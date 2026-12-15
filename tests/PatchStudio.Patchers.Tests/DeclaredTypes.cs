// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using Shouldly;

namespace PatchStudio.Patchers.Tests;

internal static class DeclaredTypes
{
    /// <summary>The Trait declares its record types, applies to some of the mods' records, and every one it applies to is of a type it declares.</summary>
    public static void ShouldCover(ITrait trait, TestModlist modlist, params IModGetter[] mods)
    {
        var types = trait.RecordTypes.ShouldNotBeNull($"{trait.Info.Name} declares no record types");
        List<IRecordContext> applied = [.. mods.SelectMany(m => m.EnumerateMajorRecords()).Select(modlist.Context).Where(trait.AppliesTo)];
        applied.ShouldNotBeEmpty($"{trait.Info.Name} applies to none of the records");
        applied.ShouldAllBe(r => types.Contains(r.RecordType), $"{trait.Info.Name} applies to a type it does not declare");
    }
}
