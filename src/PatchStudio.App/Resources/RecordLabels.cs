// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Resources;

/// <summary>What the user sees for the parts of a record that changes touch.</summary>
internal static class RecordLabels
{
    public static string Field(RecordField value) => value switch
    {
        RecordField.Weight => Strings.EditWeight,
        RecordField.Value => Strings.EditValue,
        RecordField.ArmorRating => Strings.EditArmorRating,
        RecordField.Damage => Strings.EditDamage,
        RecordField.Speed => Strings.EditSpeed,
        RecordField.Reach => Strings.EditReach,
        RecordField.CritDamage => Strings.EditCritDamage,
        RecordField.Stagger => Strings.EditStagger,
        RecordField.RangeMin => Strings.EditRangeMin,
        RecordField.RangeMax => Strings.EditRangeMax,
        RecordField.ActionPointCost => Strings.EditActionPointCost,
        RecordField.CritChanceMult => Strings.EditCritChanceMult,
        RecordField.CritDamageMult => Strings.EditCritDamageMult,
        RecordField.BashDamage => Strings.EditBashDamage,
        RecordField.WaterHeight => Strings.EditWaterHeight,
        RecordField.GlobalValue => Strings.EditGlobalValue,
        RecordField.Level => Strings.EditLevel,
        RecordField.PositionX => Strings.EditPositionX,
        RecordField.PositionY => Strings.EditPositionY,
        RecordField.PositionZ => Strings.EditPositionZ,
        RecordField.RotationX => Strings.EditRotationX,
        RecordField.RotationY => Strings.EditRotationY,
        RecordField.RotationZ => Strings.EditRotationZ,
        RecordField.Scale => Strings.EditScale,
        RecordField.Height => Strings.EditHeight,
        RecordField.ChanceNone => Strings.EditChanceNone,
        RecordField.MaxCount => Strings.EditMaxCount,
        RecordField.BaseCost => Strings.EditBaseCost,
        RecordField.ChargeTime => Strings.EditChargeTime,
        RecordField.EnchantmentAmount => Strings.EditEnchantmentAmount,
        RecordField.CalcLevelMin => Strings.EditCalcLevelMin,
        RecordField.CalcLevelMax => Strings.EditCalcLevelMax,
        RecordField.LevelMult => Strings.EditLevelMult,
        RecordField.XpValueOffset => Strings.EditXpValueOffset,
        RecordField.ProjectileSpeed => Strings.EditProjectileSpeed,
        RecordField.ProjectileRange => Strings.EditProjectileRange,
        RecordField.Gravity => Strings.EditGravity,
        RecordField.Mass => Strings.EditMass,
        RecordField.CarryWeight => Strings.EditCarryWeight,
        RecordField.StartingHealth => Strings.EditStartingHealth,
        RecordField.StartingStamina => Strings.EditStartingStamina,
        RecordField.StartingMagicka => Strings.EditStartingMagicka,
        RecordField.HealthRegen => Strings.EditHealthRegen,
        RecordField.StaminaRegen => Strings.EditStaminaRegen,
        RecordField.MagickaRegen => Strings.EditMagickaRegen,
        RecordField.UnarmedDamage => Strings.EditUnarmedDamage,
        RecordField.UnarmedReach => Strings.EditUnarmedReach,
        RecordField.MaleHeight => Strings.EditMaleHeight,
        RecordField.FemaleHeight => Strings.EditFemaleHeight,
        RecordField.MaleWeight => Strings.EditMaleWeight,
        RecordField.FemaleWeight => Strings.EditFemaleWeight,
        RecordField.AccelerationRate => Strings.EditAccelerationRate,
        RecordField.DecelerationRate => Strings.EditDecelerationRate,
        RecordField.AngularAccelerationRate => Strings.EditAngularAccelerationRate,
        RecordField.AimAngleTolerance => Strings.EditAimAngleTolerance,
        RecordField.CreatedObjectCount => Strings.EditCreatedObjectCount,
        RecordField.HeelHeight => Strings.EditHeelHeight,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static string Text(RecordText text, int? index) => text switch
    {
        RecordText.ActivateText => Strings.TextActivate,
        RecordText.ShortName => Strings.TextShortName,
        RecordText.WordTranslation => Strings.TextWordTranslation,
        RecordText.MapName => Strings.TextMapName,
        RecordText.BookText => Strings.TextBook,
        RecordText.ButtonText => Formats.Format(Formats.TextButton, index),
        RecordText.ChoiceLabel => Formats.Format(Formats.TextChoiceLabel, index),
        RecordText.PerkText => Formats.Format(Formats.TextPerkEntry, index),
        RecordText.ObjectiveText => Formats.Format(Formats.TextObjective, index),
        RecordText.ResponseText => Formats.Format(Formats.TextResponse, index),
        RecordText.Prompt => Strings.TextPrompt,
        RecordText.MarkerName => Strings.TextMarkerName,
        RecordText.SettingText => Strings.TextSetting,
        _ => text.ToString(),
    };

    public static string Stat(NpcStat stat) => stat switch
    {
        NpcStat.Scale => Strings.EditScale,
        NpcStat.Health => Strings.StatHealth,
        NpcStat.RangedDamage => Strings.StatRangedDamage,
        NpcStat.SpeedMult => Strings.StatSpeedMult,
        NpcStat.UnarmedDamage => Strings.EditUnarmedDamage,
        NpcStat.DamageResist => Strings.StatDamageResist,
        NpcStat.ElectricResist => Strings.StatElectricResist,
        NpcStat.EnergyResist => Strings.StatEnergyResist,
        NpcStat.FireResist => Strings.StatFireResist,
        NpcStat.FrostResist => Strings.StatFrostResist,
        NpcStat.PoisonResist => Strings.StatPoisonResist,
        NpcStat.RadResist => Strings.StatRadResist,
        _ => stat.ToString(),
    };

    public static string Link(RecordLink value) => value switch
    {
        RecordLink.Location => Strings.EditLocation,
        RecordLink.ParentLocation => Strings.EditParentLocation,
        RecordLink.Ammo => Strings.EditAmmo,
        RecordLink.LightingTemplate => Strings.EditLightingTemplate,
        RecordLink.ImageSpace => Strings.EditImageSpace,
        RecordLink.Music => Strings.EditMusic,
        RecordLink.AcousticSpace => Strings.EditAcousticSpace,
        RecordLink.EncounterZone => Strings.EditEncounterZone,
        RecordLink.SkyRegion => Strings.EditSkyRegion,
        RecordLink.AttachPoint => Strings.EditAttachPoint,
        RecordLink.InstanceNamingRule => Strings.EditInstanceNamingRule,
        RecordLink.WorkbenchKeyword => Strings.EditWorkbenchKeyword,
        RecordLink.CreatedObject => Strings.EditCreatedObject,
        RecordLink.NpcAmmoList => Strings.EditNpcAmmoList,
        RecordLink.BaseObject => Strings.EditBaseObject,
        RecordLink.Race => Strings.EditRace,
        RecordLink.Class => Strings.EditClass,
        RecordLink.CombatStyle => Strings.EditCombatStyle,
        RecordLink.DefaultOutfit => Strings.EditDefaultOutfit,
        RecordLink.SleepOutfit => Strings.EditSleepOutfit,
        RecordLink.VoiceType => Strings.EditVoiceType,
        RecordLink.Skin => Strings.EditSkin,
        RecordLink.Template => Strings.EditTemplate,
        RecordLink.ParentWorldspace => Strings.EditParentWorldspace,
        RecordLink.ChanceGlobal => Strings.EditChanceGlobal,
        RecordLink.Projectile => Strings.EditProjectile,
        RecordLink.DeathItem => Strings.EditDeathItem,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    /// <returns>The trait's name; a trait not shown on its own as is.</returns>
    public static string Trait(RecordTrait value) => value switch
    {
        RecordTrait.ArmorType => Strings.PreviewRecordArmorType,
        RecordTrait.WeaponAnimation => Strings.PreviewRecordWeaponType,
        _ => value.ToString(),
    };

    public static string Flag(RecordFlagKind value) => value switch
    {
        RecordFlagKind.HasWater => Strings.FlagHasWater,
        RecordFlagKind.CantTravelFromHere => Strings.FlagCantTravelFromHere,
        RecordFlagKind.NoLodWater => Strings.FlagNoLodWater,
        RecordFlagKind.PublicArea => Strings.FlagPublicArea,
        RecordFlagKind.HandChanged => Strings.FlagHandChanged,
        RecordFlagKind.ShowSky => Strings.FlagShowSky,
        RecordFlagKind.UseSkyLighting => Strings.FlagUseSkyLighting,
        RecordFlagKind.HiddenFromInteriorCellList => Strings.FlagHiddenFromInteriorCellList,
        RecordFlagKind.SunlightShadows => Strings.FlagSunlightShadows,
        RecordFlagKind.DistantLodOnly => Strings.FlagDistantLodOnly,
        RecordFlagKind.PlayerFollowersCannotTravelHere => Strings.FlagPlayerFollowersCannotTravelHere,
        RecordFlagKind.InitiallyDisabled => Strings.FlagInitiallyDisabled,
        RecordFlagKind.CalculateFromAllLevels => Strings.FlagCalculateFromAllLevels,
        RecordFlagKind.CalculateForEachItem => Strings.FlagCalculateForEachItem,
        RecordFlagKind.UseAll => Strings.FlagUseAll,
        RecordFlagKind.SpecialLoot => Strings.FlagSpecialLoot,
        RecordFlagKind.AutoCalcStats => Strings.FlagAutoCalcStats,
        RecordFlagKind.PcLevelMult => Strings.FlagPcLevelMult,
        RecordFlagKind.Essential => Strings.FlagEssential,
        RecordFlagKind.Protected => Strings.FlagProtected,
        RecordFlagKind.IsCharGenFacePreset => Strings.FlagIsCharGenFacePreset,
        RecordFlagKind.Respawn => Strings.FlagRespawn,
        RecordFlagKind.Unique => Strings.FlagUnique,
        RecordFlagKind.DoesntAffectStealthMeter => Strings.FlagDoesntAffectStealthMeter,
        RecordFlagKind.UseTemplate => Strings.FlagUseTemplate,
        RecordFlagKind.Summonable => Strings.FlagSummonable,
        RecordFlagKind.DoesNotBleed => Strings.FlagDoesNotBleed,
        RecordFlagKind.BleedoutOverride => Strings.FlagBleedoutOverride,
        RecordFlagKind.OppositeGenderAnims => Strings.FlagOppositeGenderAnims,
        RecordFlagKind.Female => Strings.FlagFemale,
        RecordFlagKind.TemplateTraits => Strings.FlagTemplateTraits,
        RecordFlagKind.SimpleActor => Strings.FlagSimpleActor,
        RecordFlagKind.LoopedScript => Strings.FlagLoopedScript,
        RecordFlagKind.LoopedAudio => Strings.FlagLoopedAudio,
        RecordFlagKind.IsGhost => Strings.FlagIsGhost,
        RecordFlagKind.Invulnerable => Strings.FlagInvulnerable,
        RecordFlagKind.Hostile => Strings.FlagHostile,
        RecordFlagKind.Recover => Strings.FlagRecover,
        RecordFlagKind.Detrimental => Strings.FlagDetrimental,
        RecordFlagKind.SnapToNavmesh => Strings.FlagSnapToNavmesh,
        RecordFlagKind.NoHitEvent => Strings.FlagNoHitEvent,
        RecordFlagKind.DispelWithKeywords => Strings.FlagDispelWithKeywords,
        RecordFlagKind.NoDuration => Strings.FlagNoDuration,
        RecordFlagKind.NoMagnitude => Strings.FlagNoMagnitude,
        RecordFlagKind.NoArea => Strings.FlagNoArea,
        RecordFlagKind.FXPersist => Strings.FlagFXPersist,
        RecordFlagKind.GoryVisuals => Strings.FlagGoryVisuals,
        RecordFlagKind.HideInUI => Strings.FlagHideInUI,
        RecordFlagKind.NoRecast => Strings.FlagNoRecast,
        RecordFlagKind.PowerAffectsMagnitude => Strings.FlagPowerAffectsMagnitude,
        RecordFlagKind.PowerAffectsDuration => Strings.FlagPowerAffectsDuration,
        RecordFlagKind.Painless => Strings.FlagPainless,
        RecordFlagKind.NoHitEffect => Strings.FlagNoHitEffect,
        RecordFlagKind.NoDeathDispel => Strings.FlagNoDeathDispel,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static string List(RecordList value) => value switch
    {
        RecordList.Factions => Strings.ListFactions,
        RecordList.Spells => Strings.ListSpells,
        RecordList.Perks => Strings.ListPerks,
        RecordList.Packages => Strings.ListPackages,
        RecordList.Regions => Strings.ListRegions,
        RecordList.Categories => Strings.ListCategories,
        RecordList.Effects => Strings.ListEffects,
        RecordList.ArmorAddons => Strings.ListArmorAddons,
        RecordList.Races => Strings.ListRaces,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static string PropertyFunction(ObjectModFunction function) => function switch
    {
        ObjectModFunction.Add => Strings.EditPropertyAdd,
        ObjectModFunction.MultAndAdd => Strings.EditPropertyMultAndAdd,
        ObjectModFunction.Remove => Strings.EditPropertyRemove,
        ObjectModFunction.And => Strings.EditPropertyAnd,
        ObjectModFunction.Or => Strings.EditPropertyOr,
        _ => Strings.EditPropertySet,
    };

    /// <param name="property">The property.</param>
    /// <param name="formName">A form's name, for a property whose value is one.</param>
    public static string PropertyValue(ObjectModProperty property, Func<FormKey, string> formName)
    {
        string Form() => property.Form is { } form ? formName(form) : Strings.EditLinkNone;
        return property switch
        {
            { Type: ObjectModValueType.Bool } => property.Value != 0 ? Strings.EditPropertyTrue : Strings.EditPropertyFalse,
            { Type: ObjectModValueType.FormInt } => Form(),
            { Type: ObjectModValueType.FormFloat } => Punctuation.List(Form(), Number(property.Value)),
            { Function: ObjectModFunction.MultAndAdd } => Formats.Format(Formats.EditPropertyMultAndAddValue, Number(property.Value), Number(property.Value2)),
            _ => Number(property.Value),
        };
    }

    // plugins store floats, so seven digits leave out their rounding noise
    public static string Number(double value) => value.ToString("G7", CultureInfo.CurrentCulture);
}
