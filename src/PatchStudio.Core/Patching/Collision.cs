// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>Edits that contradict each other on one record.</summary>
/// <param name="Edits">The contradicting Edits.</param>
/// <param name="Part">The part of the record they contradict on, as <see cref="Contract.Edits.ChangeParts"/> names it, such as <c>keyword</c>.</param>
public sealed record Collision(IReadOnlyList<AppliedEdit> Edits, string Part);
