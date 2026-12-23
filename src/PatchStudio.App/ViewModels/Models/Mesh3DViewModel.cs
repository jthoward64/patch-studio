// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>The focused record's chosen meshes, with their textures, and the body they are worn over, to draw in 3D.</summary>
internal sealed class Mesh3DViewModel : ReactiveObject, ISubjectPanel
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<ISubject?> _requests = new();
    private readonly Subject<MeshGroup?> _draws = new();
    private string? _listError;
    private IReadOnlyList<ModelFile> _body = [];
    private IReadOnlyList<WeightedPart> _drawn = [];
    private ISubject? _shown;
    private (object, MeshChoice)? _framed;
    // set while the panel picks a mesh itself, which leaves the user's choice alone
    private bool _picking;
    // set while the choices are replaced, when a list bound to them drops its selection
    private bool _replacing;
    private readonly Orbit _linked;

    /// <param name="rays">Whether patchers cast mesh shape rays.</param>
    /// <param name="previewSex">Whose mesh to draw first when a record has one for each.</param>
    /// <param name="linked">The camera of every 3D view linked to the others.</param>
    /// <param name="panel">Whether it is a panel of the project, which can be pinned and its camera linked; false for a window's own preview.</param>
    public Mesh3DViewModel(
        bool rays,
        Func<MaleFemaleGender> previewSex,
        Orbit linked,
        bool panel = true)
    {
        _linked = linked;
        IsPanel = panel;
        HasRays = rays;
        var lists = _requests.Requests.Do(r => (_shown, Working) = (r, true))
            .Latest(async (r, _) => r is not null
                ? (Files: await r.MeshesAsync().ConfigureAwait(false), Body: await r.BodyAsync().ConfigureAwait(false))
                : (Files: [], Body: []));
        _subscriptions.Add(lists.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
        {
            _listError = ProblemText.Optional(a.Error) ?? (a.Request is null ? Strings.InspectorEmpty : null);
            _body = a.Result.Body ?? [];
            Files = a.Result.Files ?? [];
            if (MeshGroup.Of(Files) is var choices && !Choices.SequenceEqual(choices))
            {
                // what is drawn stays as it is until these are, whatever their weight
                _drawn = [];
                _replacing = true;
                Choices = choices;
                _replacing = false;
            }
            this.RaisePropertyChanged(nameof(HasWeights));
            // an NPC's body starts at its own weight
            if (Files.Select(f => f.Weight).FirstOrDefault(w => w is not null) is { } weight)
            {
                Weight = (int)MathF.Round(weight);
            }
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
        _subscriptions.Add(this.WhenAnyValue(m => m.Selected).Skip(1).Where(_ => !_replacing).Subscribe(_draws.OnNext));
        _subscriptions.Add(this.WhenAnyValue(m => m.ShowBody, m => m.ShowRays, m => m.ShowSkin).Skip(1).Subscribe(_ => _draws.OnNext(Selected)));
        // no mesh is a drawing too, so it replaces a draw still running for the record before
        var drawings = _draws.Do(_ => Working = true).Latest(async (g, _) =>
        {
            if (g is null || _shown is not { } subject)
            {
                return [];
            }
            var wearer = ShowBody && g.Sex is { } sex ? _body.Where(b => b.Sex == sex).ToList() : [];
            var cast = ShowRays && rays && g.Kind.Part == ModelPart.Addon && g.Sex is { } raySex ? subject.RaysAsync(raySex) : Task.FromResult<IReadOnlyList<RenderPart>>([]);
            var skin = ShowSkin;
            static async Task<IEnumerable<WeightedPart>> Drawn(Task<IReadOnlyList<RenderPart>> high, Task<IReadOnlyList<RenderPart>>? low)
            {
                var ends = await Task.WhenAll(high, low ?? Task.FromResult<IReadOnlyList<RenderPart>>([])).ConfigureAwait(false);
                return WeightedPart.Of(ends[0], ends[1]);
            }
            var parts = await Task.WhenAll(
            [
                .. g.Files.Select(f => Drawn(subject.DrawAsync(f, skin), f.LowPath is { } low ? subject.DrawAsync(f with { Path = low, LowPath = null }, skin) : null)),
                Drawn(cast, null),
                .. wearer.Select(f => Drawn(subject.DrawAsync(f, skin), null)),
            ]).ConfigureAwait(false);
            return (IReadOnlyList<WeightedPart>)[.. parts.SelectMany(p => p)];
        });
        _subscriptions.Add(drawings.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
        {
            var framed = a.Result is { Count: > 0 } && a.Request is { } group && _shown is { Look: not null, Key: var key } ? (key, group.Kind) : default((object, MeshChoice)?);
            (KeepsView, _framed) = (framed is not null && framed.Equals(_framed), framed);
            _drawn = a.Result ?? [];
            (Parts, Working) = (AtWeight(), false);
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
            this.RaisePropertyChanged(nameof(CanShowBody));
            this.RaisePropertyChanged(nameof(HasWeights));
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

    /// <summary>Whether the meshes drawn are worn, an armor addon's models for one sex, so mesh shape rays go with them.</summary>
    public bool IsWorn => Selected is { Kind.Part: ModelPart.Addon, Sex: not null };

    /// <summary>Whether the meshes drawn are for one sex, worn or an NPC's head, so a body can be drawn with them.</summary>
    public bool CanShowBody => Selected?.Sex is not null;

    /// <summary>Whether the meshes drawn, or the body drawn with them, differ by the wearer's weight.</summary>
    public bool HasWeights => (Selected?.HasWeights ?? false) || (ShowBody && Selected?.Sex is { } sex && _body.Any(b => b.Sex == sex && b.LowPath is not null));

    /// <summary>The wearer's weight, from 0 to 100.</summary>
    public int Weight
    {
        get;
        set
        {
            if (value == field)
            {
                return;
            }
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(WeightLabel));
            if (_drawn.Any(p => p.Low is not null))
            {
                KeepsView = true;
                Parts = AtWeight();
            }
        }
    } = 100;

    public string WeightLabel => Formats.Format(Formats.ModelWeight, Weight);

    /// <summary>Whether the body the chosen mesh is worn over is drawn with it.</summary>
    public bool ShowBody
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasWeights));
        }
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

    /// <summary>Whether what is drawn is what was drawn before in another shape, which the camera stays on.</summary>
    public bool KeepsView { get; private set; }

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

    public bool IsPanel { get; }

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

    private IReadOnlyList<RenderPart> AtWeight() => [.. _drawn.Select(p => p.At(Weight))];

    public void Show(ISubject? subject) => _requests.Request(subject);

    /// <summary>Shows the subject as the modlist read again has it, also out of view; nothing when null.</summary>
    public void Move(ISubject? shown) => _requests.Again(shown);

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
        _draws.Dispose();
    }
}
