// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>A folder patching the records it names, or every record when it names none; its actions are not simulated.</summary>
/// <param name="name">The folder.</param>
/// <param name="switchKey">Its switch.</param>
/// <param name="recordType">The record type.</param>
/// <param name="named">The key naming records.</param>
/// <param name="actions">Its action keys in the order it applies them; <c>fullName</c> is its name.</param>
/// <param name="gated">Whether a file named for a plugin needs that plugin.</param>
internal sealed class NamedOrAll(string name, string switchKey, string recordType, string named, IReadOnlyList<string> actions, bool gated) : RobCoFolder
{
    public override string Name => name;

    public override string Switch => switchKey;

    public override IReadOnlyList<string> RecordTypes { get; } = [recordType];

    public override string Filter => named;

    public override bool GatedByPlugin => gated;

    public override IEnumerable<Rule> Read(RobCoLineReader line) =>
        One(
            RuleFilters.All(RuleFilters.Types(RecordTypes), line.ModNames(), line.Listed(Filter) ? line.Named(Filter) : new Negated(new IsDeleted())),
            actions.SelectMany(a => a == "fullName" ? line.Name() : line.UnmodelledActions(a)));

    // object_aimModel.cpp:150-276
    public static NamedOrAll AimModel { get; } = new("aimModel", "iEnableAimModelPatching", "AimModel", "filterByAimModels",
    [
        "aimModelMinConeDegrees", "aimModelMaxConeDegrees", "aimModelConeIncreasePerShot", "aimModelConeDecreasePerSec", "aimModelConeDecreaseDelayMs",
        "aimModelConeSneakMultiplier", "aimModelRecoilArcDeg", "aimModelRecoilArcRotateDeg", "aimModelRecoilDiminishSightsMult",
        "aimModelRecoilDiminishSpringForce", "aimModelRecoilHipMult", "aimModelRecoilMaxDegPerShot", "aimModelRecoilMinDegPerShot",
        "aimModelRecoilShotsForRunaway", "aimModelBaseStability",
    ], true);

    // object_projectile.cpp:114-151
    public static NamedOrAll Projectile { get; } = new("projectile", "iEnableProjectilePatching", "Projectile", "filterByProjectiles",
    [
        "gravity", "speed", "speedMult", "range", "rangeMult", "explosionProximity", "explosionTimer", "muzzleFlashDuration", "fadeOutTime", "force",
        "forceMult", "coneSpread", "collisionRadius", "lifetime", "relaunchInterval", "tracerFrequency", "soundLevel", "explosionType", "light",
        "muzzleFlashLight", "defaultWeaponSource", "vatsProjectile", "collisionLayer", "decalData", "fullName",
    ], false);

    // object_explosion.cpp:104-142
    public static NamedOrAll Explosion { get; } = new("explosion", "iEnableExplosionPatching", "Explosion", "filterByExplosions",
    [
        "projectileSpread", "projectileCount", "force", "forceMult", "damage", "damageToAdd", "damageMult", "innerRadius", "outerRadius",
        "imageSpaceRadius", "verticalOffsetMult", "placedObjectFadeDelay", "soundLevel", "staggerMagnitude", "projectileVectorX", "projectileVectorY",
        "projectileVectorZ", "light", "sound1", "sound2", "impactDataSet", "impactPlacedObject", "spawnProjectile", "fullName",
    ], false);
}
