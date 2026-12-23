// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Tests;

internal static class PossibleKeywords
{
    /// <summary>The record as an earlier framework hands it on that may have given it the keyword.</summary>
    public static IRecordContext MayCarry(this TestModlist modlist, IMajorRecordGetter record, FormKey keyword)
    {
        var context = modlist.Context(record);
        return new EffectiveContext(context, modlist) { Possible = EffectiveContext.Of(context, [new Edit(record.FormKey, new AddKeyword(new KeywordForm(keyword)))], modlist) };
    }

    /// <summary>The lines a layer matches on the record: null for one applied, else the chance of one only possible.</summary>
    public static IEnumerable<(int Line, double? Percent)> Lines(this IRuntimeLayer layer, IRecordContext record) =>
        layer.Matches(record).Where(m => m.Decided || m.Roll is not null).Select(m => (m.Source.Line, m.Roll?.Percent));
}
