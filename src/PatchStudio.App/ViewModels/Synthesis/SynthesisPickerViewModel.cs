// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Synthesis;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>Where a Synthesis patcher comes from: one of the registry's, a git repository, or a folder on disk.</summary>
internal enum PatcherFrom
{
    Registry,
    Repository,
    Folder,
}

/// <summary>Picks a Synthesis patcher: from Synthesis's registry for the project's game, a git repository, or a folder.</summary>
internal sealed class SynthesisPickerViewModel : ReactiveObject
{
    private readonly IReadOnlyList<RegistryPatcher> _all;

    /// <param name="registry">The registry's patchers; none when it could not be read.</param>
    /// <param name="game">The project's game, as the registry names games.</param>
    public SynthesisPickerViewModel(IReadOnlyList<RegistryPatcher> registry, string game)
    {
        _all = [.. registry.Where(p => p.Games.Count == 0 || p.Games.Contains(game, StringComparer.OrdinalIgnoreCase))];
        Listed = _all;
        this.WhenAnyValue(p => p.Search).Skip(1).Subscribe(search => Listed =
            [.. _all.Where(p => p.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || p.Description.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase))]);
        From = _all.Count > 0 ? PatcherFrom.Registry : PatcherFrom.Repository;
    }

    public PatcherFrom From
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(FromRegistry));
            this.RaisePropertyChanged(nameof(FromRepository));
            this.RaisePropertyChanged(nameof(FromFolder));
            this.RaisePropertyChanged(nameof(Source));
        }
    }

    public bool FromRegistry
    {
        get => From == PatcherFrom.Registry;
        set => From = value ? PatcherFrom.Registry : From;
    }

    public bool FromRepository
    {
        get => From == PatcherFrom.Repository;
        set => From = value ? PatcherFrom.Repository : From;
    }

    public bool FromFolder
    {
        get => From == PatcherFrom.Folder;
        set => From = value ? PatcherFrom.Folder : From;
    }

    /// <summary>Whether the registry could be read and lists any patcher for the game.</summary>
    public bool HasRegistry => _all.Count > 0;

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>The registry's patchers the search finds.</summary>
    public IReadOnlyList<RegistryPatcher> Listed
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public RegistryPatcher? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Source));
        }
    }

    /// <summary>A git repository: a URL, or a folder git reads.</summary>
    public string Repository
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Source));
        }
    } = "";

    public string Folder
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Source));
        }
    } = "";

    /// <summary>The patcher's project file inside a repository or folder; found when there is only one.</summary>
    public string Project
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Source));
        }
    } = "";

    /// <summary>Whether the modlist's mod manager runs no Synthesis we found, so the user may pick its settings.</summary>
    public bool AsksConfig { get; init; }

    /// <summary>Synthesis's settings file as the user picked it, to tell which of its plugins a layer stands in for; empty for none.</summary>
    public string Config
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>The patcher as picked; null until enough is given.</summary>
    public PatcherSource? Source => From switch
    {
        PatcherFrom.Registry when Selected is { } picked => new PatcherSource(picked.Repository, null, picked.Project, null, picked.Name),
        PatcherFrom.Repository when Repository.Trim() is { Length: > 0 } repository => new PatcherSource(repository, null, Project.Trim(), null, NameOf(repository)),
        PatcherFrom.Folder when Folder.Trim() is { Length: > 0 } folder => new PatcherSource(null, folder, Project.Trim(), null, NameOf(folder)),
        _ => null,
    };

    private string NameOf(string source) =>
        Project.Trim() is { Length: > 0 } project ? Path.GetFileNameWithoutExtension(project) : Path.GetFileNameWithoutExtension(source.TrimEnd('/', '\\'));
}
