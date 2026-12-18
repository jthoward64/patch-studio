// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Tests.Projects;

/// <summary>Filter lookups that find nothing, but for those given.</summary>
internal static class StubLookups
{
    private static readonly IReadOnlySet<FormKey> None = new HashSet<FormKey>();

    public static FilterLookups With(
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlySet<FormKey>>>? sameMeshes = null, Func<Task<IReadOnlyList<OutfitGroup>>>? outfits = null,
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<RaceSupport>>? races = null, Func<RecordKind, IReadOnlyList<RecordSummary>, CancellationToken, Task<RecordFacts>>? facts = null,
        Func<string, Task<IReadOnlySet<FormKey>>>? layer = null,
        Func<RecordKind, IReadOnlyList<RecordSummary>, MaleFemaleGender, CancellationToken, Task<IReadOnlySet<FormKey>>>? poorFit = null,
        Func<IReadOnlyList<RecordSummary>, Task<IReadOnlyList<ArmorSet>>>? sameSet = null) =>
        new(
            sameMeshes ?? ((_, _, _) => Task.FromResult(None)),
            sameSet ?? (_ => Task.FromResult<IReadOnlyList<ArmorSet>>([])),
            outfits ?? (() => Task.FromResult<IReadOnlyList<OutfitGroup>>([])),
            races ?? ((_, _) => Task.FromResult(new RaceSupport(new Dictionary<FormKey, IReadOnlySet<FormKey>>(), new Dictionary<FormKey, RecordSummary>()))),
            facts ?? ((_, _, _) => Task.FromResult(new RecordFacts(
                new Dictionary<FormKey, IReadOnlySet<string>>(), new Dictionary<FormKey, IReadOnlySet<string>>(), new Dictionary<FormKey, IReadOnlySet<string>>(), []))),
            layer ?? (_ => Task.FromResult(None)),
            poorFit);
}
