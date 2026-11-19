// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A session that offers fixed Traits, Recipes, writers, runtime layers, previews and importers.</summary>
public sealed class PatcherSession(
    IReadOnlyList<ITrait> traits,
    IReadOnlyList<IRecipe>? recipes = null,
    IReadOnlyList<IWriter>? writers = null,
    IReadOnlyList<IRuntimeLayer>? runtimeLayers = null,
    IReadOnlyList<IRecordPreview>? previews = null,
    Contract.Layout.TraitNode? layout = null,
    IReadOnlyList<IImporter>? importers = null) : IPatcherSession
{
    public IReadOnlyList<ITrait> Traits => traits;

    public Contract.Layout.TraitNode Layout => layout ?? Contract.Layout.TraitLayouts.ByCategory(traits);

    public IReadOnlyList<IRecipe> Recipes => recipes ?? [];

    public IReadOnlyList<IWriter> Writers => writers ?? [];

    public IReadOnlyList<IRuntimeLayer> RuntimeLayers => runtimeLayers ?? [];

    public IReadOnlyList<IRecordPreview> Previews => previews ?? [];

    public IReadOnlyList<IImporter> Importers => importers ?? [];
}
