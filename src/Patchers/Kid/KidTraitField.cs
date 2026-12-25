// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>A traits field as KID's <c>include/Data/Traits.h</c> reads it: tokens split on commas, untrimmed, case-sensitive; the last of each kind wins.</summary>
internal static partial class KidTraitField
{
    /// <summary>A bound at or past this stands in for none, as KID's ranges are closed.</summary>
    public const double Unbounded = 999_999_999;

    // KID's weapon-type trait names, against Mutagen's animation types
    private static readonly Dictionary<string, string> WeaponTypes = new(StringComparer.Ordinal)
    {
        ["HandToHandMelee"] = "HandToHand",
        ["OneHandSword"] = "OneHandSword",
        ["OneHandDagger"] = "OneHandDagger",
        ["OneHandAxe"] = "OneHandAxe",
        ["OneHandMace"] = "OneHandMace",
        ["TwoHandSword"] = "TwoHandSword",
        ["TwoHandAxe"] = "TwoHandAxe",
        ["Bow"] = "Bow",
        ["Staff"] = "Staff",
        ["Crossbow"] = "Crossbow",
    };

    /// <returns>A filter per trait kind; throws for a token KID cannot parse.</returns>
    public static IReadOnlyList<RuleFilter> Read(string field, string recordType)
    {
        if (field.Length == 0 || field.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }
        // an ingredient's whole field is one token (Traits.h IngredientTraits)
        if (recordType == "Ingredient")
        {
            return field switch
            {
                "F" => [new TraitIs(RecordTrait.Food, "true")],
                "-F" => [new TraitIs(RecordTrait.Food, "false")],
                _ => [],
            };
        }
        var kinds = new Dictionary<string, RuleFilter>(StringComparer.Ordinal);
        foreach (var token in field.Split(','))
        {
            if (Token(token, recordType) is { } trait)
            {
                kinds[trait.Kind] = trait.Filter;
            }
        }
        return [.. kinds.Values];
    }

