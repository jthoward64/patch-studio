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

    // types whose trait class this reproduction does not decide (Traits.h:630-657)
    private static readonly HashSet<string> Undecided = ["MagicEffect", "Ingestible", "Ingredient", "Book", "SoulGem", "Spell", "Scroll", "ObjectEffect", "Furniture"];

    /// <returns>A filter per trait kind; throws for a token KID cannot parse.</returns>
    public static IReadOnlyList<RuleFilter> Read(string field, string recordType)
    {
        if (field.Length == 0 || field.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }
        if (Undecided.Contains(recordType))
        {
            return [new FrameworkFilter(KidRules.Framework, "traits", field)];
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
            ("slot", slot is >= BipedSlotFlags.First and <= BipedSlotFlags.Last ? new HasBipedSlot((int)slot) : new FrameworkFilter(KidRules.Framework, "slot", token)),
        ("Weapon" or "Ammunition", _) when token.Contains("D(", StringComparison.Ordinal) => Range("D", token, RecordField.Damage),
        ("Weapon", _) when WeaponTypes.TryGetValue(token, out var animation) => ("animation", new TraitIs(RecordTrait.WeaponAnimation, animation)),
        ("Ammunition", "B") => ("B", new TraitIs(RecordTrait.Bolt, "true")),
        ("Ammunition", "-B") => ("B", new TraitIs(RecordTrait.Bolt, "false")),
        _ => null,
    };

    // AR(10/50) or AR(10 50), bounds included; one number is exactly that (Ranges.h:19-34); no number leaves the token ignored
    private static (string Kind, RuleFilter Filter)? Range(string kind, string token, RecordField field)
    {
        var match = Numbers().Match(token);
        if (!match.Success || !double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var min))
        {
            return null;
        }
        var max = match.Groups[2].Success && double.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var upper) ? upper : min;
        return (kind, new InRange(field, min, max));
    }

    [GeneratedRegex(@"^[^-+.\d]*([-+]?\d*\.?\d+)(?:[^-+.\d]+([-+]?\d*\.?\d+))?")]
    private static partial Regex Numbers();
}
