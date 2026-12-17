// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Core.MeshShape;

/// <summary>A check's rays, and the form <see cref="TraceKernel"/> reads them in, made once however often they are cast.</summary>
internal sealed class CastRays
{
    /// <param name="rays">The rays.</param>
    /// <param name="side">The other limb's cloth they pass through; null when they meet all cloth.</param>
    public CastRays(IReadOnlyList<MeshShapeRay> rays, OtherSide? side = null)
    {
        Rays = rays;
        Side = side;
        Traced = new TraceRay[rays.Count];
        for (var i = 0; i < rays.Count; i++)
        {
            var ray = rays[i];
            Traced[i] = new TraceRay
            {
                Origin = new Float3(ray.Origin.X, ray.Origin.Y, ray.Origin.Z),
                Direction = new Float3(ray.Direction.X, ray.Direction.Y, ray.Direction.Z),
                Min = ray.MinDistance,
                Max = ray.MaxDistance,
                Side = -1,
                Beyond = side?.Beyond ?? 0,
                After = -1,
            };
        }
    }

    public IReadOnlyList<MeshShapeRay> Rays { get; }

    public OtherSide? Side { get; }

    /// <summary>The rays as the kernel reads them, their side's mask bit left at -1 for the caster to set.</summary>
    public TraceRay[] Traced { get; }
}
