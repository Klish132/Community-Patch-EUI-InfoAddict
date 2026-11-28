using System.Text.Json;

namespace CpeuiBuild;

internal sealed class MergeConfig
{
    public List<MergeCopy> Copies { get; set; } = new();
    public List<MergeSkip> Skipped { get; set; } = new();
}

internal sealed class MergeCopy
{
    public string Source { get; set; } = "";
    public string Dest { get; set; } = "";
    public string? Comment { get; set; }
}

internal sealed class MergeSkip
{
    public string Source { get; set; } = "";
    public string Reason { get; set; } = "";
}

/// <summary>
/// Copies the (3a) VP - EUI compatibility layer over the EUI package.
/// The copy table is explicit so a reviewer can see every file that replaces an EUI file,
/// and so a new file in a future (3a) release stops the build instead of being ignored.
/// </summary>
internal static class MergeStep
{
    public static void Apply(BuildContext context)
    {
        var indexPath = Path.Combine(context.EuiSourceRoot, "merge.json");
        TextFile.RequireFile(indexPath, "merge table");
        var config = JsonSerializer.Deserialize<MergeConfig>(File.ReadAllText(indexPath), BuildContext.JsonOptions)
            ?? throw new BuildException($"Could not read {indexPath}.");

        context.Step($"Merging the (3a) compatibility layer into {context.EuiDlcRoot}");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var copied = 0;
        foreach (var copy in config.Copies)
        {
            var source = Path.Combine(context.Compat3aSourceRoot, copy.Source.Replace('/', Path.DirectorySeparatorChar));
            TextFile.RequireFile(source, $"(3a) file listed in merge.json");
            var dest = Path.GetFullPath(Path.Combine(context.EuiDlcRoot, copy.Dest.Replace('/', Path.DirectorySeparatorChar)));
            if (!dest.StartsWith(Path.GetFullPath(context.EuiDlcRoot) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new BuildException($"merge.json sends a file outside the EUI package: {copy.Dest}");
            }

            TextFile.EnsureDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(source, dest, overwrite: true);
            copied++;
            seen.Add(Normalize(copy.Source));
        }

        foreach (var skip in config.Skipped)
        {
            if (!File.Exists(Path.Combine(context.Compat3aSourceRoot, skip.Source.Replace('/', Path.DirectorySeparatorChar))))
            {
                throw new BuildException($"merge.json skips '{skip.Source}' but the (3a) folder has no such file.");
            }

            seen.Add(Normalize(skip.Source));
        }

        // Files listed in patches.json are accounted for as well, they are patched instead of copied.
        foreach (var patched in PatchedSources(context))
        {
            seen.Add(Normalize(patched));
        }

        var unknown = new List<string>();
        foreach (var directory in new[] { "LUA", "ImprovedTopPanel", "ImprovedTechTree", "EUI" })
        {
            var root = Path.Combine(context.Compat3aSourceRoot, directory);
            if (!Directory.Exists(root))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(context.Compat3aSourceRoot, file).Replace('\\', '/');
                if (!seen.Contains(Normalize(relative)))
                {
                    unknown.Add(relative);
                }
            }
        }

        if (unknown.Count > 0)
        {
            throw new BuildException(
                "The (3a) folder has files that merge.json does not mention:\n  " + string.Join("\n  ", unknown) +
                "\nAdd each one to Copies or Skipped so the decision is visible.");
        }

        context.StepDone($"{copied} files copied, {config.Skipped.Count} deliberately not merged.");
    }

    private static string Normalize(string relative) => relative.Replace('\\', '/');

    /// <summary>Files that patches.json takes from the (3a) folder; they are accounted for by patching.</summary>
    private static IEnumerable<string> PatchedSources(BuildContext context)
    {
        var indexPath = Path.Combine(context.EuiSourceRoot, "patches.json");
        if (!File.Exists(indexPath))
        {
            return Array.Empty<string>();
        }

        var config = JsonSerializer.Deserialize<PatchConfig>(File.ReadAllText(indexPath), BuildContext.JsonOptions);
        return config is null
            ? Array.Empty<string>()
            : config.Patches.Where(spec => spec.Source == "3a").Select(spec => spec.Path);
    }
}
