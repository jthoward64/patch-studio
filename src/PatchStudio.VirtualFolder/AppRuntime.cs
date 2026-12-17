// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;

namespace PatchStudio.VirtualFolder;

/// <summary>The runtime this program runs on, for a helper program without one of its own.</summary>
public static class AppRuntime
{
    /// <summary>The environment variable a program finds a runtime by.</summary>
    public const string Variable = "DOTNET_ROOT";

    /// <summary>Its folder; null when it comes with the app instead of being installed.</summary>
    public static string? Root { get; } =
        Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..")) is var root && Directory.Exists(Path.Combine(root, "host", "fxr")) ? root : null;
}
