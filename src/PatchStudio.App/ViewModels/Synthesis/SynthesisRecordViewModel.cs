// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Text.Json.Nodes;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Resources;
using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>A record in a patcher's settings: its FormKey, typed or picked, with what the modlist calls it.</summary>
internal sealed class SynthesisRecordViewModel : SettingRowViewModel
{
    private readonly ValueNode _setting;
    private readonly Type _takes;
    private readonly SynthesisModlist _modlist;

    public SynthesisRecordViewModel(ValueNode setting, LinkType type, SynthesisModlist modlist, string label, string? description)
        : base(label, description)
    {
        (_setting, _takes, _modlist) = (setting, type.Takes, modlist);
        Text = LinkType.Text(setting.Value);
        CanPick = modlist.Lists(_takes);
        Pick = ReactiveCommand.CreateFromTask(PickAsync);
        Named = NameAsync(Text);
    }

    /// <summary>The FormKey; empty for none.</summary>
    public string Text
    {
        get;
        set
        {
            var text = value?.Trim() ?? "";
            if (text == field)
            {
                return;
            }
            this.RaiseAndSetIfChanged(ref field, text);
            // text that is no FormKey is kept for the check before the run to refuse
            _setting.Value = text.Length == 0 ? null : JsonValue.Create(text);
            Named = NameAsync(text);
        }
    } = "";

    /// <summary>The record's name, or what is wrong with the FormKey; null for none.</summary>
    public string? Note
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the note says what is wrong.</summary>
    public bool IsWrong
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Done once the note is the FormKey's.</summary>
    public Task Named { get; private set; }

    public bool CanPick { get; }

    public ReactiveCommand<Unit, Unit> Pick { get; }

    private async Task NameAsync(string text)
    {
        if (text.Length == 0)
        {
            (Note, IsWrong) = (null, false);
        }
        else if (!FormKey.TryFactory(text, out var form))
        {
            (Note, IsWrong) = (Strings.SynthesisRecordFormat, true);
        }
        else
        {
            var name = await _modlist.LabelAsync(form, _takes).ConfigureAwait(true);
            // another may have been typed meanwhile
            if (text == Text)
            {
                (Note, IsWrong) = (name ?? Strings.SynthesisRecordMissing, name is null);
            }
        }
    }

    private async Task PickAsync()
    {
        var choices = await _modlist.ChoicesAsync(_takes).ConfigureAwait(true);
        var pick = new PickRecordViewModel(Label.Length > 0 ? Label : Strings.SynthesisRecordTitle, choices, Strings.SynthesisRecordUse)
        {
            Picked = FormKey.TryFactory(Text, out var held) ? choices.FirstOrDefault(c => c.Form == held) : null,
        };
        if (await _modlist.AskRecord.Handle(pick).ConfigureAwait(true) && pick.Picked?.Form is { } form)
        {
            Text = form.ToString();
        }
    }
}
