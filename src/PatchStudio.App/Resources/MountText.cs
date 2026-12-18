// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Logging;
using PatchStudio.Logging;
using PatchStudio.VirtualFolder;

namespace PatchStudio.Resources;

/// <summary>Words for a data folder that could not be mounted or was lost.</summary>
internal static class MountText
{
    /// <returns>What went wrong; logged with its trace.</returns>
    public static string Of(MountException failed)
    {
        var text = failed.Stopped ? Strings.MountStopped : failed.NotInstalled ? OperatingSystem.IsWindows() ? Strings.MountMissingWinFsp : Strings.MountMissing : Formats.Format(Formats.MountFailed, failed.Message);
        Log.For(FailureLog.Category).Shown(text, failed);
        return text;
    }
}
