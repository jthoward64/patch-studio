// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Tests.Support.Fakes;

/// <summary>Adds its keyword and those it needs, and is present wherever they all are.</summary>
public sealed class FakeKeywordTrait(string name, FormKey keyword, string? exclusiveGroup = null, string? group = null, params FormKey[] needs) : ITrait
{
    public TraitInfo Info { get; } = new(name, name, ExclusiveGroup: exclusiveGroup, Group: group);

    public bool AppliesTo(IRecordContext record) => true;

    public IReadOnlySet<string>? RecordTypes { get; init; }

    public IEnumerable<Edit> Expand(IRecordContext record) => [.. needs.Append(keyword).Select(k => new Edit(record.FormKey, new AddKeyword(new KeywordForm(k))))];

    public bool IsPresent(IRecordContext record) => needs.Append(keyword).All(record.Keywords.Contains);
}
