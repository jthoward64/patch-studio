// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Layout;

namespace PatchStudio.Tests.Support.Fakes;

public sealed class FakePatcher(
    string id,
    IReadOnlyList<ITrait> traits,
    IReadOnlyList<IRecipe>? recipes = null,
    IReadOnlyList<IRuntimeLayer>? layers = null,
    IReadOnlyList<IRecordPreview>? previews = null,
    Func<IRecordContext, IReadOnlyList<ITrait>, IEnumerable<TraitEdit>>? expand = null,
    TraitNode? layout = null,
    IReadOnlyList<IWriter>? writers = null,
    IReadOnlyList<Contract.Health.IHealthCheck>? checks = null) : IPatcher, IPatcherSession
{
    public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

    public IEnumerable<TraitEdit> Expand(IRecordContext record, IReadOnlyList<ITrait> applied) =>
        expand?.Invoke(record, applied) ?? applied.SelectMany(t => t.Expand(record).Select(e => new TraitEdit(t, e)));

    public bool ExpandsTogether => expand is not null;

    public IReadOnlyList<ITrait> Traits => traits;

    public TraitNode Layout => layout ?? TraitLayouts.ByCategory(traits);

    public IReadOnlyList<IRecipe> Recipes => recipes ?? [];

    public IReadOnlyList<IWriter> Writers => writers ?? [];

    public IReadOnlyList<IRuntimeLayer> RuntimeLayers => layers ?? [];

    public IReadOnlyList<IRecordPreview> Previews => previews ?? [];

    public IReadOnlyList<Contract.Health.IHealthCheck> HealthChecks => checks ?? [];

    public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);
}
