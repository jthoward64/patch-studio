// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>The project's Edits, and which of those made by hand a step into one rules layer can change or take back: only that layer's own.</summary>
/// <param name="Replay">The project's Edits.</param>
/// <param name="Layer">The ID of the layer a step goes into; null for rules replayed outside any layer.</param>
/// <param name="Open">Whether a step can change any: not while the layer a step goes into is generated or there is none.</param>
public sealed record HandEdits(ReplayResult Replay, string? Layer = null, bool Open = true)
{
    /// <summary>The Edits a step into the active layer can change.</summary>
    public static HandEdits Into(ReplayResult replay, RulesLayer? active) => new(replay, active?.Id, active is { Run: null });

    /// <summary>Whether the Edit was made by hand in the layer a step goes into.</summary>
    public bool Changeable(AppliedEdit edit) => Open && edit.Origin.Own() is { ByHand: true } own && own.Layer == Layer;

    /// <summary>Every Edit of the project's on the record.</summary>
    public IEnumerable<AppliedEdit> On(FormKey record) => Replay.AllOn[record];
}
