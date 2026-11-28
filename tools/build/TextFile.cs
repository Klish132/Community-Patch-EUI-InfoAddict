using System.Security.Cryptography;
using System.Text;

namespace CpeuiBuild;

/// <summary>Reading and writing the game's text files without changing their line endings.</summary>
internal static class TextFile
{
    public static string ReadNormalized(string path)
    {
        var text = File.ReadAllText(path, Encoding.UTF8);
        return text.Replace("\r\n", "\n").Replace('\r', '\n');
    }

    public static string WriteWithEol(string path, string lfText, string eol)
    {
        var output = eol == "\r\n" ? lfText.Replace("\n", "\r\n") : lfText;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return path;
    }

    /// <summary>Writes a file the way the European copy of the game expects: CRLF, no BOM.</summary>
    public static string WriteCrlf(string path, string lfText) => WriteWithEol(path, lfText, "\r\n");

    public static string ReadEol(string path)
    {
        var text = File.ReadAllText(path, Encoding.UTF8);
        return text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
    }

    public static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    public static string RequireFile(string path, string what)
    {
        if (!File.Exists(path))
        {
            throw new BuildException($"Missing {what}: {path}");
        }

        return path;
    }

    public static void EnsureDirectory(string path) => Directory.CreateDirectory(path);
}
