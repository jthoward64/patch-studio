// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Coverage;

/// <summary>Coverage checks against an armor's mesh, cast from the bones of the skeleton it is worn on.</summary>
public static class CoverageAssets
{
    /// <param name="session">The project, for the data folder, skeletons and textures.</param>
    /// <param name="file">An armor addon's mesh, as <see cref="ModelAssets.Files"/> lists it.</param>
    /// <param name="checks">The checks to run.</param>
    /// <exception cref="InvalidDataException">A mesh does not parse.</exception>
    public static IReadOnlyList<CoverageResult> Check(ProjectSession session, ModelFile file, IReadOnlyList<CoverageCheck> checks)
    {
        var parts = ModelAssets.Geometry(session, file);
        // the bones the armor is placed on: a power armor piece stands on the frame's, not the wearer race's
        var skeleton = session.Skeletons.For([.. parts.SelectMany(p => p.Bones).Distinct()], file.Skeleton);
        var textures = new Dictionary<string, DdsImage?>(StringComparer.OrdinalIgnoreCase);
        DdsImage? Diffuse(MeshPart part) => part.Shape.Textures is [{ Length: > 0 } path, ..]
            ? textures.TryGetValue(path, out var image) ? image : textures[path] = Untrusted.Try(() => ModelAssets.Texture(session, path, 1024), out _)
            : null;
        var caster = new CoverageCaster(parts, Diffuse);
        var game = session.Records.Data.Source.Release.ToCategory();
        return
        [
            .. checks.Select(check =>
            {
                var (from, to) = RegionBones.Of(game, check.Region);
                return skeleton is not null && skeleton.TryGet(from, out var start) && skeleton.TryGet(to, out var end)
                    ? new CoverageResult(check, [.. CoverageRays.For(check, start.Translation, end.Translation).Select(caster.Cast)])
                    : new CoverageResult(check, null);
            }),
        ];
    }
}
