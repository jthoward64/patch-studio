// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Health;

/// <summary>What one run of a health check read, each part by its fingerprint or value when read.</summary>
/// <param name="Plugins">The load order with each plugin's stamp, when it read anything the plugins give; null when it read none.</param>
/// <param name="Listed">Every plugin the load order lists with its masters and problem, when it read that listing; null when it did not.</param>
/// <param name="Files">Each file read or looked for, by fingerprint.</param>
/// <param name="Listings">Each folder listed, by fingerprint.</param>
/// <param name="HadProject">Whether a project was open.</param>
/// <param name="Project">What it read of the project; null with none open.</param>
/// <param name="Machine">What it read of the computer.</param>
public sealed record CheckInputs(
    string? Plugins, string? Listed, IReadOnlyDictionary<string, string> Files, IReadOnlyDictionary<string, string> Listings, bool HadProject, ProjectReads? Project,
    MachineReads Machine)
{
    /// <summary>The inputs a run read through these recorders.</summary>
    /// <param name="modlist">The modlist the run read, as its data was read.</param>
    /// <param name="read">The modlist as the run was asked through it.</param>
    /// <param name="project">The project as the run was asked through it; null with none open.</param>
    /// <param name="machine">The computer as the run was asked through it.</param>
    internal static CheckInputs Of(ModlistContext modlist, InputRecorder read, ProjectViewRecorder? project, MachineRecorder machine) => new(
        read.PluginsRead ? InputFingerprints.PluginsRead(modlist.Data) : null,
        read.ListedRead ? InputFingerprints.PluginList(modlist.Data) : null,
        read.Read.Files.ToDictionary(f => f, f => InputFingerprints.File(modlist, f), StringComparer.OrdinalIgnoreCase),
        read.Read.Listings.ToDictionary(l => l, l => InputFingerprints.Listing(modlist, l), StringComparer.OrdinalIgnoreCase),
        project is not null,
        project?.Read,
        machine.Read);

    /// <summary>Whether running the check again could find something else: any part it read is different now.</summary>
    /// <param name="modlist">The modlist as it stands.</param>
    /// <param name="project">The open project; null with none open.</param>
    /// <param name="machine">The computer as it stands.</param>
    public bool Changed(ModlistContext modlist, IProjectView? project, IMachine machine)
    {
        ArgumentNullException.ThrowIfNull(modlist);
        ArgumentNullException.ThrowIfNull(machine);
        return (Plugins is not null && Plugins != InputFingerprints.PluginsNow(modlist.Data))
            || (Listed is not null && Listed != InputFingerprints.PluginList(modlist.Data))
            || Files.Any(f => InputFingerprints.File(modlist, f.Key) != f.Value)
            || Listings.Any(l => InputFingerprints.Listing(modlist, l.Key) != l.Value)
            || HadProject != (project is not null)
            || (Project is not null && project is not null && !Project.SameIn(project))
            || !Machine.SameIn(machine);
    }
}
