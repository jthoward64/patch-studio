// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;
using static PatchStudio.Patchers.Kit.Terms;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Shorthands for writing coverage rules.</summary>
internal static class Rules
{
    /// <summary>Keywords a body piece carries: Advanced Nudity Detection takes one as covering everything unless told otherwise, and the body outfit keywords go on them alone.</summary>
    public static RecordTest BodyPieces { get; } = RecordTest.AnyKeyword("ArmorCuirass", "ClothingBody");

    /// <summary>Worn in the body slot, which Advanced Nudity Detection takes as covering everything when nothing worn has its keywords.</summary>
    public static RecordTest InBodySlot { get; } = new(Strings.InBodySlot, r => r.Record is Mutagen.Bethesda.Skyrim.IArmorGetter { BodyTemplate: { } t } && t.FirstPersonFlags.HasFlag(Mutagen.Bethesda.Skyrim.BipedObjectFlag.Body));

    /// <summary>A body piece in the body slot, so not a pauldron or a belt its author gave a body keyword.</summary>
    public static RecordTest BodySlot { get; } = new(Strings.BodySlot, r => BodyPieces.Holds(r) && InBodySlot.Holds(r));

    // cloth this far off the skin hangs, as a curtain does
    private const double Hanging = 1.5;

    private static readonly ClothFilter Swinging = new(ClothOpacity.Any) { Swinging = true };

    /// <summary>Cloth standing off the skin far enough to hang.</summary>
    public static ClothFilter HangingCloth { get; } = new(ClothOpacity.Any, MinGap: Hanging);

    /// <summary>Cloth lying closer to the skin than hanging cloth stands.</summary>
    public static ClothFilter CloseCloth { get; } = new(ClothOpacity.Any, MaxGap: Hanging);

    /// <summary>Cloth a curtain hangs: mostly covering, off the skin, and mostly weighted to bones that swing free of the body.</summary>
    public static CoverageTerm[] Hangs(string name, CoverageCheck check) =>
    [
        Covered(name, check, 0.6, new ClothFilter(ClothOpacity.Any)),
        OffSkin(name, check, Hanging, double.PositiveInfinity),
        Covered(Regions.BySwingingCloth(name), check, 0.5, Swinging),
    ];

    public static IReadOnlyList<MaleFemaleGender> Sexes { get; } = [MaleFemaleGender.Female, MaleFemaleGender.Male];

    public static CoverageRule Female(string keyword, CoverageTerm[] terms, RecordTest? requires = null) => new(keyword, MaleFemaleGender.Female, terms, requires ?? TraitGates.Of(keyword));

    public static CoverageRule Male(string keyword, CoverageTerm[] terms, RecordTest? requires = null) => new(keyword, MaleFemaleGender.Male, terms, requires ?? TraitGates.Of(keyword));

    /// <summary>A keyword set on the whole item whichever sex wears it: measured on the women's meshes.</summary>
    public static IEnumerable<CoverageRule> Both(string keyword, Func<MaleFemaleGender, CoverageTerm[]> terms, RecordTest? requires = null) =>
        [Female(keyword, terms(MaleFemaleGender.Female), requires)];

    /// <summary>As <see cref="Both"/>, decided by both legs at once, each in turn the one named first.</summary>
    public static IEnumerable<CoverageRule> LegPair(string keyword, Func<Leg, Leg, CoverageTerm[]> terms) =>
        from pair in Leg.Both
        select new CoverageRule(keyword, MaleFemaleGender.Female, terms(pair.Measured, pair.Other));

    /// <summary>As <see cref="Both"/>, decided by either leg; the other's measurements are given beside it, so a mismatch shows.</summary>
    public static IEnumerable<CoverageRule> EitherLeg(string keyword, Func<MaleFemaleGender, Leg, CoverageTerm[]> terms, RecordTest? requires = null) =>
        from pair in Leg.Both
        select new CoverageRule(keyword, MaleFemaleGender.Female, terms(MaleFemaleGender.Female, pair.Measured), requires, terms(MaleFemaleGender.Female, pair.Other));
}
