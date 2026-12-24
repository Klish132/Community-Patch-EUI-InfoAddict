using System.Text.Json;
using System.Text.RegularExpressions;

namespace CpeuiBuild;

internal sealed class PatchConfig
{
    public List<PatchSpec> Patches { get; set; } = new();
}

internal sealed class PatchSpec
{
    public string Id { get; set; } = "";
    public string Source { get; set; } = "";
    public string Path { get; set; } = "";
    public string Dest { get; set; } = "";
    public string Patch { get; set; } = "";
    public string? Comment { get; set; }
}

/// <summary>
/// Applies the small unified diffs in eui/patches to the upstream Lua files.
/// Storing diffs instead of whole files keeps the repository honest about what changed,
/// and a diff that no longer applies stops the build with the failing line.
/// </summary>
internal static class PatchStep
{
    private static readonly Regex HunkHeader = new(
        @"^@@ -(?<oldStart>\d+)(?:,(?<oldCount>\d+))? \+(?<newStart>\d+)(?:,(?<newCount>\d+))? @@",
        RegexOptions.Compiled);

    public static void Apply(BuildContext context)
    {
        var config = Load(context);

        context.Step($"Applying {config.Patches.Count} UI patches");
        foreach (var spec in config.Patches)
        {
            var sourcePath = ResolveSource(context, spec);
            var patchPath = Path.Combine(context.EuiSourceRoot, "patches", spec.Patch);
            TextFile.RequireFile(patchPath, $"patch for '{spec.Id}'");

            var sourceText = TextFile.ReadNormalized(sourcePath);
            var eol = TextFile.ReadEol(sourcePath);
            var patchText = TextFile.ReadNormalized(patchPath);
            var patched = ApplyPatch(sourceText, patchText, spec.Id);

            var dest = Path.GetFullPath(Path.Combine(context.EuiDlcRoot, spec.Dest.Replace('/', Path.DirectorySeparatorChar)));
            TextFile.EnsureDirectory(Path.GetDirectoryName(dest)!);
            TextFile.WriteWithEol(dest, patched, eol);
            context.StepDone($"{spec.Id}: {spec.Path} -> {spec.Dest}");
        }
    }

    /// <summary>Reads eui/patches.json. Capture mode uses it to find the upstream file and patch of each entry.</summary>
    internal static PatchConfig Load(BuildContext context)
    {
        var indexPath = Path.Combine(context.EuiSourceRoot, "patches.json");
        TextFile.RequireFile(indexPath, "patch table");
        return JsonSerializer.Deserialize<PatchConfig>(File.ReadAllText(indexPath), BuildContext.JsonOptions)
            ?? throw new BuildException($"Could not read {indexPath}.");
    }

    internal static string ResolveSource(BuildContext context, PatchSpec spec)
    {
        var root = spec.Source switch
        {
            "3a" => context.Compat3aSourceRoot,
            "uibc1" => context.UiBc1SourceRoot,
            "cp" => context.CpOverridesSourceRoot,
            _ => throw new BuildException($"Patch '{spec.Id}' has an unknown source '{spec.Source}' (expected 3a, uibc1 or cp)."),
        };

        return TextFile.RequireFile(
            Path.Combine(root, spec.Path.Replace('/', Path.DirectorySeparatorChar)),
            $"source file for patch '{spec.Id}'");
    }

    internal static string PatchFile(BuildContext context, PatchSpec spec) =>
        Path.Combine(context.EuiSourceRoot, "patches", spec.Patch);

    /// <summary>Applies every hunk of a unified diff; no fuzz, so a changed upstream file fails loudly.</summary>
    internal static string ApplyPatch(string source, string patch, string id)
    {
        if (!source.EndsWith('\n'))
        {
            throw new BuildException($"Patch '{id}': the source file does not end with a newline, which this tool does not handle.");
        }

        var sourceLines = SplitLines(source);
        var patchLines = SplitLines(patch);
        var output = new List<string>(sourceLines.Count + 64);
        var cursor = 0;
        var index = 0;
        var hunks = 0;

        while (index < patchLines.Count)
        {
            var line = patchLines[index];
            if (!line.StartsWith("@@", StringComparison.Ordinal))
            {
                index++;
                continue;
            }

            var match = HunkHeader.Match(line);
            if (!match.Success)
            {
                throw new BuildException($"Patch '{id}': unreadable hunk header '{line}'.");
            }

            var oldStart = int.Parse(match.Groups["oldStart"].Value);
            var oldCount = match.Groups["oldCount"].Success ? int.Parse(match.Groups["oldCount"].Value) : 1;
            var newCount = match.Groups["newCount"].Success ? int.Parse(match.Groups["newCount"].Value) : 1;
            index++;

            var oldBlock = new List<string>();
            var newBlock = new List<string>();
            while (index < patchLines.Count && !patchLines[index].StartsWith("@@", StringComparison.Ordinal))
            {
                var body = patchLines[index];
                index++;
                if (body.Length == 0)
                {
                    continue;
                }

                var text = body.Length > 1 ? body[1..] : string.Empty;
                switch (body[0])
                {
                    case ' ':
                        oldBlock.Add(text);
                        newBlock.Add(text);
                        break;
                    case '-':
                        oldBlock.Add(text);
                        break;
                    case '+':
                        newBlock.Add(text);
                        break;
                    case '\\':
                        break;
                    default:
                        throw new BuildException($"Patch '{id}': unexpected line in a hunk: '{body}'.");
                }
            }

            if (oldBlock.Count != oldCount || newBlock.Count != newCount)
            {
                throw new BuildException(
                    $"Patch '{id}': hunk at source line {oldStart} declares {oldCount}/{newCount} lines but has {oldBlock.Count}/{newBlock.Count}.");
            }

            var position = oldCount == 0 ? oldStart : oldStart - 1;
            if (position < cursor)
            {
                throw new BuildException($"Patch '{id}': hunks overlap or are out of order near source line {oldStart}.");
            }

            for (var i = cursor; i < position; i++)
            {
                output.Add(sourceLines[i]);
            }

            cursor = position;
            for (var i = 0; i < oldBlock.Count; i++)
            {
                if (cursor >= sourceLines.Count || !string.Equals(sourceLines[cursor], oldBlock[i], StringComparison.Ordinal))
                {
                    var actual = cursor < sourceLines.Count ? sourceLines[cursor] : "<end of file>";
                    throw new BuildException(
                        $"Patch '{id}' does not apply: source line {cursor + 1} is '{actual}' but the patch expects '{oldBlock[i]}'.");
                }

                cursor++;
            }

            output.AddRange(newBlock);
            hunks++;
        }

        if (hunks == 0)
        {
            throw new BuildException($"Patch '{id}' contains no hunks.");
        }

        for (var i = cursor; i < sourceLines.Count; i++)
        {
            output.Add(sourceLines[i]);
        }

        return string.Join("\n", output) + "\n";
    }

    private static List<string> SplitLines(string text)
    {
        var lines = text.Split('\n').ToList();
        if (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines;
    }
}
