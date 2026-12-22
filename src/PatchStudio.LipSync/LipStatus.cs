// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.LipSync;

/// <summary>How the lip data in the project's mod compares to what a layer is to have made.</summary>
/// <param name="Files">How many voice files the layer makes it for.</param>
/// <param name="Nothing">How many of them were tried and gave none.</param>
/// <param name="Gone">The keys of parts built for the layer that it no longer asks for.</param>
/// <param name="Edited">The files changed by something else since they were built, which are left as they are.</param>
public sealed record LipStatus(int Files, int Nothing, IReadOnlyList<string> Gone, IReadOnlyList<string> Edited)
{
    // another once the same file and words would give other lip data
    private const string Method = "1";

    /// <summary>What is not made yet, or would come out otherwise now, with its recipe.</summary>
    internal IReadOnlyList<(LipLine Line, string Recipe)> Todo { get; init; } = [];

    /// <summary>How many files are to be made.</summary>
    public int Missing => Todo.Count;

    /// <summary>Each enabled layer's, by ID; a file two of them ask for is the lower one's.</summary>
    /// <remarks>Reads files; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, LipStatus> Of(ProjectSession open)
    {
        ArgumentNullException.ThrowIfNull(open);
        List<RulesLayer> layers = [.. open.Project.Enabled(open.LayerOrder).Where(l => l.Lips is not null)];
        if (layers.Count == 0)
        {
            return new Dictionary<string, LipStatus>();
        }
        var built = new BuiltMod(open.BuiltFolder ?? "");
        var (parts, states) = (built.Parts, built.States());
        var asked = ModlistLips.Of(open.Records.Data).Lines.Select(l => (Line: l, Layer: layers.Find(a => a.Lips!.Mods.Contains(l.Mod))?.Id))
            .Where(l => l.Layer is not null).ToLookup(l => l.Layer!, l => l.Line, StringComparer.Ordinal);
        var stamps = new ConcurrentDictionary<string, FileStamp?>(StringComparer.Ordinal);
        return layers.ToDictionary(l => l.Id, l => Of(l.Id, [.. asked[l.Id]], parts, states, stamps), StringComparer.Ordinal);
    }

    private static LipStatus Of(
        string layer, IReadOnlyList<LipLine> lines, IReadOnlyDictionary<string, BuiltPart> parts, IReadOnlyDictionary<string, BuiltState> states, ConcurrentDictionary<string, FileStamp?> stamps)
    {
        var wanted = lines.Select(l => l.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var edited = lines.Where(l => states.TryGetValue(l.Key, out var state) && state == BuiltState.Edited).Select(l => l.Gap.File.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var todo = lines.Where(l => !edited.Contains(l.Gap.File.Path)).AsParallel().AsOrdered().Select(l => (Line: l, Recipe: RecipeOf(l, stamps)))
            .Where(l => !parts.TryGetValue(l.Line.Key, out var part) || part.Recipe != l.Recipe || part.Layer != layer || states[l.Line.Key] != BuiltState.Whole).ToList();
        var waiting = todo.Select(t => t.Line.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new(
            lines.Count,
            lines.Count(l => !waiting.Contains(l.Key) && parts.TryGetValue(l.Key, out var part) && part.Files.Count == 0),
            [.. parts.Where(p => p.Value.Layer == layer && p.Key.StartsWith(LipLine.Prefix, StringComparison.OrdinalIgnoreCase) && !wanted.Contains(p.Key)).Select(p => p.Key)],
            [.. edited.Order(StringComparer.OrdinalIgnoreCase)])
        {
            Todo = todo,
        };
    }

    private static string RecipeOf(LipLine line, ConcurrentDictionary<string, FileStamp?> stamps)
    {
        var (file, real) = (line.Gap.File, line.Gap.File.Installed.FullPath);
        return InputFingerprints.Hash(string.Join('\n', Method, file.Path.ToUpperInvariant(), real, stamps.GetOrAdd(real, FileStamp.Of), line.Layout, line.Gap.Text));
    }
}
