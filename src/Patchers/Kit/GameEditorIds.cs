// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A form looked up by editor ID as <c>TESForm::LookupByEditorID</c> finds it in the game's editor ID map.</summary>
/// <remarks>
/// Each record registers its editor ID as it loads and the map keeps the first form (po3 Tweaks Cache.h:26-41, an emplace), so a name an
/// override dropped still finds its form, and of two forms sharing a name the earlier wins. That the types the game keeps itself, and
/// Fallout 4's, behave the same is not verified.
/// </remarks>
public sealed class GameEditorIds(IModlistContext modlist)
{
    // the classes overriding SetFormEditorID in CommonLibSSE (include/RE), keyword aside, which has FindKeyword
    private static readonly string[] SkyrimKept =
    [
        "HeadPart", "MusicType", "SoundDescriptor", "VoiceType", "GlobalShort", "GlobalInt", "GlobalFloat", "ImageSpaceAdapter",
        "AnimatedObject", "IdleAnimation", "SoundMarker", "Race",
    ];

    // the forms Tweaks' Load EditorIDs registers (CacheEditorIDs.cpp), by Mutagen's names; placed references and runtime forms aside
    private static readonly string[] SkyrimTweaked =
    [
        "TextureSet", "Class", "Faction", "Eyes", "SoundMarker", "AcousticSpace", "MagicEffect", "LandscapeTexture", "ObjectEffect", "Spell",
        "Scroll", "Activator", "TalkingActivator", "Armor", "Book", "Container", "Door", "Ingredient", "Light", "MiscItem",
        "AlchemicalApparatus", "Static", "MoveableStatic", "Grass", "Tree", "Flora", "Furniture", "Weapon", "Ammunition",
        "Npc", "LeveledNpc", "Key", "Ingestible", "IdleMarker", "ConstructibleObject", "Projectile", "Hazard", "SoulGem", "LeveledItem",
        "Weather", "Climate", "ShaderParticleGeometry", "VisualEffect", "Region", "Package", "CombatStyle", "LoadScreen", "LeveledSpell",
        "Water", "EffectShader", "Explosion", "Debris", "ImageSpace", "FormList", "Perk", "BodyPartData", "AddonNode",
        "ActorValueInformation", "CameraShot", "CameraPath", "MaterialType", "Impact", "ImpactDataSet", "ArmorAddon", "EncounterZone",
        "Location", "Message", "LightingTemplate", "Footstep", "FootstepSet", "DialogBranch", "MusicTrack", "WordOfPower", "Shout",
        "EquipType", "Relationship", "AssociationType", "Outfit", "ArtObject", "MaterialObject", "MovementType", "SoundDescriptor",
        "DualCastData", "SoundCategory", "SoundOutputModel", "CollisionLayer", "ColorRecord", "ReverbParameters", "LensFlare",
        "VolumetricLighting",
    ];

    private static readonly ConditionalWeakTable<IModlistContext, GameEditorIds> Shared = [];

    private readonly Lazy<IReadOnlyList<string>?> _registered = new(() => Registered(modlist));

    /// <summary>The one lookup for a modlist, so Tweaks' settings are read once.</summary>
    public static GameEditorIds For(IModlistContext modlist) => Shared.GetValue(modlist, m => new GameEditorIds(m));

    /// <summary>The record types Skyrim's map holds: those the game keeps, and with Tweaks loading them, those it adds.</summary>
    public static IReadOnlyList<string> SkyrimTypes(bool tweaks) => tweaks ? [.. SkyrimKept.Union(SkyrimTweaked)] : SkyrimKept;

    /// <summary>The form the game finds by this editor ID; null when the map holds none.</summary>
    public FormKey? Find(string editorId)
    {
        var named = modlist.FormsNamed(editorId);
        if (named.Count == 0)
        {
            return null;
        }
        return _registered.Value is { } types
            ? named.Cast<FormKey?>().FirstOrDefault(f => types.Any(t => modlist.IsRecordType(f!.Value, t) == true))
            : named[0];
    }

    private static IReadOnlyList<string>? Registered(IModlistContext modlist) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim ? SkyrimTypes(Po3Tweaks.LoadsEditorIds(modlist)) : null;
}
