// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>A record's keywords, name and fields once Edits apply on top of the load order.</summary>
/// <param name="Keywords">Its keywords.</param>
/// <param name="Name">Its name, tags included.</param>
/// <param name="Fields">The fields Edits set, with their last values.</param>
/// <param name="BipedSlots">Its biped slots; null for a record without them.</param>
public sealed record EffectiveRecord(
    IReadOnlySet<KeywordRef> Keywords, string? Name, IReadOnlyDictionary<RecordField, double> Fields, IReadOnlySet<int>? BipedSlots = null)
{
    /// <summary>The links Edits set, with their last forms; null where one empties the link.</summary>
    public IReadOnlyDictionary<RecordLink, FormKey?> Links { get; init; } = new Dictionary<RecordLink, FormKey?>();

    /// <summary>The flags Edits set, with their last states.</summary>
    public IReadOnlyDictionary<RecordFlagKind, bool> Flags { get; init; } = new Dictionary<RecordFlagKind, bool>();

    /// <summary>Its attach parent slots; null for a record without them.</summary>
    public IReadOnlySet<FormKey>? AttachParentSlots { get; init; }

    /// <summary>Its object mod properties, in order; null for a record without them.</summary>
    public IReadOnlyList<ObjectModProperty>? ObjectModProperties { get; init; }

    /// <summary>The lists Edits changed, as they leave them.</summary>
    public IReadOnlyDictionary<RecordList, IReadOnlySet<FormKey>> Entries { get; init; } = new Dictionary<RecordList, IReadOnlySet<FormKey>>();

    /// <summary>Applies the Edits that target the record, in order.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="edits">Edits targeting the record, in order; later ones win.</param>
    public static EffectiveRecord Of(IRecordContext record, IEnumerable<Edit> edits)
    {
        var edited = new RecordEdits(record);
        foreach (var edit in edits)
        {
            if (edit.Target == record.FormKey)
            {
                edited.Apply(edit.Change);
            }
        }
        return edited.ToRecord();
    }
}
