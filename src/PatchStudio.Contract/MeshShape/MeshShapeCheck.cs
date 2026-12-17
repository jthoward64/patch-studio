// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>Rays cast from the body to see what of an armor they meet.</summary>
/// <param name="Origin">Where the rays start.</param>
/// <param name="Aim">The direction the pattern centres on.</param>
/// <param name="Pattern">The rays around that direction.</param>
/// <param name="MinDistance">Hits nearer than this are ignored; small, as a slim limb's sleeve can sit within two units of its bone.</param>
/// <param name="MaxDistance">Hits further than this are ignored.</param>
/// <param name="PastSkin">Cloth less than this beyond where a ray first crosses the skin is passed, as panties under a skirt are by rays from inside the body; 0 to meet all.</param>
public sealed record MeshShapeCheck(MeshShapeOrigin Origin, Aim Aim, RayPattern Pattern, float MinDistance = 0.5f, float MaxDistance = 40, float PastSkin = 0);
