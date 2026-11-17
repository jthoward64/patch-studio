// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Tests.Support.Fakes;

public sealed class FakeRecipe(string name, Func<IRecordContext, IEnumerable<string>> traits) : IRecipe
{
    public RecipeInfo Info { get; } = new(name, name);

    public IEnumerable<string> TraitsFor(IRecordContext record) => traits(record);
}
