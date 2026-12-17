// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>A switch of PGPatcher's.</summary>
public enum MeshOption
{
    Parallax,
    ComplexMaterial,
    TruePbr,
    ParallaxToComplexMaterial,
    FixMeshLighting,
    DisablePrePatchedMaterials,
    FixSubsurfaceScattering,
    HairFlowMap,
    RecalculateBounds,
}
