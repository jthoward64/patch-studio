// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis;

/// <summary>Suggests a first-slot FIS tag for armor and weapons that have none, the first candidate FIS defines.</summary>
internal sealed class FisRecipe(FisConfig config, IModlistContext modlist) : IRecipe
{
    private const string Patcher = "fis";

    public RecipeInfo Info { get; } = new("suggest", Strings.RecipeName, Strings.RecipeDescription);

    public IReadOnlySet<string> Traits => field ??= FisArmorRules.Tags.Concat(FisWeaponRules.Tags)
        .Where(t => config.Tags.Get(t) is not null)
        .Select(Qualified)
        .ToHashSet(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        if (record.Name is not { } name || config.Parse(name).First is not null || Guess(record) is not { } hit)
        {
            return [];
        }
        return hit.Tags.FirstOrDefault(t => config.Tags.Get(t) is not null) is { } tag && !ask.Dismissed.Contains(Qualified(tag))
            ? [new Suggestion(Qualified(tag), hit.Reason)]
            : [];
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
