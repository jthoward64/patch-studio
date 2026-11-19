// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>Edits that contradict each other on one record.</summary>
/// <param name="Edits">The contradicting Edits.</param>
/// <param name="Part">The kind of part of the record they contradict on.</param>
public sealed record Collision(IReadOnlyList<AppliedEdit> Edits, Contract.Edits.ChangePartKind Part);
