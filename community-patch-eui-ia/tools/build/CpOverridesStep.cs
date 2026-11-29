using System.Text.Json;

namespace CpeuiBuild;

internal sealed class CpOverridesConfig
{
    public List<CpOverrideCopy> Copies { get; set; } = new();
}

internal sealed class CpOverrideCopy
{
    public string Source { get; set; } = "";
    public string Dest { get; set; } = "";
    public string? Comment { get; set; }
}

/// <summary>
/// Copies the Community Patch's own version of every user interface file that EUI also ships under
/// the same file name.
///
/// The game resolves user interface files by file name. In the single player route the Community
/// Patch is an activated mod, and its imports win over EUI's DLC files with no effort from this
/// project. In the multiplayer modpack route the Community Patch lives inside a content pack whose
/// files lose that name collision to EUI, so EUI's file would be loaded instead: EUI's tooltip stub
/// has no Community Patch functions, its tech button include reads the arguments differently, and
/// its trade screen has no Community Patch only branch. Copying the same files into this layer puts
/// them after EUI again and makes multiplayer behave like single player.
///
/// The table is explicit and the build stops in both directions: a Community Patch file that
/// collides with an EUI file name but is not listed here fails the build, and a listed file that no
/// longer collides fails it too. That is what keeps a future Community Patch or EUI release from
/// silently reintroducing the class of bug this step exists to prevent.
/// </summary>
internal static class CpOverridesStep
{
    public static void Apply(BuildContext context)
    {
        var indexPath = Path.Combine(context.EuiSourceRoot, "cp-overrides.json");
        TextFile.RequireFile(indexPath, "Community Patch override table");
        var config = JsonSerializer.Deserialize<CpOverridesConfig>(File.ReadAllText(indexPath), BuildContext.JsonOptions)
            ?? throw new BuildException($"Could not read {indexPath}.");

        if (!Directory.Exists(context.CpOverridesSourceRoot))
        {
            throw new BuildException($"Missing the Community Patch mod for its user interface files: {context.CpOverridesSourceRoot}");
        }

        var expected = ExpectedCollisions(context);

        context.Step($"Copying the Community Patch versions of the EUI user interface files into {context.EuiModRoot}");
        var configured = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var copied = 0;
        foreach (var copy in config.Copies)
        {
            var source = TextFile.RequireFile(
                Path.Combine(context.CpOverridesSourceRoot, copy.Source.Replace('/', Path.DirectorySeparatorChar)),
                "Community Patch file listed in cp-overrides.json");

            var sourceName = Path.GetFileName(source);
            var destName = Path.GetFileName(copy.Dest.Replace('/', Path.DirectorySeparatorChar));
            if (!string.Equals(sourceName, destName, StringComparison.OrdinalIgnoreCase))
            {
                throw new BuildException(
                    $"cp-overrides.json renames '{copy.Source}' to '{copy.Dest}'. The game resolves user interface files by file name, so the name must stay the same.");
            }

            if (!configured.Add(sourceName))
            {
                throw new BuildException($"cp-overrides.json lists '{sourceName}' more than once.");
            }

            if (!copy.Dest.StartsWith("Mods/", StringComparison.OrdinalIgnoreCase))
            {
                throw new BuildException(
                    $"cp-overrides.json sends '{copy.Source}' outside the mod folder ('{copy.Dest}'). Community Patch files must stay in the in-game layer, or they would also load in the front end.");
            }

            var dest = Path.GetFullPath(Path.Combine(context.EuiDlcRoot, copy.Dest.Replace('/', Path.DirectorySeparatorChar)));
            if (!dest.StartsWith(Path.GetFullPath(context.EuiDlcRoot) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new BuildException($"cp-overrides.json sends a file outside the EUI package: {copy.Dest}");
            }

            TextFile.EnsureDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(source, dest, overwrite: true);
            copied++;
        }

        var missing = expected.Keys
            .Where(name => !configured.Contains(name))
            .OrderBy(name => expected[name], StringComparer.Ordinal)
            .ToList();
        if (missing.Count > 0)
        {
            throw new BuildException(
                "The Community Patch and EUI both ship these user interface files, but eui/cp-overrides.json does not list them:\n  "
                + string.Join("\n  ", missing.Select(name => expected[name]))
                + "\nAdd each one to cp-overrides.json so the game gets the Community Patch version.");
        }

        var stale = configured
            .Where(name => !expected.ContainsKey(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        if (stale.Count > 0)
        {
            throw new BuildException(
                "eui/cp-overrides.json lists files that the Community Patch and EUI no longer both ship as UI files:\n  "
                + string.Join("\n  ", stale)
                + "\nRemove the stale entries or correct their source paths.");
        }

        context.StepDone($"{copied} Community Patch files copied.");
    }

    /// <summary>
    /// Every Community Patch Overrides file whose file name also exists anywhere in the upstream EUI
    /// download. Those are exactly the files EUI would otherwise replace in the multiplayer modpack.
    /// </summary>
    private static Dictionary<string, string> ExpectedCollisions(BuildContext context)
    {
        var euiNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(context.UiBc1SourceRoot, "*", SearchOption.AllDirectories))
        {
            euiNames.Add(Path.GetFileName(file));
        }

        var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(context.CpOverridesSourceRoot, "*", SearchOption.AllDirectories))
        {
            var name = Path.GetFileName(file);
            if (!euiNames.Contains(name))
            {
                continue;
            }

            if (!expected.TryAdd(name, Path.GetRelativePath(context.CpOverridesSourceRoot, file).Replace('\\', '/')))
            {
                throw new BuildException(
                    $"The Community Patch has two user interface files named '{name}' under {context.CpOverridesSourceRoot}; this table cannot tell them apart.");
            }
        }

        return expected;
    }
}
