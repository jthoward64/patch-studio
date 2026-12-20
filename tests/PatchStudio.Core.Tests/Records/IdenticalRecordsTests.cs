// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class IdenticalRecordsTests
{
    [Fact]
    public void TheOriginComparisonFindsRecordsSameAsTheirOriginAndTheFullOneOnlyThoseSameAsTheLastMasterThatHasThemEachOnlyWhereAPluginBetweenHoldsThem()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var fix = game.Mod("Fix");
        var tweak = game.Mod("Tweak");
        var patch = game.Mod("Patch");
        var plain = armory.Armors.AddNew("Plain");
        var fancy = armory.Armors.AddNew("Fancy");
        fancy.Value = 10;
        tweak.Armors.GetOrAddAsOverride(fancy).Value = 20;
        patch.Armors.GetOrAddAsOverride(armory.Armors.AddNew("Quiet"));
        fix.Armors.GetOrAddAsOverride(plain).Value = 5;
        var fixKeyword = fix.Keywords.AddNew("FixKeyword");
        patch.Armors.GetOrAddAsOverride(plain);
        var sameFancy = patch.Armors.GetOrAddAsOverride(fancy);
        (sameFancy.VersionControl, sameFancy.FormVersion) = (7, 43);
        patch.Armors.GetOrAddAsOverride(armory.Armors.AddNew("Changed")).Value = 3;
        patch.Armors.AddNew("Own").Keywords = [fixKeyword.ToLink()];
        var data = GameData.Load(game.Write().Open().Source);
        var kinds = RecordKinds.For(data.Source.Release);

        IdenticalRecords.Of(data, kinds, full: false).ShouldBe([new(patch.ModKey, plain.FormKey, "Armor", armory.ModKey), new(patch.ModKey, fancy.FormKey, "Armor", armory.ModKey)]);
        IdenticalRecords.Of(data, kinds, full: true).ShouldBe([new IdenticalRecord(patch.ModKey, fancy.FormKey, "Armor", armory.ModKey)]);
    }
}
