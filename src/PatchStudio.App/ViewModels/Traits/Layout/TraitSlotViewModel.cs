// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>One side of a pair: a list's name and its dropdown.</summary>
internal sealed record TraitSlotViewModel(string Name, TraitDropdownViewModel Dropdown);
