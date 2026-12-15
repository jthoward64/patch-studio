// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>What the Plugin export writes into its plugins' headers, naming the project that wrote them.</summary>
public static class ProjectStamp
{
    public const string Author = "PatchStudio";

    /// <summary>The header description naming the project.</summary>
    public static string Description(Guid project) => $"PatchStudio project {project:D}";

    /// <summary>Whether a header description names the project.</summary>
    public static bool Names(string? description, Guid project) => string.Equals(description, Description(project), StringComparison.Ordinal);
}
