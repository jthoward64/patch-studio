// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <param name="Trait">The applied Trait the Edit is attributed to.</param>
/// <param name="Edit">The Edit.</param>
public sealed record TraitEdit(ITrait Trait, Edit Edit);
