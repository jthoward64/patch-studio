// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordResolverTests
{
    [Fact]
    public void FindsRecordsOfAnyTypeByTheirWinnerAndLeavesOutOnesNoActivePluginHas()
    {
        using var tree = new TempTree();
        var (resolver, ids) = Resolver(tree);
        var gone = new FormKey(ModKey.FromFileName("Gone.esp"), 0x800);
        var nowhere = new FormKey(ModKey.FromFileName("Base.esm"), 0xABCDE);

        var found = resolver.Resolve([ids.Sword, ids.List, ids.Cuirass, gone, nowhere], [resolver.Kind("LeveledItem")]);

        found.Keys.ShouldBe([ids.Sword, ids.List, ids.Cuirass], ignoreOrder: true);
        found[ids.Cuirass].Kind.Name.ShouldBe("Armor");
        found[ids.Cuirass].Plugin.ShouldBe(ModKey.FromFileName("Patch.esp"));
        ((IArmorGetter)found[ids.Cuirass].Record).Name!.String.ShouldBe("Plate");
        found[ids.Sword].Plugin.ShouldBe(ModKey.FromFileName("Base.esm"));
        found[ids.List].Kind.Name.ShouldBe("LeveledItem");
    }

    [Fact]
    public void LooksOnlyAmongTheTypesGivenWhenAsked()
    {
        using var tree = new TempTree();
        var (resolver, ids) = Resolver(tree);

        resolver.ResolveAmong([ids.Sword, ids.Cuirass], [resolver.Kind("Armor")]).Keys.ShouldBe([ids.Cuirass]);
    }

    [Fact]
    public void AnswersARecordsTypeItsTypesFormsAndTheFormsALinkHoldsAndNothingForATypeTheGameDoesNotList()
    {
        using var tree = new TempTree();
        var (resolver, ids) = Resolver(tree);

        resolver.FindKind("Armor")!.Name.ShouldBe("Armor");
        resolver.FindKind("armor").ShouldBeNull();
        Should.Throw<KeyNotFoundException>(() => resolver.Kind("Nonsense"));
        resolver.IsRecordType(ids.Cuirass, "Armor").ShouldBe(true);
        resolver.IsRecordType(ids.Cuirass, "Weapon").ShouldBe(false);
        resolver.IsRecordType(ids.Cuirass, "Nonsense").ShouldBeNull();
        resolver.FormsOf("Weapon").ShouldBe([ids.Sword]);
        resolver.FormsOf("Nonsense").ShouldBeNull();
        resolver.LinkValues("ConstructibleObject", RecordLink.WorkbenchKeyword).ShouldBe([ids.Forge]);
        resolver.LinkValues("Nonsense", RecordLink.WorkbenchKeyword).ShouldBeNull();
    }

    private static (RecordResolver Resolver, (FormKey Cuirass, FormKey Sword, FormKey List, FormKey Forge) Ids) Resolver(TempTree tree)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        var sword = master.Weapons.AddNew("Sword");
        var list = master.LeveledItems.AddNew("LItemArmor");
        var forge = master.Keywords.AddNew("CraftingSmithingForge");
        var recipe = master.ConstructibleObjects.AddNew("RecipeCuirass");
        recipe.WorkbenchKeyword.SetTo(forge);
        master.ConstructibleObjects.AddNew("RecipeNowhere");
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Name = "Plate";
        foreach (var mod in new[] { master, patch })
        {
            tree.Dir($"{mods}/{mod.ModKey.Name}");
            mod.WriteToBinary(tree.Path($"{mods}/{mod.ModKey.Name}/{mod.ModKey.FileName}"));
        }
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n"));
        return (new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE)), (cuirass.FormKey, sword.FormKey, list.FormKey, forge.FormKey));
    }
}
