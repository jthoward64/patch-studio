// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>One option of a <see cref="TraitPair"/> list, as the Trait that puts it in each slot.</summary>
/// <param name="FirstSlot">Puts it in the first slot; also what the option is shown and suggested as.</param>
/// <param name="SecondSlot">Puts it in the second slot.</param>
public sealed record SlotOption(string FirstSlot, string SecondSlot);
