// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>The parts of the body mesh shape rules name in their reasons, in the user's language.</summary>
public static class Regions
{
    public static string Ankle => Strings.RegionAnkle;

    public static string Back => Strings.RegionBack;

    public static string BehindTheCalf => Strings.RegionBehindTheCalf;

    public static string Belly => Strings.RegionBelly;

    public static string BellyFront => Strings.RegionBellyFront;

    public static string BetweenThighs => Strings.RegionBetweenThighs;

    public static string Body => Strings.RegionBody;

    public static string Breasts => Strings.RegionBreasts;

    public static string BreastsFronts => Strings.RegionBreastsFronts;

    public static string BreastsOuterSides => Strings.RegionBreastsOuterSides;

    public static string BreastsSides => Strings.RegionBreastsSides;

    public static string Buttocks => Strings.RegionButtocks;

    public static string ButtocksBottom => Strings.RegionButtocksBottom;

    public static string ButtocksTop => Strings.RegionButtocksTop;

    public static string Chest => Strings.RegionChest;

    public static string ChestBack => Strings.RegionChestBack;

    public static string ChestBackClose => Strings.RegionChestBackClose;

    public static string ChestFront => Strings.RegionChestFront;

    public static string ChestHanging => Strings.RegionChestHanging;

    public static string ChestOrBelly => Strings.RegionChestOrBelly;

    public static string Cleft => Strings.RegionCleft;

    public static string Cloth => Strings.RegionCloth;

    public static string Crotch => Strings.RegionCrotch;

    public static string CrotchFront => Strings.RegionCrotchFront;

    public static string Front => Strings.RegionFront;

    public static string FrontHanging => Strings.RegionFrontHanging;

    public static string Genitals => Strings.RegionGenitals;

    public static string HeelsFrameworkHeight => Strings.RegionHeelsFrameworkHeight;

    public static string InnerThighsTop => Strings.RegionInnerThighsTop;

    public static string LeftHeel => Strings.RegionLeftHeel;

    public static string LeftHighThigh => Strings.RegionLeftHighThigh;

    public static string LeftHip => Strings.RegionLeftHip;

    public static string LeftNipple => Strings.RegionLeftNipple;

    public static string LeftOuterThigh => Strings.RegionLeftOuterThigh;

    public static string LeftSide => Strings.RegionLeftSide;

    public static string LeftUpperArm => Strings.RegionLeftUpperArm;

    public static string Navel => Strings.RegionNavel;

    public static string OverTheHead => Strings.RegionOverTheHead;

    public static string Pelvis => Strings.RegionPelvis;

    public static string PelvisBack => Strings.RegionPelvisBack;

    public static string PelvisBelow => Strings.RegionPelvisBelow;

    public static string PelvisFront => Strings.RegionPelvisFront;

    public static string Rear => Strings.RegionRear;

    public static string RearHanging => Strings.RegionRearHanging;

    public static string RightHeel => Strings.RegionRightHeel;

    public static string RightHighThigh => Strings.RegionRightHighThigh;

    public static string RightHip => Strings.RegionRightHip;

    public static string RightNipple => Strings.RegionRightNipple;

    public static string RightOuterThigh => Strings.RegionRightOuterThigh;

    public static string RightSide => Strings.RegionRightSide;

    public static string RightUpperArm => Strings.RegionRightUpperArm;

    public static string Seat => Strings.RegionSeat;

    public static string Shoulders => Strings.RegionShoulders;

    public static string Torso => Strings.RegionTorso;

    public static string UnderTheBreasts => Strings.RegionUnderTheBreasts;

    public static string UnderTheBreastsHanging => Strings.RegionUnderTheBreastsHanging;

    public static string UnderTheLeftFoot => Strings.RegionUnderTheLeftFoot;

    public static string UnderTheRightFoot => Strings.RegionUnderTheRightFoot;

    public static string UpperBack => Strings.RegionUpperBack;

    public static string UpperBackHanging => Strings.RegionUpperBackHanging;

    public static string Waist => Strings.RegionWaist;

    public static string Calf(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftCalf : Strings.RegionRightCalf;

    public static string CalfStocking(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftCalfStocking : Strings.RegionRightCalfStocking;

    public static string HighThigh(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftHighThigh : Strings.RegionRightHighThigh;

    public static string Hip(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftHip : Strings.RegionRightHip;

    public static string InnerThigh(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftInnerThigh : Strings.RegionRightInnerThigh;

    public static string LowThigh(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftLowThigh : Strings.RegionRightLowThigh;

    public static string LowThighStocking(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftLowThighStocking : Strings.RegionRightLowThighStocking;

    public static string MidThigh(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftMidThigh : Strings.RegionRightMidThigh;

    public static string WholeLeg(Leg leg) => leg.Side == BodySide.Left ? Strings.RegionLeftLeg : Strings.RegionRightLeg;

    /// <summary>A ring of rays this many degrees off straight.</summary>
    public static string Degrees(int angle) => Strings.FormatRegionDegrees(angle);

    /// <summary>A ring of rays this many degrees off straight down.</summary>
    public static string DegreesUnder(int angle) => Strings.FormatRegionDegreesUnder(angle);

    public static string BySwingingCloth(string region) => Strings.FormatRegionBySwingingCloth(region);
}
