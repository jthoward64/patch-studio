// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>The contract the running host provides.</summary>
public static class HostContract
{
    /// <summary>Version of this contract. A patcher loads only when its manifest names exactly this version.</summary>
    public const int Version = 3;
}
