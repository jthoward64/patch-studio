// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>A run of DynDOLOD or xLODGen that gave nothing; the mod and the layer are as they were.</summary>
public sealed class LodFailedException : Exception
{
    public LodFailedException()
    {
    }

    public LodFailedException(string message)
        : base(message)
    {
    }

    public LodFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="failure">Why.</param>
    /// <param name="said">What the program said of it; empty for nothing.</param>
    public LodFailedException(LodFailure failure, string said = "")
        : base($"{failure}: {said}") => (Failure, Said) = (failure, said);

    /// <param name="failure">Why.</param>
    /// <param name="tool">What the program failed with.</param>
    public LodFailedException(LodFailure failure, ToolFailedException tool)
        : base($"{failure}: {tool.Message}", tool) => (Failure, Said) = (failure, tool.Message);

    /// <summary>Why.</summary>
    public LodFailure Failure { get; }

    /// <summary>What the program said of it; empty for nothing.</summary>
    public string Said { get; } = "";
}
