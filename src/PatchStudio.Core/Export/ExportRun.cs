// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>Exports a project to a folder or an archive.</summary>
public static class ExportRun
{
    /// <param name="session">The project.</param>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="target">Where the files go.</param>
    /// <param name="layout">How the Plugin target lays its records out; null for one full plugin.</param>
    /// <returns>Paths placed, relative to the target's folder, and what was not written. The places written plugins give the project's own forms are
    /// kept.</returns>
    public static ExportResult Write(ProjectSession session, ExportFormat format, ExportTarget target, PluginLayout? layout = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        var result = Unkept(session, format, target, layout);
        if (result.Files.Count > 0)
        {
            session.Keep(result.Placed);
        }
        return result;
    }

    /// <summary>As <see cref="Write"/>, keeping none of the places it gives forms.</summary>
    internal static ExportResult Unkept(ProjectSession session, ExportFormat format, ExportTarget target, PluginLayout? layout)
    {
        if (target.Refused() is { } refused)
        {
            return new ExportResult([], [refused], Complete: false);
        }
        session.BringBackBuilt();
        using var held = LayerHolds.Of(session.Project);
        var (result, output) = Gathered(session, format, layout, target.WantsMeta());
        return target.Place(result, output, session.Project);
    }

    /// <summary>What the export writes, written nowhere, keeping none of the places it gives forms.</summary>
    /// <param name="session">The project.</param>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="layout">As <see cref="Write"/> takes it.</param>
    /// <param name="meta">Whether a <c>meta.ini</c> goes with the files.</param>
    internal static (ExportResult Result, OutputFiles Files) Gathered(ProjectSession session, ExportFormat format, PluginLayout? layout, bool meta)
    {
        var output = new OutputFiles();
        var result = session.Export(format, output, layout);
        if (result.Files.Count > 0 && meta)
        {
            ModMeta.Write(output, session.Modlist.Release, DateOnly.FromDateTime(DateTime.Now));
            result = result with { Files = [.. result.Files, ModMeta.FileName] };
        }
        return (result, output);
    }

    // what the writers say they wrote, never what a failed one left behind
    internal static IEnumerable<string> Written(ExportResult result) => result.Files.Select(Slashed).Distinct(StringComparer.OrdinalIgnoreCase);

    private static string Slashed(string path) => path.Replace('\\', '/');

    /// <summary>Lists the files a folder export wrote, so the next export to that folder removes those it no longer writes.</summary>
    public const string Manifest = ExportedMods.Marker;
}
