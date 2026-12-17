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

/// <summary>The focused record's chosen meshes, with their textures, and the body they are worn over, to draw in 3D.</summary>
internal sealed class Mesh3DViewModel : ReactiveObject, IRecordPanel
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)?> _requests = new();
    private readonly Subject<MeshGroup?> _draws = new();
    private string? _listError;
    private IReadOnlyList<ModelFile> _body = [];
    private (RecordKind Kind, RecordSummary Record)? _shown;
    // set while the panel picks a mesh itself, which leaves the user's choice alone
    private bool _picking;
    private readonly Orbit _linked;

    /// <param name="files">The meshes a record is drawn from.</param>
    /// <param name="draw">A mesh's shapes with their textures, skin with its own when asked.</param>
    /// <param name="body">The body a record is worn over.</param>
    /// <param name="rays">The mesh shape rays patchers cast for a record on a wearer of that sex; null where none are cast.</param>
    /// <param name="previewSex">Whose mesh to draw first when a record has one for each.</param>
    /// <param name="linked">The camera of every 3D view linked to the others.</param>
    public Mesh3DViewModel(
        Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelFile>>> files,
        Func<ModelFile, bool, Task<IReadOnlyList<RenderPart>>> draw,
        Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelFile>>> body,
        Func<RecordKind, RecordSummary, MaleFemaleGender, Task<IReadOnlyList<RenderPart>>>? rays,
        Func<MaleFemaleGender> previewSex,
        Orbit linked)
    {
        _linked = linked;
        HasRays = rays is not null;
        var lists = _requests.Requests.Do(r => (_shown, Working) = (r, true))
            .Latest(async (r, _) => r is var (kind, record)
                ? (Files: await files(kind, record).ConfigureAwait(false), Body: await body(kind, record).ConfigureAwait(false))
                : (Files: [], Body: []));
        _subscriptions.Add(lists.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
        {
            _listError = ProblemText.Optional(a.Error) ?? (a.Request is null ? Strings.InspectorEmpty : null);
            _body = a.Result.Body ?? [];
            Files = a.Result.Files ?? [];
            Choices = MeshGroup.Of(Files);
            var sex = Choice?.Sex ?? previewSex();
            // the user's choice where this record has one like it; else what is worn, of the chosen sex if it has one; another race's meshes only when nothing is worn
            var selected = Choices.FirstOrDefault(g => g.Kind == Choice)
                ?? Choices.FirstOrDefault(g => g.Worn && g.Sex == sex) ?? Choices.FirstOrDefault(g => g.Worn) ?? Choices.FirstOrDefault(g => g.Sex == sex) ?? (Choices.Count > 0 ? Choices[0] : null);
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
        _subscriptions.Add(this.WhenAnyValue(m => m.ShowBody, m => m.ShowRays, m => m.ShowSkin).Skip(1).Subscribe(_ => _draws.OnNext(Selected)));
        // no mesh is a drawing too, so it replaces a draw still running for the record before
        var drawings = _draws.Do(_ => Working = true).Latest(async (g, _) =>
        {
            if (g is null)
            {
                return [];
            }
            var wearer = ShowBody && g.Sex is { } sex ? _body.Where(b => b.Sex == sex).ToList() : [];
            var cast = ShowRays && rays is not null && g.Sex is { } raySex && _shown is { } shown ? rays(shown.Kind, shown.Record, raySex) : Task.FromResult<IReadOnlyList<RenderPart>>([]);
            var skin = ShowSkin;
            var parts = await Task.WhenAll([.. g.Files.Select(f => draw(f, skin)), cast, .. wearer.Select(f => draw(f, skin))]).ConfigureAwait(false);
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

    /// <summary>The focused record's meshes by kind, each kind drawn together.</summary>
    public IReadOnlyList<MeshGroup> Choices
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasChoice));
            this.RaisePropertyChanged(nameof(Only));
        }
    } = [];

    /// <summary>Whether there is more than one kind of mesh to choose from.</summary>
    public bool HasChoice => Choices.Count > 1;

    /// <summary>The focused record's meshes when they are all of one kind.</summary>
    public MeshGroup? Only => Choices.Count == 1 ? Choices[0] : null;

    /// <summary>The meshes drawn; those the user picks become the <see cref="Choice"/>.</summary>
    public MeshGroup? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!_picking && value is not null)
            {
                Choice = value.Kind;
            }
            this.RaisePropertyChanged(nameof(IsWorn));
            this.RaisePropertyChanged(nameof(CanShowRays));
        }
    }

    /// <summary>The kind of mesh the user last picked, drawn for each record that has one like it; null until one is picked.</summary>
    public MeshChoice? Choice { get; set; }

    /// <summary>What a layout keeps of it: the kind of mesh the user picked, else the kind drawn; null with neither.</summary>
    public MeshChoice? Kept => Choice ?? Selected?.Kind;

    /// <summary>Takes a layout's kept kind of mesh, drawing one like it at once where the record shown has one.</summary>
    public void Keep(MeshChoice choice)
    {
        Choice = choice;
        if (Choices.FirstOrDefault(g => g.Kind == choice) is { } like && !Equals(like, Selected))
        {
            _picking = true;
            Selected = like;
            _picking = false;
        }
    }

    /// <summary>Whether the meshes drawn are worn, an armor addon's models for one sex, so a body and mesh shape rays go with them.</summary>
    public bool IsWorn => Selected?.Sex is not null;

    /// <summary>Whether the body the chosen mesh is worn over is drawn with it.</summary>
    public bool ShowBody
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Whether skin is drawn with its own textures rather than the pattern standing in for it.</summary>
    public bool ShowSkin
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether there are mesh shape rays to draw for the mesh drawn.</summary>
    public bool CanShowRays => HasRays && IsWorn;

    /// <summary>Whether the rays patchers cast to measure mesh shape are drawn with the mesh.</summary>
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

    /// <summary>Shows the record as the modlist read again has it, also out of view; nothing when null.</summary>
    public void Move((RecordKind Kind, RecordSummary Record)? shown) => _requests.Again(shown);

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
        _draws.Dispose();
    }
}
