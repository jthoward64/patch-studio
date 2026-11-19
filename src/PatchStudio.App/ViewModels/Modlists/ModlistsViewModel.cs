// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using DynamicData;
using DynamicData.Binding;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>The modlists settings page: stored and discovered modlists, edited as a working copy until applied.</summary>
internal sealed class ModlistsViewModel : ReactiveObject, ISettingsPage, IDisposable
{
    private readonly string _path;
    private readonly IReadOnlyList<Modlist> _discovered;
    private readonly SourceList<ModlistItemViewModel> _items = new();
    private readonly IDisposable _grouping;
    private readonly IDisposable _edits;
    private readonly IScheduler _settle;
    private IReadOnlyList<(Guid, string, bool, ModlistSource?, string)> _applied;

    /// <param name="path">The modlists file.</param>
    /// <param name="stored">The modlists it holds.</param>
    /// <param name="discovered">The modlists found on this computer.</param>
    /// <param name="settle">Times the wait for typing to stop; the default scheduler when null.</param>
    public ModlistsViewModel(string path, StoredModlists stored, IReadOnlyList<Modlist> discovered, IScheduler? settle = null)
    {
        _settle = settle ?? DefaultScheduler.Instance;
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
            var item = new ModlistItemViewModel(Guid.NewGuid(), Strings.ModlistNewName, discoveredName: null, starred: false, [], option.Create(PathPicker, _settle), _settle);
            _items.Add(item);
            SelectedNode = item;
        });
        Delete = ReactiveCommand.Create(DeleteSelected, this.WhenAnyValue(d => d.Selected).Select(s => s is { Discovered: false }));
        _applied = States();
        _edits = _items.Connect().Select(_ => Unit.Default)
            .Merge(_items.Connect().MergeMany(i => i.Edited))
            .Subscribe(_ => this.RaisePropertyChanged(nameof(IsDirty)));
        SelectedNode = Groups.FirstOrDefault()?.Modlists.FirstOrDefault();
    }

    public string Title => Strings.ModlistsTitle;

    public bool IsDirty => !States().SequenceEqual(_applied);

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

    public static IReadOnlyList<NewModlistOption> NewOptions => SourceEditors.New;

    /// <summary>Asks the view for a path.</summary>
    public Interaction<PathRequest, string?> PathPicker { get; } = new();

    public ReactiveCommand<NewModlistOption, Unit> Add { get; }

    public ReactiveCommand<Unit, Unit> Delete { get; }

    public string? Apply()
    {
        if (ReadOnly)
        {
            return Strings.ModlistsReadOnly;
        }
        var modlists = _items.Items.Select(i => i.ToModlist()).ToList();
        if (modlists.Contains(null))
        {
            return Strings.ModlistsIncomplete;
        }
        try
        {
            ModlistStore.Save(_path, ModlistCatalog.Storable(modlists.OfType<Modlist>(), _discovered));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return ProblemText.Of(e);
        }
        _applied = States();
        this.RaisePropertyChanged(nameof(IsDirty));
        return null;
    }

    public void Dispose()
    {
        _edits.Dispose();
        _grouping.Dispose();
        foreach (var item in _items.Items)
        {
            item.Dispose();
        }
        _items.Dispose();
    }

    private ModlistItemViewModel Item(ModlistEntry entry) => new(
        entry.Modlist.Id,
        ModlistNames.Of(entry.Modlist),
        entry.Discovered ? ModlistNames.FromSource(entry.Modlist.Source) : null,
        entry.Modlist.Starred,
        entry.Modlist.ExcludedMods,
        SourceEditors.For(entry.Modlist.Source, readOnly: entry.Discovered, PathPicker, _settle),
        _settle);

    private void DeleteSelected()
    {
        if (Selected is { } item)
        {
            _items.Remove(item);
            item.Dispose();
            SelectedNode = null;
        }
    }

    private List<(Guid, string, bool, ModlistSource?, string)> States() => [.. _items.Items.Select(i => i.State)];
}
