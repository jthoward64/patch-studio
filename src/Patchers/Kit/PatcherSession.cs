// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A session that offers fixed Traits, Recipes, writers, previews, importers, outfit facts and health checks, and runtime layers read when first asked for.</summary>
public sealed class PatcherSession(
    IReadOnlyList<ITrait> traits,
    IReadOnlyList<IRecipe>? recipes = null,
    IReadOnlyList<IWriter>? writers = null,
    Func<IReadOnlyList<IRuntimeLayer>>? runtimeLayers = null,
    IReadOnlyList<IRecordPreview>? previews = null,
    Contract.Layout.TraitNode? layout = null,
    IReadOnlyList<IImporter>? importers = null,
    IReadOnlyList<Contract.Facts.FactKeywords>? facts = null,
    IReadOnlyList<Contract.Health.IHealthCheck>? healthChecks = null) : IPatcherSession
{
    public IReadOnlyList<ITrait> Traits => traits;

    public Contract.Layout.TraitNode Layout => layout ?? KeywordLayout.Build(traits);

    public IReadOnlyList<IRecipe> Recipes => recipes ?? [];

    public IReadOnlyList<IWriter> Writers => writers ?? [];

    private readonly Lazy<IReadOnlyList<IRuntimeLayer>> _runtimeLayers = new(runtimeLayers ?? (() => []));

    public IReadOnlyList<IRuntimeLayer> RuntimeLayers => _runtimeLayers.Value;

    public bool HasRuntimeLayers => runtimeLayers is not null;

    public IReadOnlyList<IRecordPreview> Previews => previews ?? [];

    public IReadOnlyList<IImporter> Importers => importers ?? [];

    public IReadOnlyList<Contract.Facts.FactKeywords> Facts => facts ?? [];

    public IReadOnlyList<Contract.Health.IHealthCheck> HealthChecks => healthChecks ?? [];
}
