// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VirtualFolder;

/// <summary>A virtual folder could not be mounted, or its helper stopped.</summary>
public sealed class MountException : IOException
{
    public MountException()
    {
    }

    public MountException(string message)
        : base(message)
    {
    }

    public MountException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Whether what mounts folders, on Linux <c>fusermount3</c>, is not installed.</summary>
    public bool NotInstalled { get; init; }

    /// <summary>Whether what serves the folder stopped.</summary>
    public bool Stopped { get; init; }
}
