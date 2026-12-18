// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>A patcher that failed to open on the modlist, so it offers nothing.</summary>
/// <param name="Patcher">Its name.</param>
/// <param name="Error">Why.</param>
public sealed record PatcherNotOpened(string Patcher, Problem Error) : Problem;
