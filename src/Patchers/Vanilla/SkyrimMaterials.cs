// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>The vanilla material keyword a Skyrim armor or weapon's name names, only when the user runs it.</summary>
internal sealed class SkyrimMaterials(string patcher, IReadOnlyList<KeywordTrait> traits)
    : KeywordSuggestions(patcher, new RecipeInfo("material", Strings.MaterialName, Strings.MaterialDescription), traits)
{
    private readonly IReadOnlyList<(KeywordTrait Trait, Regex Named)> _armorMaterials = Materials(traits, "ArmorMaterial");
    private readonly IReadOnlyList<(KeywordTrait Trait, Regex Named)> _weaponMaterials = Materials(traits, "WeapMaterial");

    public override RecipeType Type { get; } = new($"{patcher}:material", Strings.MaterialName, Strings.MaterialDescription);

    public override IReadOnlySet<string> RecordTypes => ItemTypes.ArmorAndWeapon;

    protected override IEnumerable<string> EditorIds => _armorMaterials.Concat(_weaponMaterials).Select(m => m.Trait.Info.Name);

    protected override IEnumerable<(string EditorId, string Reason)> Candidates(IRecordContext record, bool running) =>
        !running || record.Name is not { } name
            ? []
            : record.Record switch
            {
                IArmorGetter armor => Material(_armorMaterials, name, Weight(record) ?? armor.BodyTemplate?.ArmorType) is { } found ? [found] : [],
                IWeaponGetter => Material(_weaponMaterials, name, null) is { } found ? [found] : [],
                _ => [],
            };

    private static ArmorType? Weight(IRecordContext record) =>
        record.HasKeyword("ArmorHeavy") ? ArmorType.HeavyArmor : record.HasKeyword("ArmorLight") ? ArmorType.LightArmor : null;

    // the longest material named in the name, as a whole phrase; a DLC material's light or heavy variant must match the armor's weight
    private static (string EditorId, string Reason)? Material(IReadOnlyList<(KeywordTrait Trait, Regex Named)> materials, string name, ArmorType? type)
    {
        var upper = name.ToUpperInvariant();
        foreach (var (trait, named) in materials)
        {
            if (Variant(trait.Info.Name, type) && named.IsMatch(upper))
            {
                return (trait.Info.Name, Strings.FormatReasonNameContains(trait.Info.DisplayName));
            }
        }
        return null;
    }

    // a family's materials with what finds each in an upper-case name, the longest phrase first
    private static List<(KeywordTrait Trait, Regex Named)> Materials(IReadOnlyList<KeywordTrait> traits, string family) =>
    [
        .. traits.Where(t => t.Info.Name.Contains(family, StringComparison.Ordinal))
            .Select(t => (Trait: t, Phrase: Phrase(t.Info.DisplayName)))
            .OrderByDescending(t => t.Phrase.Length)
            .Select(t => (t.Trait, Patterns.Of($@"\b{Regex.Escape(t.Phrase)}\b", RegexOptions.CultureInvariant))),
    ];

    private static string Phrase(string displayName) =>
        displayName.ToUpperInvariant().Replace(" LIGHT", "", StringComparison.Ordinal).Replace(" HEAVY", "", StringComparison.Ordinal);

    private static bool Variant(string editorId, ArmorType? type) =>
        (!editorId.EndsWith("Light", StringComparison.Ordinal) || type == ArmorType.LightArmor)
        && (!editorId.EndsWith("Heavy", StringComparison.Ordinal) || type == ArmorType.HeavyArmor);
}
