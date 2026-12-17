// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>What an export writes into its plugins' headers and its marker, naming the project that wrote them.</summary>
public static class ProjectStamp
{
    public const string Author = "PatchStudio";

    private const string Prefix = "PatchStudio project ";

    /// <summary>The header description naming the project.</summary>
    public static string Description(Guid project) => $"{Prefix}{project:D}";

    /// <summary>The project a description names; null when it names none.</summary>
    public static Guid? Read(string description)
    {
        ArgumentNullException.ThrowIfNull(description);
        return description.StartsWith(Prefix, StringComparison.Ordinal) && Guid.TryParseExact(description.AsSpan(Prefix.Length), "D", out var project) ? project : null;
    }

    /// <summary>Whether a header description names the project.</summary>
    public static bool Names(string? description, Guid project) => string.Equals(description, Description(project), StringComparison.Ordinal);
}
