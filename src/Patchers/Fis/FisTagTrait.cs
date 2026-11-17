// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>Puts a FIS tag before an item's name, replacing the FIS tag FallUI reads first there.</summary>
internal sealed class FisTagTrait(FisTag tag, FisConfig config) : ITrait
{
    public TraitInfo Info { get; } = new(tag.Keyword, tag.Text, $"Names the item \"{tag.Text} ...\" so FallUI files and draws it as {tag.Keyword}.", tag.Group ?? "FIS", "tag");

    public bool AppliesTo(IRecordContext record) => ItemTypes.Inventory.Contains(record.RecordType) && record.Name is not null;

    public bool IsPresent(IRecordContext record) => record.Name is { } name && config.Parse(name).First == tag.Keyword;

    public IEnumerable<Edit> Expand(IRecordContext record)
    {
        var name = record.Name!;
        if (config.TagPattern.Match(name) is { Success: true } first && config.Tags.Get(first.Groups[1].Value) is not null)
        {
            yield return new SetName(record.FormKey, name[(first.Index + first.Length)..]);
        }
        yield return new AddNameTag(record.FormKey, NameTagPosition.Prefix, tag.Text);
    }
}
