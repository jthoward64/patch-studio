// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Changes what the active BodySlide layer has built: groups, one preset, morphs, and which outfit wins where several write one file.</summary>
internal sealed class LayerOutfitsViewModel : ReactiveObject, IDisposable
{
    private readonly Action<Func<OutfitChoices, OutfitChoices>> _change;
    private readonly Action<OutfitsTied, Outfit> _pick;
    private ModlistOutfits? _outfits;
    private LayerOutfits? _layer;
    private IReadOnlyList<OutfitGroupRow> _groups = [];
    private IReadOnlyList<TieRow> _shared = [];
    private IReadOnlyList<BodyType> _bodies = [];
    private bool _onlySupported;
    // the group last chosen or left by itself, where a range starts
    private string? _from;

    /// <param name="actions">What can be done to the active layer.</param>
    /// <param name="find">Selects outfits in the list, the first in focus.</param>
    /// <param name="readOnly">Whether it cannot be changed.</param>
    public LayerOutfitsViewModel(OutfitActions actions, Action<IReadOnlyList<OutfitId>> find, bool readOnly)
    {
        (_change, IsReadOnly) = (actions.Change, readOnly);
        Settings = new(actions, readOnly);
        SettleTies = ReactiveCommand.Create(() => Settle(WinnersBy(new(null, null, true))));
        Rule = new(WinnersBy, Settle);
        Find = ReactiveCommand.Create<TieRow>(row => find([.. (row.Picked is { } picked ? [picked] : row.Outfits).Select(o => o.Id)]));
        _pick = (tie, winner) =>
        {
            _change(c => Ties.Settle(c, tie, winner.Id));
            find([winner.Id]);
        };
        ChooseShown = ReactiveCommand.Create(() => Choose(Groups, true));
        LeaveShown = ReactiveCommand.Create(() => Choose(Groups, false));
    }

    public bool IsReadOnly { get; }

    /// <summary>Whether a layer is shown to change.</summary>
    public bool CanChange => !IsReadOnly && _layer is not null;

    /// <summary>Whether it is a custom layer, changed outfit by outfit.</summary>
    public bool IsCustom => _layer?.Choices.Custom is not null;

    /// <summary>Changes a custom layer's outfits.</summary>
    public OutfitSettingsViewModel Settings { get; }

    /// <summary>The layer's name.</summary>
    public string Title => _layer?.Name ?? "";

    public IReadOnlyList<PresetRow> Presets => _outfits?.Presets ?? [];

    public PresetRow? Preset
    {
        get => Presets.FirstOrDefault(p => p.Id == _layer?.Choices.Preset);
        set
        {
            // null while the presets are replaced
            if (value is not null && _layer is not null && value.Id != _layer.Choices.Preset)
            {
                _change(c => c with { Preset = value.Id });
            }
        }
    }

    public bool Morphs
    {
        get => _layer?.Choices.Morphs ?? false;
        set
        {
            if (_layer is not null && value != Morphs)
            {
                _change(c => c with { Morphs = value });
            }
        }
    }

    /// <summary>The bodies the modlist has outfits for, with any the layer has that are gone from it, each to choose as a group is.</summary>
    public IReadOnlyList<OutfitGroupRow> Bodies { get; private set; } = [];

    public bool HasBodies => Bodies.Count > 0;

