// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Tests.Support.Fakes;

/// <param name="name">Its name and display name.</param>
/// <param name="traits">What it suggests for a record.</param>
/// <param name="declares">Its <see cref="IRecipe.Traits"/>; none when null.</param>
/// <param name="runOnly">Whether it suggests only when run.</param>
/// <param name="fallbacks">The Traits it suggests as fallbacks; none when null.</param>
/// <param name="type">Its <see cref="IRecipe.Type"/>.</param>
/// <param name="recordTypes">Its <see cref="IRecipe.RecordTypes"/>; <see cref="AnyItem"/> when null.</param>
/// <param name="settings">Its <see cref="IRecipe.Settings"/>; none when null.</param>
/// <param name="when">Whether it suggests anything when asked so; always when null.</param>
/// <param name="edits">The Edits it makes on a record in a run; none when null.</param>
public sealed class FakeRecipe(
    string name, Func<IRecordContext, IEnumerable<string>> traits, IReadOnlySet<string>? declares = null, bool runOnly = false, IReadOnlySet<string>? fallbacks = null,
    RecipeType? type = null, IReadOnlySet<string>? recordTypes = null, IReadOnlyList<RecipeSetting>? settings = null, Func<RecipeAsk, bool>? when = null,
    Func<IRecordContext, RecipeAsk, IEnumerable<Edit>>? edits = null) : IRecipe
{
    /// <summary>The record types a fake Recipe suggests for unless told otherwise.</summary>
    public static IReadOnlySet<string> AnyItem { get; } = new HashSet<string>
    {
        "Armor", "Weapon", "Ammunition", "Book", "Ingestible", "MiscItem", "Npc", "LeveledItem", "ConstructibleObject", "ArmorModification", "WeaponModification",
    };

    public RecipeInfo Info { get; } = new(name, name);

    public RecipeType? Type => type;

    public IReadOnlySet<string> RecordTypes => recordTypes ?? AnyItem;

    public IReadOnlyList<RecipeSetting> Settings => settings ?? [];

    public IReadOnlySet<string> Traits { get; } = declares ?? new HashSet<string>();

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
        (runOnly && !ask.Running) || when?.Invoke(ask) == false
            ? []
            : traits(record).Where(t => !ask.Dismissed.Contains(t)).Select(t => new Suggestion(t, Info.DisplayName, Fallback: fallbacks?.Contains(t) == true));

    public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask) => edits?.Invoke(record, ask) ?? [];
}
