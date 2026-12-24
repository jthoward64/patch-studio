// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Patching;
using PatchStudio.Logging;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Restores where the user left off in a saved project as it opens, then keeps it as it changes and as the project closes.</summary>
internal sealed class LeftOffKeeper : IDisposable
{
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(500);

    private static readonly string[] ListProperties =
    [
        nameof(RecordListViewModel.Kind), nameof(RecordListViewModel.Search), nameof(RecordListViewModel.StackSameMeshes), nameof(RecordListViewModel.MatchTextures),
        nameof(RecordListViewModel.SelectedRows), nameof(RecordListViewModel.Selected), nameof(RecordListViewModel.Top), nameof(RecordListViewModel.Sort),
    ];

    private readonly ProjectViewModel _project;
    private readonly LeftOffFiles _files;
    private readonly CompositeDisposable _subscriptions = [];
    private readonly CancellationTokenSource _closing = new();
    // the writes in the order asked, one at a time
    private Task _writing = Task.CompletedTask;
    // nothing is kept until what was kept before is restored
    private bool _restored;

    public LeftOffKeeper(ProjectViewModel project, LeftOffFiles files)
    {
        (_project, _files) = (project, files);
        _subscriptions.Add(Changes(project).Throttle(Settle).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Keep()));
    }

    /// <summary>Restores what was kept for the project; records and types gone since are left out.</summary>
    [SuppressMessage("Design", "CA1031", Justification = "What was kept only saves the user steps; failing to restore it leaves the project as it opened")]
    public async Task RestoreAsync(ProjectSession session)
    {
        try
        {
            if (_project.Records is not null && _files.Load(_project.Path) is { } state)
            {
                await LeftOffRestore.RunAsync(_project, session, state, _subscriptions, _closing.Token).ConfigureAwait(true);
            }
        }
        catch (Exception e)
        {
            if (!_closing.IsCancellationRequested)
            {
                Log.For(ProjectLog.Category).NotRestored(_project.Path, e);
            }
        }
        finally
        {
            _restored = !_closing.IsCancellationRequested;
        }
    }

    public void Dispose()
    {
        _closing.Cancel();
        _closing.Dispose();
        _subscriptions.Dispose();
        if (Kept() is { } kept)
        {
            _writing.Wait();
            Write(kept.Path, kept.State);
        }
    }

    private void Keep()
    {
        if (Kept() is { } kept)
        {
            _writing = _writing.ContinueWith(_ => Write(kept.Path, kept.State), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
    }

    private (string Path, LeftOff State)? Kept() =>
        _restored && _project.Records is { } list && _project.SelectionTraits is { } selection ? (_project.Path, Capture(list, selection, _project)) : null;

    // a file that cannot be written keeps what it had
    private void Write(string path, LeftOff state)
    {
        try
        {
            _files.Save(path, state);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static LeftOff Capture(RecordListViewModel list, TraitsTab selection, ProjectViewModel project)
    {
        List<TraitsTab> kept = [.. project.Kept.Where(t => t.Kept is not null)];
        return new LeftOff(
            new RecordsLeftOff(
                list.Kind?.Name, list.Filters.Snapshot("", list.StackSameMeshes, list.MatchTextures), list.Search,
                [.. list.SelectedRows.Select(r => r.Record.FormKey)], list.Selected?.Record.FormKey, list.Top, list.Sort),
            Tab(selection),
            [.. kept.Select(t => new KeptLeftOff(t.Kept!.Value.Kind, t.Kept.Value.Records, Tab(t)))],
            kept.IndexOf(project.CurrentTraits!) is >= 0 and var active ? active : null,
            project.Session?.ActiveLayer);
    }

    private static TabLeftOff Tab(TraitsTab tab) => new(tab.Document.View, tab.Traits.Outfit.ForMen, tab.Traits.Outfit.Sync);

    private static IObservable<Unit> Changes(ProjectViewModel project)
    {
        if (project.Records is not { } list || project.SelectionTraits is not { } selection)
        {
            return Observable.Never<Unit>();
        }
        var kept = Observable.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
                h => ((INotifyCollectionChanged)project.Kept).CollectionChanged += h, h => ((INotifyCollectionChanged)project.Kept).CollectionChanged -= h)
            .Select(_ => Unit.Default);
        var tabs = Observable.Switch(kept.StartWith(Unit.Default).Select(_ => project.Kept.Prepend(selection).Select(TabChanges).Merge()));
        return Observable.Merge(
            list.Changed.Where(e => ListProperties.Contains(e.PropertyName)).Select(_ => Unit.Default),
            list.Filters.Changed.Where(e => e.PropertyName == nameof(RecordFilters.ButtonText)).Select(_ => Unit.Default),
            project.Changed.Where(e => e.PropertyName == nameof(ProjectViewModel.CurrentTraits)).Select(_ => Unit.Default),
            project.Layers.Changed.Where(e => e.PropertyName == nameof(LayersViewModel.Sections)).Select(_ => Unit.Default),
            kept,
            tabs);
    }

    private static IObservable<Unit> TabChanges(TraitsTab tab) => Observable.Merge(
        tab.Document.Changed.Where(e => e.PropertyName == nameof(TraitsDocumentViewModel.View)).Select(_ => Unit.Default),
        tab.Traits.Outfit.Changed.Where(e => e.PropertyName is nameof(OutfitViewModel.ForMen) or nameof(OutfitViewModel.Sync)).Select(_ => Unit.Default));
}
