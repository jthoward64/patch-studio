// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Fis.ComplexSorter;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// Suggests a first-slot FIS tag for armor and weapons that have none, or another for those a run retags: the Complex Sorter rules mods
/// ship first, in the tag set picked, else the first candidate of PatchStudio's own rules that FIS defines, unless they are turned off.
/// </summary>
internal sealed class FisRecipe(FisConfig config, IModlistContext modlist, FisInstanceNames names, CsRuleBooks books, FisConfigurationTrait? configuration, FisLearned learned) : IRecipe
{
    private static readonly ToggleSetting OwnRules = new("own-rules", Strings.SettingOwnRules, true, Strings.SettingOwnRulesDescription);

    private static readonly ToggleSetting LoreHolotapes = new("lore-holotapes", Strings.SettingLoreHolotapes, false, Strings.SettingLoreHolotapesDescription);

    private const string Patcher = "fis";

    // how deep leveled lists inside leveled lists are followed
    private const int ListDepth = 6;

    public RecipeInfo Info { get; } = new("suggest", Strings.RecipeName, Strings.RecipeDescription);

    public RecipeType Type => RecipeTypes.ItemSorting;

    public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string>([.. FisRecordTypes.Tagged, .. configuration is null ? Array.Empty<string>() : ["InstanceNamingRules"]], StringComparer.Ordinal);

    public IReadOnlyList<RecipeSetting> Settings => field ??= [.. TagSet is { } tagSet ? [tagSet] : Array.Empty<RecipeSetting>(), OwnRules, LoreHolotapes];

    // the tag set the plugins choose, or another one they name; null without a choice to make
    private ChoiceSetting? TagSet => field ??= books.Chosen is { TagSets.Count: > 1 } chosen
        ? new ChoiceSetting(
            "tag-set", Strings.SettingTagSet,
            [new SettingChoice("", Strings.FormatSettingTagSetChosen(chosen.TagSet)), .. chosen.TagSets.Select(s => new SettingChoice(s, s))], "", Strings.SettingTagSetDescription)
        : null;

    public IReadOnlySet<string> Traits => field ??= FisArmorRules.Tags.Concat(FisWeaponRules.Tags).Concat(FisLearned.Tags).Concat(books.Chosen?.Tags ?? [])
        .Where(t => config.Tags.Get(t) is not null)
        .Concat(configuration is null ? [] : [FisConfigurationTrait.TraitName])
        .Select(Qualified)
        .ToHashSet(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        if (record.RecordType == "InstanceNamingRules")
        {
            return configuration is not null && configuration.AppliesTo(record) && !configuration.IsPresent(record) && !ask.Dismissed.Contains(Qualified(FisConfigurationTrait.TraitName))
                ? [new Suggestion(Qualified(FisConfigurationTrait.TraitName), Strings.FormatReasonNamingRule(record.EditorId))]
                : [];
        }
        if (record.Name is not { } name || (config.Parse(name).First is { } shown && !ask.Replacing.Contains(Qualified(shown))))
        {
            return [];
        }
        var rules = new Rules(books.For(TagSet is { } tagSet && ask.Value(tagSet) is { Length: > 0 } picked ? picked : null), ask.Value(OwnRules), ask.Value(LoreHolotapes), ask.Settings, ask.Modlist);
        return (Packed(record, rules) ?? Guessed(record, rules) ?? Listed(record, 0, rules)) is var (keyword, reason, rule)
            && keyword != config.Parse(name).First && !ask.Dismissed.Contains(Qualified(keyword))
            ? [new Suggestion(Qualified(keyword), reason, Rule: rule)]
            : [];
    }

    private (string Tag, string Reason, RuleSource? Rule)? Packed(IRecordContext record, Rules rules) =>
        rules.Book is { } book && book.Tag(record, rules.Settings, rules.Seen) is var (tag, source) && config.Tags.Get(tag) is not null
            ? rules.LoreHolotapes && Lore(record, tag, source, rules.Seen)
                ? (FisHolotapes.Lore, Strings.ReasonLoreHolotape, null)
                : (tag, Strings.FormatReasonComplexSorterRule(source.Ident, source.Section), new RuleSource(source.File, source.Line))
            : null;

    private bool Lore(IRecordContext record, string tag, CsSource source, IModlistContext seen) =>
        tag == FisHolotapes.Settings && source.Ident == FisHolotapes.ModIdent && config.Tags.Get(FisHolotapes.Lore) is not null
        && !FisHolotapes.HoldsSettings(record, seen, record.Name is { } name ? config.Parse(name).Rest : null);

    private (string Tag, string Reason, RuleSource? Rule)? Guessed(IRecordContext record, Rules rules) =>
        rules.Own && Guess(record, rules.Seen) is { } hit && hit.Tags.FirstOrDefault(t => config.Tags.Get(t) is not null) is { } tag ? (tag, hit.Reason, null) : null;

    // a named leveled list names what it hands out: the tag of the first entry that shows one or would be suggested one
    private (string Tag, string Reason, RuleSource? Rule)? Listed(IRecordContext record, int depth, Rules rules)
    {
        if (record.RecordType != "LeveledItem" || record.Items is not { } entries || depth > ListDepth)
        {
            return null;
        }
        foreach (var form in entries.Select(e => e.Item))
        {
            if ((rules.Seen.Record(form, "Weapon") ?? rules.Seen.Record(form, "Armor") ?? rules.Seen.Record(form, "LeveledItem")) is not { } item)
            {
                continue;
            }
            if (item.RecordType == "LeveledItem")
            {
                if (Listed(item, depth + 1, rules) is { } nested)
                {
                    return nested;
                }
                continue;
            }
            var tag = names.Through(rules.Seen).Visible(item) is { } shown && config.Parse(shown).First is { } own ? own : (Packed(item, rules) ?? Guessed(item, rules))?.Tag;
            if (tag is not null)
            {
                return (tag, Strings.FormatReasonHandsOut(item.Name ?? item.EditorId ?? form.ToString()), null);
            }
        }
        return null;
    }


    private FisGuessHit? Guess(IRecordContext record, IModlistContext seen) => record.Record switch
    {
        IArmorGetter armor when !armor.MajorFlags.HasFlag(Armor.MajorFlag.NonPlayable) =>
            FisArmorRules.For(record.BipedSlots ?? new HashSet<int>(), Keywords(record), record.Field(RecordField.ArmorRating) ?? 0),
        IWeaponGetter weapon when !weapon.MajorFlags.HasFlag(Weapon.MajorFlag.NonPlayable) => FisWeaponRules.For(Keywords(record)),
        _ => learned.For(record, seen),
    };

    private HashSet<string> Keywords(IRecordContext record) =>
        [.. record.Keywords.Select(modlist.KeywordEditorId).OfType<string>()];

    private static string Qualified(string tag) => $"{Patcher}:{tag}";

    // the Complex Sorter rules a run reads with the run's settings, whether PatchStudio's own rules follow them, and whether its holotape rule
    // retags them
    // seen: the modlist the Recipe is asked through
    private sealed record Rules(CsRuleBook? Book, bool Own, bool LoreHolotapes, IReadOnlyDictionary<string, object> Settings, IModlistContext Seen);
}
