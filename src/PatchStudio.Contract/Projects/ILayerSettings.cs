// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Projects;

/// <summary>What a layer that is not made by hand is set to make; each kind of layer has a type of its own.</summary>
public interface ILayerSettings
{
    /// <summary>The program that makes the layer; null when PatchStudio itself does.</summary>
    ToolKind? Tool { get; }

    /// <summary>How its files are built into the exported mod.</summary>
    FileBuild Built { get; }
}
