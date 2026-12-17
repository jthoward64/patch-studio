// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;

namespace PatchStudio.Synthesis.Settings;

/// <summary>A patcher's setting and what it holds.</summary>
/// <param name="member">Which setting.</param>
/// <param name="start">What it held when read.</param>
public abstract class SettingNode(SettingMember member, JsonNode? start)
{
    public SettingMember Member => member;

    /// <summary>What it held when read.</summary>
    protected JsonNode? Start => start;

    /// <summary>What it holds now, as JSON of its own; what it was read from when nothing changed.</summary>
    public abstract JsonNode? Write();

    /// <summary>Whether it holds something other than it was read with.</summary>
    public bool Changed => !JsonNode.DeepEquals(Write(), start);

    /// <summary>The names more than one entry of a dictionary in it has.</summary>
    public virtual IEnumerable<string> Repeated() => [];

    /// <param name="member">Which setting.</param>
    /// <param name="value">What it holds.</param>
    public static SettingNode Of(SettingMember member, JsonNode? value) => member.Type switch
    {
        GroupType group => new GroupNode(member, group, value),
        ListType list => new ListNode(member, list, value),
        _ => new ValueNode(member, value),
    };
}

/// <summary>A setting with one value.</summary>
public sealed class ValueNode(SettingMember member, JsonNode? start) : SettingNode(member, start)
{
    public JsonNode? Value { get; set; } = start;

    public override JsonNode? Write() => Value?.DeepClone();
}