    private static (string Kind, RuleFilter Filter)? Token(string token, string recordType) => (recordType, token) switch
    {
        ("Armor" or "Weapon", "E") => ("E", new TraitIs(RecordTrait.Enchanted, "true")),
        ("Armor" or "Weapon", "-E") => ("E", new TraitIs(RecordTrait.Enchanted, "false")),
        ("Armor" or "Weapon", "T") => ("T", new TraitIs(RecordTrait.Templated, "true")),
        ("Armor" or "Weapon", "-T") => ("T", new TraitIs(RecordTrait.Templated, "false")),
        ("Armor", "HEAVY") => ("type", new TraitIs(RecordTrait.ArmorType, "HeavyArmor")),
        ("Armor", "LIGHT") => ("type", new TraitIs(RecordTrait.ArmorType, "LightArmor")),
        ("Armor", "CLOTHING") => ("type", new TraitIs(RecordTrait.ArmorType, "Clothing")),
        ("Armor", _) when token.Contains("AR(", StringComparison.Ordinal) => Range("AR", token, RecordField.ArmorRating),
        ("Armor" or "Weapon", _) when token.Contains("W(", StringComparison.Ordinal) => Range("W", token, RecordField.Weight),
        ("Armor", _) when token.Length == 0 => throw new FormatException("an empty slot token"),
        ("Armor", _) when token.All(char.IsAsciiDigit) && CNumbers.Stoi(token).Value is { } slot =>
            ("slot", slot is >= BipedSlotFlags.First and <= BipedSlotFlags.Last ? new HasBipedSlot((int)slot) : new FrameworkFilter(KidFramework.Id, "slot", token)),
        ("Weapon" or "Ammunition", _) when token.Contains("D(", StringComparison.Ordinal) => Range("D", token, RecordField.Damage),
        ("Weapon", _) when WeaponTypes.TryGetValue(token, out var animation) => ("animation", new TraitIs(RecordTrait.WeaponAnimation, animation)),
        ("Ammunition", "B") => ("B", new TraitIs(RecordTrait.Bolt, "true")),
        ("Ammunition", "-B") => ("B", new TraitIs(RecordTrait.Bolt, "false")),
        ("Ingestible", "P") => ("P", new TraitIs(RecordTrait.Poison, "true")),
        ("Ingestible", "-P") => ("P", new TraitIs(RecordTrait.Poison, "false")),
        ("Ingestible", "F") => ("F", new TraitIs(RecordTrait.Food, "true")),
        ("Ingestible", "-F") => ("F", new TraitIs(RecordTrait.Food, "false")),
        ("Book", "S") => ("S", new TraitIs(RecordTrait.BookTeaches, "Spell")),
        ("Book", "-S") => ("S", new Negated(new TraitIs(RecordTrait.BookTeaches, "Spell"))),
        ("Book", "AV") => ("AV", new TraitIs(RecordTrait.BookTeaches, "Skill")),
        ("Book", "-AV") => ("AV", new Negated(new TraitIs(RecordTrait.BookTeaches, "Skill"))),
        // only a spell book is held to the skill, through its spell's associated skill, which is not read here
        ("Book", _) when token.All(char.IsAsciiDigit) =>
            CNumbers.Stoi(token).Value is null ? throw new FormatException($"skill {token}") : ("skill", new AnyOf([new Negated(new TraitIs(RecordTrait.BookTeaches, "Spell")), Undecided(token)])),
        ("SoulGem", "BLACK") => ("BLACK", new TraitIs(RecordTrait.HoldsNpcSoul, "true")),
        ("SoulGem", "-BLACK") => ("BLACK", new TraitIs(RecordTrait.HoldsNpcSoul, "false")),
        ("SoulGem", _) when token.Contains("SOUL(", StringComparison.Ordinal) => Single("SOUL", token, RecordTrait.ContainedSoul),
        ("SoulGem", _) => Single("GEM", token, RecordTrait.SoulCapacity),
        ("Spell" or "Scroll" or "ObjectEffect", "H" or "-H") => ("H", Undecided(token)),
        ("Spell" or "Scroll" or "ObjectEffect", _) when token.Length > 0 && token.All(char.IsAsciiDigit) => ("skill", Undecided(token)),
        ("Spell" or "Scroll" or "ObjectEffect", _) when token.Contains("ST(", StringComparison.Ordinal) => Single("ST", token, RecordTrait.SpellType),
        ("Spell" or "Scroll" or "ObjectEffect" or "MagicEffect", _) when token.Contains("D(", StringComparison.Ordinal) => Single("D", token, RecordTrait.Delivery),
        ("Spell" or "Scroll" or "ObjectEffect" or "MagicEffect", _) when token.Contains("CT(", StringComparison.Ordinal) => Single("CT", token, RecordTrait.CastType),
        ("MagicEffect", "H") => ("H", new TraitIs(RecordTrait.Hostile, "true")),
        ("MagicEffect", "-H") => ("H", new TraitIs(RecordTrait.Hostile, "false")),
        ("MagicEffect", "DISPEL") => ("DISPEL", new TraitIs(RecordTrait.DispelWithKeywords, "true")),
        ("MagicEffect", "-DISPEL") => ("DISPEL", new TraitIs(RecordTrait.DispelWithKeywords, "false")),
        ("MagicEffect", _) when token.Contains("R(", StringComparison.Ordinal) => Single("R", token, RecordTrait.ResistValue),
        ("MagicEffect", _) when token.Contains('(', StringComparison.Ordinal) => ("skill", Undecided(token)),
        ("Furniture", _) when token.Contains("BT(", StringComparison.Ordinal) => ("BT", Undecided(token)),
        ("Furniture", _) when token.Contains("US(", StringComparison.Ordinal) => ("US", Undecided(token)),
        ("Furniture", _) when token.Contains("T(", StringComparison.Ordinal) => ("T", Undecided(token)),
        _ => null,
    };

    private static FrameworkFilter Undecided(string token) => new(KidFramework.Id, "traits", token);

    // the first number in the token, as extract_single_value reads it (Traits.h:17-24); none sets nothing, a fraction is not read here
    private static (string Kind, RuleFilter Filter)? Single(string kind, string token, RecordTrait trait)
    {
        var match = FirstNumber().Match(token);
        if (!match.Success)
        {
            return null;
        }
        return int.TryParse(match.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? (kind, new TraitIs(trait, number.ToString(CultureInfo.InvariantCulture)))
            : (kind, Undecided(token));
    }

    // AR(10/50) or AR(10 50), bounds included; one number is exactly that (Ranges.h:19-34); no number leaves the token ignored
    private static (string Kind, RuleFilter Filter)? Range(string kind, string token, RecordField field)
    {
        var match = Numbers().Match(token);
        if (!match.Success || !double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var min))
        {
            return null;
        }
        var max = match.Groups[2].Success && double.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var upper) ? upper : min;
        return (kind, new InRange(field, min <= -Unbounded ? null : min, max >= Unbounded ? null : max));
    }

    [GeneratedRegex(@"^[^-+.\d]*([-+]?\d*\.?\d+)(?:[^-+.\d]+([-+]?\d*\.?\d+))?")]
    private static partial Regex Numbers();

    [GeneratedRegex(@"[-+]?\d*\.?\d+")]
    private static partial Regex FirstNumber();
}
