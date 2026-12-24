// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Contract.Facts;
using PatchStudio.Core.Facts;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Presets;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The user's presets: made new or from the selected records, named, set fact by fact, and deleted.</summary>
internal sealed class PresetEditorViewModel : ReactiveObject, IDisposable
{
    private readonly UserPresets _user;
    private readonly IDisposable _listed;

    /// <param name="user">The user's presets.</param>
    /// <param name="states">The selected records' Trait states, by qualified name, as last shown.</param>
    /// <param name="facts">The installed patchers' Traits saying facts about outfits, as last shown.</param>
    public PresetEditorViewModel(UserPresets user, Func<IReadOnlyDictionary<string, TraitState>> states, Func<OutfitFactMap> facts)
    {
        _user = user;
        Groups = [.. OutfitFacts.All.Select(f => new PresetGroupRow(f))];
        _listed = user.WhenAnyValue(u => u.All).Subscribe(all => Presets = all);
        New = ReactiveCommand.Create(() => Add(new Dictionary<string, string>(StringComparer.Ordinal)));
        FromSelection = ReactiveCommand.Create(() => Add(facts().Read(states()).Answers));
        var picked = this.WhenAnyValue(e => e.Selected).Select(s => s is not null);
        Delete = ReactiveCommand.Create(() => user.Delete(Selected!.Id), picked);
        Save = ReactiveCommand.CreateFromTask(
            async () =>
            {
                var was = Selected!.Id;
                var saved = new Preset(Name.Trim(), Groups.Where(g => g.Chosen.State is not null).ToDictionary(g => g.Id, g => g.Chosen.State!, StringComparer.Ordinal));
                if (saved.Id != was && Presets.Any(p => p.Id == saved.Id)
                    && !await AskReplace.AskAsync(new Confirmation(Strings.PresetReplaceTitle, Formats.Format(Formats.PresetReplaceIntro, saved.Id, was), Strings.ReplaceLinksReplace)).ConfigureAwait(true))
                {
                    return;
                }
                user.Save(saved, was);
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

    /// <summary>What the preset says of each fact.</summary>
    public IReadOnlyList<PresetGroupRow> Groups { get; }

    public ReactiveCommand<Unit, Unit> New { get; }

    /// <summary>A new preset of what every selected record has.</summary>
    public ReactiveCommand<Unit, Unit> FromSelection { get; }

    public ReactiveCommand<Unit, Unit> Delete { get; }

    /// <summary>Keeps the name and settings shown for the preset picked, asking first when that replaces another preset.</summary>
    public ReactiveCommand<Unit, Unit> Save { get; }

    /// <summary>Asks whether to replace the other preset of the name typed: true to.</summary>
    public Interaction<Confirmation, bool> AskReplace { get; } = new();

    public void Dispose() => _listed.Dispose();

    // a new preset gets a name no other has
    private void Add(IReadOnlyDictionary<string, string> settings)
    {
        var name = Enumerable.Range(1, Presets.Count + 1).Select(n => n == 1 ? Strings.PresetNewName : $"{Strings.PresetNewName} {n}").First(n => Presets.All(p => p.Id != n));
        _user.Save(new Preset(name, settings));
        Selected = Presets.First(p => p.Id == name);
    }
}

/// <summary>One fact as the preset edited says it: left as is, none, or a state.</summary>
internal sealed class PresetGroupRow : ReactiveObject
{
    public PresetGroupRow(OutfitFact fact)
    {
        Id = fact.Id;
        Label = PresetText.Fact(fact.Id);
        Options = [new(Strings.PresetLeave, null), new(Strings.PresetNone, OutfitFacts.None), .. fact.States.Select(s => new PresetOption(PresetText.State(s), s))];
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
/// <param name="State">The state said; null to leave the fact as is.</param>
internal sealed record PresetOption(string Label, string? State)
{
    public override string ToString() => Label;
}
