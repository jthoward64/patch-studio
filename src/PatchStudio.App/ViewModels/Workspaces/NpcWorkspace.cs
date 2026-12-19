// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.NpcAppearance;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>The modlist's NPCs with more than one face and the faces the active NPC Appearance layer chose, for every such layer.</summary>
internal sealed class NpcWorkspace : IWorkspace, IDisposable
{
    private readonly ProjectQueries _queries;
    private readonly Func<Func<Project, Project>, Task> _edit;
    private readonly Interaction<Confirmation, bool?> _ask;
    private readonly bool _readOnly;
    private readonly CompositeDisposable _subscriptions = [];
    private readonly BehaviorSubject<bool> _shown = new(true);
    private readonly Subject<EditsSource> _edits = new();
    private readonly NpcListViewModel _list = new();
    private readonly NpcAppearanceEditorViewModel _editor;
    private ModlistNpcs? _npcs;
    private RulesLayer? _layer;
    private int _reads;

    /// <param name="queries">Reads the modlist's NPCs.</param>
    /// <param name="edit">Makes the project what a change leaves, as one undo step.</param>
    /// <param name="ask">Asks whether to replace faces chosen otherwise: true to, false to choose only where none is, null for neither.</param>
    /// <param name="edits">Makes an Edits list of what it is given, read while in view.</param>
    /// <param name="readOnly">Whether the project cannot be changed.</param>
    public NpcWorkspace(
        ProjectQueries queries, Func<Func<Project, Project>, Task> edit, Interaction<Confirmation, bool?> ask, Func<IObservable<EditsSource>, IObservable<bool>, EditsViewModel> edits,
        bool readOnly)
    {
        (_queries, _edit, _ask, _readOnly) = (queries, edit, ask, readOnly);
        _editor = new(c => _ = ChangeAsync(c), row => _ = ChooseForAllAsync(row), tab => edits(_edits, _shown.CombineLatest(tab, (shown, onTab) => shown && onTab)), readOnly);
        _subscriptions.Add(_list.WhenAnyValue(l => l.Selected).Skip(1).Subscribe(_ => ShowFocused()));
        _subscriptions.Add(_list.Filters.Passing.Skip(1).Subscribe(_ => ShowFocused()));
        _subscriptions.Add(_editor.WhenAnyValue(e => e.EditsOfLayer).Skip(1).Subscribe(_ => ShowEdits()));
    }

    public bool Takes(RulesLayer? layer) => layer?.Faces is not null;

    public IWorkspaceList List => _list;

    public string ListTitle => Strings.NpcAppearanceNpcs;

    public object Editor => _editor;

    public string EditorTitle => Strings.NpcAppearanceName;

    public bool IsEditorShown
    {
        set => _shown.OnNext(value);
    }

    public ISubject? Focused => Subject(_list.Selected);

    public IObservable<ISubject> Focuses => _list.WhenAnyValue(l => l.Selected).Skip(1).Select(Subject).WhereNotNull();

    public void Follow(RulesLayer? layer)
    {
        _layer = layer;
        // the NPCs are read once an NPC Appearance layer is active
        if (_reads == 0)
        {
            _ = ReadAsync();
        }
        Show();
    }

    public void Leave()
    {
    }

    public Task MoveAsync() => _reads == 0 ? Task.CompletedTask : ReadAsync();

    public void Dispose()
    {
        // what is still being read is not shown
        _reads++;
        _subscriptions.Dispose();
        _list.Dispose();
        _editor.Dispose();
        _shown.Dispose();
        _edits.Dispose();
    }

    [SuppressMessage("Design", "CA1031", Justification = "Whatever keeps the NPCs from being read is shown in their place")]
    private async Task ReadAsync()
    {
        var read = ++_reads;
        (_list.Status, _list.Error) = (Strings.NpcAppearanceReading, null);
        try
        {
            var npcs = await _queries.NpcsAsync().ConfigureAwait(true);
            if (read != _reads)
            {
                return;
            }
            _npcs = npcs;
            _list.Read(npcs);
            _editor.Mods.Read(npcs);
            Show();
        }
        catch (Exception e) when (read == _reads)
        {
            _list.Error = ProblemText.Of(e);
        }
        finally
        {
            if (read == _reads)
            {
                _list.Status = null;
            }
        }
    }

    private void Show()
    {
        if (_npcs is null || _layer is not { Faces: { } faces })
        {
            return;
        }
        _list.Show(faces);
        _editor.Mods.Show(faces);
        ShowFocused();
    }

    private void ShowFocused()
    {
        if (_npcs is { } npcs && _layer is { Faces: { } faces })
        {
            _editor.Options.Show(_list.Selected, faces, _list.ShowsFacesOnly, npcs.FormName);
            ShowEdits();
        }
    }

    private void ShowEdits()
    {
        if (_npcs is not { } npcs || _layer is not { } layer)
        {
            return;
        }
        _edits.OnNext(
            _editor.EditsOfLayer ? EditsSource.Layer(layer.Id)
            : _list.Selected is { } row && npcs.Records.TryGetValue(row.Npc.Npc, out var record) ? EditsSource.Records(npcs.Kind, [(record, row.Name)])
            : EditsSource.Records(npcs.Kind, []));
    }

    private Task ChangeAsync(Func<NpcFaceChoices, NpcFaceChoices> change)
    {
        if (_readOnly || _layer is not { } layer)
        {
            return Task.CompletedTask;
        }
        // worked out from the choices as they are once its turn comes, so changes made in quick succession add up
        return _edit(project => project.Layers.FirstOrDefault(l => l.Id == layer.Id)?.Faces is { } before && change(before) is var after && after != before
            ? LayerOperations.Choose(project, layer.Id, after)
            : project);
    }

    private async Task ChooseForAllAsync(NpcOptionRow row)
    {
        if (_npcs is not { } npcs || _layer is not { Faces: { } faces })
        {
            return;
        }
        var mod = row.Option.Mod;
        var all = NpcChoosing.ForAll(npcs.Npcs, mod, fixes: !row.Option.ChangesFace);
        var others = NpcChoosing.Others(faces, all);
        var replacing = true;
        if (others > 0)
        {
            var asked = new Confirmation(Formats.Format(Formats.NpcChooseAllTitle, mod), Formats.Format(Formats.NpcChooseAllText, mod, all.Count, others), Strings.NpcChooseAllReplace)
            {
                Other = Strings.NpcChooseAllKeep,
            };
            if (await _ask.Handle(asked).ConfigureAwait(true) is not { } answer)
            {
                return;
            }
            replacing = answer;
        }
        await ChangeAsync(f => NpcChoosing.Take(f, all, replacing)).ConfigureAwait(true);
    }

    private RecordSubject? Subject(NpcRow? row) =>
        row is not null && _npcs is { } npcs && npcs.Records.TryGetValue(row.Npc.Npc, out var record) ? new RecordSubject(npcs.Kind, record, _queries) : null;
}