    /// <summary>Narrows the groups by name.</summary>
    public string GroupSearch
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Groups));
        }
    } = "";

    /// <summary>Whether the layer has a preset to narrow the groups by.</summary>
    public bool HasPreset => ShapeOf(_layer) is not null;

    /// <summary>Narrows the groups to those the layer's preset is meant for; off without one.</summary>
    public bool OnlySupported
    {
        get => _onlySupported && HasPreset;
        set
        {
            if (value != OnlySupported)
            {
                _onlySupported = value;
                this.RaisePropertyChanged();
                this.RaisePropertyChanged(nameof(Groups));
            }
        }
    }

    /// <summary>The modlist's groups, with any the layer has that are gone from it, as narrowed.</summary>
    public IReadOnlyList<OutfitGroupRow> Groups
    {
        get
        {
            var supported = OnlySupported ? ShapeOf(_layer)!.Groups : null;
            return [.. _groups.Where(g => g.Name.Contains(GroupSearch.Trim(), StringComparison.CurrentCultureIgnoreCase) && supported?.Contains(g.Name) != false)];
        }
    }

    /// <summary>Chooses every group shown.</summary>
    public ReactiveCommand<Unit, Unit> ChooseShown { get; }

    /// <summary>Leaves out every group shown.</summary>
    public ReactiveCommand<Unit, Unit> LeaveShown { get; }

    /// <summary>The files several outfits of the layer write, those settled included unless <see cref="OnlyUnsettled"/>.</summary>
    public IReadOnlyList<TieRow> Conflicts { get; private set; } = [];

    /// <summary>Narrows the conflicts to those without a pick.</summary>
    public bool OnlyUnsettled
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            ShowConflicts();
        }
    }

    /// <summary>Whether several outfits of the layer write one file, picked from or not.</summary>
    public bool HasShared => _shared.Count > 0;

    /// <summary>Whether a conflict has no pick.</summary>
    public bool HasConflicts => _layer?.Ties.Count > 0;

    /// <summary>Whether there were conflicts and each has a pick.</summary>
    public bool AllSettled => HasShared && !HasConflicts;

    public string ConflictsTitle => _layer is { Ties.Count: > 0 and var left } ? Formats.Format(Formats.BodySlideConflictsCount, left) : Strings.BodySlideConflicts;

    /// <summary>Selects a conflict's picked outfit in the list, or all of them while none is.</summary>
    public ReactiveCommand<TieRow, Unit> Find { get; }

    /// <summary>Picks, for each such file, the outfit of the mod that comes last.</summary>
    public ReactiveCommand<Unit, Unit> SettleTies { get; }

    /// <summary>Picks by body type, physics and mod order.</summary>
    public TieRuleViewModel Rule { get; }

    /// <summary>How many outfits are built as it stands.</summary>
    public string Summary { get; private set; } = "";

    /// <summary>What else is wrong, a line each.</summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    /// <summary>Changes a group's choice, and gives each shown between it and the one last changed the same.</summary>
    public void ChooseTo(OutfitGroupRow group)
    {
        List<OutfitGroupRow> shown = [.. Groups];
        var (from, to) = (shown.FindIndex(g => g.Name == _from), shown.IndexOf(group));
        _from = group.Name;
        Choose(from < 0 || to < 0 ? [group] : shown[Math.Min(from, to)..(Math.Max(from, to) + 1)], !group.IsChosen);
    }

    /// <summary>Offers what the modlist has.</summary>
    public void Read(ModlistOutfits outfits)
    {
        (_outfits, _groups, _shared, _bodies) = (outfits, [], [], []);
        this.RaisePropertyChanged(nameof(Presets));
        Settings.Read(outfits);
    }

    public void Dispose()
    {
        Settings.Dispose();
        SettleTies.Dispose();
        Rule.Dispose();
        Find.Dispose();
        ChooseShown.Dispose();
        LeaveShown.Dispose();
    }

    /// <summary>Shows the layer as it stands.</summary>
    public void Show(LayerOutfits layer)
    {
        var shape = ShapeOf(_layer);
        _layer = layer;
        ShowGroups(layer);
        ShowBodies(layer);
        if (_onlySupported && shape != ShapeOf(layer))
        {
            this.RaisePropertyChanged(nameof(Groups));
        }
        // the rows are kept as those of the groups are
        if (!layer.Shared.Select(Alike).SequenceEqual(_shared.Select(r => Alike(r.Tie))))
        {
            _shared = [.. layer.Shared.Select(t => new TieRow(t, tie => _layer is { } shown ? Ties.Winner(shown.Choices, tie) : null, _pick))];
        }
        ShowConflicts();
        Rule.Show(layer.Shared, layer.Ties.Count);
        Summary = Formats.Format(Formats.BodySlideSummary, layer.Plan.Builds.Count);
        Problems = [.. layer.Plan.Problems.Where(p => p is not OutfitsTied || IsCustom).Select(BodySlideText.Of)];
        Settings.Show(layer);
        Refresh();
    }

    /// <summary>Has each control show the layer again, as one whose change was refused shows otherwise.</summary>
    public void Refresh()
    {
        Settings.Refresh();
        foreach (var row in _groups.Concat(Bodies))
        {
            row.Refresh();
        }
        foreach (var row in _shared)
        {
            row.Refresh();
        }
        foreach (var property in new[] { nameof(CanChange), nameof(IsCustom), nameof(Title), nameof(Preset), nameof(HasPreset), nameof(OnlySupported), nameof(Morphs), nameof(HasShared), nameof(HasConflicts), nameof(AllSettled), nameof(ConflictsTitle), nameof(Summary), nameof(Problems) })
        {
            this.RaisePropertyChanged(property);
        }
    }

    // the rows are kept while the groups are the same, and with them where the user scrolled to
    private void ShowGroups(LayerOutfits layer)
    {
        if (_outfits is not { } outfits)
        {
            return;
        }
        List<string> names = [.. outfits.Outfits.Groups.Union(layer.Choices.Groups).Order(StringComparer.CurrentCultureIgnoreCase)];
        if (!names.SequenceEqual(_groups.Select(g => g.Name)))
        {
            _groups = [.. names.Select(g => new OutfitGroupRow(g, outfits.Outfits.In(g).Count(), () => _layer?.Choices.Groups.Contains(g) ?? false, ChooseOne))];
            this.RaisePropertyChanged(nameof(Groups));
        }
    }

    private void ShowBodies(LayerOutfits layer)
    {
        if (_outfits is not { } outfits)
        {
            return;
        }
        List<BodyType> bodies = [.. outfits.Outfits.Bodies.Union(layer.Choices.Bodies).Order()];
        if (!bodies.SequenceEqual(_bodies))
        {
            _bodies = bodies;
            Bodies = [.. bodies.Select(b => new OutfitGroupRow(BodySlideText.Of(b), outfits.Outfits.In(b).Count(), () => _layer?.Choices.Bodies.Contains(b) ?? false, (_, on) => ChooseBody(b, on)))];
            this.RaisePropertyChanged(nameof(Bodies));
            this.RaisePropertyChanged(nameof(HasBodies));
        }
    }

    private void ChooseBody(BodyType body, bool on) => _change(c => c with { Bodies = (on ? c.Bodies.Append(body) : c.Bodies.Where(b => b != body)).ToHashSet() });

    private void ShowConflicts()
    {
        List<TieRow> rows = [.. _shared.Where(r => !OnlyUnsettled || r.Picked is null)];
        if (!rows.SequenceEqual(Conflicts))
        {
            Conflicts = rows;
            this.RaisePropertyChanged(nameof(Conflicts));
        }
    }

    private IReadOnlyList<(OutfitsTied Tie, OutfitId Winner)> WinnersBy(TieRule rule) =>
        _outfits is { } outfits && _layer is { } layer ? [.. Ties.By(outfits.Data, outfits.Outfits.Folder, layer.Ties, rule)] : [];

    private void Settle(IReadOnlyList<(OutfitsTied Tie, OutfitId Winner)> winners) => _change(c => winners.Aggregate(c, (settled, w) => Ties.Settle(settled, w.Tie, w.Winner)));

    private static string Alike(OutfitsTied tie) => string.Join('\n', tie.Outfits.Select(o => $"{o.Id.File}\t{o.Id.Name}").Prepend(tie.Output));

    private Preset? ShapeOf(LayerOutfits? layer) => _outfits?.Outfits.Find(layer?.Choices.Preset);

    private void ChooseOne(OutfitGroupRow group, bool on)
    {
        _from = group.Name;
        Choose([group], on);
    }

    private void Choose(IEnumerable<OutfitGroupRow> groups, bool on)
    {
        List<string> names = [.. groups.Select(g => g.Name)];
        _change(c => c with { Groups = (on ? c.Groups.Union(names) : c.Groups.Except(names)).ToHashSet(StringComparer.Ordinal) });
    }
}
