// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using System.Diagnostics.CodeAnalysis;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.NpcAppearance;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>The modlist's NPCs and the faces the active NPC Appearance layer chose, with what building it would warn about, for every such layer.</summary>
internal sealed class NpcWorkspace : IWorkspace, IDisposable
{
    private readonly ProjectQueries _queries;
    private readonly Func<Func<Project, Project>, Task> _edit;
    private readonly Interaction<Confirmation, bool?> _ask;
    private readonly Interaction<NpcDonorPickerViewModel, NpcDonor?> _pick;
    private readonly bool _readOnly;
    private readonly CompositeDisposable _subscriptions = [];
    private readonly BehaviorSubject<bool> _shown = new(true);
    private readonly Subject<EditsSource> _edits = new();
    private readonly NpcListViewModel _list = new();
    private readonly NpcAppearanceEditorViewModel _editor;
    private ModlistNpcs? _npcs;
    private RulesLayer? _layer;
    private int _reads;
    private NpcWarnings _warnings = NpcWarnings.None;
    private CancellationTokenSource? _checking;

    /// <param name="queries">Reads the modlist's NPCs.</param>
    /// <param name="edit">Makes the project what a change leaves, as one undo step.</param>
    /// <param name="ask">Asks a question going on one of two ways: true for the first, false for the other, null for neither.</param>
    /// <param name="pick">Asks which other NPC's face an NPC takes; null for none.</param>
    /// <param name="edits">Makes an Edits list of what it is given, read while in view.</param>
    /// <param name="readOnly">Whether the project cannot be changed.</param>
    public NpcWorkspace(
        ProjectQueries queries, Func<Func<Project, Project>, Task> edit, Interaction<Confirmation, bool?> ask, Interaction<NpcDonorPickerViewModel, NpcDonor?> pick,
        Func<IObservable<EditsSource>, IObservable<bool>, EditsViewModel> edits, bool readOnly)
    {
        (_queries, _edit, _ask, _pick, _readOnly) = (queries, edit, ask, pick, readOnly);
        _editor = new(
            c => _ = ChangeAsync(c), row => _ = ChooseForAllAsync(row), npc => _ = BorrowAsync(npc), tab => edits(_edits, _shown.CombineLatest(tab, (shown, onTab) => shown && onTab)),
            readOnly);
        _subscriptions.Add(_list.WhenAnyValue(l => l.Selected).Skip(1).Subscribe(_ => ShowFocused()));
        _subscriptions.Add(_list.Filters.Passing.Skip(1).Subscribe(_ => ShowFocused()));
        _subscriptions.Add(_editor.WhenAnyValue(e => e.EditsOfLayer).Skip(1).Subscribe(_ => ShowEdits()));
    }

    public bool Takes(RulesLayer? layer) => layer?.Settings is NpcFaceChoices;

    public IWorkspaceList List => _list;

    public string ListTitle => Strings.NpcAppearanceNpcs;

    public object Editor => _editor;

    public string EditorTitle => Strings.NpcAppearanceName;

    public bool IsEditorShown
    {
        set => _shown.OnNext(value);
    }

    /// <summary>The face the user picked among the focused NPC's, else the NPC.</summary>
    public ISubject? Focused => Subject(_list.Selected, _editor.Options.Picked);

    public IObservable<ISubject> Focuses => _list.WhenAnyValue(l => l.Selected).Skip(1).Select(row => (ISubject?)Subject(row))
        .Merge(_editor.Options.WhenAnyValue(o => o.Picked).Skip(1).WhereNotNull().Select(picked => Subject(_list.Selected, picked)))
        .WhereNotNull();

    public void Follow(RulesLayer? layer)
    {
        if (layer?.Id != _layer?.Id)
        {
            _warnings = NpcWarnings.None;
            _list.Show(_warnings);
        }
        _layer = layer;
        // the NPCs are read once an NPC Appearance layer is active
        if (_reads == 0)
        {
            _ = ReadAsync();
        }
        Show();
    }

    /// <summary>Lists the NPCs flagged for their FaceGen, selecting the first of those given once listed.</summary>
    public void ShowFaceGen(IReadOnlyList<FormKey> npcs) => _list.ShowFaceGen(npcs);

    public void Leave()
    {
    }

    public Task MoveAsync() => _reads == 0 ? Task.CompletedTask : ReadAsync();

