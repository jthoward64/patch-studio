// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class KeywordUsageTests
{
    [Fact]
    public void CountsTheKeywordsAFallout4ObjectModTargetsOnlyForTheTypeItModifies()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var gun = master.Keywords.AddNew("ma_Gun");
        var vest = master.Keywords.AddNew("ma_Vest");
        var carried = master.Keywords.AddNew("ma_Carried");
        master.Armors.AddNew("Vest").Keywords = [carried.ToLink()];
        master.ObjectModifications.Add(new WeaponModification(master.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "GunScope", TargetOmodKeywords = [gun.ToLink()] });
        master.ObjectModifications.Add(new ArmorModification(master.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "VestLining", TargetOmodKeywords = [vest.ToLink()] });
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var usage = new KeywordUsage(new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4)));

        usage.On("Armor").ShouldNotBeNull().Keys.ShouldBe([carried.FormKey, vest.FormKey], ignoreOrder: true);
        usage.On("Weapon").ShouldNotBeNull().Keys.ShouldBe([gun.FormKey]);
        usage.On("Weapon")![gun.FormKey].ShouldBe([master.ModKey]);
    }
}
