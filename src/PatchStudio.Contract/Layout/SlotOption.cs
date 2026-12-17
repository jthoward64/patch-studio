// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>What either slot of a <see cref="TraitPair"/> can hold, as the Trait that puts it in each slot.</summary>
/// <param name="FirstSlot">Puts it in the first slot.</param>
/// <param name="SecondSlot">Puts it in the second slot.</param>
public sealed record SlotOption(string FirstSlot, string SecondSlot);
