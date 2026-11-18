// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Traits;

/// <summary>An attach point keyword none of the selected records offers as a slot, to add.</summary>
/// <param name="Slot">The keyword.</param>
/// <param name="Label">Its editor ID.</param>
internal sealed record AttachSlotChoice(FormKey Slot, string Label);
