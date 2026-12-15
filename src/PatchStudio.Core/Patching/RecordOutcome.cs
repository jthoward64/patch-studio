// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>What a project's steps do to one record they apply to.</summary>
/// <param name="Record">The record as the load order leaves it.</param>
/// <param name="Order">Where it sits among the others.</param>
/// <param name="Edits">Its Edits in the order they apply, with those its Traits make on other records.</param>
/// <param name="Traits">The Traits in force on it, each with the Recipe that applied it.</param>
/// <param name="Written">The Edits of steps in layers a framework applies in game rather than a plugin, each with its layer.</param>
/// <param name="Applied">The steps that applied to it, in order: those naming it with no other test, and those whose filter matched it.</param>
/// <param name="Problems">The Traits the steps applied that no installed patcher has.</param>
internal sealed record RecordOutcome(
    IRecordContext Record, RecordOrder Order, IReadOnlyList<AppliedEdit> Edits, IReadOnlyDictionary<string, string?> Traits, IReadOnlyList<(Projects.RuleLayer Layer, AppliedEdit Edit)> Written,
    IReadOnlyList<ReplayStep> Applied, IReadOnlyList<Problem> Problems);
