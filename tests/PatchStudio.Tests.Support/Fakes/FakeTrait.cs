// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Tests.Support.Fakes;

public sealed class FakeTrait(
    string name, Func<IRecordContext, IEnumerable<Edit>> expand, string? exclusiveGroup = null, string? category = null, string? group = null, string? missing = null) : ITrait
{
    public TraitInfo Info { get; } = new(name, name, Category: category, ExclusiveGroup: exclusiveGroup, Group: group, Missing: missing);

    public bool AppliesTo(IRecordContext record) => true;

    public IEnumerable<Edit> Expand(IRecordContext record) => expand(record);
}
