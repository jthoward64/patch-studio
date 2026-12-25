// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kid;

/// <summary>The actor value and archetype names an exact entry is also read as, in exact case (include/Cache.h:10-236, BaseFilters.h SetStringData).</summary>
internal static class KidEffectNames
{
    // the types whose skill or effect KID compares (ItemData.cpp:281-337)
    private static readonly HashSet<string> WithActorValues = ["Weapon", "Book", "MagicEffect", "Ingestible", "Ingredient", "Scroll", "Spell", "ObjectEffect"];
    private static readonly HashSet<string> WithArchetypes = ["MagicEffect", "Ingestible", "Ingredient", "Scroll", "Spell", "ObjectEffect"];

    private static readonly HashSet<string> ActorValues =
    [
        "Aggression", "Confidence", "Energy", "Morality", "Mood", "Assistance", "OneHanded", "TwoHanded", "Marksman", "Block", "Smithing",
        "HeavyArmor", "LightArmor", "Pickpocket", "Lockpicking", "Sneak", "Alchemy", "Speechcraft", "Alteration", "Conjuration",
        "Destruction", "Illusion", "Restoration", "Enchanting", "Health", "Magicka", "Stamina", "HealRate", "MagickaRate", "StaminaRate",
        "SpeedMult", "InventoryWeight", "CarryWeight", "CritChance", "MeleeDamage", "UnarmedDamage", "Mass", "VoicePoints", "VoiceRate",
        "DamageResist", "PoisonResist", "FireResist", "ElectricResist", "FrostResist", "MagicResist", "DiseaseResist",
        "PerceptionCondition", "EnduranceCondition", "LeftAttackCondition", "RightAttackCondition", "LeftMobilityCondition",
        "RightMobilityCondition", "BrainCondition", "Paralysis", "Invisibility", "NightEye", "DetectLifeRange", "WaterBreathing",
        "WaterWalking", "IgnoreCrippledLimbs", "Fame", "Infamy", "JumpingBonus", "WardPower", "RightItemCharge", "ArmorPerks",
        "ShieldPerks", "WardDeflection", "Variable01", "Variable02", "Variable03", "Variable04", "Variable05", "Variable06", "Variable07",
        "Variable08", "Variable09", "Variable10", "BowSpeedBonus", "FavorActive", "FavorsPerDay", "FavorsPerDayTimer", "LeftItemCharge",
        "AbsorbChance", "Blindness", "WeaponSpeedMult", "ShoutRecoveryMult", "BowStaggerBonus", "Telekinesis", "FavorPointsBonus",
        "LastBribedIntimidated", "LastFlattered", "MovementNoiseMult", "BypassVendorStolenCheck", "BypassVendorKeywordCheck",
        "WaitingForPlayer", "OneHandedMod", "TwoHandedMod", "MarksmanMod", "BlockMod", "SmithingMod", "HeavyArmorMod", "LightArmorMod",
        "PickPocketMod", "LockpickingMod", "SneakMod", "AlchemyMod", "SpeechcraftMod", "AlterationMod", "ConjurationMod", "DestructionMod",
        "IllusionMod", "RestorationMod", "EnchantingMod", "OneHandedSkillAdvance", "TwoHandedSkillAdvance", "MarksmanSkillAdvance",
        "BlockSkillAdvance", "SmithingSkillAdvance", "HeavyArmorSkillAdvance", "LightArmorSkillAdvance", "PickPocketSkillAdvance",
        "LockpickingSkillAdvance", "SneakSkillAdvance", "AlchemySkillAdvance", "SpeechcraftSkillAdvance", "AlterationSkillAdvance",
        "ConjurationSkillAdvance", "DestructionSkillAdvance", "IllusionSkillAdvance", "RestorationSkillAdvance", "EnchantingSkillAdvance",
        "LeftWeaponSpeedMult", "DragonSouls", "CombatHealthRegenMult", "OneHandedPowerMod", "TwoHandedPowerMod", "MarksmanPowerMod",
        "BlockPowerMod", "SmithingPowerMod", "HeavyArmorPowerMod", "LightArmorPowerMod", "PickPocketPowerMod", "LockpickingPowerMod",
        "SneakPowerMod", "AlchemyPowerMod", "SpeechcraftPowerMod", "AlterationPowerMod", "ConjurationPowerMod", "DestructionPowerMod",
        "IllusionPowerMod", "RestorationPowerMod", "EnchantingPowerMod", "DragonRend", "AttackDamageMult", "HealRateMult",
        "MagickaRateMult", "StaminaRateMult", "WerewolfPerks", "VampirePerks", "GrabActorOffset", "Grabbed", "DEPRECATED05",
        "ReflectDamage",
    ];

    private static readonly HashSet<string> Archetypes =
    [
        "None", "ValueMod", "Script", "Dispel", "CureDisease", "Absorb", "DualValueMod", "Calm", "Demoralize", "Frenzy", "Disarm",
        "CommandSummoned", "Invisibility", "Light", "Darkness", "NightEye", "Lock", "Open", "BoundWeapon", "SummonCreature", "DetectLife",
        "Telekinesis", "Paralysis", "Reanimate", "SoulTrap", "TurnUndead", "Guide", "WerewolfFeed", "CureParalysis", "CureAddiction",
        "CurePoison", "Concussion", "ValueAndParts", "AccumulateMagnitude", "Stagger", "PeakValueMod", "Cloak", "Werewolf", "SlowTime",
        "Rally", "EnhanceWeapon", "SpawnHazard", "Etherealize", "Banish", "SpawnScriptedRef", "Disguise", "GrabActor", "VampireLord",
    ];

    /// <summary>The entry as the value or archetype of the record's effect, left undecided; null when it names none KID compares for the type.</summary>
    public static RuleFilter? Read(string text, string recordType)
    {
        // a name that is both is read as the actor value
        if (ActorValues.Contains(text))
        {
            return WithActorValues.Contains(recordType) ? new FrameworkFilter(KidFramework.Id, "actorValue", text) : null;
        }
        return Archetypes.Contains(text) && WithArchetypes.Contains(recordType) ? new FrameworkFilter(KidFramework.Id, "archetype", text) : null;
    }
}
