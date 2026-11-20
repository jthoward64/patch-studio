// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What the record list's filters ask of the session, each off the UI thread.</summary>
/// <param name="SameMeshes">The records of a type built from the same meshes as some of them, texture overrides too when asked.</param>
/// <param name="Outfits">The outfits and what they list as the project leaves them.</param>
/// <param name="Races">The races records are built for.</param>
/// <param name="ChangedBy">Those of the records of a type a runtime framework changes.</param>
/// <param name="Keywords">The editor IDs of the keywords on records once runtime frameworks and the project's Edits apply.</param>
/// <param name="Passing">Those of the records of a type that pass a filter as the project leaves them.</param>
/// <param name="TraitGroups">The groups of the Traits that apply to any of the records.</param>
/// <param name="WithTraitOf">Those of the records with a Trait of a group, as the project leaves them.</param>
internal sealed record FilterLookups(
    Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlySet<FormKey>>> SameMeshes,
    Func<Task<IReadOnlyList<OutfitGroup>>> Outfits,
    Func<RecordKind, IReadOnlyList<RecordSummary>, Task<RaceSupport>> Races,
    Func<RecordKind, IReadOnlyList<RecordSummary>, string, Task<IReadOnlySet<FormKey>>> ChangedBy,
    Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyList<string>>> Keywords,
    Func<RecordKind, IReadOnlyList<RecordSummary>, RuleFilter, Task<IReadOnlySet<FormKey>>> Passing,
    Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyList<TraitGroup>>> TraitGroups,
    Func<RecordKind, IReadOnlyList<RecordSummary>, string, Task<IReadOnlySet<FormKey>>> WithTraitOf);
