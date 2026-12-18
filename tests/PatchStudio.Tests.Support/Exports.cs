// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;

namespace PatchStudio.Tests.Support;

public static class Exports
{
    /// <summary>The project renamed, which names the files each target writes, then exported to the folder.</summary>
    public static ExportResult ExportAs(this ProjectSession session, ExportFormat format, string folder, string name, PluginLayout? layout = null)
    {
        session.Rename(name);
        return ExportRun.Write(session, format, new ExportFolder(folder), layout);
    }
}
