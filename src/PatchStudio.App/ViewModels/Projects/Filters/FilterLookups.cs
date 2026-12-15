// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What the record list's filters ask of the session, each off the UI thread.</summary>
/// <param name="SameMeshes">The records of a type built from the same meshes as some of them, texture overrides too when asked.</param>
/// <param name="Outfits">The outfits and what they list as the project leaves them.</param>
/// <param name="Races">The races records are built for.</param>
/// <param name="Facts">What each record carries once runtime frameworks and the project's Edits apply.</param>
/// <param name="Layer">The records a layer's Edits reach now, by its ID; none for a layer the project lacks.</param>
internal sealed record FilterLookups(
    Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlySet<FormKey>>> SameMeshes,
    Func<Task<IReadOnlyList<OutfitGroup>>> Outfits,
    Func<RecordKind, IReadOnlyList<RecordSummary>, Task<RaceSupport>> Races,
    Func<RecordKind, IReadOnlyList<RecordSummary>, CancellationToken, Task<RecordFacts>> Facts,
    Func<string, Task<IReadOnlySet<FormKey>>> Layer);
