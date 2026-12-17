// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.BodySlide;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Chooses what a BodySlide layer has built: groups and outfits, one preset, morphs, and each outfit's zaps.</summary>
internal sealed class BodySlideViewModel : ReactiveObject
{
    private readonly BodySlideData _outfits;
    private readonly GameData _data;
    private readonly IReadOnlyList<OutfitRow> _rows;
    private IReadOnlyList<OutfitsTied> _ties = [];
    private HashSet<OutfitId> _grouped = [];

    /// <param name="data">The modlist's data.</param>
    /// <param name="outfits">What it has for BodySlide.</param>
    /// <param name="choices">What is chosen so far.</param>
    public BodySlideViewModel(GameData data, BodySlideData outfits, OutfitChoices choices)
    {
        (_data, _outfits, Choices) = (data, outfits, choices);
        var twice = outfits.Presets.GroupBy(p => p.Id.Name, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.Ordinal);
        Presets = [.. outfits.Presets.Select(p => new PresetRow(p.Id, twice.Contains(p.Id.Name) ? Punctuation.Qualified(p.Id.Name, p.Id.File) : p.Id.Name))];
        Groups =
        [
            .. outfits.Groups.Select(g => new OutfitGroupRow(
                g, outfits.In(g).Count(), () => Choices.Groups.Contains(g), on => Choose(Choices with { Groups = With(Choices.Groups, g, on) }))),
        ];
        _rows =
        [
            .. outfits.Outfits.OrderBy(o => o.Id.Name, StringComparer.CurrentCultureIgnoreCase).Select(o => new OutfitRow(
                o, () => Choices.Outfits.Contains(o.Id), () => _grouped.Contains(o.Id), on => Choose(Choices with { Outfits = With(Choices.Outfits, o.Id, on) }))),
        ];
        SettleTies = ReactiveCommand.Create(() => Choose(Ties.ByModOrder(_data, _outfits.Folder, _ties).Aggregate(Choices, (c, t) => Ties.Settle(c, t.Tie, t.Winner))));
        Choose(choices);
    }

    /// <summary>What is chosen.</summary>
    public OutfitChoices Choices { get; private set; }

    public IReadOnlyList<PresetRow> Presets { get; }

    public PresetRow? Preset
    {
        get => Presets.FirstOrDefault(p => p.Id == Choices.Preset);
        set
        {
            if (value is not null && value.Id != Choices.Preset)
            {
                Choose(Choices with { Preset = value.Id });
            }
        }
    }

    public bool Morphs
    {
        get => Choices.Morphs;
        set => Choose(Choices with { Morphs = value });
    }

    public IReadOnlyList<OutfitGroupRow> Groups { get; }

    /// <summary>Narrows the outfits by name or file.</summary>
    public string Search
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Outfits));
        }
    } = "";

    /// <summary>Shows only outfits that are chosen, by themselves or in a group.</summary>
    public bool OnlyChosen
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Outfits));
        }
    }

    public IReadOnlyList<OutfitRow> Outfits =>
        [.. _rows.Where(r => (!OnlyChosen || r.IsChosen || r.InGroup)
            && (r.Name.Contains(Search, StringComparison.CurrentCultureIgnoreCase) || r.File.Contains(Search, StringComparison.CurrentCultureIgnoreCase)))];

    /// <summary>The outfit whose zaps are shown.</summary>
    public OutfitRow? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Zaps = value is null ? [] : [.. value.Outfit.Zaps.Select(z => new ZapRow(z.Name, SetOf(value.Outfit.Id, z.Name), on => SetZap(value.Outfit.Id, z.Name, on)))];
            this.RaisePropertyChanged(nameof(Zaps));
            this.RaisePropertyChanged(nameof(HasZaps));
        }
    }

    public IReadOnlyList<ZapRow> Zaps { get; private set; } = [];

    public bool HasZaps => Zaps.Count > 0;

    /// <summary>The files several chosen outfits write.</summary>
    public IReadOnlyList<TieRow> Conflicts { get; private set; } = [];

    public bool HasConflicts => Conflicts.Count > 0;

    public string ConflictsTitle => HasConflicts ? Formats.Format(Formats.BodySlideConflictsCount, Conflicts.Count) : Strings.BodySlideConflicts;

    /// <summary>Picks, for each such file, the outfit of the mod that comes last.</summary>
    public ReactiveCommand<Unit, Unit> SettleTies { get; }

    /// <summary>How many outfits are built as it stands.</summary>
    public string Summary { get; private set; } = "";

    /// <summary>What else is wrong, a line each.</summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    private void Choose(OutfitChoices choices)
    {
        Choices = choices;
        _grouped = [.. choices.Groups.SelectMany(_outfits.In).Select(o => o.Id)];
        var plan = BuildPlan.Of(_outfits, [new RulesLayer("", "", Core.Export.EspWriter.Id) { Outfits = choices }]);
        _ties = [.. plan.Problems.OfType<OutfitsTied>()];
        Conflicts = [.. _ties.OrderBy(t => t.Output, StringComparer.OrdinalIgnoreCase).Select(t => new TieRow(t, (tie, winner) => Choose(Ties.Settle(Choices, tie, winner.Id))))];
        Summary = Formats.Format(Formats.BodySlideSummary, plan.Builds.Count);
        Problems = [.. plan.Problems.Where(p => p is not OutfitsTied).Select(BodySlideText.Of)];
        foreach (var row in Groups)
        {
            row.Refresh();
        }
        foreach (var row in _rows)
        {
            row.Refresh();
        }
        foreach (var property in new[] { nameof(Preset), nameof(Morphs), nameof(Conflicts), nameof(HasConflicts), nameof(ConflictsTitle), nameof(Summary), nameof(Problems) })
        {
            this.RaisePropertyChanged(property);
        }
        if (OnlyChosen)
        {
            this.RaisePropertyChanged(nameof(Outfits));
        }
    }

    private bool? SetOf(OutfitId outfit, string zap) => Choices.Zaps.TryGetValue(outfit, out var set) && set.TryGetValue(zap, out var on) ? on : null;

    private void SetZap(OutfitId outfit, string zap, bool? on)
    {
        var zaps = Choices.Zaps.ToDictionary();
        var own = zaps.GetValueOrDefault(outfit)?.ToDictionary(StringComparer.Ordinal) ?? [with(StringComparer.Ordinal)];
        own.Remove(zap);
        if (on is { } set)
        {
            own[zap] = set;
        }
        zaps.Remove(outfit);
        if (own.Count > 0)
        {
            zaps[outfit] = own;
        }
        Choices = Choices with { Zaps = zaps };
    }

    private static HashSet<T> With<T>(IReadOnlySet<T> set, T item, bool on) => on ? [.. set, item] : [.. set.Where(i => !Equals(i, item))];
}
