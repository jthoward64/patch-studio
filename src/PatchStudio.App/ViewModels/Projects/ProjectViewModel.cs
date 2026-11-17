// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using DynamicData;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An open project: its file, its modlist and that modlist's items.</summary>
internal sealed class ProjectViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly SourceList<ItemRowViewModel> _items = new();
    private readonly ReadOnlyObservableCollection<ItemRowViewModel> _visibleItems;

    public ProjectViewModel(string? path, Project project, bool readOnly, ModlistLibrary library)
    {
        Path = path;
        Project = project;
        ReadOnly = readOnly;
        var modlist = library.Find(project.ModlistId);
        ModlistName = modlist?.Name;
        Error = modlist is null ? Strings.ModlistNotFound : null;

        _subscriptions.Add(_items.Connect()
            .Filter(this.WhenAnyValue(p => p.Search).Throttle(TimeSpan.FromMilliseconds(250)).Select(Matching))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Bind(out _visibleItems)
            .Subscribe(_ => Summary = Formats.Format(Formats.RecordsSummary, _visibleItems.Count)));
        if (modlist is not null)
        {
            Status = Formats.Format(Formats.ProjectLoading, modlist.Name);
            _subscriptions.Add(Observable.Start(() => ItemCatalog.Read(GameData.Load(modlist.Open().Source)))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(Loaded, e => (Status, Error) = (null, e.Message)));
        }
    }

    public Project Project { get; }

    /// <summary>Where the project was last saved; null until it is.</summary>
    public string? Path
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool ReadOnly { get; }

    public string? ModlistName { get; }

    /// <summary>What is being read, while it is.</summary>
    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Unreadable
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public ReadOnlyObservableCollection<ItemRowViewModel> Items => _visibleItems;

    public void Dispose()
    {
        _subscriptions.Dispose();
        _items.Dispose();
    }

    private static Func<ItemRowViewModel, bool> Matching(string search) => row => search.Length == 0 || row.Matches(search);

    private void Loaded(ItemCatalog catalog)
    {
        Status = null;
        Unreadable = catalog.Unreadable.Count > 0 ? Formats.Format(Formats.UnreadablePlugins, catalog.Unreadable.Count) : null;
        _items.AddRange(catalog.Items.Select(i => new ItemRowViewModel(i)));
    }
}
