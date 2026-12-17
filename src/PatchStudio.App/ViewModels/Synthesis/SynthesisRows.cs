// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using PatchStudio.Contract;
using PatchStudio.Resources;
using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>The form's row for each kind of setting, writing what the user sets to the setting.</summary>
internal static class SynthesisRows
{
    public static IReadOnlyList<SettingRowViewModel> Of(IEnumerable<SettingNode> settings) => [.. settings.Select(Of)];

    public static SettingRowViewModel Of(SettingNode setting) =>
        Of(setting, setting.Member.Label ?? FieldNames.Words(setting.Member.Name), setting is GroupNode { Held: true });

    /// <summary>The row of an entry of a list, which its place labels.</summary>
    /// <param name="setting">What the entry holds.</param>
    /// <param name="isOpen">Whether an object's settings show at first.</param>
    public static SettingRowViewModel Item(SettingNode setting, bool isOpen) => Of(setting, "", isOpen);

    private static SettingRowViewModel Of(SettingNode setting, string label, bool isOpen)
    {
        var description = setting.Member.Description;
        return (setting, setting.Member.Type) switch
        {
            (GroupNode group, _) => new SynthesisGroupViewModel(group, label, description, isOpen),
            (ListNode list, _) => new SynthesisListViewModel(list, label, description),
            (ValueNode value, ToggleType) => Toggle(value, label, description),
            (ValueNode value, TextType) => Text(value, label, description),
            (ValueNode value, NumberType type) => new SynthesisNumberViewModel(value, type, label, description),
            (ValueNode value, ChoiceType type) when type.Choices.Count > 0 => Choice(value, type, label, description),
            _ => new SynthesisRawViewModel(label, description),
        };
    }

    private static ToggleSettingViewModel Toggle(ValueNode setting, string label, string? description)
    {
        var row = new ToggleSettingViewModel(new ToggleSetting(setting.Member.Key, label, setting.Value?.GetValueKind() == JsonValueKind.True, description));
        row.WhenAnyValue(r => r.IsOn).Skip(1).Subscribe(on => setting.Value = JsonValue.Create(on));
        return row;
    }

    private static TextSettingViewModel Text(ValueNode setting, string label, string? description)
    {
        var row = new TextSettingViewModel(new TextSetting(setting.Member.Key, label, setting.Value?.ToString() ?? "", description));
        row.WhenAnyValue(r => r.Text).Skip(1).Subscribe(text => setting.Value = JsonValue.Create(text));
        return row;
    }

    private static ChoiceSettingViewModel Choice(ValueNode setting, ChoiceType type, string label, string? description)
    {
        var held = Id(setting.Value);
        List<SettingChoice> choices = [.. type.Choices.Select(c => new SettingChoice(Id(JsonValue.Create(c)), c))];
        if (type.Nullable)
        {
            choices.Insert(0, new SettingChoice(Id(null), Strings.EditLinkNone));
        }
        // several flags at once, or a number with no name
        if (choices.All(c => c.Id != held))
        {
            choices.Add(new SettingChoice(held, setting.Value?.ToString() ?? Strings.EditLinkNone));
        }
        var row = new ChoiceSettingViewModel(new ChoiceSetting(setting.Member.Key, label, choices, held, description));
        row.WhenAnyValue(r => r.Selected).Skip(1).Subscribe(choice => setting.Value = JsonNode.Parse(choice.Id));
        return row;

        static string Id(JsonNode? value) => value?.ToJsonString() ?? "null";
    }
}
