namespace CpeuiBuild;

/// <summary>Command line options of the build tool.</summary>
internal sealed class Options
{
    public string? ZipVersion { get; private set; }
    public string? RepoRoot { get; private set; }
    public string? OutDir { get; private set; }
    public string? GameDir { get; private set; }
    public string? CaptureFrom { get; private set; }
    public bool Clean { get; private set; }
    public bool SkipLuaCheck { get; private set; }
    public bool ShowHelp { get; private set; }

    public static Options Parse(string[] args)
    {
        var options = new Options();
        var index = 0;
        while (index < args.Length)
        {
            var arg = args[index];
            switch (arg.ToLowerInvariant())
            {
                case "-repo":
                case "--repo":
                    options.RepoRoot = TakeValue(args, ref index, arg);
                    break;
                case "-out":
                case "--out":
                    options.OutDir = TakeValue(args, ref index, arg);
                    break;
                case "-gamedir":
                case "--gamedir":
                    options.GameDir = TakeValue(args, ref index, arg);
                    break;
                case "-capture":
                case "--capture":
                    options.CaptureFrom = TakeValue(args, ref index, arg);
                    break;
                case "-zip":
                case "--zip":
                    var zipVersion = TakeValue(args, ref index, arg).Trim();
                    if (zipVersion.Length == 0 || zipVersion.StartsWith("-", StringComparison.Ordinal))
                    {
                        throw new BuildException($"Option '{arg}' needs a version value.");
                    }

                    if (zipVersion.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    {
                        throw new BuildException($"Option '{arg}' has a version with a character that is not valid in a file name.");
                    }

                    options.ZipVersion = zipVersion;
                    break;
                case "-clean":
                case "--clean":
                    options.Clean = true;
                    index++;
                    break;
                case "-skipluacheck":
                case "--skip-lua-check":
                    options.SkipLuaCheck = true;
                    index++;
                    break;
                case "-help":
                case "--help":
                case "-h":
                case "-?":
                    options.ShowHelp = true;
                    index++;
                    break;
                default:
                    throw new BuildException($"Unknown option '{arg}'. Run with -Help to see the options.");
            }
        }

        return options;
    }

    private static string TakeValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length)
        {
            throw new BuildException($"Option '{option}' needs a value.");
        }

        var value = args[index + 1];
        index += 2;
        return value;
    }

    public static void PrintHelp()
    {
        Console.WriteLine(
            """
            CpeuiBuild - assembles the CP-EUI and InfoAddict DLC folders.

            Usage:
              community-patch-eui-ia\build.cmd [options]

            Options:
              -Repo <path>       Repository root, or the community-patch-eui-ia folder itself
                                 (default: found from the location of this tool).
              -Out <path>        Output folder (default: community-patch-eui-ia\dist).
              -GameDir <path>    Civilization V folder used for the Lua syntax check.
                                 Detected from the Steam registry and common paths when omitted.
              -Capture <path>    Regenerate eui/patches.json's patch files from an assembled DLC
                                 folder, instead of building. The path may be a folder that
                                 contains UI_bc1 (dist, a game Assets\DLC) or the UI_bc1 folder.
              -Zip <version>     Also write the release zip CP-EUI-InfoAddict-<version>.zip.
              -Clean             Remove the output folder before building.
              -SkipLuaCheck      Skip the Lua 5.1 syntax check (machines without the game).
              -Help              Show this text.

            The tool never touches UI_bc1, the (3a) folder or the (1) Community Patch folder in the
            repository; it only reads them.
            Everything this project owns lives in the community-patch-eui-ia folder.
            """);
    }
}
