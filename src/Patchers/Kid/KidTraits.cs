// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kid;

/// <summary>KID's trait tokens for armor and weapons, as <c>include/Data/Traits.h</c> defines them.</summary>
internal static partial class KidTraits
{
    // KID's weapon-type trait names, against Mutagen's animation types
    private static readonly Dictionary<string, WeaponAnimationType> WeaponTypes = new(StringComparer.Ordinal)
    {
        ["HandToHandMelee"] = WeaponAnimationType.HandToHand,
        ["OneHandSword"] = WeaponAnimationType.OneHandSword,
        ["OneHandDagger"] = WeaponAnimationType.OneHandDagger,
        ["OneHandAxe"] = WeaponAnimationType.OneHandAxe,
        ["OneHandMace"] = WeaponAnimationType.OneHandMace,
        ["TwoHandSword"] = WeaponAnimationType.TwoHandSword,
        ["TwoHandAxe"] = WeaponAnimationType.TwoHandAxe,
        ["Bow"] = WeaponAnimationType.Bow,
        ["Staff"] = WeaponAnimationType.Staff,
        ["Crossbow"] = WeaponAnimationType.Crossbow,
    };

    /// <summary>A check per token; null when a token is one this reproduction does not know.</summary>
    /// <remarks>What an Edit can change is read from the record as handed, the rest from the winning record.</remarks>
    public static Func<IRecordContext, bool>? Parse(string type, IReadOnlyList<string> tokens)
    {
        var checks = new List<Func<IRecordContext, bool>>();
        foreach (var token in tokens)
        {
            var check = type switch
            {
                "Armor" => Armor(token),
                "Weapon" => Weapon(token),
                _ => null,
            };
            if (check is null)
            {
                return null;
            }
            checks.Add(check);
        }
        return record => checks.All(c => c(record));
    }

    private static Func<IRecordContext, bool>? Armor(string token) => token switch
    {
        "E" => r => r.Record is IArmorGetter { ObjectEffect.IsNull: false },
        "-E" => r => r.Record is IArmorGetter { ObjectEffect.IsNull: true },
        "T" => r => r.Record is IArmorGetter { TemplateArmor.IsNull: false },
        "-T" => r => r.Record is IArmorGetter { TemplateArmor.IsNull: true },
        "HEAVY" => r => (r.Record as IArmorGetter)?.BodyTemplate?.ArmorType == ArmorType.HeavyArmor,
        "LIGHT" => r => (r.Record as IArmorGetter)?.BodyTemplate?.ArmorType == ArmorType.LightArmor,
        "CLOTHING" => r => (r.Record as IArmorGetter)?.BodyTemplate?.ArmorType == ArmorType.Clothing,
        _ when Range(token, "AR") is { } range => r => r.Record is IArmorGetter && range.Contains(r.Field(RecordField.ArmorRating)),
        _ when Range(token, "W") is { } range => r => r.Record is IArmorGetter && range.Contains(r.Field(RecordField.Weight)),
        _ when int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var slot) && slot is >= 30 and <= 61 =>
            r => r.Record is IArmorGetter && r.BipedSlots?.Contains(slot) == true,
        _ => null,
    };

    private static Func<IRecordContext, bool>? Weapon(string token) => token switch
    {
        "E" => r => r.Record is IWeaponGetter { ObjectEffect.IsNull: false },
        "-E" => r => r.Record is IWeaponGetter { ObjectEffect.IsNull: true },
        "T" => r => r.Record is IWeaponGetter { Template.IsNull: false },
        "-T" => r => r.Record is IWeaponGetter { Template.IsNull: true },
        _ when Range(token, "W") is { } range => r => r.Record is IWeaponGetter && range.Contains(r.Field(RecordField.Weight)),
        _ when Range(token, "D") is { } range => r => r.Record is IWeaponGetter && range.Contains(r.Field(RecordField.Damage)),
        _ when WeaponTypes.TryGetValue(token, out var animation) => r => (r.Record as IWeaponGetter)?.Data?.AnimationType == animation,
        _ => null,
    };

    // "AR(10/50)" or "AR(10)", any non-numeric separator
    private static NumberRange? Range(string token, string name)
    {
        if (!token.StartsWith(name + "(", StringComparison.Ordinal) || token[^1] != ')')
        {
            return null;
        }
        var numbers = Numbers().Matches(token[(name.Length + 1)..^1]).Select(m => double.Parse(m.Value, CultureInfo.InvariantCulture)).ToList();
        return numbers.Count switch
        {
            1 => new NumberRange(numbers[0], double.MaxValue),
            2 => new NumberRange(numbers[0], numbers[1]),
            _ => null,
        };
    }

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex Numbers();

    private sealed record NumberRange(double Min, double Max)
    {
        public bool Contains(double? value) => value >= Min && value <= Max;
    }
}
