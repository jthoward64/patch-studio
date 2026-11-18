// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Spid;

/// <summary>A form filter's form with the type that decides what an NPC must have (Cache.h:5-19, LookupNPC.cpp:126-182).</summary>
/// <param name="Type">A record type's name, <see cref="PluginType"/> or <see cref="PerActor"/>.</param>
/// <param name="Form">The form; none for a plugin.</param>
/// <param name="Plugin">The plugin's file name, for <see cref="PluginType"/>.</param>
internal sealed record SpidFilterForm(string Type, FormKey Form, string? Plugin = null)
{
    /// <summary>A plugin defining the NPC or its template.</summary>
    public const string PluginType = "Plugin";

    /// <summary>A placed actor, a location, or a form of a type not found here: decided per actor.</summary>
    public const string PerActor = "PerActor";

    /// <summary>The types SPID matches an NPC by, in the order looked for.</summary>
    public static IReadOnlyList<string> Matched { get; } = ["Faction", "Class", "CombatStyle", "Race", "Outfit", "Npc", "VoiceType", "FormList", "Spell", "Armor", "Perk"];

    /// <summary>The form's type among those SPID matches; a keyword is never matched, a location is per actor, as is a form of no type found.</summary>
    public static SpidFilterForm Classify(FormKey form, IModlistContext modlist)
    {
        if (Matched.FirstOrDefault(t => modlist.IsRecordType(form, t) == true) is { } type)
        {
            return new(type, form);
        }
        return modlist.IsRecordType(form, "Keyword") == true ? new("Keyword", form)
            : modlist.IsRecordType(form, "Location") == true ? new(PerActor, form)
            : Enumerable.Any(KnownOther, t => modlist.IsRecordType(form, t) == true) ? new("Other", form)
            : new(PerActor, form);
    }

    // types an NPC filter may name that SPID never matches
    private static readonly string[] KnownOther = ["Weapon", "Ammunition", "MiscItem", "Book", "Ingestible", "Ingredient", "LeveledItem", "LeveledNpc", "Shout", "Package"];
}
