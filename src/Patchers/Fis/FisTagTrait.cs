// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>Puts a FIS tag before an item's name, replacing another FIS tag the name starts with.</summary>
internal sealed class FisTagTrait(FisTag tag, IReadOnlyList<FisTag> all) : ITrait
{
    public TraitInfo Info { get; } = new(tag.Keyword, tag.Text, $"Names the item \"{tag.Text} ...\" so FallUI files and draws it as {tag.Keyword}.", tag.Group ?? "FIS", "tag");

    public bool AppliesTo(IRecordContext record) => ItemTypes.Inventory.Contains(record.RecordType) && record.Name is not null;

    public bool IsPresent(IRecordContext record) => record.Name?.StartsWith(tag.Text + " ", StringComparison.Ordinal) ?? false;

    public IEnumerable<Edit> Expand(IRecordContext record)
    {
        if (all.FirstOrDefault(t => record.Name!.StartsWith(t.Text + " ", StringComparison.Ordinal)) is { } other)
        {
            yield return new SetName(record.FormKey, record.Name![(other.Text.Length + 1)..]);
        }
        yield return new AddNameTag(record.FormKey, NameTagPosition.Prefix, tag.Text);
    }
}
