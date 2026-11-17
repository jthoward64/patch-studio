// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Coverage;

/// <summary>A stretch of the body between two bones, which coverage is checked around.</summary>
public enum BodyRegion
{
    /// <summary>From the pelvis to the base of the spine.</summary>
    Pelvis,
    /// <summary>The lower spine.</summary>
    Waist,
    /// <summary>The middle spine.</summary>
    Belly,
    /// <summary>From the upper spine to the neck: chest, breasts and upper back.</summary>
    Chest,
    /// <summary>The left collarbone, out to the upper arm.</summary>
    LeftShoulder,
    /// <summary>The right collarbone, out to the upper arm.</summary>
    RightShoulder,
    /// <summary>The left upper arm, to the elbow.</summary>
    LeftUpperArm,
    /// <summary>The right upper arm, to the elbow.</summary>
    RightUpperArm,
    /// <summary>The left thigh, to the knee.</summary>
    LeftThigh,
    /// <summary>The right thigh, to the knee.</summary>
    RightThigh,
    /// <summary>The left calf, to the foot.</summary>
    LeftCalf,
    /// <summary>The right calf, to the foot.</summary>
    RightCalf,

    /// <summary>The neck, from its base up to the head bone at the top of it.</summary>
    Neck,

    /// <summary>The left toes: rays start at the toe bone, framed upright, so an elevation of -90 casts straight down; along is ignored.</summary>
    LeftToes,

    /// <summary>The right toes, as <see cref="LeftToes"/>.</summary>
    RightToes,

    /// <summary>The left heel: rays start at the ankle bone, framed upright; along is ignored.</summary>
    LeftHeel,

    /// <summary>The right heel, as <see cref="LeftHeel"/>.</summary>
    RightHeel,

    /// <summary>The left breast, from its root out toward the nipple; only where the skeleton has breast bones.</summary>
    LeftBreast,

    /// <summary>The right breast, from its root out toward the nipple; only where the skeleton has breast bones.</summary>
    RightBreast,

    /// <summary>The male genitals: rays start from each of their base and scrotum bones the skeleton has, or the pelvis without them.</summary>
    Groin,

    /// <summary>The vulva: rays start from each of its bones the skeleton has, or the pelvis without them.</summary>
    Vulva,

    /// <summary>The skin itself: rays start at points spread over the wearer's naked body, the axis at each its outward normal, so an elevation of 90 casts straight out; along is ignored.</summary>
    Skin,

    /// <summary>The skin of both breasts, as <see cref="Skin"/>: where the body weights it to breast bones.</summary>
    BreastSkin,

    /// <summary>The skin of the buttocks, as <see cref="Skin"/>: where the body weights it to butt bones, or the pelvis's skin facing back.</summary>
    ButtSkin,
}
