// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using PatchStudio.Patchers.SkyUI;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>What the installed rules change in SkyUI's inventory columns, and the icon they give, as <c>CustomDataManager::ProcessEntry</c> applies them.</summary>
internal sealed class InjectorPreview(IModlistContext modlist, RuleFiles files) : IRecordPreview
{
    private readonly InterfaceTranslations _translations = new(modlist);

    public PreviewInfo Info { get; } = new(
        "InventoryInjector",
        string.Join(' ', ["The columns and icon InventoryInjector's rules change on top of SkyUI.", .. files.Problems]));

    public IReadOnlyList<PreviewRow> Show(IRecordContext record, EffectiveRecord effective)
    {
        if (InventoryEntry.Of(record, effective, modlist) is not { } entry)
        {
            return [];
        }
        var formType = (double)entry.Members["formType"]!;
        var relevant = files.Rules.Where(r => r.FormTypes?.Contains(formType) ?? true).ToList();
        var applied = relevant.Where(r => !r.Unmodelled.Any()).ToList();
        var skipped = new List<InjectorRule>();
        var before = new Dictionary<string, object?>(entry.Members, StringComparer.Ordinal);
        var assigned = new HashSet<string>(StringComparer.Ordinal);

        foreach (var rule in relevant)
        {
            if (rule.Unmodelled.Any())
            {
                if (rule.Affects && rule.MightMatch(entry))
                {
                    skipped.Add(rule);
                }
                continue;
            }
            if (!rule.Match(entry))
            {
                continue;
            }
            foreach (var (member, value) in rule.Data.Where(d => !d.Key.StartsWith("icon", StringComparison.Ordinal)))
            {
                Assign(entry, member, value, rule);
                assigned.Add(member);
            }
        }
        // icons are matched again once every rule has assigned its data
        foreach (var rule in applied.Where(r => r.Match(entry)))
        {
            foreach (var (member, value) in rule.Data.Where(d => d.Key.StartsWith("icon", StringComparison.Ordinal)))
            {
                Assign(entry, member, value, rule);
                assigned.Add(member);
            }
        }

        var changed = assigned
            .Where(m => entry.Members.TryGetValue(m, out var now) != before.TryGetValue(m, out var was) || !Equals(now, was))
            .ToHashSet(StringComparer.Ordinal);
        var rows = entry.Rows(changed).ToList();
        if (changed.Contains("iconLabel"))
        {
            // InventoryListEntry.cpp: the source is under Interface, SkyUI's item icons when unset; SkyUI draws an icon white unless coloured
            var swf = entry.Members.GetValueOrDefault("iconSource") as string;
            var tint = entry.Members.GetValueOrDefault("iconColor") is double rgb ? (int)rgb : 0xFFFFFF;
            rows.Add(new PreviewRow("Icon", entry.Text("iconLabel"), $"{swf ?? "SkyUI's default icons"}, {entry.Sources["iconLabel"]}")
            {
                Icon = new PreviewIcon("Interface/" + (swf ?? "skyui/icons_item_psychosteve.swf"), entry.Text("iconLabel"), tint),
            });
        }
        if (changed.Contains("iconColor") && entry.Members.GetValueOrDefault("iconColor") is double color)
        {
            rows.Add(new PreviewRow("Icon colour", $"#{(uint)color:X6}", entry.Sources["iconColor"]));
        }
        if (skipped.Count > 0)
        {
            rows.Add(new PreviewRow(
                "Not reproduced",
                skipped.Count.ToString(CultureInfo.InvariantCulture) + (skipped.Count == 1 ? " rule" : " rules"),
                string.Join("; ", skipped.Take(3).Select(r => $"{r.Name} tests {string.Join(", ", r.Unmodelled)}")) + (skipped.Count > 3 ? "; ..." : "")));
        }
        return changed.Count == 0 && skipped.Count == 0 ? [] : rows;
    }

    // CustomData's conversion: a string starting with $ is translated when assigned
    private void Assign(InventoryEntry entry, string member, object value, InjectorRule rule)
    {
        switch (value)
        {
            case Undefined:
                entry.Members.Remove(member);
                entry.Sources[member] = rule.Name;
                break;
            case string text when text.StartsWith('$', StringComparison.Ordinal):
                var (translated, source) = _translations.Translate(text);
                entry.Set(member, translated, $"{rule.Name}, {text} {source}");
                break;
            default:
                entry.Set(member, value, rule.Name);
                break;
        }
    }
}
