// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>The focused record's chosen mesh, with its textures, and the body it is worn over, to draw in 3D.</summary>
internal sealed class Mesh3DViewModel : ReactiveObject, IRecordPanel
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)> _requests = new();
    private readonly Subject<ModelFile?> _draws = new();
    private string? _listError;
    private IReadOnlyList<ModelFile> _body = [];
    private (RecordKind Kind, RecordSummary Record)? _shown;
    // set while the panel picks a mesh itself, which leaves the user's choice alone
    private bool _picking;
    private readonly Orbit _linked;

    /// <param name="files">The meshes a record is drawn from.</param>
    /// <param name="draw">A mesh's shapes with their textures.</param>
    /// <param name="body">The body a record is worn over.</param>
    /// <param name="rays">The coverage rays patchers cast for a record on a wearer of that sex; null where there is no coverage.</param>
    /// <param name="previewSex">Whose mesh to draw first when a record has one for each.</param>
    /// <param name="linked">The camera of every 3D view linked to the others.</param>
    public Mesh3DViewModel(
        Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelFile>>> files,
        Func<ModelFile, Task<IReadOnlyList<RenderPart>>> draw,
        Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelFile>>> body,
        Func<RecordKind, RecordSummary, MaleFemaleGender, Task<IReadOnlyList<RenderPart>>>? rays,
        Func<MaleFemaleGender> previewSex,
        Orbit linked)
    {
        _linked = linked;
        HasRays = rays is not null;
        var lists = _requests.Requests.Do(r => (_shown, Working) = (r, true))
            .Latest(async (r, _) => (Files: await files(r.Kind, r.Record).ConfigureAwait(false), Body: await body(r.Kind, r.Record).ConfigureAwait(false)));
        _subscriptions.Add(lists.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
        {
            _listError = ProblemText.Optional(a.Error);
            _body = a.Result.Body ?? [];
            Files = a.Result.Files ?? [];
            var sex = Choice?.Sex ?? previewSex();
            // the user's choice where this record has one like it; else what is worn, of the chosen sex if it has one; another race's mesh only when nothing is worn
            var selected = Files.Where(m => Choice?.Fits(m) == true).OrderBy(m => !m.Worn).FirstOrDefault()
                ?? Files.FirstOrDefault(m => m.Worn && m.Sex == sex) ?? Files.FirstOrDefault(m => m.Worn) ?? Files.FirstOrDefault(m => m.Sex == sex) ?? (Files.Count > 0 ? Files[0] : null);
            // another record built from the same mesh is drawn again, its rays being its own
            if (Equals(selected, Selected))
            {
                _draws.OnNext(selected);
            }
            else
            {
                _picking = true;
                Selected = selected;
                _picking = false;
            }
        }));
        _subscriptions.Add(this.WhenAnyValue(m => m.Selected).Skip(1).Subscribe(_draws.OnNext));
        _subscriptions.Add(this.WhenAnyValue(m => m.ShowBody, m => m.ShowRays).Skip(1).Subscribe(_ => _draws.OnNext(Selected)));
        // no mesh is a drawing too, so it replaces a draw still running for the record before
        var drawings = _draws.Do(_ => Working = true).Latest(async (f, _) =>
        {
            if (f is null)
            {
                return [];
            }
            var wearer = ShowBody && f.Sex is { } sex ? _body.Where(b => b.Sex == sex).ToList() : [];
            var cast = ShowRays && rays is not null && f.Sex is { } raySex && _shown is { } shown ? rays(shown.Kind, shown.Record, raySex) : Task.FromResult<IReadOnlyList<RenderPart>>([]);
            var parts = await Task.WhenAll([draw(f), cast, .. wearer.Select(draw)]).ConfigureAwait(false);
            return (IReadOnlyList<RenderPart>)[.. parts.SelectMany(p => p)];
        });
        _subscriptions.Add(drawings.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
        {
            (Parts, Working) = (a.Result ?? [], false);
            Message = ProblemText.Optional(a.Error) ?? (a.Request is null ? _listError : null) ?? (Parts.Count == 0 ? Strings.ModelNone : null);
        }));
    }

    /// <summary>The meshes the focused record is drawn from.</summary>
    public IReadOnlyList<ModelFile> Files
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasChoice));
            this.RaisePropertyChanged(nameof(Only));
        }
    } = [];

    /// <summary>Whether there is more than one mesh to choose from.</summary>
    public bool HasChoice => Files.Count > 1;

    /// <summary>The focused record's mesh when it has exactly one.</summary>
    public ModelFile? Only => Files.Count == 1 ? Files[0] : null;

    /// <summary>The mesh drawn; one the user picks becomes the <see cref="Choice"/>.</summary>
    public ModelFile? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!_picking && value is not null)
            {
                Choice = MeshChoice.Of(value);
            }
            this.RaisePropertyChanged(nameof(IsWorn));
            this.RaisePropertyChanged(nameof(CanShowRays));
        }
    }

    /// <summary>The kind of mesh the user last picked, drawn for each record that has one like it; null until one is picked.</summary>
    public MeshChoice? Choice { get; set; }

    /// <summary>What a layout keeps of it: the kind of mesh the user picked, else the kind drawn; null with neither.</summary>
    public MeshChoice? Kept => Choice ?? (Selected is { } drawn ? MeshChoice.Of(drawn) : null);

    /// <summary>Takes a layout's kept kind of mesh, drawing one like it at once where the record shown has one.</summary>
    public void Keep(MeshChoice choice)
    {
        Choice = choice;
        if (Files.Where(choice.Fits).OrderBy(m => !m.Worn).FirstOrDefault() is { } like && !Equals(like, Selected))
        {
            _picking = true;
            Selected = like;
            _picking = false;
        }
    }

    /// <summary>Whether the mesh drawn is worn, an armor addon's model for one sex, so a body and coverage go with it.</summary>
    public bool IsWorn => Selected?.Sex is not null;

    /// <summary>Whether the body the chosen mesh is worn over is drawn with it.</summary>
    public bool ShowBody
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Whether there are coverage rays to draw for the mesh drawn.</summary>
    public bool CanShowRays => HasRays && IsWorn;

    /// <summary>Whether the rays patchers cast to measure coverage are drawn with the mesh.</summary>
    public bool ShowRays
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<RenderPart> Parts
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether meshes are being read or drawn.</summary>
    public bool Working
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why nothing is drawn.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.InspectorEmpty;

    /// <summary>Its camera: its own, or the one linked views share.</summary>
    public Orbit Orbit
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = new();

    /// <summary>Whether its camera moves with the other linked views'; unlinked, it keeps its own from where the linked one was.</summary>
    public bool LinkCamera
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Orbit = value ? _linked : _linked.Copy();
        }
    }

    /// <summary>Whether the panel is in view; records focused while it is not are read once it is.</summary>
    public bool IsShown
    {
        get => _requests.IsShown;
        set => _requests.IsShown = value;
    }

    /// <summary>Whether it keeps showing its record while others are focused.</summary>
    public bool IsPinned
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    private bool HasRays { get; }

    public void Show(RecordKind kind, RecordSummary record) => _requests.Request((kind, record));

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
        _draws.Dispose();
    }
}
