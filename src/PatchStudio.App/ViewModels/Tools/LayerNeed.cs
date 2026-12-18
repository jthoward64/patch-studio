// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>A layer that needs building.</summary>
/// <param name="Id">The layer's ID.</param>
/// <param name="Name">The layer's name.</param>
/// <param name="Why">What is not as it should be with it.</param>
/// <param name="Unattended">Whether Build All and Rebuild First build it; false for a program the user drives.</param>
internal sealed record LayerNeed(string Id, string Name, string Why, bool Unattended);
