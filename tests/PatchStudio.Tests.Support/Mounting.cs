// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.VirtualFolder;

namespace PatchStudio.Tests.Support;

/// <summary>Whether this computer mounts folders, for the tests that need one mounted.</summary>
public static class Mounting
{
    /// <summary>Why such a test is skipped.</summary>
    public const string Missing = "nothing here mounts folders: fusermount3 and /dev/fuse on Linux, WinFsp on Windows";

    // a container can have fusermount3 and no /dev/fuse
    /// <summary>Whether a folder can be mounted here.</summary>
    public static bool Works => MountedFolder.CanMount && (!OperatingSystem.IsLinux() || File.Exists("/dev/fuse"));
}
