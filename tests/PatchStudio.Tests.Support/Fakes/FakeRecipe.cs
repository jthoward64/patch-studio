// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Tests.Support.Fakes;

/// <param name="name">Its name and display name.</param>
/// <param name="traits">What it suggests for a record.</param>
/// <param name="declares">Its <see cref="IRecipe.Traits"/>; none when null.</param>
/// <param name="runOnly">Whether it suggests only when run.</param>
public sealed class FakeRecipe(string name, Func<IRecordContext, IEnumerable<string>> traits, IReadOnlySet<string>? declares = null, bool runOnly = false) : IRecipe
{
    public RecipeInfo Info { get; } = new(name, name);

    public IReadOnlySet<string> Traits { get; } = declares ?? new HashSet<string>();

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
        runOnly && !ask.Running ? [] : traits(record).Where(t => !ask.Dismissed.Contains(t)).Select(t => new Suggestion(t, Info.DisplayName));
}
