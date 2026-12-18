// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A patcher's offer for one modlist.</summary>
public interface IPatcherSession
{
    /// <summary>Options the user applies to records.</summary>
    IReadOnlyList<ITrait> Traits => [];

    /// <summary>How the Traits panel lays out <see cref="Traits"/>; by default a checkbox group per category.</summary>
    Layout.TraitNode Layout => Contract.Layout.TraitLayouts.ByCategory(Traits);

    /// <summary>Presets and rules that apply Traits.</summary>
    IReadOnlyList<IRecipe> Recipes => [];

    /// <summary>Output formats the patcher contributes.</summary>
    IReadOnlyList<IWriter> Writers => [];

    /// <summary>What the patcher checks the modlist and project for.</summary>
    IReadOnlyList<Health.IHealthCheck> HealthChecks => [];

    /// <summary>What runtime frameworks do to records from the rule files installed.</summary>
    IReadOnlyList<IRuntimeLayer> RuntimeLayers => [];

    /// <summary>Whether it offers runtime layers, told without reading the files they read.</summary>
    bool HasRuntimeLayers => RuntimeLayers.Count > 0;

    /// <summary>How mods will show records in game.</summary>
    IReadOnlyList<IRecordPreview> Previews => [];

    /// <summary>What the user can bring into the project from what mods keep in the modlist.</summary>
    IReadOnlyList<IImporter> Importers => [];

    /// <summary>Which of <see cref="Traits"/> say which facts about an outfit, so outfits can be described in any vocabulary installed.</summary>
    IReadOnlyList<Facts.FactKeywords> Facts => [];

    /// <summary>The Edits this patcher's Traits applied to one record make together; by default each Trait's own.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="applied">This patcher's Traits applied to it, in the order applied.</param>
    /// <returns>Edits attributed to Traits in <paramref name="applied"/>; others are dropped.</returns>
    IEnumerable<TraitEdit> Expand(IRecordContext record, IReadOnlyList<ITrait> applied) =>
        applied.SelectMany(t => t.Expand(record).Select(e => new TraitEdit(t, e)));

    /// <summary>Whether <see cref="Expand"/> makes one applied Trait's Edits depend on the others applied with it; false when each Trait's are its own.</summary>
    bool ExpandsTogether => false;
}
