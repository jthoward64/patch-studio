// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Records;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class KeywordListsTests
{
    private static readonly ModKey Plugin = ModKey.FromFileName("Base.esm");
    private static readonly FormKey A = new(Plugin, 0x901);
    private static readonly FormKey B = new(Plugin, 0x902);
    private static readonly FormKey C = new(Plugin, 0x903);

    [Fact]
    public void AKeywordIsAddedOnceAtTheEndOfARecordsListMadeWhenItHasNone()
    {
        var armor = new Skyrim.Armor(new FormKey(Plugin, 0x800), Skyrim.SkyrimRelease.SkyrimSE);
        armor.Keywords.ShouldBeNull();

        KeywordLists.IsKeyworded(armor).ShouldBeTrue();
        KeywordLists.Add(armor, A);
        KeywordLists.Add(armor, B);
        KeywordLists.Add(armor, A);

        armor.Keywords!.Select(k => k.FormKey).ShouldBe([A, B]);
    }

    [Fact]
    public void AKeywordReplacesAnotherWhereItSatAndIsOnlyMovedWhenTheRecordAlreadyHasIt()
    {
        var weapon = new Fallout4.Weapon(new FormKey(Plugin, 0x800), Fallout4.Fallout4Release.Fallout4);
        foreach (var keyword in new[] { A, B, C })
        {
            KeywordLists.Add(weapon, keyword);
        }

        KeywordLists.Replace(weapon, B, new FormKey(Plugin, 0x904));
        weapon.Keywords!.Select(k => k.FormKey).ShouldBe([A, new FormKey(Plugin, 0x904), C]);

        KeywordLists.Replace(weapon, A, C);
        weapon.Keywords!.Select(k => k.FormKey).ShouldBe([new FormKey(Plugin, 0x904), C]);

        KeywordLists.Replace(weapon, B, A);
        weapon.Keywords!.Select(k => k.FormKey).ShouldBe([new FormKey(Plugin, 0x904), C, A]);
    }

    [Fact]
    public void AKeywordIsRemovedWhereverTheListHoldsItAndOneItLacksChangesNothing()
    {
        var armor = new Skyrim.Armor(new FormKey(Plugin, 0x800), Skyrim.SkyrimRelease.SkyrimSE)
        {
            Keywords = [new FormLink<Skyrim.IKeywordGetter>(A), new FormLink<Skyrim.IKeywordGetter>(B), new FormLink<Skyrim.IKeywordGetter>(A)],
        };

        KeywordLists.Remove(armor, A);
        KeywordLists.Remove(armor, C);

        armor.Keywords.Select(k => k.FormKey).ShouldBe([B]);
    }

    [Fact]
    public void AnObjectModTakesKeywordsAsPropertiesAndARecordWithoutKeywordsTakesNone()
    {
        var mod = new Fallout4.WeaponModification(new FormKey(Plugin, 0x800), Fallout4.Fallout4Release.Fallout4);

        KeywordLists.IsKeyworded(mod).ShouldBeTrue();
        KeywordLists.Add(mod, A);
        KeywordLists.Add(mod, A);
        KeywordLists.Add(mod, B);
        ObjectModKeywords.Of(mod).ShouldBe([A, B], ignoreOrder: true);
        KeywordLists.Replace(mod, A, C);
        KeywordLists.Remove(mod, B);
        ObjectModKeywords.Of(mod).ShouldBe([C]);

        KeywordLists.IsKeyworded(new Skyrim.GlobalFloat(new FormKey(Plugin, 0x801), Skyrim.SkyrimRelease.SkyrimSE)).ShouldBeFalse();
    }
}
