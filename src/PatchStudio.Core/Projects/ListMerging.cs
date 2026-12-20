// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>What a Merged Lists layer merges: every leveled list, container and NPC inventory two or more plugins override.</summary>
public sealed record ListMerging
{
    public static ListMerging Default { get; } = new();
}
