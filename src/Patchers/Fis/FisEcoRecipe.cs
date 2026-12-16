// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Fis.ComplexSorter;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// Equipment and Crafting Overhaul's entry point and common naming rules on armor and weapons, by the armor and weapon sections of its
/// Complex Sorter plugin; the entry point is Keyword Packs' Trait, which adds the same keyword and slot.
/// </summary>
internal sealed class FisEcoRecipe : IRecipe
{
    public const string Eco = "cpp_ecoPatcher";

    private const string EntryPoint = "packs:ECO_EntryPoint";

    private static readonly string[] Signatures = ["ARMO", "WEAP"];

    private readonly FisClaim _claim;
    private readonly (ToggleSetting Setting, string Name)[] _toggles;

    private FisEcoRecipe(FisClaim claim)
    {
        _claim = claim;
        _toggles =
        [
            (new("eco-armor-entry", Strings.SettingEcoArmorEntry, claim.Toggle("bArmourEntry"), Strings.SettingEcoEntryDescription), "bArmourEntry"),
            (new("eco-armor-naming", Strings.SettingEcoArmorNaming, claim.Toggle("bArmourINNR"), Strings.SettingEcoNamingDescription), "bArmourINNR"),
            (new("eco-weapon-entry", Strings.SettingEcoWeaponEntry, claim.Toggle("bWeaponEntry"), Strings.SettingEcoEntryDescription), "bWeaponEntry"),
            (new("eco-weapon-naming", Strings.SettingEcoWeaponNaming, claim.Toggle("bWeaponINNR"), Strings.SettingEcoNamingDescription), "bWeaponINNR"),
        ];
        Settings = [.. _toggles.Select(t => t.Setting)];
        Traits = claim.Traits(Signatures).Select(Shared).ToHashSet(StringComparer.Ordinal);
    }

    public RecipeInfo Info { get; } = new("eco", Strings.EcoRecipeName, Strings.TypeEcoDescription);

    public RecipeType Type { get; } = new("fis:eco", Strings.TypeEco, Strings.TypeEcoDescription);

    public IReadOnlySet<string> RecordTypes { get; } = Signatures.SelectMany(CsRecordTypes.Names).ToHashSet(StringComparer.Ordinal);

    public IReadOnlyList<RecipeSetting> Settings { get; }

    public IReadOnlySet<string> Traits { get; }

    /// <returns>Null when the data folder lacks ECO's plugin or the load order lacks ECO.</returns>
    public static FisEcoRecipe? For(CsRuleBook book) => book.Plugin(Eco) is { } eco ? new FisEcoRecipe(new FisClaim(eco, book)) : null;

    /// <summary>Whether a change of ECO's plugin is its entry point, which Keyword Packs' Trait gives.</summary>
    public static bool IsEntryPoint(CsEdit edit, CsPlugin plugin) => plugin.Id.Equals(Eco, StringComparison.OrdinalIgnoreCase) && Shared(FisClaim.Qualified(edit.Trait)) == EntryPoint;

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
        ask.Running && RecordTypes.Contains(record.RecordType)
            ? FisClaim.Suggested(_claim.Actions(record, ask.Modlist, _toggles.Select(t => (t.Name, (object)ask.Value(t.Setting)))).Select(a => (Shared(a.Trait), a.File)), ask)
            : [];

    private static string Shared(string trait) =>
        trait is "fis:ComplexSorter.Keyword.ECO_HasEntryPoint" or "fis:ComplexSorter.AttachParentSlot.ap_any_ECO_EE" ? EntryPoint : trait;
}
