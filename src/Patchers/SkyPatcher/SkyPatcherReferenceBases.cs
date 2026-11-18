// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>The base objects <c>replaceBaseObject</c> places (reference.cpp:30-62), as record types, the commonest first.</summary>
internal static class SkyPatcherReferenceBases
{
    public static readonly IReadOnlyList<string> Types =
    [
        "Static", "MovableStatic", "Furniture", "Container", "MiscItem", "Activator", "Light", "Flora", "Tree", "Door", "Book", "Armor", "Weapon",
        "Ammunition", "Ingestible", "Ingredient", "Key", "SoulGem", "Scroll", "AlchemicalApparatus", "TalkingActivator", "IdleMarker", "SoundMarker",
        "TextureSet", "StaticCollection",
    ];
}