    public void Dispose()
    {
        // what is still being read is not shown
        _reads++;
        _checking?.Cancel();
        _checking?.Dispose();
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
            _ = FaceGenAsync(read);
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

    [SuppressMessage("Design", "CA1031", Justification = "Whatever keeps the FaceGen meshes from being read is shown with the warnings")]
    private async Task FaceGenAsync(int read)
    {
        try
        {
            var mismatched = await _queries.FaceGenMismatchesAsync().ConfigureAwait(true);
            if (read == _reads)
            {
                _list.ShowFaceGen(mismatched);
            }
        }
        catch (Exception e) when (read == _reads)
        {
            _list.WarningsError = Formats.Format(Formats.NpcWarningsFailed, ProblemText.Of(e));
        }
    }

    private void Show()
    {
        if (_npcs is null || _layer is not { Settings: NpcFaceChoices faces })
        {
            return;
        }
        _list.Show(faces, _npcs.NameOf);
        _editor.Mods.Show(faces, _warnings);
        ShowFocused();
        _ = CheckAsync();
    }

    // what building the layer would warn about, worked out again a moment after the last change
    [SuppressMessage("Design", "CA1031", Justification = "Whatever keeps the warnings from being worked out is shown in their place")]
    private async Task CheckAsync()
    {
        if (_layer is not { } layer)
        {
            return;
        }
        if (_checking is { } previous)
        {
            await previous.CancelAsync().ConfigureAwait(true);
            previous.Dispose();
        }
        var checking = _checking = new CancellationTokenSource();
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(300), checking.Token).ConfigureAwait(true);
            var warnings = await _queries.NpcWarningsAsync(layer.Id, checking.Token).ConfigureAwait(true);
            if (checking.IsCancellationRequested || _layer?.Settings is not NpcFaceChoices faces)
            {
                return;
            }
            (_warnings, _list.WarningsError) = (warnings, null);
            _list.Show(warnings);
            _editor.Mods.Show(faces, warnings);
        }
        catch (OperationCanceledException) when (checking.IsCancellationRequested)
        {
        }
        catch (Exception e) when (!checking.IsCancellationRequested)
        {
            _list.WarningsError = Formats.Format(Formats.NpcWarningsFailed, ProblemText.Of(e));
        }
    }

    private void ShowFocused()
    {
        if (_npcs is { } npcs && _layer is { Settings: NpcFaceChoices faces })
        {
            _editor.Options.Show(_list.Selected, faces, _list.ShowsFacesOnly, npcs);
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
        return _edit(project => project.Layers.FirstOrDefault(l => l.Id == layer.Id)?.Settings is NpcFaceChoices before && change(before) is var after && after != before
            ? LayerOperations.Choose(project, layer.Id, after)
            : project);
    }

    private async Task ChooseForAllAsync(NpcOptionRow row)
    {
        if (_npcs is not { } npcs || _layer is not { Settings: NpcFaceChoices faces })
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

    private async Task BorrowAsync(NpcRow row)
    {
        if (_npcs is not { } npcs || _readOnly)
        {
            return;
        }
        using var picker = new NpcDonorPickerViewModel(row.Name, npcs.Donors.Where(d => d.Npc != row.Npc.Npc), npcs.FormName);
        if (await _pick.Handle(picker).ConfigureAwait(true) is not { } face)
        {
            return;
        }
        var race = NpcChoosing.RaceOf(row.Npc, npcs);
        bool? takesRace = null;
        if (face.Race != race)
        {
            var donor = face.Name ?? face.EditorId ?? face.Npc.ToString();
            var asked = new Confirmation(
                Formats.Format(Formats.NpcFaceFromRaceTitle, donor),
                Formats.Format(Formats.NpcFaceFromRaceText, row.Name, donor, npcs.FormName(face.Race), npcs.FormName(race)),
                Strings.NpcFaceFromTakeRace)
            {
                Other = Formats.Format(Formats.NpcFaceFromKeepRace, npcs.FormName(race)),
            };
            if (await _ask.Handle(asked).ConfigureAwait(true) is not { } takes)
            {
                return;
            }
            takesRace = takes;
        }
        await ChangeAsync(f => NpcChoosing.Borrow(f, row.Npc.Npc, face, takesRace)).ConfigureAwait(true);
    }

    private ISubject? Subject(NpcRow? row, NpcOptionRow? picked) =>
        picked is not null && Subject(row) is { } npc ? new NpcOptionSubject(npc, picked.Option, picked.From ?? row!.Npc.Npc, _queries) : Subject(row);

    private RecordSubject? Subject(NpcRow? row) =>
        row is not null && _npcs is { } npcs && npcs.Records.TryGetValue(row.Npc.Npc, out var record) ? new RecordSubject(npcs.Kind, record, _queries) : null;
}
