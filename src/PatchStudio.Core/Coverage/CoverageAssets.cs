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
    /// <param name="body">The wearer's whole naked body, as <see cref="ModelAssets.Naked"/> lists it, for where rays cross the skin.</param>
    /// <param name="checks">The checks to run.</param>
    /// <exception cref="InvalidDataException">A mesh does not parse.</exception>
    public static IReadOnlyList<CoverageResult> Check(ProjectSession session, IReadOnlyList<ModelFile> files, IReadOnlyList<ModelFile> body, IReadOnlyList<CoverageCheck> checks)
    {
        var parts = files.SelectMany(f => ModelAssets.Geometry(session, f)).ToList();
        // the bones the armor is placed on: a power armor piece stands on the frame's, not the wearer race's
        var skeleton = session.Skeletons.For([.. parts.SelectMany(p => p.Bones).Distinct()], files.Select(f => f.Skeleton).FirstOrDefault(s => s is not null));
        var textures = new Dictionary<string, DdsImage?>(StringComparer.OrdinalIgnoreCase);
        DdsImage? Diffuse(MeshPart part) => part.Shape.Textures is [{ Length: > 0 } path, ..]
            ? textures.TryGetValue(path, out var image) ? image : textures[path] = Untrusted.Try(() => ModelAssets.Texture(session, path, 1024), out _)
            : null;
        var caster = new CoverageCaster([.. parts, .. body.SelectMany(f => ModelAssets.Geometry(session, f))], Diffuse);
        var game = session.Records.Data.Source.Release.ToCategory();
        return
        [
            .. checks.Select(check =>
            {
                var origin = skeleton is null ? null : RegionBones.Of(game, check.Origin.Region).Select(o => o.Locate(b => skeleton.TryGet(b, out var t) ? t.Translation : null, check.Origin.Along)).FirstOrDefault(o => o is not null);
                return origin is { } start
                    ? new CoverageResult(check, [.. start.Points.SelectMany(p => CoverageRays.For(check, p, start.Axis, start.Inset)).Select(ray => caster.Cast(ray, RegionBones.OtherSide(game, check.Origin.Region), RegionBones.OtherSideAt(check.Origin.Region)))])
                    : new CoverageResult(check, null);
            }),
        ];
    }
}
