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
    private ModlistOutfits? _outfits;
    private LayerOutfits? _layer;
    private IReadOnlyList<OutfitGroupRow> _groups = [];

    /// <param name="actions">What can be done to the active layer.</param>
    /// <param name="readOnly">Whether it cannot be changed.</param>
    public LayerOutfitsViewModel(OutfitActions actions, bool readOnly)
    {
        (_change, IsReadOnly) = (actions.Change, readOnly);
        Settings = new(actions, readOnly);
        SettleTies = ReactiveCommand.Create(() =>
        {
            if (_outfits is { } outfits && _layer is { } layer)
            {
                List<(OutfitsTied Tie, OutfitId Winner)> winners = [.. Ties.ByModOrder(outfits.Data, outfits.Outfits.Folder, layer.Ties)];
                _change(c => winners.Aggregate(c, (settled, w) => Ties.Settle(settled, w.Tie, w.Winner)));
            }
        });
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

    /// <summary>The modlist's groups, with any the layer has that are gone from it.</summary>
    public IReadOnlyList<OutfitGroupRow> Groups => [.. _groups.Where(g => g.Name.Contains(GroupSearch.Trim(), StringComparison.CurrentCultureIgnoreCase))];

    /// <summary>The files several outfits of the layer write.</summary>
    public IReadOnlyList<TieRow> Conflicts { get; private set; } = [];

    public bool HasConflicts => Conflicts.Count > 0;

    public string ConflictsTitle => HasConflicts ? Formats.Format(Formats.BodySlideConflictsCount, Conflicts.Count) : Strings.BodySlideConflicts;

    /// <summary>Picks, for each such file, the outfit of the mod that comes last.</summary>
    public ReactiveCommand<Unit, Unit> SettleTies { get; }

    /// <summary>How many outfits are built as it stands.</summary>
    public string Summary { get; private set; } = "";

    /// <summary>What else is wrong, a line each.</summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    /// <summary>Offers what the modlist has.</summary>
    public void Read(ModlistOutfits outfits)
    {
        (_outfits, _groups) = (outfits, []);
        this.RaisePropertyChanged(nameof(Presets));
        Settings.Read(outfits);
    }

    public void Dispose()
    {
        Settings.Dispose();
        SettleTies.Dispose();
    }

    /// <summary>Shows the layer as it stands.</summary>
    public void Show(LayerOutfits layer)
    {
        _layer = layer;
        ShowGroups(layer);
        Conflicts = [.. layer.Ties.Select(t => new TieRow(t, (tie, winner) => _change(c => Ties.Settle(c, tie, winner.Id))))];
        Summary = Formats.Format(Formats.BodySlideSummary, layer.Plan.Builds.Count);
        Problems = [.. layer.Plan.Problems.Where(p => p is not OutfitsTied || IsCustom).Select(BodySlideText.Of)];
        Settings.Show(layer);
        Refresh();
    }

    /// <summary>Has each control show the layer again, as one whose change was refused shows otherwise.</summary>
    public void Refresh()
    {
        Settings.Refresh();
        foreach (var row in _groups)
        {
            row.Refresh();
        }
        foreach (var property in new[] { nameof(CanChange), nameof(IsCustom), nameof(Title), nameof(Preset), nameof(Morphs), nameof(Conflicts), nameof(HasConflicts), nameof(ConflictsTitle), nameof(Summary), nameof(Problems) })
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
            _groups = [.. names.Select(g => new OutfitGroupRow(g, outfits.Outfits.In(g).Count(), () => _layer?.Choices.Groups.Contains(g) ?? false, on => Choose(g, on)))];
            this.RaisePropertyChanged(nameof(Groups));
        }
    }

    private void Choose(string group, bool on) => _change(c => c with { Groups = on ? [.. c.Groups, group] : c.Groups.Where(g => g != group).ToHashSet(StringComparer.Ordinal) });
}
