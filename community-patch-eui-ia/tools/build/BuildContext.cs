using System.Text.Json;

namespace CpeuiBuild;

/// <summary>Resolved paths and switches for one build run.</summary>
internal sealed class BuildContext
{
    /// <summary>The one folder in the repository that this project owns.</summary>
    public const string ProjectFolderName = "community-patch-eui-ia";

    /// <summary>Repository root: the fork of Community-Patch-DLL that also holds the upstream inputs.</summary>
    public string RepoRoot { get; }

    /// <summary>Project folder: this project's sources, docs and build tooling.</summary>
    public string ProjectRoot { get; }

    public string Version { get; private set; }
    public string OutRoot { get; }
    public string? GameDir { get; }
    public bool Zip { get; }
    public bool SkipLuaCheck { get; }

    /// <summary>Suppresses the step log, used when the capture mode verifies itself with a rebuild.</summary>
    public bool Quiet { get; }

    public string EuiDlcRoot => Path.Combine(OutRoot, "UI_bc1");
    public string InfoAddictDlcRoot => Path.Combine(OutRoot, "InfoAddict");

    /// <summary>The text file for Documents\My Games\Sid Meier's Civilization 5\Text.</summary>
    public string TextOutRoot => Path.Combine(OutRoot, "Text");

    /// <summary>The CP-EUI mod inside the EUI package: the game loads its user interface after EUI's.</summary>
    public string EuiModRoot => Path.Combine(EuiDlcRoot, "Mods", "CP-EUI");

    public string InfoAddictModRoot => Path.Combine(InfoAddictDlcRoot, "Mods", "InfoAddict (v 22)");

    /// <summary>The companion mod that loads InfoAddict's text, because the mod inside its DLC cannot.</summary>
    public string InfoAddictTextModRoot => Path.Combine(InfoAddictDlcRoot, "Mods", "InfoAddict Text");

    public string UiBc1SourceRoot => Path.Combine(RepoRoot, "UI_bc1");
    public string Compat3aSourceRoot => Path.Combine(RepoRoot, "(3a) VP - EUI Compatibility Files");

    /// <summary>The Community Patch mod's own user interface files for EUI, under its Overrides folder.</summary>
    public string CpOverridesSourceRoot => Path.Combine(RepoRoot, "(1) Community Patch", "Core Files", "Overrides");

    public string EuiSourceRoot => Path.Combine(ProjectRoot, "eui");

    /// <summary>Files this project authors that belong to the CP-EUI mod (they are copied into Mods/CP-EUI).</summary>
    public string EuiModSourceRoot => Path.Combine(ProjectRoot, "eui", "mod");

    public string InfoAddictSourceRoot => Path.Combine(ProjectRoot, "infoaddict");
    public string DocsRoot => Path.Combine(ProjectRoot, "docs");

    private BuildContext(
        string repoRoot,
        string projectRoot,
        string version,
        string outRoot,
        string? gameDir,
        bool zip,
        bool skipLuaCheck,
        bool quiet)
    {
        RepoRoot = repoRoot;
        ProjectRoot = projectRoot;
        Version = version;
        OutRoot = outRoot;
        GameDir = gameDir;
        Zip = zip;
        SkipLuaCheck = skipLuaCheck;
        Quiet = quiet;
    }

    public static BuildContext Create(Options options)
    {
        var (repoRoot, projectRoot) = ResolveRoots(options.RepoRoot);
        var version = (options.Version ?? ReadVersionFile(projectRoot)).Trim();
        if (version.Length == 0)
        {
            version = "dev";
        }

        var outRoot = Path.GetFullPath(options.OutDir ?? Path.Combine(projectRoot, "dist"));
        var gameDir = options.GameDir is null ? DetectGameDir() : Path.GetFullPath(options.GameDir);
        return new BuildContext(repoRoot, projectRoot, version, outRoot, gameDir, options.Zip, options.SkipLuaCheck, quiet: false);
    }

