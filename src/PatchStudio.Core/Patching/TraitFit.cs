// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>How a Trait fits records by where the load order uses it, best first.</summary>
public enum TraitFit
{
    /// <summary>Used only on the records' types, or usage says nothing.</summary>
    Usual,

    /// <summary>Used on the records' types and others.</summary>
    Mixed,

    /// <summary>Used only on other types.</summary>
    Unusual,

    /// <summary>Used on none.</summary>
    Unused,
}
