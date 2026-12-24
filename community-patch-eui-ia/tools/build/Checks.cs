using System.Security.Cryptography;
using System.Xml.Linq;

namespace CpeuiBuild;

/// <summary>
/// All checks that must pass before an output folder counts as a build.
/// Every problem is collected and reported together so one build run shows everything wrong.
/// </summary>
internal static class Checks
{
    private sealed record Marker(string File, string Text, string Description);

    /// <summary>Files of the EUI skin this project patches; they are allowed to differ from upstream.</summary>
    private static readonly string[] PatchedSkinFiles =
    {
        "EUI_2.Civ5Pkg",
        "Options/OptionsMenu.lua",
        "GameSetup/LoadScreen.lua",
    };

    /// <summary>Files this project adds to the EUI skin tree, on top of what upstream has.</summary>
    private static readonly string[] AddedSkinFiles =
    {
        "CPEUI.Civ5Pkg",
        "Core/Highlights.xml",
    };

    public static void Run(BuildContext context)
    {
        context.Step("Checking the assembled packages");

        var problems = new List<string>();
        var euiFiles = FilesUnder(context.EuiDlcRoot);
        var infoAddictFiles = FilesUnder(context.InfoAddictDlcRoot);
        var textFiles = FilesUnder(context.TextOutRoot);

        CheckPackages(context, problems);
        CheckAuthoredXml(context, problems);
        CheckZeroBytes(problems, euiFiles.Concat(infoAddictFiles).Concat(textFiles));
        CheckEuiSkin(context, problems);
        CheckGeneratedModInfo(context, problems, context.EuiModRoot, ModInfoStep.EuiModInfoFileName, requireTextUpdates: true);
        CheckGeneratedModInfo(context, problems, context.InfoAddictTextModRoot, ModInfoStep.InfoAddictTextModInfoFileName, requireTextUpdates: true);
        CheckUniqueModFileNames(context, problems);
        CheckMarkers(context, problems);
        CheckInfoAddict(context, problems);
        CheckTextFile(context, problems);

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

            // The CP-EUI package activates the mod through a GameplaySkin; a Skin directory would
            // also load the mod files in the front end, where their libraries are not needed.
            if (Path.GetFileName(package) == "CPEUI.Civ5Pkg")
            {
                if (!document.Descendants("GameplaySkin").Elements("Directory").Any(element => element.Value.Trim() == "Mods"))
                {
                    problems.Add("CPEUI.Civ5Pkg: no GameplaySkin directory 'Mods', so nothing would activate the CP-EUI mod.");
                }

                if (document.Descendants("Skin").Any())
                {
                    problems.Add("CPEUI.Civ5Pkg: a plain Skin directory is declared; its files would also load in the front end.");
                }
            }
        }
    }

    /// <summary>
    /// Parses the XML this project authors: the package files, the generated modinfo files and the
    /// text and style sheets this project writes. Upstream EUI, (3a) and InfoAddict files are not
    /// parsed: some are deliberate stubs or carry repeated attributes that the game tolerates.
    /// </summary>
    private static void CheckAuthoredXml(BuildContext context, List<string> problems)
    {
        var authored = new List<string>();
        authored.AddRange(Directory.EnumerateFiles(context.EuiDlcRoot, "*.Civ5Pkg", SearchOption.TopDirectoryOnly));
        authored.AddRange(Directory.EnumerateFiles(context.InfoAddictDlcRoot, "*.Civ5Pkg", SearchOption.TopDirectoryOnly));
        authored.Add(Path.Combine(context.EuiModRoot, "Text", "CPEUI_vp_keys.xml"));
        authored.Add(Path.Combine(context.EuiDlcRoot, "Core", "Highlights.xml"));
        authored.AddRange(Directory.EnumerateFiles(context.EuiModRoot, "*.modinfo", SearchOption.TopDirectoryOnly));
        authored.AddRange(Directory.EnumerateFiles(context.InfoAddictTextModRoot, "*.modinfo", SearchOption.TopDirectoryOnly));

        foreach (var file in authored)
        {
            if (!File.Exists(file))
            {
                problems.Add($"Expected authored XML file is missing: {Relative(context, file)}");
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

    /// <summary>
    /// The EUI skin must stay the EUI skin: only the files this project deliberately patches or adds
    /// may differ from the upstream download. That is what keeps EUI's front-end screens and
    /// libraries loading their own code instead of the mod's in-game variants.
    /// </summary>
    private static void CheckEuiSkin(BuildContext context, List<string> problems)
    {
        var upstream = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(context.UiBc1SourceRoot, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(context.UiBc1SourceRoot, file).Replace(Path.DirectorySeparatorChar, '/');
            upstream[relative] = file;
        }

        var patched = new HashSet<string>(PatchedSkinFiles, StringComparer.OrdinalIgnoreCase);
        foreach (var (relative, source) in upstream)
        {
            var built = Path.Combine(context.EuiDlcRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(built))
            {
                problems.Add($"UI_bc1/{relative}: missing from the EUI skin.");
                continue;
            }

            if (!patched.Contains(relative) && !SameBytes(source, built))
            {
                problems.Add($"UI_bc1/{relative}: differs from upstream EUI but nothing in patches.json patches it.");
            }
        }

        var added = new HashSet<string>(AddedSkinFiles, StringComparer.OrdinalIgnoreCase);
        foreach (var file in FilesUnder(context.EuiDlcRoot))
        {
            var relative = Path.GetRelativePath(context.EuiDlcRoot, file).Replace(Path.DirectorySeparatorChar, '/');
            if (relative.StartsWith("Mods/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!upstream.ContainsKey(relative) && !added.Contains(relative))
            {
                problems.Add($"UI_bc1/{relative}: not part of upstream EUI and not a known addition.");
            }
        }

        foreach (var removed in new[] { "LUA", "ImprovedTopPanel", "ImprovedTechTree" })
        {
            if (Directory.Exists(Path.Combine(context.EuiDlcRoot, removed)))
            {
                problems.Add($"UI_bc1/{removed}: the (3a) files belong in Mods/CP-EUI, not in the EUI skin.");
            }
        }

        var skinLibrary = Path.Combine(context.EuiDlcRoot, "Core", "EUI_tooltip_library.lua");
        if (File.Exists(skinLibrary) && !File.ReadAllText(skinLibrary).Contains("PushScratchDeal", StringComparison.Ordinal))
        {
            problems.Add("UI_bc1/Core/EUI_tooltip_library.lua is not the upstream EUI library; the mod's in-game copy belongs in Mods/CP-EUI.");
        }
    }

    /// <summary>
    /// Checks a generated modinfo against the folder it describes: every listed file exists with the
    /// listed md5, every file in the folder is listed, and every text file is loaded by an action.
    /// </summary>
    private static void CheckGeneratedModInfo(BuildContext context, List<string> problems, string modRoot, string modInfoName, bool requireTextUpdates)
    {
        var modinfo = Path.Combine(modRoot, modInfoName);
        if (!File.Exists(modinfo))
        {
            problems.Add($"Missing generated modinfo: {Relative(context, modinfo)}");
            return;
        }

        XDocument document;
        try
        {
            document = XDocument.Load(modinfo);
        }
        catch (Exception exception)
        {
            problems.Add($"{Relative(context, modinfo)}: {exception.Message}");
            return;
        }

        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var updates = new HashSet<string>(
            document.Descendants("UpdateDatabase").Select(element => element.Value.Trim()),
            StringComparer.OrdinalIgnoreCase);

        var files = document.Descendants("File").ToList();
        if (files.Count == 0)
        {
            problems.Add($"{Relative(context, modinfo)} lists no files.");
            return;
        }

        foreach (var element in files)
        {
            var relative = element.Value.Trim();
            var import = (string?)element.Attribute("import") ?? "0";
            var expected = (string?)element.Attribute("md5");
            var path = Path.Combine(modRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            listed.Add(relative);

            if (!File.Exists(path))
            {
                problems.Add($"{Relative(context, modinfo)}: file '{relative}' is missing.");
                continue;
            }

            if (expected is not null)
            {
                var actual = Md5Upper(path);
                if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                {
                    problems.Add($"{Relative(context, modinfo)}: '{relative}' does not match its md5.");
                }
            }

            if (import == "0" && requireTextUpdates && !updates.Contains(relative))
            {
                problems.Add($"{Relative(context, modinfo)}: '{relative}' is a database file but no UpdateDatabase action loads it.");
            }
        }

        foreach (var file in FilesUnder(modRoot))
        {
            var relative = Path.GetRelativePath(modRoot, file).Replace(Path.DirectorySeparatorChar, '/');
            if (string.Equals(relative, modInfoName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!listed.Contains(relative))
            {
                problems.Add($"{Relative(context, modinfo)}: the folder has '{relative}' but the modinfo does not list it.");
            }
        }

        foreach (var update in updates)
        {
            if (!listed.Contains(update))
            {
                problems.Add($"{Relative(context, modinfo)}: UpdateDatabase loads '{update}', which is not listed as a file.");
            }
        }
    }

    /// <summary>
    /// The game resolves user interface files by file name, so two files with the same name inside the
    /// CP-EUI mod would leave it to the game which one loads. The (3a) replacements and the Community
    /// Patch files must therefore all keep distinct names inside the mod folder.
    /// </summary>
    private static void CheckUniqueModFileNames(BuildContext context, List<string> problems)
    {
        var duplicates = FilesUnder(context.EuiModRoot)
            .GroupBy(file => Path.GetFileName(file), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1);
        foreach (var group in duplicates)
        {
            problems.Add(
                $"Mods/CP-EUI has more than one file named '{group.Key}': "
                + string.Join(", ", group.Select(file => Path.GetRelativePath(context.EuiModRoot, file).Replace('\\', '/'))));
        }
    }

    private static void CheckMarkers(BuildContext context, List<string> problems)    {
        var markers = new[]
        {
            new Marker("Mods/CP-EUI/LUA/DiploCorner.lua", "Exe.TryScheduleResync", "Force Resync scheduler call"),
            new Marker("Mods/CP-EUI/LUA/DiploCorner.lua", "Exe.CanScheduleResync", "Force Resync availability check"),
            new Marker("Mods/CP-EUI/LUA/DiploCorner.xml", "ForceResyncButton", "Force Resync button control"),
            new Marker("Mods/CP-EUI/LUA/DiploCorner.lua", "GetNumSpies() > 0", "espionage button check includes ordinary spies"),
            new Marker("Mods/CP-EUI/LUA/DiploCorner.lua", "if Game.IsCustomModOption(\"BALANCE_SPY_POINTS\") then", "spy-point tooltip is Vox Populi only"),
            new Marker("Mods/CP-EUI/ImprovedTopPanel/TopPanel.lua", "CPEUI_HappinessText", "CP-only happiness display"),
            new Marker("Mods/CP-EUI/ImprovedTopPanel/TopPanel.lua", "show the count and name of each luxury that gives happiness", "CP-only happiness tooltip lists luxury counts and names"),
            new Marker("Mods/CP-EUI/ImprovedTopPanel/TopPanel.lua", "BALANCE_VP", "Vox Populi / CP switch"),
            new Marker("Mods/CP-EUI/ImprovedTopPanel/TopPanel.lua", "TXT_KEY_UNIT_SUPPLY_REACHED_TOOLTIP", "Community Patch supply tooltip"),
            new Marker("Mods/CP-EUI/ImprovedTopPanel/TopPanel.lua", "if not CPEUI_IS_VP then", "CP-only branches in the top panel"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "not MOD_BALANCE_VP", "Community Patch only city view hides the Vox Populi happiness rows"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "if city:IsPuppet() or not MOD_BALANCE_VP then", "free-specialist row is Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "MOD_BALANCE_VP and not isDisabled and orderID == OrderTypes.ORDER_CONSTRUCT", "purchase building tooltip is Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "MOD_BALANCE_VP and not isDisabled and orderID == OrderTypes.ORDER_TRAIN", "purchase unit tooltip is Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "comparable yields are a Vox Populi display", "specialist yields keep the real modifier"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "if MOD_BALANCE_VP and itemInfo then", "production-queue gold button is Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "if MOD_BALANCE_VP and UI.ShiftKeyDown() then", "multi-city buying is Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "elseif MOD_BALANCE_VP and wParam == Keys.H", "hide-building key is Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/CityView.lua", "not MOD_BALANCE_VP or city:GetNumHiddenBuildings() == 0", "Unhide button is Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/CityBannerManager.lua", "if MOD_BALANCE_VP then", "Community Patch only city banners hide the Vox Populi happiness icon"),
            new Marker("Mods/CP-EUI/LUA/CityBannerManager.lua", "the range and indirect-fire rows below are Vox Populi only", "banner bombard rows are Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/CityStateDiploPopup.lua", "a Community Patch only game gets the conventional Gold/Faith gifts", "City-State first-contact gift text for both game modes"),
            new Marker("Mods/CP-EUI/LUA/CityStateDiploPopup.lua", "TXT_KEY_CITY_STATE_GIFT_FIRST", "conventional City-State gift text"),
            new Marker("Mods/CP-EUI/LUA/LeaderHeadRoot.lua", "InfoAddictInit", "InfoAddict start hook"),
            new Marker("Mods/CP-EUI/LUA/LeaderHeadRoot.lua", "war weariness is a Vox Populi mechanic", "leader war tooltip war-weariness rows are Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/LeaderHeadRoot.lua", "if Game.IsCustomModOption(\"BALANCE_VP\") then", "war-weariness guard in the leader screen"),
            new Marker("Mods/CP-EUI/LUA/NotificationPanel.lua", "war weariness is a Vox Populi mechanic", "notification war tooltip war-weariness rows are Vox Populi only"),
            new Marker("Mods/CP-EUI/LUA/NotificationPanel.lua", "if Game.IsCustomModOption(\"BALANCE_VP\") then", "war-weariness guard in the notification panel"),
            new Marker("Mods/CP-EUI/LUA/EUI_tooltip_library.lua", "pcall( UI.GetScratchDeal )", "front-end guard for the scratch deal"),
            new Marker("Mods/CP-EUI/LUA/InfoTooltipInclude.lua", "GetBorderGrowthTooltip", "Community Patch tooltip functions the city view calls"),
            new Marker("Mods/CP-EUI/LUA/TechButtonInclude.lua", "AddSmallButtonsToTechButton", "Community Patch tech button code the tech tree calls"),
            new Marker("Mods/CP-EUI/LUA/TechButtonInclude.lua", "EUI.GetHelpTextForImprovement", "top-left research panel and tech tree improvement buttons use EUI's full tooltip"),
            new Marker("Mods/CP-EUI/ImprovedTechTree/TechTree.lua", "EUI.GetHelpTextForImprovement", "tech tree improvement buttons use EUI's full tooltip"),
            new Marker("Mods/CP-EUI/ImprovedTechTree/TechTree.lua", "the Community Patch improvement tooltip only shows the pre-written Help text", "improvement tooltip rationale"),
            new Marker("Mods/CP-EUI/LUA/TradeLogic.lua", "MOD_BALANCE_VP", "Community Patch trade screen with the Community Patch only map trading guard"),
            new Marker("Mods/CP-EUI/LUA/TradeLogic.lua", "if bShowMap then", "map trading is skipped when no team can trade maps"),
            new Marker("Options/OptionsMenu.lua", "ZMP_ApplyEuiOptionLabels", "EUI option labels"),
            new Marker("GameSetup/LoadScreen.lua", "MapModData = nil", "MapModData reset"),
            new Marker("Core/Highlights.xml", "<Highlights", "highlight styles"),
            new Marker("Mods/CP-EUI/Text/CPEUI_vp_keys.xml", "Language_en_US", "fallback text keys"),
            new Marker("EUI_2.Civ5Pkg", "<Priority>350</Priority>", "EUI priority above the multiplayer modpack"),
            new Marker("CPEUI.Civ5Pkg", "<Priority>360</Priority>", "project package priority above EUI"),
            new Marker("CPEUI.Civ5Pkg", "<GameplaySkin>", "the package activates the CP-EUI mod"),
            new Marker("Mods/CP-EUI/CPEUI.modinfo", "<UpdateDatabase>", "the mod loads its text at game start"),
            new Marker("Mods/CP-EUI/CPEUI.modinfo", "Text/CPEUI_vp_keys.xml", "fallback text keys are loaded"),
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

        foreach (var file in FilesUnder(context.EuiDlcRoot).Concat(FilesUnder(context.InfoAddictDlcRoot)))
        {
            if (File.ReadAllText(file).Contains("RevealStartingArea", StringComparison.Ordinal))
            {
                problems.Add($"{Relative(context, file)} still mentions the removed settler vision code.");
            }
        }

        var removed = new[]
        {
            new Marker("Mods/CP-EUI/LUA/CityStateDiploPopup.lua", "GiveStackCSD", "the removed CSD gift stack"),
            new Marker("Mods/CP-EUI/LUA/CityStateDiploPopup.lua", "DenyInfluenceButton", "the removed CSD-only Deny Influence button"),
            new Marker("Mods/CP-EUI/LUA/CityStateDiploPopup.xml", "GiveStackCSD", "the removed CSD gift stack"),
        };

        foreach (var marker in removed)
        {
            var path = Path.Combine(context.EuiDlcRoot, marker.File.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(path) && File.ReadAllText(path).Contains(marker.Text, StringComparison.Ordinal))
            {
                problems.Add($"{marker.File} still contains '{marker.Text}' ({marker.Description}). The CSD stack repeats the normal gift menu control IDs, so it must stay removed.");
            }
        }
    }

    /// <summary>
    /// The Documents\Text file is the only text channel this game build reads for a hand-made DLC, so a
    /// build without it would show raw TXT_KEY_ names everywhere. Check that it exists, parses and
    /// carries the keys the screens look up.
    /// </summary>
    private static void CheckTextFile(BuildContext context, List<string> problems)
    {
        var path = Path.Combine(context.TextOutRoot, TextStep.TextFileName);
        if (!File.Exists(path))
        {
            problems.Add($"Missing {TextStep.TextFileName} in the Text folder output.");
            return;
        }

        XDocument document;
        try
        {
            document = XDocument.Load(path);
        }
        catch (Exception exception)
        {
            problems.Add($"{Relative(context, path)}: {exception.Message}");
            return;
        }

        var english = document.Root?.Elements().FirstOrDefault(element => element.Name.LocalName == "Language_en_US");
        if (english is null)
        {
            problems.Add($"{TextStep.TextFileName}: no Language_en_US section.");
            return;
        }

        var tags = new HashSet<string>(
            english.Elements().Select(element => (string?)element.Attribute("Tag") ?? string.Empty),
            StringComparer.Ordinal);
        foreach (var key in TextStep.RequiredKeys)
        {
            if (!tags.Contains(key))
            {
                problems.Add($"{TextStep.TextFileName}: missing '{key}'.");
            }
        }

        if (tags.Count < 500)
        {
            problems.Add($"{TextStep.TextFileName}: only {tags.Count} English strings; the sources did not all load.");
        }
    }

    private static void CheckInfoAddict(BuildContext context, List<string> problems)
    {
        var sourceRoot = Path.Combine(context.InfoAddictSourceRoot, "Mods", "InfoAddict (v 22)");
        var builtRoot = context.InfoAddictModRoot;
        var modinfo = Path.Combine(builtRoot, "InfoAddict (v 22).modinfo");
        if (!File.Exists(modinfo))
        {
            problems.Add("The InfoAddict DLC has no modinfo file.");
            return;
        }

        try
        {
            var document = XDocument.Load(modinfo);
            var files = document.Descendants("File").ToList();
            if (files.Count == 0)
            {
                problems.Add("InfoAddict modinfo lists no files.");
            }

            foreach (var element in files)
            {
                var relative = element.Value.Trim();
                var path = Path.Combine(builtRoot, relative.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(path))
                {
                    problems.Add($"InfoAddict: file '{relative}' from its modinfo is missing.");
                }
            }
        }
        catch (Exception exception)
        {
            problems.Add($"InfoAddict modinfo: {exception.Message}");
        }

        // InfoAddict must ship byte-identical to its download; only the packaging around it is ours.
        var sourceFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
        {
            sourceFiles[Path.GetRelativePath(sourceRoot, file).Replace(Path.DirectorySeparatorChar, '/')] = file;
        }

        var builtFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in FilesUnder(builtRoot))
        {
            builtFiles[Path.GetRelativePath(builtRoot, file).Replace(Path.DirectorySeparatorChar, '/')] = file;
        }

        foreach (var (relative, source) in sourceFiles)
        {
            if (!builtFiles.TryGetValue(relative, out var built))
            {
                problems.Add($"InfoAddict: '{relative}' is missing from the DLC.");
            }
            else if (!SameBytes(source, built))
            {
                problems.Add($"InfoAddict: '{relative}' is not byte-identical to the mod download.");
            }
        }

        if (builtFiles.Count != sourceFiles.Count)
        {
            problems.Add("InfoAddict: the DLC folder does not match the mod download file list.");
        }
    }

    private static bool SameBytes(string left, string right)
    {
        if (new FileInfo(left).Length != new FileInfo(right).Length)
        {
            return false;
        }

        return File.ReadAllBytes(left).AsSpan().SequenceEqual(File.ReadAllBytes(right));
    }

    private static string Md5Upper(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(MD5.HashData(stream));
    }
}
