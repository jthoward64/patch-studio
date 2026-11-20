// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class AttachExportTests
{
    [Fact]
    public void ReadsAndWritesAnObjectModsAttachPointInstanceNamingRulesAndARecipesWorkbench()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var muzzle = master.Keywords.AddNew("ap_gun_Muzzle");
        var any = master.Keywords.AddNew("ap_any_EE");
        var bench = master.Keywords.AddNew("WorkbenchWeapon");
        var naming = master.InstanceNamingRules.AddNew("dn_CommonGun");
        var suppressor = new Fallout4.WeaponModification(master) { EditorID = "mod_Suppressor" };
        master.ObjectModifications.Add(suppressor);
        suppressor.AttachPoint.SetTo(muzzle);
        var pistol = master.Weapons.AddNew("Pistol");
        pistol.InstanceNaming.SetTo(naming);
        var vest = master.Armors.AddNew("Vest");
        var recipe = master.ConstructibleObjects.AddNew("co_Suppressor");
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits =
        [
            new Edit(suppressor.FormKey, new SetLink(RecordLink.AttachPoint, any.FormKey)),
            new Edit(pistol.FormKey, new SetLink(RecordLink.InstanceNamingRule, null)),
            new Edit(vest.FormKey, new SetLink(RecordLink.InstanceNamingRule, naming.FormKey)),
            new Edit(recipe.FormKey, new SetLink(RecordLink.WorkbenchKeyword, bench.FormKey)),
        ];

        var (records, path) = Export(tree, GameRelease.Fallout4, edits);

        (records[suppressor.FormKey].Link(RecordLink.AttachPoint), records[pistol.FormKey].Link(RecordLink.InstanceNamingRule)).ShouldBe((muzzle.FormKey, naming.FormKey));
        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        patch.ObjectModifications.ShouldHaveSingleItem().AttachPoint.FormKey.ShouldBe(any.FormKey);
        patch.Weapons.ShouldHaveSingleItem().InstanceNaming.IsNull.ShouldBeTrue();
        patch.Armors.ShouldHaveSingleItem().InstanceNaming.FormKey.ShouldBe(naming.FormKey);
        patch.ConstructibleObjects.ShouldHaveSingleItem().WorkbenchKeyword.FormKey.ShouldBe(bench.FormKey);
    }

    [Fact]
    public void WritesNamingRuleEntriesInRuleSetsBeforeTheRulesOwnWithTheKeywordTheItemIsGiven()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var scope = master.Keywords.AddNew("dn_HasScope");
        var naming = master.InstanceNamingRules.AddNew("dn_CommonGun");
        naming.RuleSets.Add(new Fallout4.InstanceNamingRuleSet { Names = [new Fallout4.InstanceNamingRule { Name = "Scoped", Keywords = [scope.ToLink()] }] });
        var pistol = master.Weapons.AddNew("Pistol");
        pistol.InstanceNaming.SetTo(naming);
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        var tag = new RuntimeKeyword("FIS_Tag_Pistol");
        Edit[] edits =
        [
            new Edit(pistol.FormKey, new AddKeyword(tag)),
            new Edit(naming.FormKey, new AddNamingRuleEntry(0, "[Pistol]", [tag])),
            new Edit(naming.FormKey, new AddNamingRuleEntry(1, "[Mod]", [new KeywordForm(scope.FormKey)])),
            new Edit(naming.FormKey, new AddNamingRuleEntry(0, "[Pistol]", [tag])),
            new Edit(naming.FormKey, new AddNamingRuleEntry(0, "[Rifle]", [new RuntimeKeyword("FIS_Tag_Rifle")])),
            new Edit(naming.FormKey, new AddNamingRuleEntry(0, "[Ranged]", [], Order: 1)),
            new Edit(naming.FormKey, new AddNamingRuleEntry(0, "[Sniper]", [new KeywordForm(scope.FormKey), new RuntimeKeyword("FIS_Tag_Rifle")], Order: 1)),
            new Edit(naming.FormKey, new AddNamingRuleEntry(0, "[First]", [new KeywordForm(scope.FormKey)], Order: -1)),
        ];

        var (_, path) = Export(tree, GameRelease.Fallout4, edits);

        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        var defined = patch.Keywords.ToDictionary(k => k.EditorID!, k => k.FormKey);
        defined.Keys.ShouldBe(["FIS_Tag_Pistol", "FIS_Tag_Rifle"], ignoreOrder: true);
        patch.Weapons.ShouldHaveSingleItem().Keywords.ShouldNotBeNull().Select(k => k.FormKey).ShouldBe([defined["FIS_Tag_Pistol"]]);
        var sets = patch.InstanceNamingRules.ShouldHaveSingleItem().RuleSets
            .Select(s => s.Names!.Select(n => (n.Name?.String, Keywords: string.Join(',', n.Keywords!.Select(k => k.FormKey)), n.Index)).ToList())
            .ToList();
        sets.ShouldBe(
        [
            [
                ("[First]", scope.FormKey.ToString(), 10000),
                ("[Pistol]", defined["FIS_Tag_Pistol"].ToString(), 10000),
                ("[Rifle]", defined["FIS_Tag_Rifle"].ToString(), 10000),
                ("[Ranged]", "", 10000),
                ("[Sniper]", $"{scope.FormKey},{defined["FIS_Tag_Rifle"]}", 10000),
            ],
            [("[Mod]", scope.FormKey.ToString(), 10000)],
            [("Scoped", scope.FormKey.ToString(), null)],
        ]);
    }

    [Fact]
    public void ReadsAndWritesALeveledListsOwnNameAsItsName()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var named = master.LeveledItems.AddNew("LL_Kellogg");
        named.OverrideName = "Kellogg's Pistol";
        var plain = master.LeveledItems.AddNew("LL_Guns");
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits = [new Edit(named.FormKey, new SetName("Kellogg's Pistol")), new Edit(named.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Pistol]"))];

        var (records, path) = Export(tree, GameRelease.Fallout4, edits);

        records[named.FormKey].Name.ShouldBe("Kellogg's Pistol");
        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        patch.LeveledItems.ShouldHaveSingleItem().OverrideName?.String.ShouldBe("[Pistol] Kellogg's Pistol");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var found = resolver.Resolve([plain.FormKey], []).Single().Value;
        modlist.ContextOf(found.Record, found.Kind, found.Plugin).Name.ShouldBeNull();
    }

    [Fact]
    public void RenamesTheObjectTemplatesOfOneNameAndLeavesTheRest()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var pistol = master.Weapons.AddNew("Pistol");
        pistol.ObjectTemplates =
        [
            new Fallout4.ObjectTemplate<Fallout4.Weapon.Property> { Name = "Unique" },
            new Fallout4.ObjectTemplate<Fallout4.Weapon.Property> { Name = "Default" },
            new Fallout4.ObjectTemplate<Fallout4.Weapon.Property> { Name = "Unique" },
        ];
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits = [new Edit(pistol.FormKey, new RenameObjectTemplates("Unique", "[Old] Unique")), new Edit(pistol.FormKey, new RenameObjectTemplates("Unique", "[Pistol] Unique"))];

        var (_, path) = Export(tree, GameRelease.Fallout4, edits);

        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        patch.Weapons.ShouldHaveSingleItem().ObjectTemplates.ShouldNotBeNull().Select(t => t.Name?.String).ShouldBe(["[Pistol] Unique", "Default", "[Pistol] Unique"]);
    }

    [Fact]
    public void ReadsAnObjectModsKeywordsFromItsAddPropertiesAndWritesThemThere()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var scope = master.Keywords.AddNew("dn_HasScope");
        var featured = master.Keywords.AddNew("FeaturedItem");
        var automatic = master.Keywords.AddNew("WeaponTypeAutomatic");
        var mod = new Fallout4.WeaponModification(master) { EditorID = "mod_Scope" };
        mod.Properties.Add(Keyword(scope.FormKey, Fallout4.ObjectModProperty.FormLinkFunctionType.Add));
        mod.Properties.Add(Keyword(automatic.FormKey, Fallout4.ObjectModProperty.FormLinkFunctionType.Remove));
        mod.Properties.Add(new Fallout4.ObjectModFloatProperty<Fallout4.Weapon.Property> { Property = Fallout4.Weapon.Property.Weight, Value = 1 });
        master.ObjectModifications.Add(mod);
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits =
        [
            new Edit(mod.FormKey, new RemoveKeyword(new KeywordForm(scope.FormKey))),
            new Edit(mod.FormKey, new AddKeyword(new KeywordForm(featured.FormKey))),
        ];

        var (records, path) = Export(tree, GameRelease.Fallout4, edits);

        records[mod.FormKey].Keywords.ShouldBe([scope.FormKey]);
        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        var written = patch.ObjectModifications.ShouldHaveSingleItem().ShouldBeAssignableTo<Fallout4.IWeaponModificationGetter>()!;
        written.Properties.OfType<Fallout4.IObjectModFormLinkIntPropertyGetter<Fallout4.Weapon.Property>>().Select(p => (p.Record.FormKey, p.FunctionType))
            .ShouldBe([(automatic.FormKey, Fallout4.ObjectModProperty.FormLinkFunctionType.Remove), (featured.FormKey, Fallout4.ObjectModProperty.FormLinkFunctionType.Add)]);
        written.Properties.Count.ShouldBe(3);
    }

    private static Fallout4.ObjectModFormLinkIntProperty<Fallout4.Weapon.Property> Keyword(FormKey keyword, Fallout4.ObjectModProperty.FormLinkFunctionType function) => new()
    {
        Property = Fallout4.Weapon.Property.Keywords,
        Record = new FormLink<Fallout4.IFallout4MajorRecordGetter>(keyword),
        FunctionType = function,
    };

    [Fact]
    public void AddsAttachParentSlotsAfterAWeaponsArmorsAndModsOwnAndTakesOthersOff()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var muzzle = master.Keywords.AddNew("ap_gun_Muzzle");
        var scope = master.Keywords.AddNew("ap_gun_Scope");
        var entry = master.Keywords.AddNew("ap_any_ECO_EE");
        var pistol = master.Weapons.AddNew("Pistol");
        pistol.AttachParentSlots = [muzzle.ToLink(), scope.ToLink()];
        var vest = master.Armors.AddNew("Vest");
        var receiver = new Fallout4.WeaponModification(master) { EditorID = "mod_Receiver" };
        master.ObjectModifications.Add(receiver);
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        Edit[] edits =
        [
            new Edit(pistol.FormKey, new AddAttachParentSlot(entry.FormKey)),
            new Edit(pistol.FormKey, new RemoveAttachParentSlot(muzzle.FormKey)),
            new Edit(vest.FormKey, new AddAttachParentSlot(entry.FormKey)),
            new Edit(receiver.FormKey, new AddAttachParentSlot(muzzle.FormKey)),
        ];

        var (records, path) = Export(tree, GameRelease.Fallout4, edits);

        records[pistol.FormKey].AttachParentSlots.ShouldBe([muzzle.FormKey, scope.FormKey], ignoreOrder: true);
        records[vest.FormKey].AttachParentSlots.ShouldNotBeNull().ShouldBeEmpty();
        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        patch.Weapons.ShouldHaveSingleItem().AttachParentSlots!.Select(s => s.FormKey).ShouldBe([scope.FormKey, entry.FormKey]);
        patch.Armors.ShouldHaveSingleItem().AttachParentSlots!.Select(s => s.FormKey).ShouldBe([entry.FormKey]);
        patch.ObjectModifications.ShouldHaveSingleItem().AttachParentSlots.Select(s => s.FormKey).ShouldBe([muzzle.FormKey]);
    }

    [Fact]
    public void FillsAnObjectModsEmptyAmmoPropertiesAndKeepsItsKeywordsAndOtherProperties()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var shells = master.Ammunitions.AddNew("AmmoShells");
        var shellList = master.LeveledItems.AddNew("LL_Ammo_Shells");
        var naming = master.Keywords.AddNew("dn_HasReceiver_Converted");
        var mod = new Fallout4.WeaponModification(master) { EditorID = "mod_ECO_W_AC_Shells" };
        mod.Properties.Add(Link(Fallout4.Weapon.Property.NPCAmmoList, FormKey.Null));
        mod.Properties.Add(Link(Fallout4.Weapon.Property.Ammo, FormKey.Null));
        mod.Properties.Add(Keyword(naming.FormKey, Fallout4.ObjectModProperty.FormLinkFunctionType.Add));
        mod.Properties.Add(new Fallout4.ObjectModFloatProperty<Fallout4.Weapon.Property> { Property = Fallout4.Weapon.Property.Weight, Value = 1 });
        master.ObjectModifications.Add(mod);
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        static ObjectModProperty Empty(string name) => new(name, ObjectModValueType.FormInt, ObjectModFunction.Set);
        Edit[] edits =
        [
            new Edit(mod.FormKey, new RemoveObjectModProperty(Empty("Ammo"))),
            new Edit(mod.FormKey, new AddObjectModProperty(Empty("Ammo") with { Form = shells.FormKey })),
            new Edit(mod.FormKey, new RemoveObjectModProperty(Empty("NPCAmmoList"))),
            new Edit(mod.FormKey, new AddObjectModProperty(Empty("NPCAmmoList") with { Form = shellList.FormKey })),
        ];

        var (records, path) = Export(tree, GameRelease.Fallout4, edits);

        records[mod.FormKey].ObjectModProperties.ShouldBe(
            [Empty("NPCAmmoList"), Empty("Ammo"), new ObjectModProperty("Weight", ObjectModValueType.Number, ObjectModFunction.Set, 1)]);
        records[mod.FormKey].Keywords.ShouldBe([naming.FormKey]);
        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        var written = patch.ObjectModifications.ShouldHaveSingleItem().ShouldBeAssignableTo<Fallout4.IWeaponModificationGetter>()!;
        written.Properties.Select(p => p.Property).ShouldBe([Fallout4.Weapon.Property.Keywords, Fallout4.Weapon.Property.Weight, Fallout4.Weapon.Property.Ammo, Fallout4.Weapon.Property.NPCAmmoList]);
        written.Properties.OfType<Fallout4.IObjectModFormLinkIntPropertyGetter<Fallout4.Weapon.Property>>().Select(p => p.Record.FormKey)
            .ShouldBe([naming.FormKey, shells.FormKey, shellList.FormKey]);
    }

    [Fact]
    public void SwapsTheFormAnObjectModsFormPropertiesNameLeavingOtherProperties()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var bullets = master.Ammunitions.AddNew("Ammo308");
        var shells = master.Ammunitions.AddNew("AmmoShells");
        var mod = new Fallout4.WeaponModification(master) { EditorID = "mod_Receiver" };
        mod.Properties.Add(Link(Fallout4.Weapon.Property.Ammo, bullets.FormKey));
        mod.Properties.Add(new Fallout4.ObjectModFloatProperty<Fallout4.Weapon.Property> { Property = Fallout4.Weapon.Property.Weight, Value = 1 });
        master.ObjectModifications.Add(mod);
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));

        var (records, path) = Export(tree, GameRelease.Fallout4, [new Edit(mod.FormKey, new SwapObjectModPropertyForm(bullets.FormKey, shells.FormKey))]);

        records[mod.FormKey].ObjectModProperties!.Single(p => p.Name == "Ammo").Form.ShouldBe(bullets.FormKey);
        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);
        var written = patch.ObjectModifications.ShouldHaveSingleItem().ShouldBeAssignableTo<Fallout4.IWeaponModificationGetter>()!;
        written.Properties.OfType<Fallout4.IObjectModFormLinkIntPropertyGetter<Fallout4.Weapon.Property>>().Single().Record.FormKey.ShouldBe(shells.FormKey);
        written.Properties.Select(p => p.Property).ShouldBe([Fallout4.Weapon.Property.Weight, Fallout4.Weapon.Property.Ammo], ignoreOrder: true);
    }

    private static Fallout4.ObjectModFormLinkIntProperty<Fallout4.Weapon.Property> Link(Fallout4.Weapon.Property property, FormKey form) => new()
    {
        Property = property,
        Record = new FormLink<Fallout4.IFallout4MajorRecordGetter>(form),
        FunctionType = Fallout4.ObjectModProperty.FormLinkFunctionType.Set,
    };

    [Fact]
    public void ReadsAndWritesASkyrimRecipesWorkbench()
    {
        using var tree = new TempTree();
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Base.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var forge = master.Keywords.AddNew("CraftingSmithingForge");
        var anvil = master.Keywords.AddNew("CraftingSmithingSkyforge");
        var recipe = master.ConstructibleObjects.AddNew("RecipeSword");
        recipe.WorkbenchKeyword.SetTo(forge);
        tree.Dir("game/Data");
        Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));

        var (records, path) = Export(tree, GameRelease.SkyrimSE, [new Edit(recipe.FormKey, new SetLink(RecordLink.WorkbenchKeyword, anvil.FormKey))]);

        records[recipe.FormKey].Link(RecordLink.WorkbenchKeyword).ShouldBe(forge.FormKey);
        using var patch = Skyrim.SkyrimMod.CreateFromBinaryOverlay(path, Skyrim.SkyrimRelease.SkyrimSE);
        patch.ConstructibleObjects.ShouldHaveSingleItem().WorkbenchKeyword.FormKey.ShouldBe(anvil.FormKey);
    }

    private static (Dictionary<FormKey, IRecordContext> Records, string Path) Export(TempTree tree, GameRelease release, Edit[] edits)
    {
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(release, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(release));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var records = resolver.Resolve(edits.Select(e => e.Target).Distinct(), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(release, data.LoadOrder, GameLanguage.Of(data.Source));
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Attach", groupOf: null).Problems.ShouldBeEmpty();
        return (records, tree.Path("out/Attach.esp"));
    }
}
