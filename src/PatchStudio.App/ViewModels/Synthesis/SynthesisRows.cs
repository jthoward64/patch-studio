// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Resources;
using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>The form's row for each kind of setting, writing what the user sets to the setting.</summary>
/// <param name="modlist">The records and plugins settings can name.</param>
internal sealed class SynthesisRows(SynthesisModlist modlist)
{
    public IReadOnlyList<SettingRowViewModel> Of(IEnumerable<SettingNode> settings) => [.. settings.Select(Of)];

    public SettingRowViewModel Of(SettingNode setting) =>
        Of(setting, setting.Member.Label ?? FieldNames.Words(setting.Member.Name), setting is GroupNode { Held: true }, Strings.SynthesisSettingsUnnamed);

    /// <summary>The row of an entry of a list, which its place labels.</summary>
    /// <param name="setting">What the entry holds.</param>
    /// <param name="keyed">Whether the entry has a name beside it.</param>
    /// <param name="isOpen">Whether an object's settings show at first.</param>
    public SettingRowViewModel Item(SettingNode setting, bool keyed, bool isOpen) =>
        Of(setting, "", isOpen, keyed ? Strings.RunRecipesSettings : Strings.SynthesisSettingsUnnamed);

    private SettingRowViewModel Of(SettingNode setting, string label, bool isOpen, string unnamed)
    {
        var description = setting.Member.Description;
        return (setting, setting.Member.Type) switch
        {
            (GroupNode group, _) => new SynthesisGroupViewModel(group, this, label, description, isOpen, unnamed),
            (ListNode list, _) => new SynthesisListViewModel(list, this, label, description),
            (ValueNode value, ToggleType) => Toggle(value, label, description),
            (ValueNode value, TextType) => Text(value, label, description),
            (ValueNode value, NumberType type) => new SynthesisNumberViewModel(value, type, label, description),
            (ValueNode value, ChoiceType type) when type.Choices.Count > 0 => Choice(value, type, label, description),
            (ValueNode value, LinkType type) => new SynthesisRecordViewModel(value, type, modlist, label, description),
            (ValueNode value, PluginType) => Plugin(value, label, description),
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

    private SynthesisPluginViewModel Plugin(ValueNode setting, string label, string? description)
    {
        var held = ModKey.TryFromNameAndExtension(setting.Value?.ToString() ?? "", out var plugin) && !plugin.IsNull ? plugin : (ModKey?)null;
        List<PluginChoice> choices = [new(null, Strings.EditLinkNone), .. modlist.Plugins.Select(p => new PluginChoice(p, p.FileName))];
        if (choices.All(c => c.Plugin != held))
        {
            choices.Insert(1, new(held, Formats.Format(Formats.SynthesisPluginMissing, held!.Value.FileName)));
        }
        var row = new SynthesisPluginViewModel(choices, choices.First(c => c.Plugin == held), label, description);
        row.WhenAnyValue(r => r.Selected).Skip(1).Subscribe(choice => setting.Value = choice.Plugin is { } picked ? JsonValue.Create(picked.FileName.String) : null);
        return row;
    }
}
