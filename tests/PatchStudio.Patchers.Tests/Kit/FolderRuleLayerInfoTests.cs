// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class FolderRuleLayerInfoTests
{
    [Fact]
    public void AFolderLayerSaysWhichTypesItsRulesChangeAndClaimsNamesAndSlotsOnlyWhereARuleChangesThem()
    {
        var mod = new SkyrimMod(ModKey.FromFileName("Gear.esp"), SkyrimRelease.SkyrimSE);
        var keyword = new KeywordForm(mod.Keywords.AddNew("Tag").FormKey);
        var modlist = new TestModlist(GameRelease.SkyrimSE, mod);
        RuntimeLayerInfo Info(params Change[] changes) => new FolderRuleLayer(
            new FrameworkIdentity("t", "T"), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "t.dll"), "", [],
            [(["Armor", "Weapon"], [new Rule(new RecordTypeIs("Armor"), changes, new RuleSource("armor/a.ini", 1))])], [], new HashSet<string>(), modlist).Info;

        var keywords = Info(new AddKeyword(keyword));
        keywords.Types.ShouldNotBeNull().ShouldBe(["Armor", "Weapon"], ignoreOrder: true);
        keywords.Changes.ShouldNotContain(typeof(SetName));
        keywords.Changes.ShouldNotContain(typeof(AddBipedSlot));
        Info(new SetName("Plate")).Changes.ShouldContain(typeof(SetName));
        Info(new AddBipedSlot(32)).Changes.IsSupersetOf([typeof(AddBipedSlot), typeof(RemoveBipedSlot)]).ShouldBeTrue();
    }
}
