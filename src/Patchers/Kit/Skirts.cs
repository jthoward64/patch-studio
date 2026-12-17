// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Garments;
using static PatchStudio.Patchers.Kit.Terms;

namespace PatchStudio.Patchers.Kit;

/// <summary>A skirt length a vocabulary names: the shorter leg's hem range, and what else it asks, such as how much of the buttocks shows.</summary>
/// <param name="Keyword">The keyword.</param>
/// <param name="From">The shortest hem.</param>
/// <param name="To">The longest hem.</param>
/// <param name="Also">Further terms.</param>
public sealed record SkirtLength(string Keyword, double From, double To, params IReadOnlyList<MeshShapeTerm> Also);

/// <summary>A way a skirt hangs: its terms on a leg, and how far down that leg it reaches.</summary>
/// <param name="Terms">The shape's terms on the leg.</param>
/// <param name="Hem">How far down the leg it reaches.</param>
public sealed record SkirtShape(Func<Leg, MeshShapeTerm[]> Terms, Func<Leg, MeshShapeMeasure> Hem);

/// <summary>Skirt shapes, and lengths read from both legs at once so a skirt takes one length.</summary>
public static class Skirts
{
    // a step down the leg: hems this close are one length
    private const double Step = 0.05;

    /// <summary>
    /// Each length's terms on a pair of legs, the shorter first: a skirt round the hips, or panels before and behind with a hip
    /// bared by a slit. Legs further apart than a step take the length after the shorter side's.
    /// </summary>
    /// <param name="lengths">Shortest first; two may share a hem range and part on what else they ask.</param>
    /// <param name="cloth">Which cloth counts; opaque cloth when null.</param>
    public static IEnumerable<(string Keyword, Func<Leg, Leg, MeshShapeTerm[]> Terms)> Lengths(IReadOnlyList<SkirtLength> lengths, ClothFilter? cloth = null) =>
        from shape in Shapes(cloth)
        from length in Choices(lengths)
        select (length.Keyword, (Func<Leg, Leg, MeshShapeTerm[]>)((leg, other) => [.. shape.Terms(leg), .. length.Terms(shape.Hem(leg), shape.Hem(other))]));

    /// <summary>A skirt round the hips, or panels before and behind with a hip bared by a slit, each measured by its own hem.</summary>
    /// <param name="cloth">Which cloth counts; opaque cloth when null.</param>
    public static IReadOnlyList<SkirtShape> Shapes(ClothFilter? cloth = null) =>
    [
        new(leg => Skirt(leg, cloth), leg => new LongerHem(leg.Hem(cloth), leg.PanelHem(cloth))),
        new(leg => [.. PanelSkirt(leg, cloth), Under(Regions.LeftHip, LeftHip, SkirtHips, cloth)], leg => leg.PanelHem(cloth)),
        new(leg => [.. PanelSkirt(leg, cloth), Under(Regions.RightHip, RightHip, SkirtHips, cloth)], leg => leg.PanelHem(cloth)),
    ];

    private static IEnumerable<(string Keyword, Func<MeshShapeMeasure, MeshShapeMeasure, MeshShapeTerm[]> Terms)> Choices(IReadOnlyList<SkirtLength> lengths)
    {
        for (var i = 0; i < lengths.Count; i++)
        {
            var length = lengths[i];
            var next = lengths.Where(l => l.From > length.To).Min(l => (double?)l.From);
            yield return (length.Keyword, (shorter, other) => [.. Own(length, shorter), Within(other, length.From, next is { } n ? Math.Round(n + Step, 2) : 1)]);
            if (next is { } from && i + 1 < lengths.Count)
            {
                yield return (lengths[i + 1].Keyword, (shorter, other) => [.. Own(length, shorter), Within(other, Math.Round(from + (2 * Step), 2), 1)]);
            }
        }
    }

    private static MeshShapeTerm[] Own(SkirtLength length, MeshShapeMeasure hem) => [Within(hem, length.From, length.To), .. length.Also];
}
