namespace CpeuiBuild;

/// <summary>The build: copy upstream files, stage the CP-EUI mod, patch, check, package.</summary>
internal sealed class BuildRunner
{
    private readonly BuildContext _context;

    public BuildRunner(BuildContext context)
    {
        _context = context;
    }

    public int Run()
    {
        PrintHeader();
        PrepareOutput();
        CopyBasePackage();
        MergeStep.Apply(_context);
        CpOverridesStep.Apply(_context);
        PatchStep.Apply(_context);
        CopyOwnFiles();
        CopyOwnModFiles();
        CopyInfoAddict();
        ModInfoStep.WriteAll(_context);
        TextStep.Write(_context);

        var fileCount = Checks.FilesUnder(_context.EuiDlcRoot).Count
            + Checks.FilesUnder(_context.InfoAddictDlcRoot).Count
            + Checks.FilesUnder(_context.TextOutRoot).Count;

        Checks.Run(_context);
        var checksums = Packager.WriteChecksums(_context);
        var zip = _context.Zip ? Packager.CreateZip(_context) : null;

        _context.Step("Result");
        if (_context.ZipVersion is not null)
        {
            _context.StepDone($"zip version {_context.ZipVersion}");
        }

        _context.StepDone($"files     {fileCount}");
        _context.StepDone($"output    {_context.OutRoot}");
        _context.StepDone($"sums      {checksums}");
        if (zip is not null)
        {
            _context.StepDone($"zip       {zip}");
        }

        _context.Say(string.Empty);
        _context.Say("BUILD PASSED");
        return 0;
    }

    private void PrintHeader()
    {
        _context.Say("CP-EUI + InfoAddict build");
        _context.Say($"  repository  {_context.RepoRoot}");
        _context.Say($"  project     {_context.ProjectRoot}");
        if (_context.ZipVersion is not null)
        {
            _context.Say($"  zip version {_context.ZipVersion}");
        }

        _context.Say($"  output      {_context.OutRoot}");
        _context.Say($"  game        {_context.GameDir ?? "(not found; Lua check skipped)"}");
    }

    private void PrepareOutput()
    {
        _context.Step("Preparing the output folder");
        if (Directory.Exists(_context.OutRoot))
        {
            foreach (var folder in new[] { _context.EuiDlcRoot, _context.InfoAddictDlcRoot, _context.TextOutRoot })
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        }

        TextFile.EnsureDirectory(_context.EuiDlcRoot);
        TextFile.EnsureDirectory(_context.InfoAddictDlcRoot);
        TextFile.EnsureDirectory(_context.TextOutRoot);
        _context.StepDone(_context.OutRoot);
    }

    /// <summary>Copies the EUI package unmodified: the skin keeps loading its own screens and libraries.</summary>
    private void CopyBasePackage()
    {
        _context.Step("Copying the upstream EUI package");
        TextFile.RequireFile(
            Path.Combine(_context.UiBc1SourceRoot, "EUI_2.Civ5Pkg"),
            "upstream EUI package (UI_bc1)");

        var copied = 0;
        foreach (var file in Directory.EnumerateFiles(_context.UiBc1SourceRoot, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(_context.UiBc1SourceRoot, file);
            var dest = Path.Combine(_context.EuiDlcRoot, relative);
            TextFile.EnsureDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
            copied++;
        }

        _context.StepDone($"{copied} files from UI_bc1.");
    }

    private void CopyOwnFiles()
    {
        var root = Path.Combine(_context.EuiSourceRoot, "files");
        if (!Directory.Exists(root))
        {
            throw new BuildException($"Missing eui/files folder: {root}");
        }

        var copied = 0;
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            var dest = Path.Combine(_context.EuiDlcRoot, relative);
            TextFile.EnsureDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
            copied++;
        }

        _context.Step("Copying the files this project applies to the EUI skin");
        _context.StepDone($"{copied} files from eui/files.");
    }

    private void CopyOwnModFiles()
    {
        var root = _context.EuiModSourceRoot;
        if (!Directory.Exists(root))
        {
            throw new BuildException($"Missing eui/mod folder: {root}");
        }

        var copied = 0;
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            var dest = Path.Combine(_context.EuiModRoot, relative);
            TextFile.EnsureDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
            copied++;
        }

        _context.Step("Copying the files this project owns inside the CP-EUI mod");
        _context.StepDone($"{copied} files from eui/mod.");
    }

    private void CopyInfoAddict()
    {
        _context.Step("Assembling the InfoAddict package");
        var mods = Path.Combine(_context.InfoAddictSourceRoot, "Mods");
        if (!Directory.Exists(mods))
        {
            throw new BuildException($"Missing InfoAddict files: {mods}");
        }

        var copied = 0;
        foreach (var file in Directory.EnumerateFiles(mods, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(_context.InfoAddictSourceRoot, file);
            var dest = Path.Combine(_context.InfoAddictDlcRoot, relative);
            TextFile.EnsureDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
            copied++;
        }

        var package = TextFile.RequireFile(
            Path.Combine(_context.InfoAddictSourceRoot, "InfoAddict.Civ5Pkg"),
            "InfoAddict package file");
        File.Copy(package, Path.Combine(_context.InfoAddictDlcRoot, "InfoAddict.Civ5Pkg"), overwrite: true);

        // The unmodified mod files are copied as they are, but a mod inside a DLC never runs its
        // own database updates, so the text it needs is loaded by a companion mod of our own.
        var infoAddictMod = Path.Combine(_context.InfoAddictSourceRoot, "Mods", "InfoAddict (v 22)");
        var textFolder = Path.Combine(infoAddictMod, "XML");
        var textCopied = 0;
        foreach (var file in Directory.EnumerateFiles(textFolder, "InfoAddictText_*.xml", SearchOption.TopDirectoryOnly))
        {
            var dest = Path.Combine(_context.InfoAddictTextModRoot, "XML", Path.GetFileName(file));
            TextFile.EnsureDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
            textCopied++;
        }

        if (textCopied == 0)
        {
            throw new BuildException($"No InfoAddict text files found in {textFolder}.");
        }

        _context.StepDone($"{copied} mod files plus the package file and {textCopied} text files.");
    }
}
