// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using DynamicData;
using DynamicData.Binding;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>The modlists dialog: stored and discovered modlists, edited as a working copy until saved.</summary>
internal sealed class ModlistsViewModel : ReactiveObject, IDisposable
{
    private readonly string _path;
    private readonly IReadOnlyList<Modlist> _discovered;
    private readonly SourceList<ModlistItemViewModel> _items = new();
    private readonly IDisposable _grouping;

    public ModlistsViewModel(string path, StoredModlists stored, IReadOnlyList<Modlist> discovered)
    {
        _path = path;
        _discovered = discovered;
        ReadOnly = stored.ReadOnly;
        _items.AddRange(ModlistCatalog.Merge(stored, discovered).Select(Item));
        _grouping = _items.Connect()
            .AutoRefresh(i => i.GameName)
            .GroupOn(i => i.GameName)
            .Transform(g => new ModlistGroupViewModel(g))
            .DisposeMany()
            .Sort(SortExpressionComparer<ModlistGroupViewModel>.Ascending(g => g.Game))
            .Bind(out var groups)
            .Subscribe();
        Groups = groups;
        Add = ReactiveCommand.Create<NewModlistOption>(option =>
        {
            var item = new ModlistItemViewModel(Guid.NewGuid(), Strings.ModlistNewName, discovered: false, starred: false, [], option.Create(PathPicker));
            _items.Add(item);
            SelectedNode = item;
        });
        Delete = ReactiveCommand.Create(DeleteSelected, this.WhenAnyValue(d => d.Selected).Select(s => s is { Discovered: false }));
        Save = ReactiveCommand.Create(SaveAll, Observable.Return(!ReadOnly));
        Save.ThrownExceptions.Subscribe(e => Error = e.Message);
        Cancel = ReactiveCommand.Create(() => { });
        SelectedNode = Groups.FirstOrDefault()?.Modlists.FirstOrDefault();
    }

    public ReadOnlyObservableCollection<ModlistGroupViewModel> Groups { get; }

    /// <summary>What the tree has selected: a game or a modlist.</summary>
    public object? SelectedNode
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Selected = value as ModlistItemViewModel;
        }
    }

    public ModlistItemViewModel? Selected
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            value?.IsActive = true;
        }
    }

    /// <summary>A newer version wrote the stored modlists, so they cannot be saved.</summary>
    public bool ReadOnly { get; }

    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public static IReadOnlyList<NewModlistOption> NewOptions => SourceEditors.New;

    /// <summary>Asks the view for a path.</summary>
    public Interaction<PathRequest, string?> PathPicker { get; } = new();

    public ReactiveCommand<NewModlistOption, Unit> Add { get; }

    public ReactiveCommand<Unit, Unit> Delete { get; }

    /// <summary>True when saved, so the dialog can close.</summary>
    public ReactiveCommand<Unit, bool> Save { get; }

    public ReactiveCommand<Unit, Unit> Cancel { get; }

    public void Dispose()
    {
        _grouping.Dispose();
        foreach (var item in _items.Items)
        {
            item.Dispose();
        }
        _items.Dispose();
    }

    private ModlistItemViewModel Item(ModlistEntry entry) => new(
        entry.Modlist.Id,
        entry.Modlist.Name,
        entry.Discovered,
        entry.Modlist.Starred,
        entry.Modlist.ExcludedMods,
        SourceEditors.For(entry.Modlist.Source, readOnly: entry.Discovered, PathPicker));

    private void DeleteSelected()
    {
        if (Selected is { } item)
        {
            _items.Remove(item);
            item.Dispose();
            SelectedNode = null;
        }
    }

    private bool SaveAll()
    {
        var modlists = _items.Items.Select(i => i.ToModlist()).ToList();
        if (modlists.Contains(null))
        {
            Error = Strings.ModlistsIncomplete;
            return false;
        }
        ModlistStore.Save(_path, ModlistCatalog.Storable(modlists.OfType<Modlist>(), _discovered));
        return true;
    }
}
