// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>
/// How many quests point at each record, read from every winning quest once when first asked; see
/// <see cref="Contract.IModlistContext.QuestsPointingAt"/>.
/// </summary>
public sealed class QuestLinks(RecordResolver records)
{
    private readonly Lazy<IReadOnlyDictionary<FormKey, int>?> _counts = new(() => Untrusted.Try(() => Read(records)));

    /// <param name="form">The record.</param>
    /// <returns>Null when the quests cannot be read.</returns>
    public int? Of(FormKey form) => _counts.Value is { } counts ? counts.GetValueOrDefault(form) : null;

    private static Dictionary<FormKey, int> Read(RecordResolver records)
    {
        var counts = new ConcurrentDictionary<FormKey, int>();
        if (records.FindKind("Quest") is not { } quests)
        {
            return [];
        }
        var references = records.ReferencesAsync().Result;
        WinningRecords.Each(records, new PluginReader(records.Data), quests, quest =>
        {
            foreach (var form in quest.EnumerateFormLinks().Select(l => references.Find(l.FormKey)?.Base ?? l.FormKey).Where(f => !f.IsNull).Distinct())
            {
                counts.AddOrUpdate(form, 1, (_, n) => n + 1);
            }
        });
        return counts.ToDictionary();
    }
}
