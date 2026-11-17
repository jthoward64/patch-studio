// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A session that offers fixed Traits, Recipes and writers.</summary>
public sealed class PatcherSession(
    IReadOnlyList<ITrait> traits,
    IReadOnlyList<IRecipe>? recipes = null,
    IReadOnlyList<IWriter>? writers = null,
    IReadOnlyList<IRuntimeLayer>? runtimeLayers = null,
    IReadOnlyList<IRecordPreview>? previews = null) : IPatcherSession
{
    public IReadOnlyList<ITrait> Traits => traits;

    public IReadOnlyList<IRecipe> Recipes => recipes ?? [];

    public IReadOnlyList<IWriter> Writers => writers ?? [];

    public IReadOnlyList<IRuntimeLayer> RuntimeLayers => runtimeLayers ?? [];

    public IReadOnlyList<IRecordPreview> Previews => previews ?? [];
}
