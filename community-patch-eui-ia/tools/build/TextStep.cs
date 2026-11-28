using System.Text;
using System.Xml.Linq;

namespace CpeuiBuild;

/// <summary>
/// Writes the text file the game loads from <c>Documents\My Games\Sid Meier's Civilization 5\Text</c>.
///
/// The game does not load text from a hand-made DLC package on this build (neither &lt;TextData&gt; nor
/// &lt;GameData&gt; nor an Override folder), and a mod that lives inside a DLC does not run its database
/// actions either. The Text folder is the one channel the game reads at startup regardless of what is
/// installed, in single player and multiplayer; the official Vox Populi installer ships its EUI option
/// labels and loading tips the same way. So every string this project adds is merged here once.
/// </summary>
internal static class TextStep
{
    private sealed record TextSource(string Path, string Description);

    /// <summary>Languages this project has strings for, in output order.</summary>
    private static readonly string[] LanguageOrder =
    {
        "Language_en_US",
        "Language_de_DE",
        "Language_es_ES",
        "Language_fr_FR",
        "Language_it_IT",
        "Language_ru_RU",
    };

    /// <summary>English keys the build must contain; checked after writing.</summary>
    public static readonly string[] RequiredKeys =
    {
        "TXT_KEY_ITP_TOP_PANEL_GOLD",
        "TXT_KEY_CITYVIEW_HAPPINESS_TEXT",
        "TXT_KEY_CITYVIEW_UNHAPPINESS_TEXT",
        "TXT_KEY_HAPPINESS_TOP_PANEL_VP",
        "TXT_KEY_INFOADDICT_MAIN_TITLE",
        "TXT_KEY_EUI_REQUIRES_RELOAD",
    };

    public static void Write(BuildContext context)
    {
        context.Step("Writing the Documents\\Text file");

        var sources = Sources(context);
        var strings = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var source in sources)
        {
            var sourcePath = TextFile.RequireFile(source.Path, source.Description);
            if (!seen.Add(sourcePath))
            {
                continue;
            }

            var sourceDocument = XDocument.Load(sourcePath);
            if (sourceDocument.Root is null)
            {
                throw new BuildException($"{Path.GetFileName(sourcePath)} has no root element.");
            }

            foreach (var language in sourceDocument.Root.Elements().Where(element => element.Name.LocalName.StartsWith("Language_", StringComparison.Ordinal)))
            {
                if (!strings.TryGetValue(language.Name.LocalName, out var table))
                {
                    table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    strings[language.Name.LocalName] = table;
                }

                foreach (var entry in language.Elements())
                {
                    // Some upstream files carry the key as a Tag attribute, others as a child element.
                    var tag = (string?)entry.Attribute("Tag") ?? entry.Element("Tag")?.Value;
                    if (tag is null)
                    {
                        continue;
                    }

                    var text = (entry.Element("Text")?.Value ?? string.Empty).Trim('\n', '\r', '\t', ' ');
                    // The game aborts the whole text file at the first row with an empty value
                    // ("Text may not be NULL"), and later sources win over earlier ones.
                    if (text.Length == 0)
                    {
                        continue;
                    }
                    table[tag.Trim()] = text;
                }
            }
        }

        if (!strings.TryGetValue("Language_en_US", out var english) || english.Count == 0)
        {
            throw new BuildException("None of the text sources produced English strings.");
        }

        var root = new XElement("GameData");
        root.Add(new XComment(
            " Text this project adds: EUI and Vox Populi UI strings, Improved Top Panel strings," +
            " Community Patch only fallbacks and InfoAddict. Place this file in" +
            " Documents\\My Games\\Sid Meier's Civilization 5\\Text\\ and delete the game cache."));

        var orderedLanguages = strings.Keys
            .OrderBy(name => Array.IndexOf(LanguageOrder, name) is var index && index >= 0 ? index : int.MaxValue)
            .ThenBy(name => name, StringComparer.Ordinal);

        foreach (var languageName in orderedLanguages)
        {
            var language = new XElement(languageName);
            foreach (var (tag, text) in strings[languageName].OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                language.Add(new XElement("Replace",
                    new XAttribute("Tag", tag),
                    new XElement("Text", text)));
            }

            root.Add(language);
        }

        var outputDocument = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        var textOut = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n"
                      + outputDocument.ToString().Replace("\r\n", "\n").Replace('\r', '\n');
        var outputPath = Path.Combine(context.TextOutRoot, TextFileName);
        TextFile.WriteCrlf(outputPath, textOut);

        context.StepDone($"{TextFileName}: {strings.Values.Sum(table => table.Count)} strings in {strings.Count} languages.");
    }

    public const string TextFileName = "CP-EUI-InfoAddict_Text.xml";

    private static List<TextSource> Sources(BuildContext context)
    {
        var result = new List<TextSource>
        {
            // The upstream Vox Populi UI text file: EUI option labels (the same file the official
            // installer puts in the Text folder) and the loading-screen tips. English only.
            new(Path.Combine(context.RepoRoot, "VPUI Text", "VPUI_tips_en_us.xml"), "upstream VPUI text file"),
            new(Path.Combine(context.Compat3aSourceRoot, "EUI", "EUI_text_en_us.xml"), "(3a) EUI text"),
            new(Path.Combine(context.Compat3aSourceRoot, "EUI", "NeededText.xml"), "(3a) EUI needed text"),
            new(Path.Combine(context.Compat3aSourceRoot, "ImprovedTopPanel", "Text.xml"), "(3a) Improved Top Panel text"),
            new(Path.Combine(context.EuiModSourceRoot, "Text", "CPEUI_vp_keys.xml"), "project fallback text"),
        };

        var infoAddictXml = Path.Combine(context.InfoAddictSourceRoot, "Mods", "InfoAddict (v 22)", "XML");
        foreach (var language in new[] { "EN", "DE", "ES", "FR", "IT", "RU" })
        {
            result.Add(new TextSource(
                Path.Combine(infoAddictXml, $"InfoAddictText_{language}.xml"),
                $"InfoAddict {language} text"));
        }

        return result;
    }
}
