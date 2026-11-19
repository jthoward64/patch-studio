// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;
using Mutagen.Bethesda;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Coverage;

/// <summary>Coverage checks against an armor's mesh, cast from the bones of the skeleton it is worn on.</summary>
public static class CoverageAssets
{
    /// <param name="session">The project, for the data folder, skeletons and textures.</param>
    /// <param name="files">An armor's meshes for one wearer, as <see cref="ModelAssets.Files"/> lists them, checked together.</param>
    /// <param name="body">The wearer's whole naked body, for where rays cross the skin.</param>
    /// <param name="textures">Textures' alpha, shared across the armors checked.</param>
    /// <param name="checks">The checks to run.</param>
    /// <exception cref="InvalidDataException">A mesh does not parse.</exception>
    public static IReadOnlyList<CoverageResult> Check(ProjectSession session, IReadOnlyList<ModelFile> files, NakedBody body, TextureAlphas textures, IReadOnlyList<CoverageCheck> checks)
    {
        var parts = files.SelectMany(f => ModelAssets.Geometry(session, f)).ToList();
        // the bones the armor is placed on: a power armor piece stands on the frame's, not the wearer race's
        var skeleton = session.Skeletons.For([.. parts.SelectMany(p => p.Bones).Distinct()], files.Select(f => f.Skeleton).FirstOrDefault(s => s is not null));
        AlphaMap? Diffuse(MeshPart part) => part.Shape.Textures is [{ Length: > 0 } path, ..] ? textures.Of(path) : null;
        var swings = SwingingBones.Of(skeleton);
        var caster = new CoverageCaster([.. parts.Where(p => !HairShapes.Of(p, swings))], Diffuse, body, swings);
        var wearer = new Wearer(b => skeleton is not null && skeleton.TryGet(b, out var t) ? t.Translation : null, body.Skin);
        var game = session.Records.Data.Source.Release.ToCategory();
        // every check's rays cast together, then handed back to each check
        List<CastRays?> sets = [.. checks.Select(check => check.Origin switch
        {
            BodyPoint point => RegionBones.Of(game, point.Region).Select(o => o.Locate(wearer, point.Along)).FirstOrDefault(o => o is not null) is { } origins
                ? new CastRays(CoverageRays.For(check, origins), RegionBones.OtherSide(game, point.Region))
                : null,
            SkinArea area => body.SkinRays(check, area),
            _ => throw new ArgumentOutOfRangeException(nameof(checks), check.Origin, null),
        })];
        var hits = caster.Cast([.. sets.OfType<CastRays>()]);
        var results = new List<CoverageResult>(checks.Count);
        var next = 0;
        for (var i = 0; i < checks.Count; i++)
        {
            if (sets[i] is { } set)
            {
                results.Add(new CoverageResult(checks[i], new ArraySegment<RayHit>(hits, next, set.Rays.Count)));
                next += set.Rays.Count;
            }
            else
            {
                results.Add(new CoverageResult(checks[i], null));
            }
        }
        return results;
    }
}
