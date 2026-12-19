// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>Every mod giving NPCs faces, and how the layer takes each.</summary>
/// <param name="change">Changes how a mod is taken, as one undo step.</param>
/// <param name="readOnly">Whether the layer cannot be changed.</param>
internal sealed class NpcModsViewModel(Action<string, Func<FaceModSettings, FaceModSettings>> change, bool readOnly) : ReactiveObject
{
    public bool CanChange => !readOnly;

    /// <summary>The mods, by name.</summary>
    public IReadOnlyList<FaceModRow> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public FaceModRow? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    private ModlistNpcs? _npcs;
    private IReadOnlyDictionary<string, int> _gives = new Dictionary<string, int>();

    /// <summary>Lists the mods giving NPCs other than the first plugin's face of their own.</summary>
    public void Read(ModlistNpcs npcs)
    {
        _npcs = npcs;
        _gives = npcs.Npcs.SelectMany(n => n.Options.Skip(1).Where(o => o.ChangesFace).Select(o => o.Mod).Distinct(StringComparer.OrdinalIgnoreCase))
            .GroupBy(m => m, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        Rows = [];
    }

    /// <summary>Shows how the layer takes each mod, those its NPCs take other NPCs' faces from among them, and what building would warn about each.</summary>
    public void Show(NpcFaceChoices faces, NpcWarnings warnings)
    {
        if (_npcs is not { } npcs)
        {
            return;
        }
        var lent = faces.Chosen.Values.Where(c => c.Donor is not null).Select(c => npcs.Donor(c.Donor!.Value, c.Plugin)?.Mod).OfType<string>()
            .GroupBy(m => m, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        var names = _gives.Keys.Concat(lent.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        if (!names.SequenceEqual(Rows.Select(r => r.Name), StringComparer.OrdinalIgnoreCase))
        {
            var kept = Rows.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);
            Rows = [.. names.Select(n => kept.GetValueOrDefault(n) ?? new FaceModRow(n, npcs.Fields, change))];
        }
        foreach (var row in Rows)
        {
            row.Npcs = _gives.GetValueOrDefault(row.Name) + lent.GetValueOrDefault(row.Name);
            row.Show(faces.SettingsOf(row.Name), warnings.Of(row.Name));
        }
    }
}
