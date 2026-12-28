// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.VirtualFolder;

namespace PatchStudio.Tools;

/// <summary>What a tool's output depends on: a layer of it is stale once any of it changes.</summary>
/// <param name="Records">Whether it reads records, so any change to the load order or to the Edits of the layers below counts.</param>
/// <param name="Files">Files in the data folder, there or not.</param>
/// <param name="Folders">Folders in the data folder, with every file under them.</param>
public sealed record ToolReads(bool Records, IReadOnlyCollection<string> Files, IReadOnlyCollection<string> Folders)
{
    /// <summary>A tool that reads records and whose other files are not told.</summary>
    public static ToolReads RecordsAlone { get; } = new(true, [], []);

    /// <summary>A tool of which nothing is told: what it looks at in its data folder counts.</summary>
    public static ToolReads Noted { get; } = new(true, [], []);

    /// <summary>As <see cref="Noted"/>, for a tool that also reads records other than through its data folder.</summary>
    public static ToolReads NotedAndRecords { get; } = new(true, [], []);

    /// <summary>What a run looked at.</summary>
    /// <param name="reads">What was looked at, each time a program of it ran.</param>
    /// <param name="counts">Whether a path read or looked for counts; null for all. Plugins never do, as the load order tells of them.</param>
    /// <param name="listing">Whether listing a folder counts; null for all.</param>
    public static ToolReads Of(IEnumerable<FolderReads> reads, Func<string, bool>? counts = null, Func<string, bool>? listing = null)
    {
        ArgumentNullException.ThrowIfNull(reads);
        HashSet<string> files = [with(StringComparer.OrdinalIgnoreCase)], folders = [with(StringComparer.OrdinalIgnoreCase)];
        var records = false;
        foreach (var run in reads)
        {
            records |= run.Read.Any(IsPlugin);
            files.UnionWith(run.Read.Where(r => !IsPlugin(r) && counts?.Invoke(r) != false));
            // of a folder that is not there nothing else is looked for
            var missing = run.Missing.Where(m => counts?.Invoke(m) != false).ToLookup(m => Path.HasExtension(m));
            files.UnionWith(missing[true]);
            folders.UnionWith(missing[false]);
            folders.UnionWith(run.Listed.Where(f => listing?.Invoke(f) != false).Select(f => InputFingerprints.ListingOf(f, nested: false)));
        }
        return new(records, files, folders);
    }

    internal static bool IsPlugin(string path) => !path.Contains('/', StringComparison.Ordinal) && Path.GetExtension(path).ToUpperInvariant() is ".ESP" or ".ESM" or ".ESL";
}
