// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Import;

/// <summary>What kind of change an imported rule makes.</summary>
public enum ImportGroupKind
{
    /// <summary>Applies or removes a Trait.</summary>
    Traits,

    /// <summary>Adds or removes a keyword no Trait stands for.</summary>
    Keywords,

    /// <summary>Anything else.</summary>
    Other,
}

/// <summary>A part of imported rules that can be taken in or left to their framework.</summary>
/// <param name="Kind">What its changes do.</param>
/// <param name="Name">The Traits' group, as <see cref="Patching.SessionTrait.GroupName"/> names it; null for the other kinds.</param>
public sealed record ImportGroup(ImportGroupKind Kind, string? Name = null);
