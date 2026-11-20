// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>Why an export leaves an Edit out.</summary>
public enum UnexpressedCause
{
    /// <summary>The format for its kind, or every format that writes the kind, cannot write this one.</summary>
    NotByFormat,

    /// <summary>No installed format writes its kind of change.</summary>
    NoFormat,

    /// <summary>Its record is not in the load order.</summary>
    RecordMissing,
}
