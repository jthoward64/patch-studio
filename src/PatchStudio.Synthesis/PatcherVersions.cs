// SPDX-FileCopyrightText: 2026 Justin Swanson
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Synthesis 14cf3fa045e72da68430fbcf7470e9552b0ea8ad: Synthesis.Bethesda.Execution/Patchers/Git/Services/ModifyProject/SwapInDesiredVersionsForProjectString.cs

using System.Xml.Linq;
using Mutagen.Bethesda;

namespace PatchStudio.Synthesis;

/// <summary>Points a patcher's project at the Mutagen and Synthesis versions the host runs, so it builds against the assemblies it is handed.</summary>
internal static class PatcherVersions
{
    private static readonly HashSet<string> MutagenLibraries =
    [
        .. Enum.GetValues<GameCategory>().Select(c => $"Mutagen.Bethesda.{c}"),
        "Mutagen.Bethesda", "Mutagen.Bethesda.Core", "Mutagen.Bethesda.Kernel", "Mutagen.Bethesda.Json", "Mutagen.Bethesda.Sqlite", "Mutagen.Bethesda.Autofac",
        "Mutagen.Bethesda.WPF",
    ];

    private static readonly HashSet<string> SynthesisLibraries = ["Mutagen.Bethesda.Synthesis", "Mutagen.Bethesda.Synthesis.WPF"];

    /// <summary>The project with each Mutagen and Synthesis package reference at the versions given.</summary>
    /// <param name="project">The project file's root.</param>
    /// <param name="mutagen">The Mutagen version.</param>
    /// <param name="synthesis">The Synthesis version.</param>
    /// <returns>Whether any reference changed.</returns>
    public static bool Swap(XElement project, string mutagen, string synthesis)
    {
        var changed = false;
        foreach (var reference in project.Descendants().Where(e => e.Name.LocalName is "PackageReference" or "PackageVersion"))
        {
            var library = (string?)reference.Attribute("Include") ?? (string?)reference.Attribute("Update");
            var version = library is null ? null : SynthesisLibraries.Contains(library) ? synthesis : MutagenLibraries.Contains(library) ? mutagen : null;
            if (version is null || (string?)reference.Attribute("Version") == version)
            {
                continue;
            }
            reference.SetAttributeValue("Version", version);
            reference.Element(reference.Name.Namespace + "Version")?.Remove();
            changed = true;
        }
        return changed;
    }
}
