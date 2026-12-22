// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.BodySlide;
using PatchStudio.Core;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Changes how a custom layer has the outfit in focus built, and the others selected with it.</summary>
internal sealed class OutfitSettingsViewModel : ReactiveObject, IDisposable
{
    private static readonly PresetRow Own = new(new PresetId("", ""), Strings.BodySlideOwnShape);

    private readonly CompositeDisposable _subscriptions = [];
    private readonly OutfitActions _actions;
    private readonly bool _readOnly;
    private readonly Subject<Unit> _moves = new();
    private readonly Subject<Unit> _looks = new();
    private readonly SliderDraft _draft = new();
    private ModlistOutfits? _outfits;
    private LayerOutfits? _layer;
    private Outfit? _outfit;
    private IReadOnlyCollection<OutfitId> _selected = [];
    private OutfitSliders _known = OutfitSliders.None;
    private IReadOnlyList<SliderRow> _sliders = [];
    private int _reads;

    /// <param name="actions">What can be done to the active layer.</param>
    /// <param name="readOnly">Whether it cannot be changed.</param>
    public OutfitSettingsViewModel(OutfitActions actions, bool readOnly)
    {
        (_actions, _readOnly) = (actions, readOnly);
        Add = ReactiveCommand.Create(() => actions.Add([.. _selected.Where(o => !Has(o))]), this.WhenAnyValue(s => s.CanAdd));
        Remove = ReactiveCommand.Create(() => actions.Remove([.. _selected.Where(Has)]), this.WhenAnyValue(s => s.CanChange));
        ResetAll = ReactiveCommand.Create(() =>
        {
            Send();
            Update(s => s with { Sliders = new Dictionary<string, SliderValue>(), Zaps = new Dictionary<string, bool>() });
        }, this.WhenAnyValue(s => s.CanChange));
        CopyToHigh = ReactiveCommand.Create(() => Copy(s => new(null, s.Small)), this.WhenAnyValue(s => s.CanChange));
        CopyToLow = ReactiveCommand.Create(() => Copy(s => new(s.Big, null)), this.WhenAnyValue(s => s.CanChange));
        // a drag comes to rest before it is an undo step
        _subscriptions.Add(_moves.Throttle(TimeSpan.FromMilliseconds(400)).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Send()));
    }

    /// <summary>Told when the outfit in focus is to look otherwise, before the project has the change.</summary>
    public IObservable<Unit> Looks => _looks;

    /// <summary>The outfit in focus; empty for none.</summary>
    public string Title => _outfit is { } outfit ? Punctuation.Qualified(outfit.Id.Name, outfit.Id.File) : "";

    public bool HasOutfit => _outfit is not null;

    /// <summary>Whether the layer has the outfit in focus.</summary>
    public bool IsInLayer => _outfit is { } outfit && Has(outfit.Id);

    public bool IsMissing => HasOutfit && !IsInLayer;

    public bool CanChange => !_readOnly && IsInLayer;

    public bool CanAdd => !_readOnly && _layer?.Choices.Custom is not null && _selected.Any(o => !Has(o));

    /// <summary>That a change goes to several outfits; null when it does not.</summary>
    public string? Several => Targets.Count > 1 ? Formats.Format(Formats.OutfitSettingsSeveral, Targets.Count) : null;

    public IReadOnlyList<PresetRow> Presets { get; private set; } = [Own];

    public PresetRow? Preset
    {
        get => Settings.Preset is { } chosen ? Presets.FirstOrDefault(p => p.Id == chosen) : Own;
        set
        {
            // null while the presets are replaced
            if (value is not null && IsInLayer && value != Preset)
            {
                Update(s => s with { Preset = value == Own ? null : value.Id });
            }
        }
    }

    public bool Morphs
    {
        get => Settings.Morphs;
        set
        {
            if (IsInLayer && value != Morphs)
            {
                Update(s => s with { Morphs = value });
            }
        }
    }

    /// <summary>Whether the outfit has a mesh for each end of the weight slider, and so each slider two values.</summary>
    public bool HasWeights => _outfit?.Weights ?? true;

    /// <summary>Narrows the sliders by name.</summary>
    public string Search
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Sliders));
        }
    } = "";

    /// <summary>Whether only the sliders the user set are listed.</summary>
    public bool OnlySet
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Sliders));
        }
    }

    /// <summary>The sliders of the outfit in focus.</summary>
    public IReadOnlyList<SliderRow> Sliders => [.. _sliders.Where(s => s.Name.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase) && (!OnlySet || s.IsSet))];

    /// <summary>The zaps of the outfit in focus.</summary>
    public IReadOnlyList<ZapRow> Zaps { get; private set; } = [];

    public bool HasZaps => Zaps.Count > 0;

    public bool HasNoZaps => !HasZaps && !IsReading;

    /// <summary>Whether the sliders of the outfit in focus are still being read from the projects it is linked to.</summary>
    public bool IsReading { get; private set; }

    /// <summary>Why only the outfit's own sliders are listed; null when all are.</summary>
    public string? ReadProblem { get; private set; }

    /// <summary>Puts the selected outfits into the layer.</summary>
    public ReactiveCommand<Unit, Unit> Add { get; }

    /// <summary>Takes the selected outfits out of the layer.</summary>
    public ReactiveCommand<Unit, Unit> Remove { get; }

    /// <summary>Takes back every slider and zap the user set.</summary>
    public ReactiveCommand<Unit, Unit> ResetAll { get; }

    /// <summary>Sets every slider at the highest weight to what it is at the lowest.</summary>
    public ReactiveCommand<Unit, Unit> CopyToHigh { get; }

    /// <summary>Sets every slider at the lowest weight to what it is at the highest.</summary>
    public ReactiveCommand<Unit, Unit> CopyToLow { get; }

    private OutfitSettings Settings => (_outfit is { } outfit ? Of(outfit.Id) : null) ?? new();

    /// <returns>The settings of an outfit, with what the project does not have yet; null when the layer does not have it.</returns>
    public OutfitSettings? Of(OutfitId outfit) =>
        _layer?.Choices.Custom?.GetValueOrDefault(outfit) is not { } settings ? null : outfit == _outfit?.Id ? _draft.Over(settings) : settings;

    private List<OutfitId> Targets => [.. _selected.Where(Has)];

    /// <summary>Offers what the modlist has.</summary>
    public void Read(ModlistOutfits outfits)
    {
        (_outfits, Presets) = (outfits, [Own, .. outfits.Presets]);
        this.RaisePropertyChanged(nameof(Presets));
    }

    /// <summary>Shows the layer as it stands, which what was not sent yet stays over.</summary>
    public void Show(LayerOutfits layer)
    {
        if (_layer?.Layer != layer.Layer)
        {
            Send();
        }
        _layer = layer;
        Refresh();
    }

    /// <summary>Shows other outfits.</summary>
    /// <param name="outfit">The one in focus.</param>
    /// <param name="selected">Those changed with it.</param>
    public void Select(Outfit? outfit, IReadOnlyCollection<OutfitId> selected)
    {
        Send();
        _selected = outfit is not null && !selected.Contains(outfit.Id) ? [outfit.Id] : selected;
        if (!ReferenceEquals(outfit, _outfit))
        {
            _outfit = outfit;
            _draft.Settle();
            _ = ReadSlidersAsync();
        }
        Show();
    }

    /// <summary>Has each control show the layer again, as one whose change was refused shows otherwise.</summary>
    public void Refresh()
    {
        _draft.Settle();
        Show();
    }

    public void Dispose()
    {
        Send();
        _reads++;
        _subscriptions.Dispose();
        _moves.Dispose();
        _looks.Dispose();
        Add.Dispose();
        Remove.Dispose();
        ResetAll.Dispose();
        CopyToHigh.Dispose();
        CopyToLow.Dispose();
    }

    private bool Has(OutfitId outfit) => _layer?.Choices.Custom?.ContainsKey(outfit) ?? false;

    private void Show()
    {
        foreach (var row in _sliders)
        {
            row.Refresh();
        }
        foreach (var row in Zaps)
        {
            row.Refresh();
        }
        foreach (var property in new[] { nameof(Title), nameof(HasOutfit), nameof(IsInLayer), nameof(IsMissing), nameof(CanChange), nameof(CanAdd), nameof(Several), nameof(Preset), nameof(Morphs), nameof(HasWeights) })
        {
            this.RaisePropertyChanged(property);
        }
        if (OnlySet)
        {
            this.RaisePropertyChanged(nameof(Sliders));
        }
    }

    private async Task ReadSlidersAsync()
    {
        var read = ++_reads;
        if (_outfit is not { } outfit || _outfits is not { } outfits)
        {
            Offer(OutfitSliders.None);
            return;
        }
        // its own zaps are known, and all it has unless it is linked, which alone takes a while
        var linked = outfit.LinkedProjects.Count > 0;
        Offer(linked ? OutfitSliders.None : new([], outfit.Zaps), linked);
        OutfitSliders sliders;
        string? problem = null;
        try
        {
            sliders = await outfits.SlidersOfAsync(outfit).ConfigureAwait(true);
        }
        catch (ProblemException e)
        {
            problem = Formats.Format(Formats.OutfitLinkedUnread, ProblemText.Of(e));
            sliders = await Task.Run(() => OutfitSliders.Own(outfits.Data, outfit)).ConfigureAwait(true);
        }
        if (read == _reads)
        {
            Offer(sliders, problem: problem);
        }
    }

    private void Offer(OutfitSliders sliders, bool reading = false, string? problem = null)
    {
        (_known, IsReading, ReadProblem) = (sliders, reading, problem);
        bool IsSet(string name) => Settings.Sliders.ContainsKey(name);
        _sliders = [.. sliders.Sliders.Select(s => s is Toggle toggle ? new ToggleRow(toggle, Now, IsSet, SetToggle, Reset) : new SliderRow(s, Now, Held, IsSet, Move, Reset))];
        Zaps = [.. sliders.Zaps.Select(z => new ZapRow(z, IsOn, n => HeldZap(n)?.By, n => Settings.Zaps.ContainsKey(n), SetZap, ResetZap))];
        foreach (var property in new[] { nameof(Sliders), nameof(Zaps), nameof(HasZaps), nameof(HasNoZaps), nameof(IsReading), nameof(ReadProblem) })
        {
            this.RaisePropertyChanged(property);
        }
    }

    private Preset Shape => _outfits?.Outfits.Find(Settings.Preset) ?? PatchStudio.BodySlide.Preset.None;

    private SliderValue Now(Slider slider) => Settings.Sliders.GetValueOrDefault(slider.Name).Over(Shape.Sliders.GetValueOrDefault(slider.Name)).Over(slider.Value);

    // with one mesh, only the highest weight counts
    private HeldSlider? Held(string name) => _known.Held(name, t => Now(t) is var now && HasWeights ? now : new(now.Big, now.Big));

    // at the highest weight, which decides for both
    private HeldSlider? HeldZap(string name) => Held(name) is { Value.Big: not null } held ? held : null;

    private bool IsOn(Zap zap) => HeldZap(zap.Name) is { Value.Big: { } at } ? zap.IsOnAt(at) : Settings.Zaps.TryGetValue(zap.Name, out var set) ? set : zap.IsOn(Shape);

    private void Move(string slider, SliderValue value)
    {
        if (!CanChange)
        {
            return;
        }
        _draft.Move(slider, value);
        _sliders.FirstOrDefault(s => s.Name == slider)?.Refresh();
        _moves.OnNext(Unit.Default);
        _looks.OnNext(Unit.Default);
    }

    private void Reset(string slider)
    {
        Send();
        Update(s => s with { Sliders = s.Sliders.Where(v => v.Key != slider).ToDictionary() });
    }

    // every slider whose ends differ, also those the search leaves out
    private void Copy(Func<SliderValue, SliderValue> to)
    {
        var copied = _known.Sliders.Where(s => s is not Toggle).Select(s => (s.Name, Value: Now(s))).Where(s => s.Value.Small != s.Value.Big).ToDictionary(s => s.Name, s => to(s.Value));
        Send();
        if (copied.Count > 0)
        {
            Update(s => s with { Sliders = SliderDraft.With(s.Sliders, copied) });
        }
    }

    private void SetToggle(string toggle, SliderValue value) => Update(s => s with { Sliders = SliderDraft.With(s.Sliders, new Dictionary<string, SliderValue> { [toggle] = value }) });

    private void SetZap(string zap, bool on) => Update(s => s with { Zaps = new Dictionary<string, bool>(s.Zaps) { [zap] = on } });

    private void ResetZap(string zap) => Update(s => s with { Zaps = s.Zaps.Where(z => z.Key != zap).ToDictionary() });

    private void Send()
    {
        if (!_draft.IsEmpty)
        {
            var moved = _draft.Send();
            Update(s => s with { Sliders = SliderDraft.With(s.Sliders, moved) });
        }
    }

    private void Update(Func<OutfitSettings, OutfitSettings> change)
    {
        var targets = Targets;
        _actions.Change(c => c.Custom is not { } custom ? c : c with { Custom = custom.ToDictionary(o => o.Key, o => targets.Contains(o.Key) ? change(o.Value) : o.Value) });
    }
}
