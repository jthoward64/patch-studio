// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>A mark the user puts on a record to organize their work; it changes nothing in the patch.</summary>
public enum FlagKind
{
    None,
    Suspect,
    Important,
    Done,
    Flagged,
}
