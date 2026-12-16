// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Inspection;

namespace PatchStudio.Core.Patching;

/// <summary>Where a framework reads the project's framework layers back from their written files otherwise than the layers' Edits mean.</summary>
internal static class ReadBack
{
    /// <returns>For each framework layer, the records the framework gives otherwise than the layer's Edits there; null while the frameworks have not
    /// read the layers as they stand.</returns>
    /// <param name="state">The project's Edits and frameworks.</param>
    /// <param name="known">A record as the load order leaves it; null for one not read.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="cancel">Stops between records.</param>
    public static IReadOnlyDictionary<string, IReadOnlySet<FormKey>>? Otherwise(
        SessionState state, Func<FormKey, IRecordContext?> known, IModlistContext modlist, CancellationToken cancel)
    {
        var (frameworks, replay) = (state.Frameworks, state.Replay);
        if (state.FrameworksPending || !frameworks.Layers.WrittenFrom(replay.WrittenOn))
        {
            return null;
        }
        var keywords = new PreviewKeywords(modlist);
        var found = new Dictionary<string, HashSet<FormKey>>(StringComparer.Ordinal);
        foreach (var (record, written) in replay.WrittenOn)
        {
            cancel.ThrowIfCancellationRequested();
            if (known(record) is not { } context)
            {
                continue;
            }
            var read = frameworks.Runtime.Effects(context, frameworks.Runtime.Layers.Count, replay.EditsOn).ToLookup(e => frameworks.Layers.WriterOf(e.Origin), e => e.Edit);
            foreach (var framework in written.GroupBy(w => w.Layer.Framework, StringComparer.Ordinal))
            {
                if (Same(context, [.. framework.Select(w => w.Edit.Edit)], [.. read[framework.Key]], modlist, keywords))
                {
                    continue;
                }
                foreach (var layer in framework.Select(w => w.Layer.Id).Distinct())
                {
                    (found.TryGetValue(layer, out var records) ? records : found[layer] = []).Add(record);
                }
            }
        }
        return found.ToDictionary(f => f.Key, f => (IReadOnlySet<FormKey>)f.Value, StringComparer.Ordinal);
    }

    // the same Edits, else the record as each set leaves it, field by field, as a line may leave out what changes nothing
    private static bool Same(IRecordContext record, IReadOnlyList<Edit> meant, IReadOnlyList<Edit> read, IModlistContext modlist, PreviewKeywords keywords) =>
        (meant.Count == read.Count && meant.CountBy(e => e).All(c => read.Count(e => e == c.Key) == c.Value))
        || !RecordInspection.Compare([RecordFields.Read(EditPreview.Of(record, meant, modlist, keywords)), RecordFields.Read(EditPreview.Of(record, read, modlist, keywords))])
            .Any(Differs);

    private static bool Differs(InspectedField field) => field.Changed || field.Children.Any(Differs);
}
