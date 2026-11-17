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
    /// <param name="checks">The checks to run.</param>
    /// <exception cref="InvalidDataException">A mesh does not parse.</exception>
    public static IReadOnlyList<CoverageResult> Check(ProjectSession session, IReadOnlyList<ModelFile> files, NakedBody body, IReadOnlyList<CoverageCheck> checks)
    {
        var parts = files.SelectMany(f => ModelAssets.Geometry(session, f)).ToList();
        // the bones the armor is placed on: a power armor piece stands on the frame's, not the wearer race's
        var skeleton = session.Skeletons.For([.. parts.SelectMany(p => p.Bones).Distinct()], files.Select(f => f.Skeleton).FirstOrDefault(s => s is not null));
        var textures = new Dictionary<string, DdsImage?>(StringComparer.OrdinalIgnoreCase);
        DdsImage? Diffuse(MeshPart part) => part.Shape.Textures is [{ Length: > 0 } path, ..]
            ? textures.TryGetValue(path, out var image) ? image : textures[path] = Untrusted.Try(() => ModelAssets.Texture(session, path, 1024), out _)
            : null;
        var caster = new CoverageCaster(parts, Diffuse, body);
        var wearer = new Wearer(b => skeleton is not null && skeleton.TryGet(b, out var t) ? t.Translation : null, body.Skin);
        var game = session.Records.Data.Source.Release.ToCategory();
        // every check's rays cast together, then handed back to each check
        var requests = checks.Select(check => check.Origin switch
        {
            BodyPoint point => (Origin: RegionBones.Of(game, point.Region).Select(o => o.Locate(wearer, point.Along)).FirstOrDefault(o => o is not null), Side: RegionBones.OtherSide(game, point.Region)),
            SkinArea area => (Origin: body.Samples.In(area), Side: null),
            _ => throw new ArgumentOutOfRangeException(nameof(checks), check.Origin, null),
        }).ToList();
        List<List<CoverageRay>?> rays = [.. checks.Select((check, i) => requests[i].Origin is { } start ? start.Starts.SelectMany(s => CoverageRays.For(check, s.Point, s.Axis, start.Inset, start.Normal)).ToList() : null)];
        var hits = caster.Cast([.. rays.SelectMany((list, i) => (list ?? []).Select(ray => (ray, requests[i].Side)))]);
        var results = new List<CoverageResult>(checks.Count);
        var next = 0;
        for (var i = 0; i < checks.Count; i++)
        {
            if (rays[i] is { } list)
            {
                results.Add(new CoverageResult(checks[i], [.. Enumerable.Range(next, list.Count).Select(h => hits[h])]));
                next += list.Count;
            }
            else
            {
                results.Add(new CoverageResult(checks[i], null));
            }
        }
        return results;
    }
}
