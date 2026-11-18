// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Traits;

/// <param name="Slot">The attach parent slot's keyword.</param>
/// <param name="Held">Whether the selected records are to offer it.</param>
internal sealed record AttachSlotChange(FormKey Slot, bool Held);
