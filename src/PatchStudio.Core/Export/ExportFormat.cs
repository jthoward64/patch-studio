// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>What an export writes.</summary>
public enum ExportFormat
{
    /// <summary>One plugin overriding every changed record.</summary>
    Plugin,

    /// <summary>The plugin as Spriggit text.</summary>
    Spriggit,

    /// <summary>Runtime frameworks' files, a file per group and patched plugin, in the format chosen for each kind of Edit.</summary>
    PatcherConfig,
}
