// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Coverage;

/// <summary>Rays cast from a point on the body to see what of an armor they meet.</summary>
/// <param name="Origin">Where the rays start.</param>
/// <param name="Aim">The direction the pattern centres on.</param>
/// <param name="Pattern">The rays around that direction.</param>
/// <param name="MinDistance">Hits nearer than this are ignored; small, as a slim limb's sleeve can sit within two units of its bone.</param>
/// <param name="MaxDistance">Hits further than this are ignored.</param>
public sealed record CoverageCheck(BodyPoint Origin, Aim Aim, RayPattern Pattern, float MinDistance = 0.5f, float MaxDistance = 40);
