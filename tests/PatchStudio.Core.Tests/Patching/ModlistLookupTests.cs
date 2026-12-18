// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ModlistLookupTests
{
    [Fact]
    public void NamesEveryFormAnyRecordOfWhichCarriesTheEditorIdInTheOrderTheGameMeetsThemAndLeavesQuestsOut()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        var gloves = master.Armors.AddNew("IronGloves");
        var misc = master.MiscItems.AddNew("Shared");
        master.Quests.AddNew("SomeQuest");
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(gloves).EditorID = "RenamedGloves";
        var list = patch.FormLists.AddNew("Shared");
        patch.MiscItems.GetOrAddAsOverride(misc);

        var modlist = Open(tree, master, patch).Modlist;

        modlist.FormsNamed("ironcuirass").ShouldBe([cuirass.FormKey]);
        modlist.FormsNamed("RenamedGloves").ShouldBe([gloves.FormKey]);
        modlist.FormsNamed("IronGloves").ShouldBe([gloves.FormKey]);
        modlist.FormsNamed("Shared").ShouldBe([misc.FormKey, list.FormKey]);
        modlist.FormsNamed("SomeQuest").ShouldBeEmpty();
        modlist.FormsNamed("Missing").ShouldBeEmpty();
    }

    [Fact]
    public void GivesARecordOfATypeAsItsWinningPluginLeavesIt()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var list = master.FormLists.AddNew("flPlanterPlantableItem");
        var cuirass = master.Armors.AddNew("IronCuirass");
        list.Items.Add(cuirass);
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        var gloves = patch.Armors.AddNew("IronGloves");
        patch.FormLists.GetOrAddAsOverride(list).Items.Add(gloves);

        var modlist = Open(tree, master, patch).Modlist;

        var found = modlist.Record(list.FormKey, "FormList").ShouldNotBeNull();
        found.RecordType.ShouldBe("FormList");
        found.Plugin.ShouldBe(patch.ModKey);
        found.Record.ShouldBeAssignableTo<IFormListGetter>()!.Items.Select(i => i.FormKey).ShouldBe([cuirass.FormKey, gloves.FormKey]);
        modlist.Record(list.FormKey, "Armor").ShouldBeNull();
        modlist.Record(cuirass.FormKey, "NoSuchType").ShouldBeNull();
    }

    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void EveryRecordTypeLeftOutOfTheEditorIdIndexIsOneTheGameHas(GameRelease release) =>
        EditorIdIndex.Unindexed.Except(RecordKinds.For(release).Select(k => k.Name)).ShouldBeEmpty();

    private static ProjectSession Open(TempTree tree, SkyrimMod master, SkyrimMod patch)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.Dir($"{mods}/Patch");
        patch.WriteToBinary(tree.Path($"{mods}/Patch/Patch.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        return new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n")), Project.Of([]), tree.Path("project"), []);
    }
}
