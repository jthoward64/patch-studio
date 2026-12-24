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
    IReadOnlyList<ReplayStep> Applied, IReadOnlyList<Problem> Problems)
{
    /// <summary>The step making each of <see cref="Edits"/>.</summary>
    public IReadOnlyList<ReplayStep> EditSteps { get; init; } = [];

    /// <summary>The step making each of <see cref="Written"/>.</summary>
    public IReadOnlyList<ReplayStep> WrittenSteps { get; init; } = [];

    /// <summary>What each layer's steps that applied asserted on the record, in order, its mask's parts among them.</summary>
    public IReadOnlyList<LayerOp> Ops { get; init; } = [];

    /// <summary>The layer of the step that last applied each Trait of <see cref="Traits"/>.</summary>
    public IReadOnlyDictionary<string, string?> TraitLayers { get; init; } = new Dictionary<string, string?>();

    /// <summary>The values of those of <see cref="Traits"/> set to one.</summary>
    public IReadOnlyDictionary<string, TraitValue> TraitValues { get; init; } = new Dictionary<string, TraitValue>();

    /// <summary>Pairs of layers, the lower first, such that the layers up to the lower one leave the record other than the Edits and Traits here of those
    /// layers: Traits the lower one applied the upper one took out, or Traits of both expand together.</summary>
    public IReadOnlyList<(string? Lower, string? Upper)> Crossings { get; init; } = [];
}

/// <summary>A change a layer's step applied to a record, or the parts of the record its mask leaves out.</summary>
/// <param name="Layer">The layer's ID.</param>
/// <param name="Change">The change; null for the mask's parts.</param>
/// <param name="Masked">The parts the layer's mask leaves out; null for a change.</param>
internal readonly record struct LayerOp(string Layer, Contract.Edits.Change? Change, IReadOnlyCollection<Contract.Edits.ChangePart>? Masked);
