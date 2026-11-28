namespace CpeuiBuild;

/// <summary>The build: copy upstream files, merge the compatibility layer, patch, check, package.</summary>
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
        PatchStep.Apply(_context);
        CopyOwnFiles();
        CopyInfoAddict();

        var fingerprint = Checks.Fingerprint(_context);
        var fileCount = Checks.FilesUnder(_context.EuiDlcRoot).Count + Checks.FilesUnder(_context.InfoAddictDlcRoot).Count + 1;
        Packager.WriteBuildInfo(_context, fingerprint, fileCount);

        Checks.Run(_context);
        var checksums = Packager.WriteChecksums(_context);
        var zip = _context.Zip ? Packager.CreateZip(_context) : null;

        _context.Step("Result");
        _context.StepDone($"version   {_context.Version}");
        _context.StepDone($"files     {fileCount}");
        _context.StepDone($"stamp     {fingerprint}");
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
        _context.Say($"  version     {_context.Version}");
        _context.Say($"  output      {_context.OutRoot}");
        _context.Say($"  game        {_context.GameDir ?? "(not found; Lua check skipped)"}");
    }

    private void PrepareOutput()
    {
        _context.Step("Preparing the output folder");
        if (Directory.Exists(_context.OutRoot))
        {
            foreach (var folder in new[] { _context.EuiDlcRoot, _context.InfoAddictDlcRoot })
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        }

        TextFile.EnsureDirectory(_context.EuiDlcRoot);
        TextFile.EnsureDirectory(_context.InfoAddictDlcRoot);
        _context.StepDone(_context.OutRoot);
    }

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

        _context.Step("Copying the CP-EUI files");
        _context.StepDone($"{copied} files from eui/files.");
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
        _context.StepDone($"{copied} mod files plus the package file.");
    }
}
