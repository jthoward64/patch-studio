// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Tests.Support;

/// <summary>Mesh shape read from a table of each check's share of rays meeting cloth; checks not in it meet none, and an empty table is an armor with no mesh.</summary>
public sealed class FakeMeshShape : Dictionary<MeshShapeCheck, double>, IMeshShape
{
    // enough that shares step by 5%
    private const int Rays = 20;

    /// <summary>How far each check's cloth stands off the skin its rays cross; a check not in it crosses no skin.</summary>
    public Dictionary<MeshShapeCheck, float> Gaps { get; init; } = [];

    /// <summary>Checks whose cloth is modelled solid, each ray leaving it again; others meet single sheets. A sheer check also solid passes its sheer cloth and meets solid cloth behind it.</summary>
    public HashSet<MeshShapeCheck> Solid { get; init; } = [];

    /// <summary>How see-through each check's cloth is, blended and passed through; others meet opaque cloth.</summary>
    public Dictionary<MeshShapeCheck, double> Sheer { get; init; } = [];

    /// <summary>How high above the ground each check's rays, cast up from below, meet a sole; these checks are not read from the table.</summary>
    public Dictionary<MeshShapeCheck, float> Soles { get; init; } = [];

    /// <summary>How far a heels framework raises the wearer; none by default.</summary>
    public float? Heel { get; init; }

    /// <summary>Whose meshes each check was asked of, in order.</summary>
    public IReadOnlyList<MaleFemaleGender> Measured => _measured;

    private readonly List<MaleFemaleGender> _measured = [];

    public float? HeelHeight(IRecordContext record, MaleFemaleGender sex) => Count == 0 ? null : Heel;

    public IReadOnlyList<MeshShapeResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<MeshShapeCheck> checks)
    {
        lock (_measured)
        {
            _measured.Add(sex);
        }
        return Count == 0
            ? null
            : [.. checks.Select(c => Soles.TryGetValue(c, out var sole) ? Sole(c, sole) : Result(c, this.GetValueOrDefault(c), Gaps.TryGetValue(c, out var gap) ? gap : null, Solid.Contains(c), Sheer.GetValueOrDefault(c)))];
    }

    private static MeshShapeResult Sole(MeshShapeCheck check, float height) =>
        new(check, [.. Enumerable.Range(0, Rays).Select(_ => new RayHit(new MeshShapeRay(new Vector3(0, 0, -25), Vector3.UnitZ, 0, 50), 25 + height, "Sole", new HitAlpha(false, false, 0, null)))]);

    /// <summary>
    /// A check's result with that share of its rays meeting cloth half a unit out, or that gap beyond the skin: opaque, leaving it
    /// half a unit on where solid, or passed through where sheer.
    /// </summary>
    public static MeshShapeResult Result(MeshShapeCheck check, double share, float? gap = null, bool solid = false, double sheer = 0) =>
        new(check, [.. Enumerable.Range(0, Rays).Select(i => Hit(i < Math.Round(share * Rays), gap, solid, sheer))]);

    private static RayHit Hit(bool met, float? gap, bool solid, double sheer)
    {
        var ray = new MeshShapeRay(Vector3.Zero, Vector3.UnitY, 0, 1);
        var (distance, skin) = (gap ?? 0.5f, gap is null ? (float?)null : 0);
        if (!met)
        {
            return new(ray, null, null, null, skin);
        }
        var layer = new SheerLayer(distance, new HitAlpha(true, false, 0, (byte)Math.Round(255 * (1 - sheer))));
        return (sheer > 0, solid) switch
        {
            (true, true) => new(ray, distance + 0.5f, "Cloth", new HitAlpha(false, false, 0, null), skin, distance + 1, Sheer: layer),
            (true, false) => new(ray, null, null, null, skin, Sheer: layer),
            _ => new(ray, distance, "Cloth", new HitAlpha(false, false, 0, null), skin, solid ? distance + 0.5f : null),
        };
    }
}
