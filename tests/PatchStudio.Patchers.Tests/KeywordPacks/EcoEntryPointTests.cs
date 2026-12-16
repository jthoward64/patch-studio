// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.KeywordPacks;

public sealed class EcoEntryPointTests
{
    [Fact]
    public void AddsEcosEntryPointKeywordAndSlotWhereMissingAndWritesThemAsEcosOwnRobCoFileDoes()
    {
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var bare = game.Armors.AddNew("Vest");
        var gun = game.Weapons.AddNew("Pistol");
        var npc = game.Npcs.AddNew("Raider");
        var eco = new Fallout4Mod(ModKey.FromFileName("Dank_ECO.esp"), Fallout4Release.Fallout4);
        var keyword = eco.Keywords.AddNew("ECO_HasEntryPoint");
        var slot = eco.Keywords.AddNew("ap_any_ECO_EE");
        slot.Type = Keyword.TypeEnum.AttachPoint;
        gun.Keywords = [keyword.ToLink()];
        var modlist = new TestModlist(GameRelease.Fallout4, game, eco);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=1\niEnableWeaponPatching=1\n";
        var trait = BuiltPatchers.Open("packs", modlist).Traits.Single(t => t.Info.Name == "ECO_EntryPoint");
        DeclaredTypes.ShouldCover(trait, modlist, game, eco);

        trait.AppliesTo(modlist.Context(bare)).ShouldBeTrue();
        trait.AppliesTo(modlist.Context(npc)).ShouldBeFalse();
        trait.IsPresent(modlist.Context(gun)).ShouldBeFalse();
        trait.Expand(modlist.Context(bare)).ShouldBe([new Edit(bare.FormKey, new AddKeyword(new KeywordForm(keyword.FormKey))), new Edit(bare.FormKey, new AddAttachParentSlot(slot.FormKey))]);
        trait.Expand(modlist.Context(gun)).ShouldBe([new Edit(gun.FormKey, new AddAttachParentSlot(slot.FormKey))]);
        BuiltPatchers.Open("packs", new TestModlist(GameRelease.Fallout4, game)).Traits.ShouldNotContain(t => t.Info.Name == "ECO_EntryPoint");

        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        var records = new[] { modlist.Context(bare) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        writer.Write(new WriteRequest([.. trait.Expand(records[bare.FormKey])], records, modlist, new FolderFiles(output.Root), "ECO")).Problems.ShouldBeEmpty();
        output.Lines("F4SE/Plugins/RobCo_Patcher/armor/ECO/Fallout4.esm.ini").Skip(1).ShouldBe(
            [$"filterByArmors=Fallout4.esm|{bare.FormKey.ID:X}:keywordsToAdd=Dank_ECO.esp|{keyword.FormKey.ID:X}:attachParentSlotKeywordsToAdd=Dank_ECO.esp|{slot.FormKey.ID:X}"]);
    }
}
