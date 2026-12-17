// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;

namespace PatchStudio.Synthesis.Settings;

/// <summary>An object's settings. What its JSON holds besides them is written back as it was.</summary>
public sealed class GroupNode : SettingNode
{
    private readonly GroupType _type;

    // made when first asked for, since an empty object of a type holding itself never ends
    private readonly Lazy<IReadOnlyList<SettingNode>> _members;

    public GroupNode(SettingMember member, GroupType type, JsonNode? start)
        : base(member, start)
    {
        _type = type;
        var held = start as JsonObject;
        _members = new(() => [.. type.Members.Select(m => Of(m, held is not null && held.TryGetPropertyValue(m.Key, out var value) ? value : m.Default))]);
    }

    public IReadOnlyList<SettingNode> Members => _members.Value;

    /// <summary>Whether the JSON has an object here rather than null.</summary>
    public bool Held => Start is JsonObject;

    /// <summary>What tells it from others of its type: the members the patcher names it by, else its first text; null when those are empty.</summary>
    public string? Name
    {
        get
        {
            var held = _members.IsValueCreated ? Write() as JsonObject : Start as JsonObject;
            var keys = _type.NamedBy.Count > 0 ? _type.NamedBy : [.. _type.Members.Where(m => m.Type is TextType).Select(m => m.Key).Take(1)];
            List<string> names = [.. keys.Select(k => held?[k]?.ToString()).OfType<string>().Where(n => !string.IsNullOrWhiteSpace(n))];
            return names.Count > 0 ? string.Join(" ", names) : null;
        }
    }

    public override IEnumerable<string> Repeated() => _members.IsValueCreated ? Members.SelectMany(m => m.Repeated()) : [];

    public override JsonNode? Write()
    {
        if (!_members.IsValueCreated)
        {
            return Start?.DeepClone();
        }
        var written = Start is JsonObject held ? (JsonObject)held.DeepClone() : [];
        foreach (var node in Members.Where(n => n.Changed))
        {
            written[node.Member.Key] = node.Write();
        }
        return Start is null && written.Count == 0 ? null : written;
    }
}
