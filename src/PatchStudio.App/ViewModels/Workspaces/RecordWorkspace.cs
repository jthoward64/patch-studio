// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>The modlist's records, edited by their Traits, for every layer no other workspace takes.</summary>
/// <param name="records">The record list.</param>
/// <param name="traits">The Traits tab that follows its selection.</param>
/// <param name="queries">Reads the focused record.</param>
/// <param name="touched">Ticks when a change may show the focused record otherwise.</param>
internal sealed class RecordWorkspace(RecordListViewModel records, TraitsTab traits, ProjectQueries queries, IObservable<Unit> touched) : IWorkspace
{
    public bool Takes(RulesLayer? layer) => true;

    public IWorkspaceList List => records;

    public string ListTitle => Strings.PanelRecords;

    public object Editor => traits.Document;

    public string EditorTitle => Strings.EditorTitle;

    public bool IsEditorShown
    {
        set => traits.IsShown = value;
    }

    public ISubject? Focused => Subject(records.Selected);

    public IObservable<ISubject> Focuses => records.WhenAnyValue(r => r.Selected).Skip(1).Merge(touched.Select(_ => records.Selected)).Select(Subject).WhereNotNull();

    // the records are the same for every layer
    public void Follow(RulesLayer? layer)
    {
    }

    public void Leave()
    {
    }

    public async Task MoveAsync()
    {
        await records.MoveAsync().ConfigureAwait(true);
        traits.Move(TraitsTarget.Of(records.SelectedRows));
    }

    private RecordSubject? Subject(RecordRowViewModel? row) => row is null ? null : new(row.Kind, row.Record, queries);
}
