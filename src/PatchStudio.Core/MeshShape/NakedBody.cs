// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>A wearer's naked body, placed and ready to cast against: built once and shared by every armor worn on it.</summary>
public sealed class NakedBody
{
    private readonly Lazy<SkinSamples> _samples;
    private readonly ConcurrentDictionary<MeshShapeCheck, Lazy<CastRays?>> _skinRays = new();
    private readonly ShapeBox? _box;

    // of a shape under the soles, the share of its ground extent within the body's footprint for it to be worn
    private const double UnderFootShare = 0.75;

    /// <param name="parts">The body's shapes, placed.</param>
    public NakedBody(IReadOnlyList<MeshPart> parts)
    {
        Parts = parts;
        Skin = [.. parts.Where(p => p.Shape.Skin)];
        Trees = MeshShapeCaster.Trees(parts);
        Flat = FlatShapes.Of(Trees);
        _box = ShapeBox.Of(parts);
        _samples = new(() => SkinSamples.Of(Skin));
    }

    /// <summary>Every shape of the body.</summary>
    public IReadOnlyList<MeshPart> Parts { get; }

    /// <summary>The data files it was made from, as <see cref="ModelAssets.Geometry"/> gives them.</summary>
    public IReadOnlyCollection<string> Inputs { get; init; } = [];

    /// <summary>The shapes that are skin.</summary>
    public IReadOnlyList<MeshPart> Skin { get; }

    /// <summary>The skin, sampled over its area.</summary>
    public SkinSamples Samples => _samples.Value;

    /// <summary>
    /// Whether a shape is worn on the body: one lying mostly under the soles stays mostly within the body's footprint, as a heel
    /// does and a shield resting on the ground does not; any other reaches into the box the body fills. Any shape is when
    /// the body has none.
    /// </summary>
    /// <param name="part">The armor's shape, placed.</param>
    public bool Reaches(MeshPart part) => _box is not { } box || ShapeBox.Of([part]) is not { } shape || (shape.Middle.Z < box.Min.Z ? box.GroundShare(shape) >= UnderFootShare : box.Overlaps(shape));

    internal IReadOnlyList<(MeshPart Part, TriangleTree Tree)> Trees { get; }

    internal FlatShapes Flat { get; }

    /// <summary>A skin check's rays, made the first time they are asked for; null when the area has no skin.</summary>
    /// <param name="check">The check.</param>
    /// <param name="area">The check's origin.</param>
    internal CastRays? SkinRays(MeshShapeCheck check, SkinArea area) =>
        _skinRays.GetOrAdd(check, _ => new(() => Samples.In(area) is { } origins ? new CastRays(MeshShapeRays.For(check, origins)) : null)).Value;

    /// <summary>Reads a wearer's naked body.</summary>
    /// <param name="session">The project.</param>
    /// <param name="files">The body's meshes, as <see cref="ModelAssets.Naked"/> lists them.</param>
    public static NakedBody Of(Patching.ProjectSession session, IReadOnlyList<ModelFile> files)
    {
        var read = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return new([.. files.SelectMany(f => ModelAssets.Geometry(session, f, read))]) { Inputs = read };
    }
}
