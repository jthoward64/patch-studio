// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>A patcher whose <see cref="IPatcher.Open"/> returned nothing.</summary>
public sealed record NoSession : Problem;
