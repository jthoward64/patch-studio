// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>The Edits each enabled layer makes that its writer cannot express, worked out again only for the records a change touched.</summary>
internal sealed class InexpressibleEdits
{
    private readonly IReadOnlyList<IWriter> _writers;

    // by layer ID, the target it was worked out for and the records with Edits it cannot express; records with none are left out
    private readonly Dictionary<string, (string Target, Dictionary<FormKey, HashSet<Edit>> Records)> _layers;

    private InexpressibleEdits(IReadOnlyList<IWriter> writers, Dictionary<string, (string Target, Dictionary<FormKey, HashSet<Edit>> Records)> layers) =>
        (_writers, _layers) = (writers, layers);

    /// <param name="replay">The project's Edits.</param>
    /// <param name="enabled">The enabled layers.</param>
    /// <param name="writers">The writers.</param>
    /// <param name="holds">Whether the writer can express the Edit on its record.</param>
    /// <param name="before">What the replay <paramref name="replay"/> follows on from came to; null to work every record out.</param>
    public static InexpressibleEdits Of(
        ReplayResult replay, IReadOnlyList<RulesLayer> enabled, IReadOnlyList<IWriter> writers, Func<IWriter, Edit, bool> holds, InexpressibleEdits? before)
    {
        var changed = before is not null && before.WrittenBy(writers) ? replay.Changed : null;
        Dictionary<string, (string, Dictionary<FormKey, HashSet<Edit>>)> layers = [with(StringComparer.Ordinal)];
        foreach (var layer in enabled)
        {
            var writer = writers.FirstOrDefault(w => w.Info.Id == layer.Target);
            bool Cannot(Edit edit) => writer is null || !holds(writer, edit);
            Dictionary<FormKey, HashSet<Edit>> records;
            if (changed is not null && before!._layers.TryGetValue(layer.Id, out var was) && was.Target == layer.Target)
            {
                records = was.Records.ToDictionary();
                foreach (var record in changed)
                {
                    records.Remove(record);
                    Add(records, replay.AllOn[record].Where(e => e.Origin.Own()?.Layer == layer.Id).Select(e => e.Edit).Where(Cannot));
                }
            }
            else
            {
                records = [];
                Add(records, replay.ByLayer[layer.Id].Select(e => e.Edit).Distinct().Where(Cannot));
            }
            layers[layer.Id] = (layer.Target, records);
        }
        return new(writers, layers);
    }

    /// <summary>Whether these were worked out for the same writers.</summary>
    public bool WrittenBy(IReadOnlyList<IWriter> writers) => _writers.SequenceEqual(writers, ReferenceEqualityComparer.Instance);

    /// <summary>The layer's Edits its writer cannot express, in the order the replay gives them; none for a layer not worked out.</summary>
    public IReadOnlyList<Edit> Of(ReplayResult replay, string layer) =>
        _layers.TryGetValue(layer, out var found) && found.Records.Count > 0
            ? [.. replay.ByLayer[layer].Select(e => e.Edit).Distinct().Where(e => found.Records.TryGetValue(e.Target, out var cannot) && cannot.Contains(e))]
            : [];

    private static void Add(Dictionary<FormKey, HashSet<Edit>> records, IEnumerable<Edit> edits)
    {
        foreach (var edit in edits)
        {
            (records.TryGetValue(edit.Target, out var cannot) ? cannot : records[edit.Target] = []).Add(edit);
        }
    }
}
