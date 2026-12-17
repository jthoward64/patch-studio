// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.PgPatcher;

/// <summary>What PGPatcher does when a layer does not say.</summary>
public static class MeshDefaults
{
    /// <summary>The switches that are on.</summary>
    public static IReadOnlySet<MeshOption> On { get; } = new HashSet<MeshOption>
    {
        MeshOption.Parallax, MeshOption.ComplexMaterial, MeshOption.TruePbr, MeshOption.ParallaxToComplexMaterial, MeshOption.DisablePrePatchedMaterials,
    };

    /// <summary>The meshes never patched, as PGPatcher lists them.</summary>
    public static IReadOnlyList<string> Never { get; } = [@"*\cameras\*", @"*\dyndolod\*", @"*\lod\*", "*_lod_*", "*_lod.*", @"*\markers\*"];

    /// <summary>Whether a switch is on in a layer.</summary>
    public static bool IsOn(this MeshPatching patching, MeshOption option)
    {
        ArgumentNullException.ThrowIfNull(patching);
        return patching.Options.TryGetValue(option, out var on) ? on : On.Contains(option);
    }
}
