namespace CpeuiBuild;

/// <summary>
/// Line based unified diffs, the format of the files in eui/patches.
/// Capture mode uses this to rewrite a patch from an edited assembled file; the build then
/// reads the same patch back through <see cref="PatchStep"/>.
/// </summary>
internal static class UnifiedDiff
{
    private enum Kind
    {
        Keep,
        Delete,
        Insert,
    }

    private sealed record Edit(Kind Kind, string Line);

    private sealed record Hunk(int OldStart, int OldCount, int NewStart, int NewCount, List<(char Prefix, string Line)> Lines);

    /// <summary>Builds a unified diff that turns <paramref name="oldText"/> into <paramref name="newText"/>.</summary>
    public static string Create(string oldText, string newText, string name, int context = 3)
    {
        var oldLines = SplitLines(oldText, name, "upstream");
        var newLines = SplitLines(newText, name, "captured");
        var edits = Diff(oldLines, newLines);
        var hunks = BuildHunks(edits, name, context);
        return Render(hunks, name);
    }

    /// <summary>Counts the added and removed lines of a patch, for the capture log.</summary>
    public static (int Added, int Removed) Stat(string patchText)
    {
        var added = 0;
        var removed = 0;
        foreach (var line in patchText.Split('\n'))
        {
            if (line.StartsWith("+++", StringComparison.Ordinal) || line.StartsWith("---", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith('+'))
            {
                added++;
            }
            else if (line.StartsWith('-'))
            {
                removed++;
            }
        }

        return (added, removed);
    }

    private static string[] SplitLines(string text, string name, string side)
    {
        if (text.Length > 0 && !text.EndsWith('\n'))
        {
            throw new BuildException($"Cannot diff {name}: the {side} file does not end with a newline.");
        }

        if (text.Contains('\r'))
        {
            throw new BuildException($"Cannot diff {name}: the {side} file has Windows line endings after normalisation.");
        }

        var lines = text.Split('\n');
        if (lines.Length > 0 && lines[^1].Length == 0)
        {
            return lines[..^1];
        }

        return lines;
    }

    /// <summary>Myers' shortest edit script over lines, with the unchanged lines kept.</summary>
    private static List<Edit> Diff(IReadOnlyList<string> oldLines, IReadOnlyList<string> newLines)
    {
        var n = oldLines.Count;
        var m = newLines.Count;
        var max = n + m;
        if (max == 0)
        {
            return new List<Edit>();
        }

        var offset = max + 1;
        var v = new int[(2 * max) + 3];
        var trace = new List<int[]>(max + 1);

        for (var d = 0; d <= max; d++)
        {
            trace.Add((int[])v.Clone());
            for (var k = -d; k <= d; k += 2)
            {
                int x;
                if (k == -d || (k != d && v[offset + k - 1] < v[offset + k + 1]))
                {
                    x = v[offset + k + 1];
                }
                else
                {
                    x = v[offset + k - 1] + 1;
                }

                var y = x - k;
                while (x < n && y < m && string.Equals(oldLines[x], newLines[y], StringComparison.Ordinal))
                {
                    x++;
                    y++;
                }

                v[offset + k] = x;
                if (x >= n && y >= m)
                {
                    return Backtrack(trace, oldLines, newLines, offset);
                }
            }
        }

        throw new BuildException("Could not compute a diff for the captured file.");
    }

    private static List<Edit> Backtrack(List<int[]> trace, IReadOnlyList<string> oldLines, IReadOnlyList<string> newLines, int offset)
    {
        var x = oldLines.Count;
        var y = newLines.Count;
        var edits = new List<Edit>(x + y);

        for (var d = trace.Count - 1; d >= 0; d--)
        {
            var v = trace[d];
            var k = x - y;
            var previousK = k == -d || (k != d && v[offset + k - 1] < v[offset + k + 1]) ? k + 1 : k - 1;
            var previousX = v[offset + previousK];
            var previousY = previousX - previousK;

            while (x > previousX && y > previousY)
            {
                edits.Add(new Edit(Kind.Keep, oldLines[x - 1]));
                x--;
                y--;
            }

            if (d == 0)
            {
                break;
            }

            if (x == previousX)
            {
                edits.Add(new Edit(Kind.Insert, newLines[y - 1]));
                y--;
            }
            else
            {
                edits.Add(new Edit(Kind.Delete, oldLines[x - 1]));
                x--;
            }
        }

        edits.Reverse();
        return edits;
    }

    private static List<Hunk> BuildHunks(List<Edit> edits, string name, int context)
    {
        var changed = new List<int>();
        for (var i = 0; i < edits.Count; i++)
        {
            if (edits[i].Kind != Kind.Keep)
            {
                changed.Add(i);
            }
        }

        if (changed.Count == 0)
        {
            throw new BuildException($"The captured file is identical to upstream, there is nothing to store for {name}.");
        }

        var clusters = new List<(int Start, int End)>();
        var clusterStart = changed[0];
        var clusterEnd = changed[0];
        for (var i = 1; i < changed.Count; i++)
        {
            if (changed[i] - clusterEnd <= 2 * context)
            {
                clusterEnd = changed[i];
                continue;
            }

            clusters.Add((clusterStart, clusterEnd));
            clusterStart = changed[i];
            clusterEnd = changed[i];
        }

        clusters.Add((clusterStart, clusterEnd));

        var hunks = new List<Hunk>();
        foreach (var (start, end) in clusters)
        {
            var from = Math.Max(0, start - context);
            var to = Math.Min(edits.Count - 1, end + context);
            hunks.Add(BuildHunk(edits, from, to));
        }

        return hunks;
    }

    private static Hunk BuildHunk(List<Edit> edits, int from, int to)
    {
        var oldBefore = 0;
        var newBefore = 0;
        for (var i = 0; i < from; i++)
        {
            if (edits[i].Kind != Kind.Insert)
            {
                oldBefore++;
            }

            if (edits[i].Kind != Kind.Delete)
            {
                newBefore++;
            }
        }

        var oldCount = 0;
        var newCount = 0;
        var lines = new List<(char, string)>();
        for (var i = from; i <= to; i++)
        {
            var edit = edits[i];
            switch (edit.Kind)
            {
                case Kind.Keep:
                    oldCount++;
                    newCount++;
                    lines.Add((' ', edit.Line));
                    break;
                case Kind.Delete:
                    oldCount++;
                    lines.Add(('-', edit.Line));
                    break;
                case Kind.Insert:
                    newCount++;
                    lines.Add(('+', edit.Line));
                    break;
            }
        }

        var oldStart = oldCount == 0 ? oldBefore : oldBefore + 1;
        var newStart = newCount == 0 ? newBefore : newBefore + 1;
        return new Hunk(oldStart, oldCount, newStart, newCount, lines);
    }

    private static string Render(List<Hunk> hunks, string name)
    {
        var builder = new System.Text.StringBuilder();
        builder.Append("diff --git a/").Append(name).Append(" b/").Append(name).Append('\n');
        builder.Append("--- a/").Append(name).Append('\n');
        builder.Append("+++ b/").Append(name).Append('\n');
        foreach (var hunk in hunks)
        {
            builder.Append("@@ -").Append(hunk.OldStart).Append(',').Append(hunk.OldCount)
                .Append(" +").Append(hunk.NewStart).Append(',').Append(hunk.NewCount).Append(" @@\n");
            foreach (var (prefix, line) in hunk.Lines)
            {
                builder.Append(prefix).Append(line).Append('\n');
            }
        }

        return builder.ToString();
    }
}
