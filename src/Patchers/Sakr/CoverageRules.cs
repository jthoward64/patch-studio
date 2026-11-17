// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Sakr;

/// <summary>SAKR tags that follow from what an armor covers. First guesses at checks and shares, to be tuned against real outfits.</summary>
internal static class CoverageRules
{
    private static readonly CoverageCheck ChestFront = new(new BodyPoint(BodyRegion.Chest, 0.35f), new Aim(0), new Cone(25, 9));
    private static readonly CoverageCheck ChestBack = new(new BodyPoint(BodyRegion.Chest, 0.35f), new Aim(180), new Cone(25, 9));
    private static readonly CoverageCheck BackCross = new(new BodyPoint(BodyRegion.Chest, 0.4f), new Aim(180), new Fan(35, 7, Fans: 2));
    private static readonly CoverageCheck ChestLeftSide = new(new BodyPoint(BodyRegion.Chest, 0.3f), new Aim(75), new Cone(12, 5));
    private static readonly CoverageCheck ChestRightSide = new(new BodyPoint(BodyRegion.Chest, 0.3f), new Aim(-75), new Cone(12, 5));
    private static readonly CoverageCheck BellyFront = new(new BodyPoint(BodyRegion.Belly), new Aim(0), new Cone(20, 7));
    private static readonly CoverageCheck LeftUpperArm = new(new BodyPoint(BodyRegion.LeftUpperArm), new Aim(0), new Fan(180, 13));
    private static readonly CoverageCheck RightUpperArm = new(new BodyPoint(BodyRegion.RightUpperArm), new Aim(0), new Fan(180, 13));
    // on a sideways bone azimuth 90 is up: the top of the shoulder
    private static readonly CoverageCheck LeftShoulderTop = new(new BodyPoint(BodyRegion.LeftShoulder, 0.6f), new Aim(90), new Fan(30, 5), MaxDistance: 15);
    private static readonly CoverageCheck RightShoulderTop = new(new BodyPoint(BodyRegion.RightShoulder, 0.6f), new Aim(90), new Fan(30, 5), MaxDistance: 15);
    private static readonly CoverageCheck ThighHigh = new(new BodyPoint(BodyRegion.LeftThigh, 0.15f), new Aim(0), new Fan(180, 9));
    private static readonly CoverageCheck ThighMiddle = new(new BodyPoint(BodyRegion.LeftThigh, 0.5f), new Aim(0), new Fan(180, 9));
    private static readonly CoverageCheck ThighLow = new(new BodyPoint(BodyRegion.LeftThigh, 0.9f), new Aim(0), new Fan(180, 9));
    private static readonly CoverageCheck Calf = new(new BodyPoint(BodyRegion.LeftCalf), new Aim(0), new Fan(180, 9));
    // toward the other leg: a trouser leg's inner wall is near, a skirt hangs beyond this
    private static readonly CoverageCheck InnerThigh = new(new BodyPoint(BodyRegion.LeftThigh, 0.4f), new Aim(-90), new Cone(10, 5), MaxDistance: 9);

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        .. Both("sakr_kwd_topTagTankTop", Covered("chest front", ChestFront), Covered("chest back", ChestBack), Open("left upper arm", LeftUpperArm, 0.2), Open("right upper arm", RightUpperArm, 0.2), Covered("left shoulder top", LeftShoulderTop, 0.2), Covered("right shoulder top", RightShoulderTop, 0.2)),
        .. Both("sakr_kwd_topTagHalterTop", Covered("chest front", ChestFront), Open("back", BackCross, 0.3), Open("left shoulder top", LeftShoulderTop, 0.2), Open("right shoulder top", RightShoulderTop, 0.2)),
        .. Both("sakr_kwd_topTagCropTop", Covered("chest front", ChestFront), Open("belly", BellyFront, 0.3)),
        new CoverageRule("sakr_kwd_topTagSideBoob", MaleFemaleGender.Female, [Covered("chest front", ChestFront, 0.7), Open("left side", ChestLeftSide, 0.3), Open("right side", ChestRightSide, 0.3)]),
        .. Both("sakr_kwd_pantsLong", Covered("inner thigh", InnerThigh, 0.6), Covered("high thigh", ThighHigh), Covered("mid thigh", ThighMiddle), Covered("low thigh", ThighLow), Covered("calf", Calf, 0.7)),
        .. Both("sakr_kwd_pantsShorts", Covered("inner thigh", InnerThigh, 0.6), Covered("high thigh", ThighHigh), Covered("mid thigh", ThighMiddle), Open("low thigh", ThighLow, 0.3)),
        .. Both("sakr_kwd_pantsHotPants", Covered("inner thigh", InnerThigh, 0.6), Covered("high thigh", ThighHigh, 0.7), Open("mid thigh", ThighMiddle, 0.3)),
    ];

    private static CoverageTerm Covered(string name, CoverageCheck check, double atLeast = 0.8) => new(name, check, AtLeast: atLeast);

    private static CoverageTerm Open(string name, CoverageCheck check, double atMost) => new(name, check, AtMost: atMost);

    // SAKR's male keywords end in _MALE
    private static IEnumerable<CoverageRule> Both(string keyword, params CoverageTerm[] terms) =>
    [
        new CoverageRule(keyword, MaleFemaleGender.Female, terms),
        new CoverageRule(keyword + "_MALE", MaleFemaleGender.Male, terms),
    ];
}
