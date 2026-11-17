// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Adds one keyword, removing the other keywords of its exclusive group the record carries.</summary>
public sealed class KeywordTrait(TraitInfo info, FormKey keyword, IReadOnlySet<string> recordTypes, IReadOnlyCollection<FormKey> othersInGroup) : ITrait
{
    public TraitInfo Info => info;

    public FormKey Keyword => keyword;

    public bool AppliesTo(IRecordContext record) => recordTypes.Contains(record.RecordType);

    public bool IsPresent(IRecordContext record) => record.Keywords.Contains(keyword);

    public IEnumerable<Edit> Expand(IRecordContext record) =>
    [
        .. othersInGroup.Where(record.Keywords.Contains).Select(k => new RemoveKeyword(record.FormKey, new KeywordForm(k))),
        new AddKeyword(record.FormKey, new KeywordForm(keyword)),
    ];
}
