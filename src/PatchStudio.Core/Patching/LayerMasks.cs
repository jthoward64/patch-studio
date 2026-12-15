// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What each layer's mask leaves out, by layer and record.</summary>
internal sealed class LayerMasks
{
    private readonly Dictionary<(string Layer, FormKey Record), RecordMask> _masks = [];

    private LayerMasks(IEnumerable<(string Layer, MaskEntry Entry)> entries)
    {
        foreach (var (layer, entry) in entries)
        {
            if (!_masks.TryGetValue((layer, entry.Record), out var mask))
            {
                _masks[(layer, entry.Record)] = mask = new RecordMask();
            }
            if (entry.Part is { } part)
            {
                mask.Parts.Add(part);
            }
            else
            {
                mask.Whole = true;
            }
            mask.Entries.Add(entry);
        }
    }

    public static LayerMasks None { get; } = new([]);

    /// <summary>The masks of the project's layers.</summary>
    public static LayerMasks Of(Project project) => new(project.Layers.SelectMany(l => l.Mask.Select(m => (l.Id, m))));

    /// <summary>What the layer's mask leaves out of the record; null when nothing.</summary>
    public RecordMask? For(string? layer, FormKey record) => layer is not null && _masks.TryGetValue((layer, record), out var mask) ? mask : null;

    /// <summary>The records an entry names that one of the masks has and the other lacks.</summary>
    public IEnumerable<FormKey> ChangedFrom(LayerMasks before) =>
        _masks.Keys.Union(before._masks.Keys)
            .Where(k => !(_masks.TryGetValue(k, out var now) && before._masks.TryGetValue(k, out var was) && now.Entries.SetEquals(was.Entries)))
            .Select(k => k.Record)
            .Distinct();

    /// <summary>What one layer's mask leaves out of one record.</summary>
    internal sealed class RecordMask
    {
        public bool Whole { get; set; }

        public HashSet<ChangePart> Parts { get; } = [];

        public HashSet<MaskEntry> Entries { get; } = [];

        /// <summary>Whether the change is left out.</summary>
        public bool Leaves(Change change) => Whole || (ChangeParts.Of(change) is { } part && Parts.Contains(part));
    }
}
