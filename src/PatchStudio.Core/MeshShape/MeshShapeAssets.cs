// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using Mutagen.Bethesda;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.MeshShape;

/// <summary>Mesh shape checks against an armor's mesh, cast from the bones of the skeleton it is worn on.</summary>
public static class MeshShapeAssets
{
    /// <param name="session">The project, for the data folder, skeletons and textures.</param>
    /// <param name="files">An armor's meshes for one wearer, as <see cref="ModelAssets.Files"/> lists them, checked together.</param>
    /// <param name="body">The wearer's whole naked body, for where rays cross the skin, unless the armor carries its own (<see cref="OwnBody"/>).</param>
    /// <param name="seen">What of that body is drawn while the armor is worn, for checks of <see cref="SeenSkin"/>; null when none is.</param>
    /// <param name="textures">Textures' alpha, shared across the armors checked.</param>
    /// <param name="checks">The checks to run.</param>
    /// <param name="read">Given every data file the results can depend on, read now or kept from before; null when not wanted.</param>
    /// <param name="skipped">Given each attachment left out for not parsing; null to throw for those.</param>
    /// <exception cref="ProblemException">A mesh does not parse.</exception>
    public static IReadOnlyList<MeshShapeResult> Check(
        ProjectSession session, IReadOnlyList<ModelFile> files, NakedBody body, NakedBody? seen, TextureAlphas textures, IReadOnlyList<MeshShapeCheck> checks, ICollection<string>? read = null,
        ICollection<Problem>? skipped = null)
    {
        var parts = files.SelectMany(f => ModelAssets.Geometry(session, f, read, skipped)).ToList();
        var worn = OwnBody.For(body, parts);
        // the bones the armor is placed on: a power armor piece stands on the frame's, not the wearer race's
        var skeleton = session.Skeletons.For([.. parts.SelectMany(p => p.Bones).Distinct()], files.Select(f => f.Skeleton).FirstOrDefault(s => s is not null), read);
        static string? DiffusePath(MeshPart part) => part.Shape.Textures is [{ Length: > 0 } path, ..] ? path : null;
        AlphaMap? Diffuse(MeshPart part) => DiffusePath(part) is { } path ? textures.Of(path) : null;
        if (read is not null)
        {
            foreach (var path in body.Inputs.Concat(seen?.Inputs ?? []).Concat(parts.Select(DiffusePath).OfType<string>().Select(ModelAssets.TexturePath)))
            {
                read.Add(path);
            }
        }
        var swings = SwingingBones.Of(skeleton);
        List<MeshPart> reaching = [.. parts.Where(p => !HairShapes.Of(p, swings) && worn.Reaches(p))];
        var wearer = new Wearer(b => skeleton is not null && skeleton.TryGet(b, out var t) ? t.Translation : null, worn.Skin);
        var game = session.Records.Data.Source.Release.ToCategory();
        var results = new MeshShapeResult[checks.Count];
        if (Where(seenSkin: false) is { Count: > 0 } onWorn)
        {
            Cast(worn, onWorn);
        }
        if (Where(seenSkin: true) is { Count: > 0 } onSeen)
        {
            Cast(new NakedBody([.. parts.Where(p => p.Shape.Skin && p.Shape.Drawn), .. seen?.Parts ?? []]), onSeen);
        }
        return results;

        List<int> Where(bool seenSkin) => [.. Enumerable.Range(0, checks.Count).Where(i => (checks[i].Origin is SeenSkin) == seenSkin)];

        // the checks' rays cast together on a body, then handed back to each
        void Cast(NakedBody on, IReadOnlyList<int> asked)
        {
            var caster = new MeshShapeCaster(reaching.Except(on.Parts), Diffuse, on, swings);
            List<CastRays?> sets = [.. asked.Select(i => checks[i]).Select(check => check.Origin switch
            {
                BodyPoint point => RegionBones.Of(game, point.Region).Select(o => o.Locate(wearer, point.Along)).FirstOrDefault(o => o is not null) is { } origins
                    ? new CastRays(MeshShapeRays.For(check, origins), RegionBones.OtherSide(game, point.Region))
                    : null,
                SkinArea area => on.SkinRays(check, area),
                SeenSkin skin => on.SkinRays(check, new SkinArea(skin.Part)),
                _ => throw new ArgumentOutOfRangeException(nameof(checks), check.Origin, null),
            })];
            var hits = caster.Cast([.. sets.OfType<CastRays>()]);
            var next = 0;
            foreach (var (i, set) in asked.Zip(sets))
            {
                results[i] = set is null ? new MeshShapeResult(checks[i], null) : new MeshShapeResult(checks[i], new ArraySegment<RayHit>(hits, next, set.Rays.Count));
                next += set?.Rays.Count ?? 0;
            }
        }
    }
}
