// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Presets;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The presets offered for the selected records: those that ship, then the user's; picking one applies it as one undo step.</summary>
internal sealed class PresetsViewModel : ReactiveObject, IDisposable
{
    private readonly PresetCatalog _catalog;
    private readonly PlanOnStates _plan;
    private readonly IDisposable _choices;

    /// <param name="catalog">The groups presets set, and the presets that ship.</param>
    /// <param name="user">The user's presets.</param>
    /// <param name="plan">Records as one undo step the actions worked out from the records' Trait states as the change finds them.</param>
    /// <param name="states">The selected records' Trait states, by qualified name, as last shown.</param>
    public PresetsViewModel(PresetCatalog catalog, UserPresets user, PlanOnStates plan, Func<IReadOnlyDictionary<string, TraitState>> states)
    {
        (_catalog, _plan) = (catalog, plan);
        _choices = user.WhenAnyValue(u => u.All).Subscribe(mine => Choices =
        [
            .. catalog.Presets.Select(p => new PresetChoice(PresetText.Preset(p.Id), p.Settings)),
            .. mine.Select(p => new PresetChoice(p.Id, p.Settings)),
        ]);
        Edit = ReactiveCommand.CreateFromTask(() => ShowEditor.Handle(new PresetEditorViewModel(catalog, user, states)));
    }

    public IReadOnlyList<PresetChoice> Choices
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Applies the preset picked; it is cleared again at once, so the same one can be picked again.</summary>
    public PresetChoice? Picked
    {
        get => null;
        set
        {
            if (value is not null)
            {
                Apply(value.Settings);
            }
            this.RaisePropertyChanged();
        }
    }

    /// <summary>Whether the presets are listed to pick from, as the keyboard shortcut asks.</summary>
    public bool IsOpen
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Opens the editor of the user's presets.</summary>
    public ReactiveCommand<Unit, Unit> Edit { get; }

    public Interaction<PresetEditorViewModel, Unit> ShowEditor { get; } = new();

    /// <summary>Sets the groups to the states the settings name, as one undo step.</summary>
    public void Apply(IReadOnlyDictionary<string, string> settings) => _plan(now => PresetActions.For(_catalog, settings, now));

    public void Dispose() => _choices.Dispose();
}

/// <summary>A preset to pick, by what it is called.</summary>
/// <param name="Label">What it is called.</param>
/// <param name="Settings">The state each group it sets is set to, by group ID.</param>
internal sealed record PresetChoice(string Label, IReadOnlyDictionary<string, string> Settings)
{
    public override string ToString() => Label;
}
