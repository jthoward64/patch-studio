// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Fis.ComplexSorter;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// Immersive Animation Framework's keywords on food, drink and chems, by the item sorting tag Complex Sorter finds, with the rules of its
/// own plugin for the framework or of Angel's ALCH Enhancements and IAF; an item showing another tag than that one goes by the tag it shows.
/// </summary>
internal sealed class FisAnimationsRecipe : IRecipe
{
    public const string Iaf = "cpp_immAniFwPatcher";
    public const string Angel = "AngelALCHEnhandIAF";

    private const string Signature = "ALCH";
    private const string VanillaName = "bVanilla";

    private readonly FisConfig _config;
    private readonly Dictionary<string, FisClaim> _rules;
    private readonly ChoiceSetting _rule;
    private readonly ToggleSetting _vanilla;
    private readonly (ToggleSetting Setting, string Name)[] _kinds;

    private FisAnimationsRecipe(List<FisClaim> claims, FisConfig config)
    {
        _config = config;
        _rules = claims.ToDictionary(c => c.Plugin.Id, StringComparer.OrdinalIgnoreCase);
        // the first the user animates with in Complex Sorter, else the first found
        var preferred = claims.FirstOrDefault(c => c.Book.IsActive(c.Plugin) && Names.Any(c.Toggle)) ?? claims[0];
        _rule = new ChoiceSetting(
            "animation-rules", Strings.SettingAnimationRules, [.. claims.Select(c => new SettingChoice(c.Plugin.Id, c.Plugin.Name))], preferred.Plugin.Id,
            Strings.SettingAnimationRulesDescription);
        _kinds =
        [
            (new("animate-food", Strings.SettingAnimateFood, preferred.Toggle("bFood")), "bFood"),
            (new("animate-drink", Strings.SettingAnimateDrink, preferred.Toggle("bDrink")), "bDrink"),
            (new("animate-aid", Strings.SettingAnimateAid, preferred.Toggle("bAids")), "bAids"),
            (new("animate-chems", Strings.SettingAnimateChems, preferred.Toggle("bChems")), "bChems"),
        ];
        _vanilla = new ToggleSetting(
            "animate-vanilla", Strings.SettingAnimateVanilla, _rules.GetValueOrDefault(Iaf)?.Toggle(VanillaName) ?? false, Strings.SettingAnimateVanillaDescription);
        Settings = [_rule, .. _kinds.Select(k => k.Setting), _vanilla];
        Traits = claims.SelectMany(c => c.Traits(Signature)).ToHashSet(StringComparer.Ordinal);
    }

    private static IEnumerable<string> Names => ["bFood", "bDrink", "bAids", "bChems"];

    public RecipeInfo Info { get; } = new("animations", Strings.AnimationsName, Strings.TypeAnimationsDescription);

    public RecipeType Type { get; } = new("fis:animations", Strings.TypeAnimations, Strings.TypeAnimationsDescription);

    public IReadOnlySet<string> RecordTypes { get; } = CsRecordTypes.Names(Signature).ToHashSet(StringComparer.Ordinal);

    public IReadOnlyList<RecipeSetting> Settings { get; }

    public IReadOnlySet<string> Traits { get; }

    /// <returns>Null when the data folder has neither plugin or the load order does not meet their requirements.</returns>
    public static FisAnimationsRecipe? For(CsRuleBook book, FisConfig config)
    {
        List<FisClaim> claims = [.. new[] { Iaf, Angel }.Select(book.Plugin).OfType<CsPlugin>().Select(p => new FisClaim(p, book))];
        return claims.Count == 0 ? null : new FisAnimationsRecipe(claims, config);
    }

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        if (!ask.Running || !RecordTypes.Contains(record.RecordType))
        {
            return [];
        }
        var rules = _rules.GetValueOrDefault(ask.Value(_rule)) ?? _rules[_rule.Default];
        // Angel's plugin has no setting to leave the game's own alone
        if (!rules.Declares(VanillaName) && !ask.Value(_vanilla) && FisClaim.Vanilla(record))
        {
            return [];
        }
        var shown = record.Name is { } name ? _config.Parse(name).First : null;
        return FisClaim.Suggested(rules.Actions(record, ask.Modlist, [.. _kinds.Select(k => (k.Name, (object)ask.Value(k.Setting))), (VanillaName, ask.Value(_vanilla))], shown), ask);
    }
}
