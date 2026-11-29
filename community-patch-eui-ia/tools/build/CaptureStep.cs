namespace CpeuiBuild;

/// <summary>
/// Regenerates the patch files in eui/patches from an assembled DLC folder and copies edited files
/// of eui/files back into the project.
/// This is the authoring path: a maintainer edits the assembled UI (in dist, or in the game install
/// while testing), then runs the tool with -Capture. The patch files are generated, never written by
/// hand. A rebuild then proves that the captured edits are exactly what the project now produces.
/// </summary>
internal static class CaptureStep
{
    public static int Run(BuildContext context, string capturePath)
    {
        var captureRoot = ResolveCaptureRoot(capturePath);
        var capturedUi = Path.Combine(captureRoot, "UI_bc1");
        var capturedInfoAddict = Directory.Exists(Path.Combine(captureRoot, "InfoAddict"))
            ? Path.Combine(captureRoot, "InfoAddict")
            : null;

        context.Say("CP-EUI + InfoAddict capture");
        context.Say($"  repository  {context.RepoRoot}");
        context.Say($"  project     {context.ProjectRoot}");
        context.Say($"  captured    {capturedUi}");

        var patches = PatchStep.Load(context).Patches;
        var rewritten = CapturePatchedFiles(context, capturedUi, patches);
        var updated = CaptureOwnFiles(context, capturedUi);
        Verify(context, capturedUi, capturedInfoAddict);

        context.Say(string.Empty);
        context.Say("CAPTURE PASSED");
        context.Say($"  patches     {rewritten} of {patches.Count} rewritten");
        context.Say($"  eui/files   {updated} updated");
        context.Say("Review the change with: git diff community-patch-eui-ia/eui");
        return 0;
    }

    private static int CapturePatchedFiles(BuildContext context, string capturedUi, List<PatchSpec> patches)
    {
        context.Step($"Capturing {patches.Count} patched UI files");
        var rewritten = 0;
        foreach (var spec in patches)
        {
            var source = TextFile.ReadNormalized(PatchStep.ResolveSource(context, spec));
            var capturedPath = Path.Combine(capturedUi, spec.Dest.Replace('/', Path.DirectorySeparatorChar));
            TextFile.RequireFile(capturedPath, $"captured file for patch '{spec.Id}'");

            var captured = TextFile.ReadNormalized(capturedPath);
            if (!captured.EndsWith('\n'))
            {
                captured += "\n";
            }

            var patchText = UnifiedDiff.Create(source, captured, "UI_bc1/" + spec.Dest);
            var applied = PatchStep.ApplyPatch(source, patchText, spec.Id);
            if (!string.Equals(applied, captured, StringComparison.Ordinal))
            {
                throw new BuildException(
                    $"Capture for '{spec.Id}' produced a patch that does not reproduce the captured file. This is a bug in the build tool.");
            }

            var patchPath = PatchStep.PatchFile(context, spec);
            TextFile.RequireFile(patchPath, $"patch file for '{spec.Id}'");
            var eol = TextFile.ReadEol(patchPath);
            var before = TextFile.ReadNormalized(patchPath);
            TextFile.WriteWithEol(patchPath, patchText, eol);

            var (added, removed) = UnifiedDiff.Stat(patchText);
            var changed = !string.Equals(before, patchText, StringComparison.Ordinal);
            if (changed)
            {
                rewritten++;
            }

            context.StepDone($"{spec.Id}: +{added} -{removed}{(changed ? string.Empty : " (unchanged)")}");
        }

        return rewritten;
    }

