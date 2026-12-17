// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;

namespace PatchStudio.Synthesis.Settings;

/// <summary>An entry of a list.</summary>
/// <param name="key">Its name, when the list is keyed by text.</param>
/// <param name="setting">What it holds.</param>
public sealed class ListItem(string key, SettingNode setting)
{
    public string Key { get; set; } = key;

    public SettingNode Setting => setting;
}

/// <summary>A list, set or dictionary of settings.</summary>
public sealed class ListNode : SettingNode
{
    private readonly ListType _type;

    public ListNode(SettingMember member, ListType type, JsonNode? start)
        : base(member, start)
    {
        _type = type;
        Items = start switch
        {
            JsonArray held => [.. held.Select(v => Item("", v))],
            JsonObject held => [.. held.Select(p => Item(p.Key, p.Value))],
            _ => [],
        };
    }

    public bool Keyed => _type.Keyed;

    public IReadOnlyList<ListItem> Items { get; set; }

    /// <summary>An entry as the patcher makes a new one, not yet in the list.</summary>
    public ListItem New() => Item("", _type.Item.Blank);

    public override JsonNode? Write()
    {
        if (Start is null && Items.Count == 0)
        {
            return null;
        }
        if (!Keyed)
        {
            return new JsonArray([.. Items.Select(i => i.Setting.Write())]);
        }
        var written = new JsonObject();
        foreach (var item in Items)
        {
            written[item.Key] = item.Setting.Write();
        }
        return written;
    }

    public override IEnumerable<string> Repeated() =>
        (Keyed ? Items.GroupBy(i => i.Key, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key) : []).Concat(Items.SelectMany(i => i.Setting.Repeated()));

    private ListItem Item(string key, JsonNode? value) => new(key, Of(new SettingMember("", "", null, null, _type.Item, null), value));
}
