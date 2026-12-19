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

    /// <summary>Lists the mods giving the NPCs a face of their own.</summary>
    public void Read(ModlistNpcs npcs) => Rows =
    [
        .. npcs.Npcs.SelectMany(n => n.Options.Where(o => o.ChangesFace).Select(o => o.Mod).Distinct(StringComparer.OrdinalIgnoreCase))
            .GroupBy(m => m, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new FaceModRow(g.Key, g.Count(), npcs.Fields, change)),
    ];

    /// <summary>Shows how the layer takes each mod.</summary>
    public void Show(NpcFaceChoices faces)
    {
        foreach (var row in Rows)
        {
            row.Show(faces.SettingsOf(row.Name));
        }
    }
}
