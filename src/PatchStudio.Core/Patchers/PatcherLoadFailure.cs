// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patchers;

/// <summary>A patcher folder that could not be loaded, and why.</summary>
public sealed record PatcherLoadFailure(string Directory, Problem Error);
