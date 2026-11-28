using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace CpeuiBuild;

/// <summary>
/// All checks that must pass before an output folder counts as a build.
/// Every problem is collected and reported together so one build run shows everything wrong.
/// </summary>
internal static class Checks
{
    private sealed record Marker(string File, string Text, string Description);

    public static void Run(BuildContext context)
    {
        context.Step("Checking the assembled packages");

        var problems = new List<string>();
        var euiFiles = FilesUnder(context.EuiDlcRoot);
        var infoAddictFiles = FilesUnder(context.InfoAddictDlcRoot);

        CheckPackages(context, problems);
        CheckAuthoredXml(context, problems, euiFiles);
        CheckZeroBytes(problems, euiFiles.Concat(infoAddictFiles));
        CheckDuplicates(problems, context.EuiDlcRoot);
        CheckMarkers(context, problems);
        CheckInfoAddictModinfo(context, problems);

        var luaFiles = euiFiles.Concat(infoAddictFiles)
            .Where(file => file.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var checkedLua = LuaSyntaxCheck.Check(context, luaFiles);

        if (problems.Count > 0)
        {
            throw new BuildException("Package checks failed:\n  " + string.Join("\n  ", problems));
        }

        context.StepDone($"{euiFiles.Count + infoAddictFiles.Count} files checked, {checkedLua} Lua files compiled.");
    }

    public static string Fingerprint(BuildContext context)
    {
        var entries = FilesUnder(context.EuiDlcRoot)
            .Concat(FilesUnder(context.InfoAddictDlcRoot))
            .Select(file => (Path: Path.GetRelativePath(context.OutRoot, file).Replace('\\', '/'), Hash: TextFile.Sha256(file)))
            .Where(entry => entry.Path != "UI_bc1/CPEUI/CPEUI_BuildInfo.lua")
            .OrderBy(entry => entry.Path, StringComparer.Ordinal)
            .ToList();

        var builder = new StringBuilder();
        foreach (var entry in entries)
        {
            builder.Append(entry.Path).Append('\n').Append(entry.Hash).Append('\n');
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(hash)[..8].ToLowerInvariant();
    }

    public static List<string> FilesUnder(string root)
    {
        if (!Directory.Exists(root))
        {
            return new List<string>();
        }

        return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal).ToList();
    }

    public static string Relative(BuildContext context, string path) =>
        Path.GetRelativePath(context.OutRoot, path).Replace('\\', '/');

    private static void CheckPackages(BuildContext context, List<string> problems)
    {
        var packages = new List<string>();
        packages.AddRange(Directory.EnumerateFiles(context.EuiDlcRoot, "*.Civ5Pkg"));
        packages.AddRange(Directory.EnumerateFiles(context.InfoAddictDlcRoot, "*.Civ5Pkg"));
        if (packages.Count == 0)
        {
            problems.Add("No .Civ5Pkg file was produced.");
            return;
        }

        foreach (var package in packages)
        {
            XDocument document;
            try
            {
                document = XDocument.Load(package);
            }
            catch (Exception exception)
            {
                problems.Add($"{Relative(context, package)}: {exception.Message}");
                continue;
            }

            var packageFolder = Path.GetDirectoryName(package)!;
            foreach (var element in document.Descendants("Directory"))
            {
                var directory = Path.Combine(packageFolder, element.Value.Trim());
                if (!Directory.Exists(directory))
                {
                    problems.Add($"{Relative(context, package)}: directory '{element.Value.Trim()}' does not exist.");
                    continue;
                }

                if (!Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Any())
                {
                    problems.Add($"{Relative(context, package)}: directory '{element.Value.Trim()}' is empty.");
                }
            }

            foreach (var element in document.Descendants("TextData"))
            {
                var file = Path.Combine(packageFolder, element.Value.Trim());
                if (!File.Exists(file))
                {
                    problems.Add($"{Relative(context, package)}: text file '{element.Value.Trim()}' does not exist.");
                }
            }
        }
    }

    /// <summary>
    /// Parses the XML this project authors, such as the package files and the text files.
    /// Upstream EUI and (3a) files are not parsed: several of them are deliberate stubs or contain
    /// repeated attributes that the game tolerates, and they are byte-identical to their source.
    /// </summary>
    private static void CheckAuthoredXml(BuildContext context, List<string> problems, List<string> files)
    {
        var textFolder = Path.Combine(context.EuiDlcRoot, "Text");
        var addedFolder = Path.Combine(context.EuiDlcRoot, "CPEUI") + Path.DirectorySeparatorChar;

        foreach (var file in files)
        {
            var isPackage = file.EndsWith(".Civ5Pkg", StringComparison.OrdinalIgnoreCase);
            var isAddedXml = file.StartsWith(addedFolder, StringComparison.OrdinalIgnoreCase)
                             && file.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);
            var isText = string.Equals(Path.GetDirectoryName(file), textFolder, StringComparison.OrdinalIgnoreCase)
                         && file.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);
            if (!isPackage && !isAddedXml && !isText)
            {
                continue;
            }

            try
            {
                XDocument.Load(file);
            }
            catch (Exception exception)
            {
                problems.Add($"{Relative(context, file)}: {exception.Message}");
            }
        }
    }

    private static void CheckZeroBytes(List<string> problems, IEnumerable<string> files)
    {
        foreach (var file in files)
        {
            if (new FileInfo(file).Length == 0)
            {
                problems.Add($"{file}: file is empty.");
            }
        }
    }

    private static void CheckDuplicates(List<string> problems, string euiRoot)
    {
        var added = Path.Combine(euiRoot, "CPEUI");
        if (!Directory.Exists(added))
        {
            problems.Add("The CPEUI folder was not written into the EUI package.");
            return;
        }

        var others = new HashSet<string>(
            FilesUnder(euiRoot)
                .Where(file => !file.StartsWith(added + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                .Select(Path.GetFileName)
                .Where(name => name is not null)!,
            StringComparer.OrdinalIgnoreCase);

        foreach (var file in FilesUnder(added))
        {
            var name = Path.GetFileName(file);
            if (others.Contains(name))
            {
                problems.Add($"CPEUI/{name} would duplicate a file that already exists in the EUI package.");
            }
        }
    }

    private static void CheckMarkers(BuildContext context, List<string> problems)
    {
        var markers = new[]
        {
            new Marker("CPEUI/DiploCorner.lua", "Exe.TryScheduleResync", "Force Resync scheduler call"),
            new Marker("CPEUI/DiploCorner.lua", "[CP-EUI]", "build stamp"),
            new Marker("CPEUI/DiploCorner.lua", "Exe.CanScheduleResync", "Force Resync availability check"),
            new Marker("NotificationPanel/DiploCorner.xml", "ForceResyncButton", "Force Resync button control"),
            new Marker("TopPanel/TopPanel.lua", "CPEUI_HappinessText", "CP-only happiness display"),
            new Marker("TopPanel/TopPanel.lua", "BALANCE_VP", "Vox Populi / CP switch"),
            new Marker("LeaderHead/LeaderHeadRoot.lua", "InfoAddictInit", "InfoAddict start hook"),
            new Marker("Options/OptionsMenu.lua", "ZMP_ApplyEuiOptionLabels", "EUI option labels"),
            new Marker("GameSetup/LoadScreen.lua", "MapModData = nil", "MapModData reset"),
            new Marker("Core/Highlights.xml", "<Highlights", "highlight styles"),
            new Marker("Text/CPEUI_vp_keys.xml", "Language_en_US", "fallback text keys"),
        };

        foreach (var marker in markers)
        {
            var path = Path.Combine(context.EuiDlcRoot, marker.File.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path))
            {
                problems.Add($"Missing {marker.File} ({marker.Description}).");
                continue;
            }

            if (!File.ReadAllText(path).Contains(marker.Text, StringComparison.Ordinal))
            {
                problems.Add($"{marker.File} does not contain '{marker.Text}' ({marker.Description}).");
            }
        }

        foreach (var file in FilesUnder(context.EuiDlcRoot))
        {
            if (File.ReadAllText(file).Contains("RevealStartingArea", StringComparison.Ordinal))
            {
                problems.Add($"{Relative(context, file)} still mentions the removed settler vision code.");
            }
        }
    }

    private static void CheckInfoAddictModinfo(BuildContext context, List<string> problems)
    {
        var modRoot = Path.Combine(context.InfoAddictDlcRoot, "Mods", "InfoAddict (v 22)");
        var modinfo = Path.Combine(modRoot, "InfoAddict (v 22).modinfo");
        if (!File.Exists(modinfo))
        {
            problems.Add("The InfoAddict DLC has no modinfo file.");
            return;
        }

        XDocument document;
        try
        {
            document = XDocument.Load(modinfo);
        }
        catch (Exception exception)
        {
            problems.Add($"InfoAddict modinfo: {exception.Message}");
            return;
        }

        var files = document.Descendants("File").ToList();
        foreach (var element in files)
        {
            var expected = (string?)element.Attribute("md5");
            var relative = element.Value.Trim();
            var path = Path.Combine(modRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path))
            {
                problems.Add($"InfoAddict: file '{relative}' from its modinfo is missing.");
                continue;
            }

            if (expected is null)
            {
                continue;
            }

            using var stream = File.OpenRead(path);
            var actual = Convert.ToHexString(MD5.HashData(stream));
            if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            {
                problems.Add($"InfoAddict: '{relative}' does not match the md5 in its modinfo (the game checks this).");
            }
        }

        if (files.Count == 0)
        {
            problems.Add("InfoAddict modinfo lists no files.");
        }
    }
}
