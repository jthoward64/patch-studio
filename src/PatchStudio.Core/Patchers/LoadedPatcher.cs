// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patchers;

/// <summary>A patcher that loaded, and the folder it came from.</summary>
public sealed record LoadedPatcher(IPatcher Patcher, string Directory);
