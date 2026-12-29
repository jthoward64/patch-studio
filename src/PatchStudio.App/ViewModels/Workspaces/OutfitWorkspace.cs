// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>The modlist's outfits and what the active BodySlide layer has built of them, for every BodySlide layer.</summary>
internal sealed class OutfitWorkspace : IWorkspace, IDisposable
{
    // how long the panels may take to ask for a drawing, which none does while it is out of view
    private static readonly TimeSpan Begins = TimeSpan.FromMilliseconds(30);

    private readonly ProjectQueries _queries;
    private readonly Func<Func<Project, Project>, Task> _edit;
    private readonly OutfitPreview _preview;
    private readonly CompositeDisposable _subscriptions = [];
    private readonly Subject<Unit> _looks = new();
    private readonly OutfitListViewModel _list;
    private readonly LayerOutfitsViewModel _editor;
    private ModlistOutfits? _outfits;
    private RulesLayer? _layer;
    private LayerOutfits? _shown;
    private int _reads;
    private bool _disposed;
    private OutfitLook? _look;
    // whether a look is being drawn, and another asked for since
    private (bool Drawing, bool Again) _looking;

    /// <param name="queries">Reads the modlist's outfits.</param>
    /// <param name="edit">Makes the project what a change leaves, as one undo step.</param>
    /// <param name="customize">Puts outfits of a batch layer into a custom one.</param>
    /// <param name="readOnly">Whether the project cannot be changed.</param>
    /// <param name="cache">Where outfits are built to look at.</param>
    public OutfitWorkspace(ProjectQueries queries, Func<Func<Project, Project>, Task> edit, Func<string, IReadOnlyCollection<OutfitId>, Task> customize, bool readOnly, Func<string> cache)
    {
        (_queries, _edit) = (queries, edit);
        _preview = new(cache);
        var actions = new OutfitActions(
            c => _ = ChangeAsync(c),
            added => _ = EditAsync((project, layer, outfits) => CustomOutfits.Add(project, outfits.Outfits, layer, added)),
            customized => _ = _layer is { } layer ? customize(layer.Id, customized) : Task.CompletedTask);
        _list = new(actions, readOnly);
        _editor = new(actions, _list.Find, readOnly);
        _subscriptions.Add(_list.WhenAnyValue(l => l.Selected, l => l.SelectedRows, (focused, rows) => (Focused: focused, Rows: rows)).Skip(1)
            .Subscribe(s => _editor.Settings.Select(s.Focused?.Outfit, [.. s.Rows.Select(r => r.Outfit.Id)])));
        _subscriptions.Add(_editor.Settings.Looks.Subscribe(async _ => await LookAsync().ConfigureAwait(true)));
    }

    public bool Takes(RulesLayer? layer) => layer?.Settings is OutfitChoices;

    public IWorkspaceList List => _list;

    public string ListTitle => Strings.BodySlideOutfits;

    public object Editor => _editor;

    public string EditorTitle => Strings.BodySlideTitle;

    // it shows the layer, whose plan its list needs too
    public bool IsEditorShown
    {
        set { }
    }

    public ISubject? Focused => Subject(_list.Selected);

    public IObservable<ISubject> Focuses => _list.WhenAnyValue(l => l.Selected).Skip(1).Merge(_looks.Select(_ => _list.Selected)).Select(Subject).WhereNotNull();

    public void Follow(RulesLayer? layer)
    {
        _layer = layer;
        // the outfits are read once a BodySlide layer is active
        if (_reads == 0)
        {
            _ = ReadAsync();
        }
        Show();
    }

    public void Leave() => _preview.Stop();

    public Task MoveAsync() => _reads == 0 ? Task.CompletedTask : ReadAsync();

    public void Dispose()
    {
        // what is still being read is not shown
        _reads++;
        _disposed = true;
        _subscriptions.Dispose();
        _list.Dispose();
        _editor.Dispose();
        _looks.Dispose();
        _preview.Dispose();
    }

    [SuppressMessage("Design", "CA1031", Justification = "Whatever keeps the outfits from being read is shown in their place")]
    private async Task ReadAsync()
    {
        var read = ++_reads;
        (_list.Status, _list.Error) = (Strings.BodySlideReading, null);
        try
        {
            var outfits = await _queries.ModlistOutfitsAsync().ConfigureAwait(true);
            if (read != _reads)
            {
                return;
            }
            (_outfits, _shown, _look) = (outfits, null, null);
            _list.Read(outfits);
            _editor.Read(outfits);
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
        if (_outfits is not { } outfits || _layer is not { Settings: OutfitChoices choices } layer
            || (_shown is { } shown && shown.Layer == layer.Id && shown.Name == layer.Name && shown.Choices == choices))
        {
            return;
        }
        _shown = LayerOutfits.Of(outfits.Outfits, layer.Id, layer.Name, choices);
        _list.Show(_shown);
        _editor.Show(_shown);
        _ = LookAsync();
    }

    // worked out from the choices as they are once its turn comes, so changes made in quick succession add up
    private Task ChangeAsync(Func<OutfitChoices, OutfitChoices> change) => EditAsync((project, layer, outfits) =>
        project.Layers.FirstOrDefault(l => l.Id == layer)?.Settings is OutfitChoices before && Ties.Grouped(outfits.Outfits, change(before)) is var after && after != before
            ? LayerOperations.Choose(project, layer, after)
            : project);

    private async Task EditAsync(Func<Project, string, ModlistOutfits, Project> change)
    {
        if (_layer is not { } layer || _outfits is not { } outfits)
        {
            return;
        }
        try
        {
            await _edit(project => change(project, layer.Id, outfits)).ConfigureAwait(true);
        }
        finally
        {
            _editor.Refresh();
        }
    }

    // one look at a time is built and drawn, then the latest asked for meanwhile, so a drag shows on its way
    private async Task LookAsync()
    {
        if (_looking.Drawing)
        {
            _looking.Again = true;
            return;
        }
        do
        {
            _looking = (true, false);
            if (_list.Selected is { } row && LookOf(row) != _look)
            {
                _looks.OnNext(Unit.Default);
                if (_look is { } look)
                {
                    await look.Begun.WaitAsync(Begins).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
                    await look.Settled.ConfigureAwait(true);
                }
            }
        }
        while (_looking.Again && !_disposed);
        _looking = default;
    }

    private OutfitSubject? Subject(OutfitRow? row)
    {
        if (row is null || _outfits is not { } outfits)
        {
            return null;
        }
        _look = LookOf(row);
        return new(row.Outfit, outfits, _queries, _look, _preview);
    }

    // the one there is while nothing about it changed
    private OutfitLook? LookOf(OutfitRow row) =>
        _outfits is not { } outfits || SettingsOf(row) is not { } settings ? null
        : _look?.Outfit == row.Outfit.Id && _look.Settings == settings ? _look
        : OutfitLook.Of(row.Outfit, settings, outfits, _queries, _preview);

    // morphs do not show
    private OutfitSettings? SettingsOf(OutfitRow row) => _shown?.Choices switch
    {
        { Custom: not null } => _editor.Settings.Of(row.Outfit.Id) is { } settings ? settings with { Morphs = false } : null,
        { Preset: { } preset } when _shown.Offered.Contains(row.Outfit.Id) => new() { Preset = preset },
        _ => null,
    };
}
