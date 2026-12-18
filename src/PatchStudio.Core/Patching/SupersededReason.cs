// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>Why a layer stands in for something still active.</summary>
public enum SupersededReason
{
    /// <summary>The layer took it in, so it applies twice.</summary>
    Imported,

    /// <summary>It is the program's own earlier output, which the layer made anew.</summary>
    EarlierOutput,
}
