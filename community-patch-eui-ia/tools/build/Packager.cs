using System.IO.Compression;
using System.Text;

namespace CpeuiBuild;

/// <summary>Writes the generated files that belong to a build: the checksums and the release zip.</summary>
internal static class Packager
{
    private static readonly string[] ForbiddenExtensions = { ".ps1", ".bat", ".cmd", ".exe", ".dll", ".py" };

    public static string WriteChecksums(BuildContext context)
    {
        var lines = new List<string>();
        foreach (var file in AllPackageFiles(context))
        {
            lines.Add($"{TextFile.Sha256(file)}  {Checks.Relative(context, file)}");
        }

        var path = Path.Combine(context.OutRoot, "SHA256SUMS.txt");
        File.WriteAllText(path, string.Join("\n", lines) + "\n", new UTF8Encoding(false));
        return path;
    }

    public static string CreateZip(BuildContext context)
    {
        foreach (var file in AllPackageFiles(context))
        {
            var extension = Path.GetExtension(file);
            if (ForbiddenExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                throw new BuildException($"A script or executable reached the release folder: {Checks.Relative(context, file)}");
            }
        }

        var version = context.ZipVersion ?? throw new BuildException("The zip was requested without a version.");
        var zipPath = Path.Combine(context.OutRoot, $"CP-EUI-InfoAddict-{version}.zip");
        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
        }

        var checksums = Path.Combine(context.OutRoot, "SHA256SUMS.txt");
        TextFile.RequireFile(checksums, "checksum file");

        using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            foreach (var file in AllPackageFiles(context))
            {
                archive.CreateEntryFromFile(file, Checks.Relative(context, file), CompressionLevel.Optimal);
            }

            archive.CreateEntryFromFile(Document(context, "install.md"), "INSTALL.md", CompressionLevel.Optimal);
            archive.CreateEntryFromFile(Document(context, "credits.md"), "CREDITS.md", CompressionLevel.Optimal);
            archive.CreateEntryFromFile(checksums, "SHA256SUMS.txt", CompressionLevel.Optimal);
        }

        return zipPath;
    }

    private static IEnumerable<string> AllPackageFiles(BuildContext context) =>
        Checks.FilesUnder(context.EuiDlcRoot)
            .Concat(Checks.FilesUnder(context.InfoAddictDlcRoot))
            .Concat(Checks.FilesUnder(context.TextOutRoot));

    private static string Document(BuildContext context, string name) =>
        TextFile.RequireFile(Path.Combine(context.DocsRoot, name), "player documentation");
}
