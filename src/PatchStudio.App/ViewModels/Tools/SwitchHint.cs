// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>What was found to say a switch should be.</summary>
/// <param name="Wanted">Whether it should be on.</param>
/// <param name="Note">What to say while it is not.</param>
internal sealed record SwitchHint(bool Wanted, string Note);
