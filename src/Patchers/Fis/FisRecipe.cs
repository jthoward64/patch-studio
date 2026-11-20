// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Fis.ComplexSorter;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// Suggests a first-slot FIS tag for armor and weapons that have none: the Complex Sorter rules mods ship first, else the first
/// candidate of PatchStudio's own rules that FIS defines.
/// </summary>
internal sealed class FisRecipe(FisConfig config, IModlistContext modlist, FisInstanceNames names, ILogger log) : IRecipe
{
    private const string Patcher = "fis";

    // how deep leveled lists inside leveled lists are followed
    private const int ListDepth = 6;

    private readonly Lazy<CsRuleBook?> _book = new(() => Loaded(CsRuleBook.Load(modlist), log));

    public RecipeInfo Info { get; } = new("suggest", Strings.RecipeName, Strings.RecipeDescription);

    public IReadOnlySet<string> Traits => field ??= FisArmorRules.Tags.Concat(FisWeaponRules.Tags).Concat(_book.Value?.Tags ?? [])
        .Where(t => config.Tags.Get(t) is not null)
        .Select(Qualified)
        .ToHashSet(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        if (record.Name is not { } name || config.Parse(name).First is not null)
        {
            return [];
        }
        return (Packed(record) ?? Guessed(record) ?? Listed(record, 0)) is var (keyword, reason) && !ask.Dismissed.Contains(Qualified(keyword)) ? [new Suggestion(Qualified(keyword), reason)] : [];
    }

    private (string Tag, string Reason)? Packed(IRecordContext record) =>
        _book.Value is { } book && CsItems.For(record, modlist) is { } item && book.Tag(item) is var (tag, file) && config.Tags.Get(tag) is not null
            ? (tag, Strings.FormatReasonComplexSorter(file))
            : null;

    private (string Tag, string Reason)? Guessed(IRecordContext record) =>
        Guess(record) is { } hit && hit.Tags.FirstOrDefault(t => config.Tags.Get(t) is not null) is { } tag ? (tag, hit.Reason) : null;

    // a named leveled list names what it hands out: the tag of the first entry that shows one or would be suggested one
    private (string Tag, string Reason)? Listed(IRecordContext record, int depth)
    {
        if (record.Record is not ILeveledItemGetter list || depth > ListDepth)
        {
            return null;
        }
        foreach (var entry in list.Entries ?? [])
        {
            if (entry.Data?.Reference.FormKey is not { } form
                || (modlist.Record(form, "Weapon") ?? modlist.Record(form, "Armor") ?? modlist.Record(form, "LeveledItem")) is not { } item)
            {
                continue;
            }
            if (item.RecordType == "LeveledItem")
            {
                if (Listed(item, depth + 1) is { } nested)
                {
                    return nested;
                }
                continue;
            }
            var tag = names.Visible(item) is { } shown && config.Parse(shown).First is { } own ? own : (Packed(item) ?? Guessed(item))?.Tag;
            if (tag is not null)
            {
                return (tag, Strings.FormatReasonHandsOut(item.Name ?? item.EditorId ?? form.ToString()));
            }
        }
        return null;
    }

    private static CsRuleBook? Loaded(CsRuleBook? book, ILogger log)
    {
        if (book is { Skipped: > 0 and var skipped })
        {
            log.SkippedRules(skipped);
        }
        return book;
    }

    private FisGuessHit? Guess(IRecordContext record) => record.Record switch
    {
        IArmorGetter armor when !armor.MajorFlags.HasFlag(Armor.MajorFlag.NonPlayable) =>
            FisArmorRules.For(record.BipedSlots ?? new HashSet<int>(), Keywords(record), record.Field(RecordField.ArmorRating) ?? 0),
        IWeaponGetter weapon when !weapon.MajorFlags.HasFlag(Weapon.MajorFlag.NonPlayable) => FisWeaponRules.For(Keywords(record)),
        _ => null,
    };

    private HashSet<string> Keywords(IRecordContext record) =>
        [.. record.Keywords.Select(modlist.KeywordEditorId).OfType<string>()];

    private static string Qualified(string tag) => $"{Patcher}:{tag}";
}