    private static int CaptureOwnFiles(BuildContext context, string capturedUi)
    {
        var roots = new (string Root, string DestPrefix)[]
        {
            (Path.Combine(context.EuiSourceRoot, "files"), string.Empty),
            (context.EuiModSourceRoot, "Mods/CP-EUI/"),
        };

        context.Step("Capturing the files this project owns (eui/files and eui/mod)");
        var updated = 0;
        var missing = new List<string>();
        var seen = 0;
        foreach (var (root, destPrefix) in roots)
        {
            if (!Directory.Exists(root))
            {
                throw new BuildException($"Missing project source folder: {root}");
            }

            foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file);
                var capturedPath = Path.Combine(capturedUi, destPrefix.Replace('/', Path.DirectorySeparatorChar), relative);
                seen++;
                if (!File.Exists(capturedPath))
                {
                    missing.Add(destPrefix + relative.Replace(Path.DirectorySeparatorChar, '/'));
                    continue;
                }

                if (SameBytes(file, capturedPath))
                {
                    continue;
                }

                File.Copy(capturedPath, file, overwrite: true);
                updated++;
                context.StepDone($"updated {(destPrefix + relative).Replace(Path.DirectorySeparatorChar, '/')}");
            }
        }

        if (seen == 0)
        {
            throw new BuildException("This project owns no files to capture; check eui/files and eui/mod.");
        }

        if (missing.Count > 0)
        {
            throw new BuildException(
                "The captured folder is missing files this project owns:\n  "
                + string.Join("\n  ", missing)
                + "\nBuild the current sources into the captured folder first, then capture.");
        }

        return updated;
    }

    private static void Verify(BuildContext context, string capturedUi, string? capturedInfoAddict)
    {
        var temp = Path.Combine(Path.GetTempPath(), "cpeui-capture-" + Guid.NewGuid().ToString("N"));
        try
        {
            context.Step("Verifying the captured files against a rebuild");
            var verify = context.WithOutRoot(temp);
            new BuildRunner(verify).Run();

            var problems = new List<string>();
            var files = Compare(capturedUi, verify.EuiDlcRoot, "UI_bc1", problems);
            if (capturedInfoAddict is not null)
            {
                var infoAddictFiles = Compare(capturedInfoAddict, verify.InfoAddictDlcRoot, "InfoAddict", problems);
                files += infoAddictFiles;
            }

            if (problems.Count > 0)
            {
                throw new BuildException(
                    "The captured folder does not match a rebuild of the project:\n  "
                    + string.Join("\n  ", problems)
                    + "\nOnly the files listed in eui/patches.json, eui/files and eui/mod can be captured. Every other file"
                    + " comes from upstream EUI, from the (3a) compatibility mod, from the Community Patch (see"
                    + " eui/cp-overrides.json) or is generated by the build, so a change to it needs either a new entry in"
                    + " eui/patches.json or a copy of the file in eui/files or eui/mod.");
            }

            context.StepDone($"{files} files match the rebuild");
        }
        finally
        {
            try
            {
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, recursive: true);
                }
            }
            catch (IOException)
            {
                // A leftover temporary folder is not worth failing a successful capture.
            }
        }
    }

    /// <summary>Compares one folder of the captured build with the same folder of a fresh build.</summary>
    private static int Compare(string capturedRoot, string builtRoot, string label, List<string> problems)
    {
        var captured = FilesByRelativePath(capturedRoot);
        var built = FilesByRelativePath(builtRoot);
        var compared = 0;

        foreach (var (relative, builtPath) in built)
        {
            // Older builds wrote this generated file. Ignore it so a captured folder built before
            // it was removed does not fail the comparison.
            if (relative == "CPEUI/CPEUI_BuildInfo.lua")
            {
                continue;
            }

            compared++;
            if (!captured.TryGetValue(relative, out var capturedPath))
            {
                problems.Add($"{label}: missing in the captured folder: {relative}");
                continue;
            }

            if (!SameBytes(builtPath, capturedPath))
            {
                problems.Add($"{label}: differs from the rebuild: {relative}");
            }
        }

        foreach (var relative in captured.Keys)
        {
            if (relative == "CPEUI/CPEUI_BuildInfo.lua")
            {
                continue;
            }
            if (!built.ContainsKey(relative))
            {
                problems.Add($"{label}: exists in the captured folder but the build does not produce it: {relative}");
            }
        }

        return compared;
    }

    private static Dictionary<string, string> FilesByRelativePath(string root)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!Directory.Exists(root))
        {
            return files;
        }

        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            files[Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/')] = file;
        }

        return files;
    }

    private static string ResolveCaptureRoot(string path)
    {
        var full = Path.GetFullPath(path);
        if (!Directory.Exists(full))
        {
            throw new BuildException($"The capture folder does not exist: {full}");
        }

        if (File.Exists(Path.Combine(full, "EUI_2.Civ5Pkg")))
        {
            return Directory.GetParent(full)?.FullName
                ?? throw new BuildException($"'{full}' looks like a UI_bc1 folder but has no parent folder.");
        }

        if (Directory.Exists(Path.Combine(full, "UI_bc1")))
        {
            return full;
        }

        throw new BuildException(
            $"'{full}' has no UI_bc1 folder. Pass the folder that contains UI_bc1 (dist or the game's Assets\\DLC folder), or the UI_bc1 folder itself.");
    }

    private static bool SameBytes(string left, string right)
    {
        if (new FileInfo(left).Length != new FileInfo(right).Length)
        {
            return false;
        }

        return File.ReadAllBytes(left).AsSpan().SequenceEqual(File.ReadAllBytes(right));
    }
}
