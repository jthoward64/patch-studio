// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Picks the modlist a new project patches; starring one saves it at once.</summary>
internal sealed class ModlistPickerViewModel : ReactiveObject
{
    private readonly string _path;
    private readonly IReadOnlyList<Modlist> _discovered;
    private readonly ModlistIdentity? _binding;
    private IReadOnlyList<ModlistChoice> _all = [];

    /// <param name="library">The modlists to pick from.</param>
    /// <param name="path">The stored modlists' file.</param>
    /// <param name="binding">The project being bound: only its game's modlists are offered, those its identity names first; null for a new project.</param>
    public ModlistPickerViewModel(ModlistLibrary library, string path, ModlistIdentity? binding = null)
    {
        (_path, _binding) = (path, binding);
        _discovered = library.Discovered;
        Show(library.Entries.Select(e => e.Modlist));
        Choose = ReactiveCommand.Create(() => Selected?.Modlist, this.WhenAnyValue(p => p.Selected).Select(s => s is not null));
        Cancel = ReactiveCommand.Create(() => (Modlist?)null);
        Add = ReactiveCommand.Create(() =>
        {
            WantsToAdd = true;
            return (Modlist?)null;
        });
        ToggleStar = ReactiveCommand.Create<ModlistChoice>(Star, Observable.Return(!library.Stored.ReadOnly));
        ToggleStar.ThrownExceptions.Subscribe(e => Error = ProblemText.Of(e));
    }

    /// <summary>Whether a new project is being started, rather than an existing one bound.</summary>
    public bool IsNewProject => _binding is null;

    public string Title => _binding is null ? Strings.ChooseModlistTitle : Strings.BindModlistTitle;

    public IReadOnlyList<ModlistChoice> Choices
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public string Search
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Filter();
        }
    } = "";

    public ModlistChoice? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the new project starts by taking in every installed patcher config it can, rather than from scratch.</summary>
    public bool ImportFromGame
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(FromScratch));
        }
    }

    /// <summary>The other choice of <see cref="ImportFromGame"/>, for its own radio button.</summary>
    public bool FromScratch
    {
        get => !ImportFromGame;
        set => ImportFromGame = !value;
    }

    /// <summary>The chosen modlist, so the dialog can close with it.</summary>
    public ReactiveCommand<Unit, Modlist?> Choose { get; }

    public ReactiveCommand<Unit, Modlist?> Cancel { get; }

    /// <summary>Closes the dialog without a choice, to add a modlist in the settings.</summary>
    public ReactiveCommand<Unit, Modlist?> Add { get; }

    /// <summary>Whether the dialog closed through <see cref="Add"/>.</summary>
    public bool WantsToAdd { get; private set; }

    /// <summary>Whether there is no modlist to pick, whatever the search.</summary>
    public bool NoneFound => _all.Count == 0;

    public ReactiveCommand<ModlistChoice, Unit> ToggleStar { get; }

    private void Star(ModlistChoice choice)
    {
        var changed = choice.Modlist with { Starred = !choice.Modlist.Starred };
        var modlists = _all.Select(c => c.Modlist.Id == changed.Id ? changed : c.Modlist).ToList();
        ModlistStore.Save(_path, ModlistCatalog.Storable(modlists, _discovered));
        Error = null;
        Show(modlists);
    }

    private void Show(IEnumerable<Modlist> modlists)
    {
        _all =
        [
            .. modlists.Where(m => _binding is null || m.Source.ReadGame() == _binding.Release).Select(m => new ModlistChoice(m))
                .OrderByDescending(c => _binding is not null && _binding.Names(c.Modlist, _binding.Release))
                .ThenByDescending(c => c.Modlist.Starred)
                .ThenBy(c => c.Game, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
        Filter();
    }

    private void Filter()
    {
        var selected = Selected?.Modlist.Id;
        Choices = [.. _all.Where(c => c.Matches(Search))];
        Selected = Choices.FirstOrDefault(c => c.Modlist.Id == selected);
    }
}
