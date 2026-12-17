// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Caching;
using Shouldly;

namespace PatchStudio.Core.Tests.Caching;

public sealed class CanonicalKeyTests
{
    private sealed record Hem(string Name, IReadOnlyList<(double At, MeshShapeCheck Check)> Steps, double Covered);

    private sealed record Named(string? Name, IReadOnlyList<string> Words);

    private sealed record Calls(Func<int> Next);

    private static MeshShapeCheck Check(BodyRegion region, float along = 0.5f) => new(new BodyPoint(region, along), new Aim(), new Cone());

    [Fact]
    public void ValuesDifferingInOneNestedValueGetDifferentKeys()
    {
        var hem = new Hem("hem", [(0.2, Check(BodyRegion.LeftThigh)), (0.4, Check(BodyRegion.LeftCalf))], 0.5);
        var otherSteps = hem with { Steps = [(0.2, Check(BodyRegion.LeftThigh)), (0.6, Check(BodyRegion.LeftCalf))] };
        // what record text cannot tell apart
        hem.ToString().ShouldBe(otherSteps.ToString());

        (object?, object?)[] pairs =
        [
            (hem, otherSteps),
            (hem, hem with { Steps = [(0.2, Check(BodyRegion.LeftThigh)), (0.4, Check(BodyRegion.LeftCalf, 0.6f))] }),
            (hem, hem with { Steps = [(0.2, Check(BodyRegion.LeftThigh))] }),
            (Check(BodyRegion.LeftThigh, 0.5f), Check(BodyRegion.LeftThigh, BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(0.5f) + 1))),
            (Check(BodyRegion.LeftThigh), Check(BodyRegion.LeftThigh) with { Pattern = new Cone(Count: 2) }),
            (Check(BodyRegion.LeftThigh), Check(BodyRegion.LeftThigh) with { Origin = new SkinArea(null) }),
            (new Named("a,b", []), new Named("a", ["b"])),
            (new Named(null, []), new Named("~", [])),
            (new Named("", ["", ""]), new Named("", [""])),
        ];

        foreach (var (a, b) in pairs)
        {
            CanonicalKey.Of(a).ShouldNotBe(CanonicalKey.Of(b));
        }
    }

    [Fact]
    public void EqualValuesGetTheSameKeyInAnyCulture()
    {
        static Hem Made() => new("hem", [(0.25, Check(BodyRegion.LeftThigh, 0.75f))], 0.5);
        var invariant = CanonicalKey.Of(Made());
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            CanonicalKey.Of(Made()).ShouldBe(invariant);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void AValueHoldingCodeHasNoKey() =>
        Should.Throw<NotSupportedException>(() => CanonicalKey.Of(new Calls(() => 1)));
}
