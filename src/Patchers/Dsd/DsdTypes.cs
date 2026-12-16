// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Dsd;

/// <summary>The <c>type</c>s DSD 1.4.3 reads (Manager.cpp getTranslationType); any other it skips.</summary>
internal static class DsdTypes
{
    private static readonly Dictionary<string, string> Named = new(StringComparer.Ordinal)
    {
        ["ACTI"] = "Activator",
        ["ALCH"] = "Ingestible",
        ["AMMO"] = "Ammunition",
        ["APPA"] = "AlchemicalApparatus",
        ["ARMO"] = "Armor",
        ["AVIF"] = "ActorValueInformation",
        ["BOOK"] = "Book",
        ["CELL"] = "Cell",
        ["CONT"] = "Container",
        ["CLAS"] = "Class",
        ["DOOR"] = "Door",
        ["ENCH"] = "ObjectEffect",
        ["EXPL"] = "Explosion",
        ["FLOR"] = "Flora",
        ["FURN"] = "Furniture",
        ["HAZD"] = "Hazard",
        ["INGR"] = "Ingredient",
        ["KEYM"] = "Key",
        ["LCTN"] = "Location",
        ["LIGH"] = "Light",
        ["MESG"] = "Message",
        ["MGEF"] = "MagicEffect",
        ["MISC"] = "MiscItem",
        ["PERK"] = "Perk",
        ["PROJ"] = "Projectile",
        ["QUST"] = "Quest",
        ["RACE"] = "Race",
        ["SCRL"] = "Scroll",
        ["SHOU"] = "Shout",
        ["SLGM"] = "SoulGem",
        ["SPEL"] = "Spell",
        ["TACT"] = "TalkingActivator",
        ["TREE"] = "Tree",
        ["WATR"] = "Water",
        ["WEAP"] = "Weapon",
        ["WOOP"] = "WordOfPower",
        ["WRLD"] = "Worldspace",
        ["LSCR"] = "LoadScreen",
        ["NPC_"] = "Npc",
        ["REGN"] = "Region",
        ["DIAL"] = "DialogTopic",
        ["INFO"] = "DialogResponses",
        ["GMST"] = "GameSettingString",
        ["REFR"] = "PlacedObject",
    };

    private static readonly string[] FullNamed =
    [
        "ACTI", "ALCH", "AMMO", "APPA", "ARMO", "AVIF", "BOOK", "CELL", "CONT", "CLAS", "DOOR", "ENCH", "EXPL", "FLOR", "FURN", "HAZD", "INGR", "KEYM", "LCTN",
        "LIGH", "MESG", "MGEF", "MISC", "PERK", "PROJ", "QUST", "RACE", "SCRL", "SHOU", "SLGM", "SPEL", "TACT", "TREE", "WATR", "WEAP", "WOOP", "WRLD",
    ];

    private static readonly string[] Described = ["AMMO", "ARMO", "AVIF", "MESG", "PERK", "RACE", "SCRL", "SHOU", "SPEL", "WEAP"];

    private static readonly Dictionary<string, DsdType> Types = Build().ToDictionary(t => t.Name, StringComparer.Ordinal);

    /// <summary>The type as written; null for one DSD skips.</summary>
    public static DsdType? Of(string name) => Types.GetValueOrDefault(name);

    /// <summary>Every type, by name.</summary>
    public static IReadOnlyDictionary<string, DsdType> All => Types;

    // DSD writes a fixed string that would be empty as a space (Manager.cpp fixedStringChange)
    private static string Fixed(string text) => text.Length == 0 ? " " : text;

    private static IEnumerable<DsdType> Build()
    {
        static DsdType Make(string name, DsdStore store, Func<string, int?, Change?> change, string? kind = null, bool indexed = false, int phase = 1) =>
            new(name, store, kind ?? name, indexed, Named[name[..4]], change, phase);
        foreach (var signature in FullNamed)
        {
            yield return Make($"{signature} FULL", DsdStore.Const, (s, _) => new SetName(s), "FULL");
        }
        yield return Make("LSCR DESC", DsdStore.Const, (s, _) => new SetDescription(Fixed(s)));
        yield return Make("MGEF DNAM", DsdStore.Const, (s, _) => new SetDescription(Fixed(s)));
        yield return Make("NPC_ SHRT", DsdStore.Const, (s, _) => new SetText(RecordText.ShortName, Fixed(s)));
        yield return Make("REGN RDMP", DsdStore.Const, (s, _) => new SetText(RecordText.MapName, Fixed(s)));
        yield return Make("WOOP TNAM", DsdStore.Const, (s, _) => new SetText(RecordText.WordTranslation, Fixed(s)));
        yield return Make("MESG ITXT", DsdStore.Const, (s, i) => i is null ? null : new SetText(RecordText.ButtonText, Fixed(s), i), indexed: true);
        yield return Make("PERK EPF2", DsdStore.Const, (s, i) => i is null ? null : new SetText(RecordText.ChoiceLabel, Fixed(s), i), indexed: true);
        yield return Make("QUST NNAM", DsdStore.Const, (s, i) => i is null ? null : new SetText(RecordText.ObjectiveText, Fixed(s), i), indexed: true);
        yield return Make("PERK EPFD", DsdStore.Const, (s, i) => i is null ? null : new SetText(RecordText.PerkText, Fixed(s), i), indexed: true);
        yield return Make("ACTI RNAM", DsdStore.Const, (s, _) => new SetText(RecordText.ActivateText, Fixed(s)), "RNAM");
        yield return Make("FLOR RNAM", DsdStore.Const, (s, _) => new SetText(RecordText.ActivateText, Fixed(s)), "RNAM");
        yield return Make("REFR FULL", DsdStore.Const, (s, _) => new SetText(RecordText.MarkerName, s));
        yield return Make("GMST DATA", DsdStore.Const, (s, _) => new SetText(RecordText.SettingText, s));
        yield return Make("DIAL FULL", DsdStore.Runtime1, (s, _) => new SetName(s), phase: 2);
        foreach (var signature in Described)
        {
            yield return Make($"{signature} DESC", DsdStore.Runtime1, (s, _) => new SetDescription(s), phase: 2);
        }
        yield return Make("BOOK DESC", DsdStore.Runtime1, (s, _) => new SetText(RecordText.BookText, s), phase: 2);
        yield return Make("NPC_ FULL", DsdStore.Runtime2, (s, _) => new SetName(s), phase: 0);
        yield return Make("BOOK CNAM", DsdStore.Runtime2, (s, _) => new SetDescription(s), phase: 2);
        yield return Make("INFO RNAM", DsdStore.Runtime2, (s, _) => new SetText(RecordText.Prompt, s), phase: 2);
        yield return Make("INFO NAM1", DsdStore.Runtime2, (s, i) => new SetText(RecordText.ResponseText, s, i ?? 0), phase: 2);
        yield return Make("QUST CNAM", DsdStore.Legacy, (_, _) => null, phase: 2);
    }
}
