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
            var effects = frameworks.Runtime.Effects(context, frameworks.Runtime.Layers.Count, replay.EditsOn);
            List<Edit> own = [.. replay.EditsOn[record].Select(e => e.Edit)];
            foreach (var framework in written.GroupBy(w => w.Layer.Framework, StringComparer.Ordinal))
            {
                if (Same(context, own, effects, framework.Key, [.. framework.Select(w => w.Edit.Edit)], frameworks.Layers, modlist, keywords))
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

    // the same Edits, else the record as everything leaves it, field by field, against the same with the framework's Edits put back as meant, as a
    // framework gives nothing a record already holds and a line may leave out what changes nothing
    private static bool Same(
        IRecordContext record, List<Edit> own, IReadOnlyList<AppliedEdit> effects, string? framework, IReadOnlyList<Edit> meant, FrameworkLayers layers,
        IModlistContext modlist, PreviewKeywords keywords)
    {
        List<Edit> read = [], others = [];
        var at = -1;
        foreach (var effect in effects)
        {
            if (layers.WriterOf(effect.Origin) == framework)
            {
                read.Add(effect.Edit);
                at = at < 0 ? others.Count : at;
            }
            else
            {
                others.Add(effect.Edit);
            }
        }
        if (meant.Count == read.Count && meant.CountBy(e => e).All(c => read.Count(e => e == c.Key) == c.Value))
        {
            return true;
        }
        others.InsertRange(at < 0 ? others.Count : at, meant);
        return !RecordInspection.Compare(
            [RecordFields.Read(EditPreview.Of(record, [.. own, .. others], modlist, keywords)), RecordFields.Read(EditPreview.Of(record, [.. own, .. effects.Select(e => e.Edit)], modlist, keywords))])
            .Any(Differs);
    }

    private static bool Differs(InspectedField field) => field.Changed || field.Children.Any(Differs);
}
