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
/// <param name="usage">Where the load order uses the keyword, for <see cref="UsedOn"/>; null to leave it unknown.</param>
public sealed class KeywordTrait(TraitInfo info, FormKey keyword, IReadOnlySet<string> recordTypes, IReadOnlyCollection<FormKey> othersInGroup, IModlistContext? usage = null)
    : ITrait
{
    private readonly Lazy<IReadOnlySet<string>?> _usedOn = new(() => UsedOnBy(keyword, recordTypes, usage));

    public TraitInfo Info => info;

    public FormKey Keyword => keyword;

    public bool AppliesTo(IRecordContext record) => recordTypes.Contains(record.RecordType);

    /// <summary>Going by the keyword's own plugin where it uses the keyword, and by every plugin where it does not.</summary>
    public IReadOnlySet<string>? UsedOn => _usedOn.Value;

    private static HashSet<string>? UsedOnBy(FormKey keyword, IReadOnlySet<string> recordTypes, IModlistContext? usage)
    {
        if (usage is null || recordTypes.Count < 2)
        {
            return null;
        }
        var users = new List<(string Type, IReadOnlySet<ModKey> Plugins)>();
        foreach (var type in recordTypes)
        {
            if (usage.KeywordsUsedOn(type) is not { } used)
            {
                return null;
            }
            if (used.GetValueOrDefault(keyword) is { Count: > 0 } plugins)
            {
                users.Add((type, plugins));
            }
        }
        var own = users.Where(u => u.Plugins.Contains(keyword.ModKey)).ToList();
        return [.. (own.Count > 0 ? own : users).Select(u => u.Type)];
    }

    public bool IsPresent(IRecordContext record) => record.Keywords.Contains(keyword);

    public IEnumerable<Edit> Expand(IRecordContext record) =>
    [
        .. othersInGroup.Where(record.Keywords.Contains).Select(k => new Edit(record.FormKey, new RemoveKeyword(new KeywordForm(k)))),
        new Edit(record.FormKey, new AddKeyword(new KeywordForm(keyword))),
    ];
}
