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
        List<(string Id, LipChoices Choices)> layers = [.. open.Project.Enabled(open.LayerOrder).Where(l => l.Settings is LipChoices).Select(l => (l.Id, (LipChoices)l.Settings!))];
        if (layers.Count == 0)
        {
            return new Dictionary<string, LipStatus>();
        }
        var built = new BuiltMod(open.BuiltFolder ?? "");
        var (parts, states) = (built.Parts, built.States());
        var modlist = ModlistLips.Of(open.Records.Data);
        var lines = layers.Exists(l => l.Choices.Own) ? modlist.Lines.Concat(modlist.Own(open, parts)) : modlist.Lines;
        var asked = lines.Select(l => (Line: l, Layer: layers.Find(a => l.IsOwn ? a.Choices.Own : a.Choices.Mods.Contains(l.Mod)).Id))
            .Where(l => l.Layer is not null).ToLookup(l => l.Layer!, l => l.Line, StringComparer.Ordinal);
        var stamps = new ConcurrentDictionary<string, FileStamp?>(StringComparer.Ordinal);
        return layers.ToDictionary(l => l.Id, l => Of(l.Id, [.. asked[l.Id]], parts, states, stamps), StringComparer.Ordinal);
    }

    /// <summary>How many of the voice files the project's own layers made lip data can be made for; null when no enabled layer makes any.</summary>
    /// <remarks>Reads files; not for the UI thread.</remarks>
    public static int? OwnFiles(ProjectSession open)
    {
        ArgumentNullException.ThrowIfNull(open);
        return open.Project.Enabled(open.LayerOrder).Any(l => l.Settings is VoiceChoices) ? ModlistLips.Of(open.Records.Data).Own(open, new BuiltMod(open.BuiltFolder ?? "").Parts).Count : null;
    }

    private static LipStatus Of(
        string layer, IReadOnlyList<LipLine> lines, IReadOnlyDictionary<string, BuiltPart> parts, IReadOnlyDictionary<string, BuiltState> states, ConcurrentDictionary<string, FileStamp?> stamps)
    {
        var asked = PartsAsked<LipLine>.Of(layer, LipLine.Prefix, lines, l => l.Gap.File.Path, l => RecipeOf(l, stamps), parts, states);
        return new(asked.Asked, asked.Nothing, asked.Gone, asked.Edited) { Todo = asked.Todo };
    }

    private static string RecipeOf(LipLine line, ConcurrentDictionary<string, FileStamp?> stamps)
    {
        var (file, real) = (line.Gap.File, line.Gap.File.Installed.FullPath);
        return InputFingerprints.Hash(string.Join('\n', Method, file.Path.ToUpperInvariant(), real, stamps.GetOrAdd(real, FileStamp.Of), line.Layout, line.Gap.Text));
    }
}