    /// <summary>The same context, assembling into another folder without a step log.</summary>
    public BuildContext WithOutRoot(string outRoot) =>
        new(RepoRoot, ProjectRoot, Version, Path.GetFullPath(outRoot), GameDir, zip: false, SkipLuaCheck, quiet: true);

    private static (string RepoRoot, string ProjectRoot) ResolveRoots(string? explicitRoot)
    {
        if (explicitRoot is not null)
        {
            var full = Path.GetFullPath(explicitRoot);
            if (IsRepoRoot(full))
            {
                return (full, Path.Combine(full, ProjectFolderName));
            }

            if (IsProjectRoot(full))
            {
                var parent = Directory.GetParent(full)?.FullName;
                if (parent is null || !Directory.Exists(Path.Combine(parent, "UI_bc1")))
                {
                    throw new BuildException($"The folder '{full}' is the project folder, but the repository root above it has no UI_bc1 folder.");
                }

                return (parent, full);
            }

            throw new BuildException(
                $"'{full}' is neither the repository root (UI_bc1 and {ProjectFolderName} folders) nor the {ProjectFolderName} folder itself.");
        }

        var candidate = new DirectoryInfo(AppContext.BaseDirectory);
        while (candidate is not null)
        {
            if (IsProjectRoot(candidate.FullName))
            {
                var parent = candidate.Parent?.FullName;
                if (parent is null || !Directory.Exists(Path.Combine(parent, "UI_bc1")))
                {
                    throw new BuildException($"Found the project folder '{candidate.FullName}', but the repository root above it has no UI_bc1 folder.");
                }

                return (parent, candidate.FullName);
            }

            if (IsRepoRoot(candidate.FullName))
            {
                return (candidate.FullName, Path.Combine(candidate.FullName, ProjectFolderName));
            }

            candidate = candidate.Parent;
        }

        throw new BuildException("Could not find the repository root. Run the build from the repository or pass -Repo.");
    }

    private static bool IsProjectRoot(string folder) =>
        Directory.Exists(Path.Combine(folder, "eui"))
        && Directory.Exists(Path.Combine(folder, "infoaddict"))
        && Directory.Exists(Path.Combine(folder, "tools", "build"));

    private static bool IsRepoRoot(string folder) =>
        Directory.Exists(Path.Combine(folder, "UI_bc1"))
        && Directory.Exists(Path.Combine(folder, ProjectFolderName, "eui"));

    private static string ReadVersionFile(string projectRoot)
    {
        var path = Path.Combine(projectRoot, "eui", "version.txt");
        return File.Exists(path) ? File.ReadAllText(path).Trim() : "dev";
    }

    private static string? DetectGameDir()
    {
        var candidates = new List<string>();
        foreach (var key in new[] { @"SOFTWARE\WOW6432Node\Valve\Steam", @"SOFTWARE\Valve\Steam" })
        {
            var steam = ReadRegistryValue(key, "InstallPath");
            if (steam is not null)
            {
                candidates.Add(Path.Combine(steam, "steamapps", "common", "Sid Meier's Civilization V"));
            }
        }

        candidates.Add(@"D:\SteamLibrary\steamapps\common\Sid Meier's Civilization V");
        candidates.Add(@"C:\Program Files (x86)\Steam\steamapps\common\Sid Meier's Civilization V");
        candidates.Add(@"C:\Program Files\Steam\steamapps\common\Sid Meier's Civilization V");

        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "lua51_Win32.dll")))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string? ReadRegistryValue(string keyPath, string name)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(keyPath);
            return key?.GetValue(name) as string;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public void Say(string text)
    {
        if (!Quiet)
        {
            Console.WriteLine(text);
        }
    }

    public void Step(string text)
    {
        if (!Quiet)
        {
            Console.WriteLine();
        }
    }

    public void StepDone(string text)
    {
        if (!Quiet)
        {
            Console.WriteLine("  " + text);
        }
    }

    public void Warn(string text)
    {
        if (!Quiet)
        {
            Console.WriteLine("WARN  " + text);
        }
    }
}
