// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Puts an open project back where the user left off in it.</summary>
internal static class LeftOffRestore
{
    /// <param name="project">The project, open.</param>
    /// <param name="session">Its session.</param>
    /// <param name="state">Where the user left off.</param>
    /// <param name="waiting">Holds what waits for a Traits tab to show its records, to be applied once it does.</param>
    /// <param name="cancel">Stops restoring, as when the project closes.</param>
    public static async Task RunAsync(ProjectViewModel project, ProjectSession session, LeftOff state, CompositeDisposable waiting, CancellationToken cancel)
    {
        if (state.Layer is { } layer && layer != session.ActiveLayer)
        {
            await project.ActivateAsync(layer).ConfigureAwait(true);
            cancel.ThrowIfCancellationRequested();
        }
        var list = project.Records!;
        var saved = state.Records;
        (list.StackSameMeshes, list.MatchTextures, list.Search, list.Sort) = (saved.Filter.Group, saved.Filter.Textures, saved.Search, saved.Sort);
        if (list.Kinds.FirstOrDefault(k => k.Name == saved.Kind) is { } kind)
        {
            list.Kind = kind;
            // checked once the change has run its course, as listing ends by asking for the stacks
            await list.WhenAnyValue(l => l.Status, l => l.Stacking).ObserveOn(RxSchedulers.MainThreadScheduler)
                .Where(_ => list.Status is null && !list.Stacking).FirstAsync().ToTask(cancel).ConfigureAwait(true);
            list.Filters.Apply(saved.Filter);
            var selected = list.Find(saved.Selected);
            if (selected.Count > 0)
            {
                // focused first, as the grid takes one focused row as the whole selection
                list.Selected = selected.FirstOrDefault(r => r.Record.FormKey == saved.Focused) ?? selected[0];
                list.SelectedRows = selected;
            }
            if (saved.Top is { } top)
            {
                list.ScrollTo(top);
            }
        }
        var selection = project.SelectionTraits!;
        Apply(selection, state.Selection, [.. list.SelectedRows.Select(r => r.Record.FormKey)], waiting);
        List<TraitsTab?> kept = [];
        foreach (var tab in state.Kept)
        {
            var rows = await RowsAsync(list, session, tab.Kind, tab.Records).ConfigureAwait(true);
            cancel.ThrowIfCancellationRequested();
            var opened = rows.Count == 0 ? null : project.Keep(new TraitsTarget(rows));
            if (opened is not null)
            {
                Apply(opened, tab.Tab, [.. rows.Select(r => r.Record.FormKey)], waiting);
            }
            kept.Add(opened);
        }
        if (kept.Any(t => t is not null))
        {
            var active = state.Active is { } index && index < kept.Count ? kept[index] ?? selection : selection;
            project.CurrentTraits = active;
            project.ShowTraits.Run(active);
        }
    }

    // the Outfit view and Sync wait for the tab to show the records, whose default Sync would otherwise replace the one kept
    private static void Apply(TraitsTab tab, TabLeftOff saved, HashSet<FormKey> records, CompositeDisposable waiting)
    {
        if (saved.View != TraitsDocumentView.Outfit)
        {
            tab.Document.View = saved.View;
        }
        tab.Traits.Outfit.ForMen = saved.ForMen;
        if (records.Count == 0)
        {
            return;
        }
        waiting.Add(tab.ShownTargets.ObserveOn(RxSchedulers.MainThreadScheduler)
            .Where(t => t.Rows.Count > 0 && records.SetEquals(t.Rows.Select(r => r.Record.FormKey)))
            .Take(1)
            .Subscribe(_ =>
            {
                if (saved.View == TraitsDocumentView.Outfit && tab.Document.OffersOutfit)
                {
                    tab.Document.View = TraitsDocumentView.Outfit;
                }
                tab.Traits.Outfit.Sync = saved.Sync;
            }));
    }

    // the rows the list has for them, else rows of the records as the plugins have them, in the order kept
    public static async Task<IReadOnlyList<RecordRowViewModel>> RowsAsync(RecordListViewModel list, ProjectSession session, string type, IReadOnlyList<FormKey> records)
    {
        if (session.Records.PlacedKinds.FirstOrDefault(k => k.Name == type) is { } placed)
        {
            var index = await session.Records.ReferencesAsync().ConfigureAwait(true);
            return [.. records.Select(index.Find).OfType<IndexedReference>().Where(r => r.Kind == type).Select(r => new RecordRowViewModel(placed, r.Summary, new Dictionary<int, string>()))];
        }
        if (session.Records.FindKind(type) is not { } kind)
        {
            return [];
        }
        var listed = list.Kind == kind ? list.Find(records).ToDictionary(r => r.Record.FormKey) : [];
        var catalog = await Task.Run(() => session.Catalog(kind)).ConfigureAwait(true);
        return [.. records.Select(catalog.Find).OfType<RecordSummary>().Select(s => listed.GetValueOrDefault(s.FormKey) ?? new RecordRowViewModel(kind, s, new Dictionary<int, string>()))];
    }
}
