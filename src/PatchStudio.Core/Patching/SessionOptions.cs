// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>How a project is opened, fixed for as long as it stays open.</summary>
/// <param name="Coverage">Whether patchers may measure what armor covers from its meshes.</param>
/// <param name="QuietPatchers">IDs of the patchers whose Recipes suggest nothing; still replayed where the project applied them.</param>
public sealed record SessionOptions(bool Coverage, IReadOnlySet<string> QuietPatchers)
{
    /// <summary>No coverage and every patcher suggesting, as the settings start out.</summary>
    public static SessionOptions Default { get; } = new(false, new HashSet<string>());
}
