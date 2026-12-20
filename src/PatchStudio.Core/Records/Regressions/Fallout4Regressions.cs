// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Activator = Mutagen.Bethesda.Fallout4.Activator;
using Mutagen.Bethesda.Plugins.Records;
using static PatchStudio.Core.Records.Regressions.TagGroups;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>Fallout 4's record fields by Wrye Bash's import groups (6b34d6b <c>game/fallout4/__init__.py</c> and the mergers in
/// <c>patcher/patchers/mergers.py</c>), less leveled lists, inventories and NPC faces, which other checks cover; object mods, whose Mutagen classes are
/// abstract, are left out.</summary>
internal static class Fallout4Regressions
{
    public static IReadOnlyList<RegressionKind> Kinds(Func<IMajorRecordGetter, bool> partial) => TagGroups.Kinds(partial,
    [
        .. Each("Names", ["Name"], typeof(ActionRecord), typeof(Activator), typeof(Ingestible), typeof(Ammunition), typeof(Armor), typeof(ActorValueInformation),
            typeof(Book), typeof(Class), typeof(ColorRecord), typeof(Component), typeof(Container), typeof(Door), typeof(ObjectEffect), typeof(Explosion),
            typeof(Faction), typeof(Flora), typeof(FormList), typeof(Furniture), typeof(Hazard), typeof(HeadPart), typeof(Ingredient), typeof(Key), typeof(Keyword),
            typeof(Light), typeof(Message), typeof(MagicEffect), typeof(MiscItem), typeof(MovableStatic), typeof(Holotape), typeof(Npc), typeof(Perk),
            typeof(Projectile), typeof(StaticCollection), typeof(SoundCategory), typeof(Spell), typeof(Static)),
        .. Each("Keywords", ["Keywords"], typeof(Activator), typeof(Ingestible), typeof(Ammunition), typeof(Armor), typeof(ArtObject), typeof(Book), typeof(Container),
            typeof(Door), typeof(Flora), typeof(Furniture), typeof(IdleMarker), typeof(Ingredient), typeof(Key), typeof(Location), typeof(Light), typeof(MagicEffect),
            typeof(MiscItem), typeof(MovableStatic), typeof(Npc), typeof(Spell)).Select(e => e with { Lists = true }),
        .. Each("ObjectBounds", ["ObjectBounds"], typeof(Activator), typeof(AddonNode), typeof(Ingestible), typeof(Ammunition), typeof(Armor), typeof(ArtObject),
            typeof(AcousticSpace), typeof(BendableSpline), typeof(Book), typeof(Component), typeof(Container), typeof(Door), typeof(ObjectEffect), typeof(Explosion),
            typeof(Flora), typeof(Furniture), typeof(Grass), typeof(Hazard), typeof(IdleMarker), typeof(Ingredient), typeof(Key), typeof(Light), typeof(LeveledItem),
            typeof(LeveledNpc), typeof(MiscItem), typeof(MovableStatic), typeof(Holotape), typeof(Npc), typeof(PackIn), typeof(Projectile), typeof(StaticCollection),
            typeof(SoundMarker), typeof(Spell), typeof(Static)),
        .. Each("Destructible", ["Destructible"], typeof(Activator), typeof(Ingestible), typeof(Ammunition), typeof(Armor), typeof(Book), typeof(Container),
            typeof(Door), typeof(Flora), typeof(Furniture), typeof(Ingredient), typeof(Key), typeof(Light), typeof(MiscItem), typeof(MovableStatic), typeof(Npc),
            typeof(Projectile)),
        .. Each("Enchantments", ["ObjectEffect"], typeof(Armor), typeof(Explosion)),
        One("EnchantmentStats", typeof(ObjectEffect), "EnchantmentCost", "Flags", "CastType", "EnchantmentAmount", "TargetType", "EnchantType", "ChargeTime",
            "BaseEnchantment", "WornRestrictions"),
        One("EffectStats", typeof(MagicEffect), "Flags", "BaseCost", "TaperWeight", "MinimumSkillLevel", "SpellmakingArea", "SpellmakingCastingTime", "TaperCurve",
            "TaperDuration", "SecondActorValueWeight", "Archetype", "CastType", "TargetType", "SkillUsageMultiplier", "ScriptEffectAIScore",
            "ScriptEffectAIDelayTime", "ResistValue", "SecondActorValue", "EquipAbility", "PerkToApply"),
        One("Actors.ACBS", typeof(Npc), "Flags", "XpValueOffset", "Level", "CalcMinLevel", "CalcMaxLevel", "DispositionBase", "BleedoutOverride"),
        One("Actors.AIData", typeof(Npc), "Aggression", "Confidence", "EnergyLevel", "Responsibility", "Mood", "Assistance", "AggroRadiusBehaviorEnabled",
            "AggroRadiusWarn", "AggroRadiusWarnOrAttack", "AggroRadiusAttack", "NoSlowApproach"),
        One("Actors.Stats", typeof(Npc), "Properties"),
        One("Actors.CombatStyle", typeof(Npc), "CombatStyle"),
        One("Actors.DeathItem", typeof(Npc), "DeathItem"),
        One("Actors.Voice", typeof(Npc), "Voice"),
        One("NPC.AIPackageOverrides", typeof(Npc), "SpectatorOverridePackageList", "ObserveDeadBodyOverridePackageList", "GuardWarnOverridePackageList",
            "CombatOverridePackageList"),
        One("NPC.AttackRace", typeof(Npc), "AttackRace"),
        One("NPC.Class", typeof(Npc), "Class"),
        One("NPC.CrimeFaction", typeof(Npc), "CrimeFaction"),
        One("NPC.DefaultOutfit", typeof(Npc), "DefaultOutfit"),
        One("NPC.Race", typeof(Npc), "Race"),
        .. SkyrimRegressions.Mergers(typeof(Npc), typeof(Outfit), typeof(Faction)),
    ]);
}
