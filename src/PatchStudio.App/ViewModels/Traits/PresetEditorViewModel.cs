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

/// <summary>The user's presets: made new or from the selected records, named, set group by group, and deleted.</summary>
internal sealed class PresetEditorViewModel : ReactiveObject, IDisposable
{
    private readonly UserPresets _user;
    private readonly IDisposable _listed;

    /// <param name="catalog">The groups presets set.</param>
    /// <param name="user">The user's presets.</param>
    /// <param name="states">The selected records' Trait states, by qualified name, as last shown.</param>
    public PresetEditorViewModel(PresetCatalog catalog, UserPresets user, Func<IReadOnlyDictionary<string, TraitState>> states)
    {
        _user = user;
        Groups = [.. catalog.Groups.Select(g => new PresetGroupRow(g))];
        _listed = user.WhenAnyValue(u => u.All).Subscribe(all => Presets = all);
        New = ReactiveCommand.Create(() => Add(new Dictionary<string, string>(StringComparer.Ordinal)));
        FromSelection = ReactiveCommand.Create(() => Add(PresetCapture.Of(catalog, states())));
        var picked = this.WhenAnyValue(e => e.Selected).Select(s => s is not null);
        Delete = ReactiveCommand.Create(() => user.Delete(Selected!.Id), picked);
        Save = ReactiveCommand.Create(
            () =>
            {
                var saved = new Preset(Name.Trim(), Groups.Where(g => g.Chosen.State is not null).ToDictionary(g => g.Id, g => g.Chosen.State!, StringComparer.Ordinal));
                user.Save(saved, Selected!.Id);
                Selected = Presets.FirstOrDefault(p => p.Id == saved.Id);
            },
            this.WhenAnyValue(e => e.Selected, e => e.Name, (s, n) => s is not null && !string.IsNullOrWhiteSpace(n)));
    }

    public IReadOnlyList<Preset> Presets
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The preset being edited; picking one shows its name and settings.</summary>
    public Preset? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Name = value?.Id ?? "";
            foreach (var group in Groups)
            {
                group.Show(value?.Settings.GetValueOrDefault(group.Id));
            }
        }
    }

    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>What the preset does to each group.</summary>
    public IReadOnlyList<PresetGroupRow> Groups { get; }

    public ReactiveCommand<Unit, Unit> New { get; }

    /// <summary>A new preset of what every selected record has.</summary>
    public ReactiveCommand<Unit, Unit> FromSelection { get; }

    public ReactiveCommand<Unit, Unit> Delete { get; }

    /// <summary>Keeps the name and settings shown for the preset picked.</summary>
    public ReactiveCommand<Unit, Unit> Save { get; }

    public void Dispose() => _listed.Dispose();

    // a new preset gets a name no other has
    private void Add(IReadOnlyDictionary<string, string> settings)
    {
        var name = Enumerable.Range(1, Presets.Count + 1).Select(n => n == 1 ? Strings.PresetNewName : $"{Strings.PresetNewName} {n}").First(n => Presets.All(p => p.Id != n));
        _user.Save(new Preset(name, settings));
        Selected = Presets.First(p => p.Id == name);
    }
}

/// <summary>One group as the preset edited sets it: left as is, cleared, or set to a state.</summary>
internal sealed class PresetGroupRow : ReactiveObject
{
    public PresetGroupRow(PresetGroup group)
    {
        Id = group.Id;
        Label = PresetText.Group(group.Id);
        Options = [new(Strings.PresetLeave, null), new(Strings.PresetNone, PresetGroup.None), .. group.States.Select(s => new PresetOption(PresetText.State(s.Id), s.Id))];
        Chosen = Options[0];
    }

    public string Id { get; }

    public string Label { get; }

    public IReadOnlyList<PresetOption> Options { get; }

    public PresetOption Chosen
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public void Show(string? state) => Chosen = Options.FirstOrDefault(o => o.State == state) ?? Options[0];
}

/// <param name="Label">What it is called.</param>
/// <param name="State">The state set; null to leave the group as is.</param>
internal sealed record PresetOption(string Label, string? State)
{
    public override string ToString() => Label;
}
