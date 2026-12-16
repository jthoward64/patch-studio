// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Adds one keyword and those it needs, removing the other keywords of its exclusive group the record carries.</summary>
/// <param name="info">Identity and grouping.</param>
/// <param name="keyword">The keyword added: one a plugin defines, or one named by editor ID for a runtime distributor to resolve.</param>
/// <param name="recordTypes">The record types it may apply to.</param>
/// <param name="othersInGroup">The keywords it replaces.</param>
/// <param name="usage">Where the load order uses the keyword, for <see cref="UsedOn"/>; null to leave it unknown.</param>
/// <param name="needs">Keywords a framework reads only alongside it; it is present only with them all.</param>
/// <param name="only">What a record of those types must also have for it to apply; null for every one.</param>
public sealed class KeywordTrait(
    TraitInfo info, KeywordRef keyword, IReadOnlySet<string> recordTypes, IReadOnlyCollection<KeywordRef> othersInGroup, IModlistContext? usage = null,
    IReadOnlyList<KeywordRef>? needs = null, RecordTest? only = null)
    : ITrait
{
    private readonly Lazy<IReadOnlySet<string>?> _usedOn = new(() => UsedOnBy(keyword, recordTypes, usage));

    public TraitInfo Info => info;

    public KeywordRef Keyword => keyword;

    public bool AppliesTo(IRecordContext record) => recordTypes.Contains(record.RecordType) && (only?.Holds(record) ?? true);

    public IReadOnlySet<string>? RecordTypes => recordTypes;

    /// <summary>Going by the keyword's own plugin where it uses the keyword, and by every plugin where it does not.</summary>
    public IReadOnlySet<string>? UsedOn => _usedOn.Value;

    private static HashSet<string>? UsedOnBy(KeywordRef reference, IReadOnlySet<string> recordTypes, IModlistContext? usage)
    {
        if (usage is null || recordTypes.Count < 2 || reference is not KeywordForm { FormKey: var keyword })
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

    public bool IsPresent(IRecordContext record)
    {
        if (!Carries(record, keyword))
        {
            return false;
        }
        foreach (var need in needs ?? [])
        {
            if (!Carries(record, need))
            {
                return false;
            }
        }
        return true;
    }

    public IEnumerable<Edit> Expand(IRecordContext record) =>
    [
        .. othersInGroup.Where(k => Carries(record, k)).Select(k => new Edit(record.FormKey, new RemoveKeyword(k))),
        .. (needs ?? []).Select(k => new Edit(record.FormKey, new AddKeyword(k))),
        new Edit(record.FormKey, new AddKeyword(keyword)),
    ];

    private static bool Carries(IRecordContext record, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => record.Keywords.Contains(form.FormKey),
        RuntimeKeyword runtime => record.HasKeyword(runtime.EditorId),
    };
}
