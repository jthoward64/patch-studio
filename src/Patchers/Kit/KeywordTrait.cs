// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Adds one keyword, removing the other keywords of its exclusive group the record carries.</summary>
/// <param name="info">Identity and grouping.</param>
/// <param name="keyword">The keyword added.</param>
/// <param name="recordTypes">The record types it may apply to.</param>
/// <param name="othersInGroup">The keywords it replaces.</param>
/// <param name="usage">
/// Narrows <paramref name="recordTypes"/> to those whose records carry the keyword, when any do; null to keep them all.
/// </param>
public sealed class KeywordTrait(TraitInfo info, FormKey keyword, IReadOnlySet<string> recordTypes, IReadOnlyCollection<FormKey> othersInGroup, IModlistContext? usage = null)
    : ITrait
{
    public TraitInfo Info => info;

    public FormKey Keyword => keyword;

    public bool AppliesTo(IRecordContext record) => recordTypes.Contains(record.RecordType) && (usage is null || UsedOn(record.RecordType) || !recordTypes.Any(UsedOn));

    private bool UsedOn(string recordType) => usage?.KeywordsUsedOn(recordType)?.Contains(keyword) ?? true;

    public bool IsPresent(IRecordContext record) => record.Keywords.Contains(keyword);

    public IEnumerable<Edit> Expand(IRecordContext record) =>
    [
        .. othersInGroup.Where(record.Keywords.Contains).Select(k => new RemoveKeyword(record.FormKey, new KeywordForm(k))),
        new AddKeyword(record.FormKey, new KeywordForm(keyword)),
    ];
}
