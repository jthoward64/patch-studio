// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Records;

public static class BipedSlots
{
    /// <summary>The biped slots both games have, in order.</summary>
    public static IReadOnlyList<int> All { get; } = [.. Enumerable.Range(30, 32)];
}
