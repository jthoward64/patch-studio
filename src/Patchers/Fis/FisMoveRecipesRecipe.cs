// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Fis.ComplexSorter;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// Crafting recipes moved to Equipment and Crafting Overhaul's workbenches, by the recipe section of its Complex Sorter plugin, or to
/// the Armor and Weapon Keywords Community Resource's, by Complex Sorter's own plugin for them; offered for whichever the load order has.
/// </summary>
internal sealed class FisMoveRecipesRecipe : IRecipe
{
    public const string Awkcr = "cpp_awkcrWorkbenches";

    private const string Signature = "COBJ";
    private const string ToEco = "eco";
    private const string ToAwkcr = "awkcr";

    private readonly Dictionary<string, FisClaim> _targets;
    private readonly ChoiceSetting _target;
    private readonly ToggleSetting _ignoreVanilla;
    private readonly ToggleSetting _chemOnly;
    private readonly (ToggleSetting Setting, string Name)[] _kinds;

    private FisMoveRecipesRecipe(FisClaim? eco, FisClaim? awkcr)
    {
        _targets = new Dictionary<string, FisClaim?> { [ToEco] = eco, [ToAwkcr] = awkcr }.Where(t => t.Value is not null).ToDictionary(t => t.Key, t => t.Value!);
        // AWKCR's when the user moves recipes with it in Complex Sorter and not with ECO, else ECO's
        var ecoMoves = eco is not null && eco.Book.IsActive(eco.Plugin) && eco.Toggle("bMoveRecipe");
        var preferred = eco is null || (awkcr is not null && awkcr.Book.IsActive(awkcr.Plugin) && !ecoMoves) ? ToAwkcr : ToEco;
        var kinds = eco ?? awkcr!;
        _target = new ChoiceSetting(
            "move-target", Strings.SettingTarget,
            [.. eco is null ? [] : new[] { new SettingChoice(ToEco, Strings.ChoiceEcoWorkbenches) }, .. awkcr is null ? [] : new[] { new SettingChoice(ToAwkcr, Strings.ChoiceAwkcrWorkbenches) }],
            preferred, Strings.SettingTargetDescription);
        _kinds =
        [
            (new("move-ammo", Strings.SettingMoveAmmo, kinds.Toggle("bAmmo")), "bAmmo"),
            (new("move-armor", Strings.SettingMoveArmor, kinds.Toggle("bArmo")), "bArmo"),
            (new("move-weapons", Strings.SettingMoveWeapons, kinds.Toggle("bWeap")), "bWeap"),
            (new("move-explosives", Strings.SettingMoveExplosives, kinds.Toggle("bExpl"), Strings.SettingMoveExplosivesDescription), "bExpl"),
            (new("move-aid", Strings.SettingMoveAid, eco?.Toggle("bAlch") ?? false, Strings.SettingMoveAidDescription), "bAlch"),
            (new("move-misc", Strings.SettingMoveMisc, eco?.Toggle("bMisc") ?? true, Strings.SettingMoveMiscDescription), "bMisc"),
            (new("move-notes", Strings.SettingMoveNotes, eco?.Toggle("bNote") ?? true), "bNote"),
        ];
        _ignoreVanilla = new ToggleSetting("move-ignore-vanilla", Strings.SettingIgnoreVanilla, eco?.Toggle("bNoVanillaItems") ?? true, Strings.SettingIgnoreVanillaDescription);
        _chemOnly = new ToggleSetting("move-chem-only", Strings.SettingChemOnly, eco?.Toggle("bFromChemistryStationOnly") ?? true, Strings.SettingChemOnlyDescription);
        Settings = [_target, .. _kinds.Select(k => k.Setting), _ignoreVanilla, _chemOnly];
        Traits = _targets.Values.SelectMany(t => t.Traits(Signature)).ToHashSet(StringComparer.Ordinal);
        Info = new("move-recipes", Strings.MoveRecipesName, (eco, awkcr) switch
        {
            (null, _) => Strings.MoveRecipesAwkcr,
            (_, null) => Strings.MoveRecipesEco,
            _ => Strings.MoveRecipesBoth,
        });
    }

    public RecipeInfo Info { get; }

    public RecipeType Type => RecipeTypes.MoveRecipes;

    public IReadOnlySet<string> RecordTypes { get; } = CsRecordTypes.Names(Signature).ToHashSet(StringComparer.Ordinal);

    public IReadOnlyList<RecipeSetting> Settings { get; }

    public IReadOnlySet<string> Traits { get; }

    /// <returns>Null when the load order has neither mod's workbenches, or the data folder neither plugin.</returns>
    public static FisMoveRecipesRecipe? For(CsRuleBook book)
    {
        var eco = book.Plugin(FisEcoRecipe.Eco) is { } e ? new FisClaim(e, book) : null;
        var awkcr = book.Plugin(Awkcr) is { } a ? new FisClaim(a, book) : null;
        return eco is null && awkcr is null ? null : new FisMoveRecipesRecipe(eco, awkcr);
    }

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        if (!ask.Running || !RecordTypes.Contains(record.RecordType))
        {
            return [];
        }
        var target = _targets.GetValueOrDefault(ask.Value(_target)) ?? _targets[_target.Default];
        // Complex Sorter's plugin for AWKCR moves only recipes from the Chem Station and has no setting to leave the game's own alone
        if (target.Plugin.Id == Awkcr && ask.Value(_ignoreVanilla) && FisClaim.Vanilla(record))
        {
            return [];
        }
        List<(string, object)> values =
        [
            .. _kinds.Select(k => (k.Name, (object)ask.Value(k.Setting))),
            ("bMoveRecipe", true),
            ("bNoVanillaItems", ask.Value(_ignoreVanilla)),
            ("bFromChemistryStationOnly", ask.Value(_chemOnly)),
        ];
        return FisClaim.Suggested(target.Actions(record, ask.Modlist, values), ask);
    }
}
