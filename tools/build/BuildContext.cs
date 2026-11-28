using System.Text.Json;

namespace CpeuiBuild;

/// <summary>Resolved paths and switches for one build run.</summary>
internal sealed class BuildContext
{
    public string RepoRoot { get; }
    public string Version { get; private set; }
    public string OutRoot { get; }
    public string? GameDir { get; }
    public bool Zip { get; }
    public bool SkipLuaCheck { get; }

    public string EuiDlcRoot => Path.Combine(OutRoot, "UI_bc1");
    public string InfoAddictDlcRoot => Path.Combine(OutRoot, "InfoAddict");

    public string UiBc1SourceRoot => Path.Combine(RepoRoot, "UI_bc1");
    public string Compat3aSourceRoot => Path.Combine(RepoRoot, "(3a) VP - EUI Compatibility Files");
    public string EuiSourceRoot => Path.Combine(RepoRoot, "eui");
    public string InfoAddictSourceRoot => Path.Combine(RepoRoot, "infoaddict");

    private BuildContext(string repoRoot, string version, string outRoot, string? gameDir, bool zip, bool skipLuaCheck)
    {
        RepoRoot = repoRoot;
        Version = version;
        OutRoot = outRoot;
        GameDir = gameDir;
        Zip = zip;
        SkipLuaCheck = skipLuaCheck;
    }

    public static BuildContext Create(Options options)
    {
        var repoRoot = ResolveRepoRoot(options.RepoRoot);
        var version = (options.Version ?? ReadVersionFile(repoRoot)).Trim();
        if (version.Length == 0)
        {
            version = "dev";
        }

        var outRoot = Path.GetFullPath(options.OutDir ?? Path.Combine(repoRoot, "dist"));
        var gameDir = options.GameDir is null ? DetectGameDir() : Path.GetFullPath(options.GameDir);
        return new BuildContext(repoRoot, version, outRoot, gameDir, options.Zip, options.SkipLuaCheck);
    }

    private static string ResolveRepoRoot(string? explicitRoot)
    {
        if (explicitRoot is not null)
        {
            var full = Path.GetFullPath(explicitRoot);
            if (!Directory.Exists(Path.Combine(full, "eui")))
            {
                throw new BuildException($"The folder '{full}' does not look like the repository root (no eui folder).");
            }

            return full;
        }

        var candidate = new DirectoryInfo(AppContext.BaseDirectory);
        while (candidate is not null)
        {
            if (Directory.Exists(Path.Combine(candidate.FullName, "UI_bc1"))
                && Directory.Exists(Path.Combine(candidate.FullName, "eui")))
            {
                return candidate.FullName;
            }

            candidate = candidate.Parent;
        }

        throw new BuildException("Could not find the repository root. Run build.cmd from the repository or pass -Repo.");
    }

    private static string ReadVersionFile(string repoRoot)
    {
        var path = Path.Combine(repoRoot, "eui", "version.txt");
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

    public void Say(string text) => Console.WriteLine(text);

    public void Step(string text) => Console.WriteLine();
    public void StepDone(string text) => Console.WriteLine("  " + text);
    public void Warn(string text) => Console.WriteLine("WARN  " + text);
}
