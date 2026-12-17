// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;

namespace PatchStudio.Synthesis.Settings;

/// <summary>An object's settings. What its JSON holds besides them is written back as it was.</summary>
public sealed class GroupNode : SettingNode
{
    // made when first asked for, since an empty object of a type holding itself never ends
    private readonly Lazy<IReadOnlyList<SettingNode>> _members;

    public GroupNode(SettingMember member, GroupType type, JsonNode? start)
        : base(member, start)
    {
        Type = type;
        var held = start as JsonObject;
        _members = new(() => [.. type.Members.Select(m => Of(m, held is not null && held.TryGetPropertyValue(m.Key, out var value) ? value : m.Default))]);
    }

    public GroupType Type { get; }

    public IReadOnlyList<SettingNode> Members => _members.Value;

    /// <summary>Whether the JSON has an object here rather than null.</summary>
    public bool Held => Start is JsonObject;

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
