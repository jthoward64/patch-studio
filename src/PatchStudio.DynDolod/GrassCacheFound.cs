// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.DynDolod;

/// <summary>Whether a DynDOLOD run of a layer sees a grass cache.</summary>
/// <param name="Found">Whether the modlist or a layer below has one.</param>
/// <param name="Above">The name of a grass cache layer the run does not read, when none is found.</param>
public sealed record GrassCacheFound(bool Found, string? Above)
{
    /// <param name="session">The project.</param>
    /// <param name="layer">The DynDOLOD layer; null for a new one, which reads the layers through the active one.</param>
    public static GrassCacheFound Of(ProjectSession session, string? layer)
    {
        ArgumentNullException.ThrowIfNull(session);
        var order = session.LayerOrder;
        var read = LayerOperations.ReadBy(session.Project, layer, session.ActiveLayer, order).Enabled(order);
        if (session.Records.Data.FilesUnder("grass").Any(p => p.EndsWith(".cgid", StringComparison.OrdinalIgnoreCase)) || read.Any(l => l.Settings is GrassSettings))
        {
            return new(true, null);
        }
        return new(false, session.Project.Enabled(order).FirstOrDefault(l => l.Settings is GrassSettings && l.Id != layer)?.Name);
    }
}
