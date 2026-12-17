// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Spriggit.Fallout4;

/// <summary>The translation package the text is of, as Spriggit writes it into the text.</summary>
public sealed class SpriggitSource
{
    public string PackageName { get; set; } = "";

    public string Version { get; set; } = "";
}
