// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using DynamicData;
using DynamicData.Binding;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>One modlist in the dialog: its name, source, mods and exclusions.</summary>
internal sealed class ModlistItemViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly HashSet<string> _excluded;
    private readonly BehaviorSubject<IReadOnlyCollection<string>> _exclusions;
    private readonly BehaviorSubject<ModlistContents?> _contents = new(null);
    private readonly SourceList<ModRowViewModel> _mods = new();
    private readonly ReadOnlyObservableCollection<ModRowViewModel> _visibleMods;
    // a discovered modlist's name until the user renames it; null for one the user made
    private readonly string? _discoveredName;

    /// <param name="id">The modlist's ID.</param>
    /// <param name="name">What it is called.</param>
    /// <param name="discoveredName">A discovered modlist's name; null for one the user made.</param>
    /// <param name="starred">Whether it is starred.</param>
    /// <param name="excluded">The mods left out of it.</param>
    /// <param name="source">Edits where it is read from.</param>
    /// <param name="settle">Times the wait for typing to stop.</param>
    public ModlistItemViewModel(Guid id, string name, string? discoveredName, bool starred, IEnumerable<string> excluded, SourceEditorViewModel source, IScheduler settle)
    {
        Id = id;
        Name = name;
        Starred = starred;
        _discoveredName = discoveredName;
        var discovered = Discovered = discoveredName is not null;
        Source = source;
        SourceLabel = discovered ? Formats.Format(Formats.SourceDiscovered, source.Kind) : source.Kind;
        _excluded = new HashSet<string>(excluded, StringComparer.OrdinalIgnoreCase);
        _exclusions = new BehaviorSubject<IReadOnlyCollection<string>>([.. _excluded]);

        GameName = GameOf(source.Current);
        // a source being typed is read once typing stops
        _subscriptions.Add(source.Sources.Skip(1).Throttle(Settling.Delay, settle)
            .Latest((s, _) => Task.Run(() => GameOf(s)))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => GameName = a.Result ?? Strings.UnknownGame));
        _subscriptions.Add(_mods.Connect()
            .Filter(this.WhenAnyValue(i => i.Filter).Throttle(Settling.Delay, settle).Select(Matching))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Bind(out _visibleMods)
            .Subscribe());
        _subscriptions.Add(_mods.Connect()
            .WhenPropertyChanged(r => r.Excluded, notifyOnInitialValue: false)
            .Subscribe(change => SetExcluded(change.Sender, change.Value)));
        var sources = this.WhenAnyValue(i => i.IsActive)
            .Where(active => active)
            .Take(1)
            .SelectMany(_ => source.Sources.Throttle(Settling.Delay, settle))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Do(_ => IsLoading = true);
        _subscriptions.Add(sources.Latest((source, _) => source is null ? Task.FromResult<ModlistContents?>(null) : Task.Run(() => (ModlistContents?)ModlistContents.Load(source)))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => Loaded(a.Result, a.Error is { } error ? Formats.Format(Formats.ModsLoadFailed, ProblemText.Of(error)) : null)));
        var dropped = _contents.CombineLatest(_exclusions.Throttle(Settling.Delay, settle), (contents, exclusions) => (Contents: contents, Exclusions: exclusions))
            .Latest((d, _) => d.Contents is null ? Task.FromResult<IReadOnlyList<Plugin>>([]) : Task.Run(() => d.Contents.DroppedBy(d.Exclusions)));
        _subscriptions.Add(dropped
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a =>
            {
                DroppedPlugins = [.. (a.Result ?? []).Select(Describe)];
                LoadError = ProblemText.Optional(a.Error) ?? LoadError;
            }));
    }

    public Guid Id { get; }

    public bool Discovered { get; }

    public SourceEditorViewModel Source { get; }

    /// <summary>The kind of source, and whether it was found on this computer.</summary>
    public string SourceLabel { get; }

    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Starred
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The game the source is for, by name; the dialog groups modlists by it.</summary>
    public string GameName
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.UnknownGame;

    /// <summary>Set once the user first selects it; nothing is read before.</summary>
    public bool IsActive
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Filter
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public bool IsLoading
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? LoadError
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool PluginsFileMissing
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string ModsSummary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public IReadOnlyList<string> DroppedPlugins
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(DroppedHeader));
            this.RaisePropertyChanged(nameof(HasDroppedPlugins));
        }
    } = [];

    public string DroppedHeader => Formats.Format(Formats.DroppedPluginsHeader, DroppedPlugins.Count);

    public bool HasDroppedPlugins => DroppedPlugins.Count > 0;

    public ReadOnlyObservableCollection<ModRowViewModel> Mods => _visibleMods;

    /// <summary>What saving would keep, compared by value, complete or not.</summary>
    public (Guid Id, string Name, bool Starred, ModlistSource? Source, string Excluded) State =>
        (Id, Name, Starred, Source.Current, string.Join('\n', _excluded.Order(StringComparer.OrdinalIgnoreCase)));

    /// <summary>Fires as anything in <see cref="State"/> may have changed.</summary>
    public IObservable<Unit> Edited =>
        Observable.Merge(
            this.WhenAnyValue(i => i.Name, i => i.Starred).Select(_ => Unit.Default),
            Source.Sources.Select(_ => Unit.Default),
            _exclusions.Select(_ => Unit.Default));

    /// <returns>Null while the source is incomplete.</returns>
    public Modlist? ToModlist() =>
        Source.Current is { } source ? new Modlist(Id, Name == _discoveredName ? null : Name, source, [.. _excluded.Order(StringComparer.OrdinalIgnoreCase)], Starred) : null;

    public void Dispose()
    {
        _subscriptions.Dispose();
        _exclusions.Dispose();
        _contents.Dispose();
        _mods.Dispose();
    }

    private static string GameOf(ModlistSource? source) => source?.ReadGame() is { } game ? SupportedGames.Name(game) : Strings.UnknownGame;

    private static Func<ModRowViewModel, bool> Matching(string filter) =>
        row => row.Name.Contains(filter, StringComparison.OrdinalIgnoreCase);

    private static string Describe(Plugin plugin) => plugin.Problem switch
    {
        PluginProblem.Unreadable => Formats.Format(Formats.PluginUnreadable, plugin.ModKey.FileName),
        PluginProblem.MasterNotLoaded => Formats.Format(Formats.PluginMasterNotLoaded, plugin.ModKey.FileName, plugin.Master?.FileName),
        _ => Formats.Format(Formats.PluginMissing, plugin.ModKey.FileName),
    };

    private void Loaded(ModlistContents? contents, string? error)
    {
        IsLoading = false;
        LoadError = error;
        PluginsFileMissing = contents?.Source.PluginsFileMissing ?? false;
        var mods = contents?.Source.Mods.Select(m => new ModRowViewModel(m.Name, m.Mod, _excluded.Contains(m.Name), missing: false)) ?? [];
        var missing = contents?.Source.UnknownMods(_excluded).Select(m => new ModRowViewModel(m, null, excluded: true, missing: true)) ?? [];
        _mods.Edit(rows =>
        {
            rows.Clear();
            rows.AddRange(mods.Concat(missing));
        });
        _contents.OnNext(contents);
        Summarize();
    }

    private void SetExcluded(ModRowViewModel row, bool excluded)
    {
        if (excluded ? _excluded.Add(row.Name) : _excluded.Remove(row.Name))
        {
            if (row.Missing && !excluded)
            {
                _mods.Remove(row);
            }
            _exclusions.OnNext([.. _excluded]);
            Summarize();
        }
    }

    private void Summarize() => ModsSummary = Formats.Format(Formats.ModsSummary, _mods.Items.Count(r => !r.Missing), _excluded.Count);
}
