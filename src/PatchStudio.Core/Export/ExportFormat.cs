// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>How an export writes the Plugin target.</summary>
public enum ExportFormat
{
    /// <summary>One plugin overriding every changed record.</summary>
    Plugin,

    /// <summary>The plugin as Spriggit text.</summary>
    Spriggit,
}
