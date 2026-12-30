// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

using PatchStudio.Core.Tests.Export;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ProjectSessionTests
{
    [Fact]
    public void OpeningTellsEachStepInOrder()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var steps = new Steps();

        _ = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n"), steps), Project.Of([]), tree.Path("project"), [], steps);

        steps.Told.ShouldBe(Enum.GetValues<OpenStage>());
    }

    [Fact]
    public void KnowsTheKeywordsEachRecordTypesWinningRecordsCarryAndThePluginsThoseRecordsComeFrom()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var dropped = master.Keywords.AddNew("Dropped");
        var blade = master.Keywords.AddNew("WeapTypeSword");
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Keywords = [heavy.ToLink(), dropped.ToLink()];
        master.Weapons.AddNew("Sword").Keywords = [blade.ToLink()];
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Keywords = [heavy.ToLink()];
        patch.Armors.AddNew("Plate").Keywords = [heavy.ToLink()];
        foreach (var plugin in new[] { master, patch })
        {
            tree.Dir($"{mods}/{plugin.ModKey.Name}");
            plugin.WriteToBinary(tree.Path($"{mods}/{plugin.ModKey.Name}/{plugin.ModKey.FileName}"));
        }
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");

        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n")), Project.Of([]), tree.Path("project"), []);

        var armor = session.Modlist.KeywordsUsedOn("Armor").ShouldNotBeNull();
        armor.Keys.ShouldBe([heavy.FormKey]);
        armor[heavy.FormKey].ShouldBe([master.ModKey, patch.ModKey], ignoreOrder: true);
        var weapon = session.Modlist.KeywordsUsedOn("Weapon").ShouldNotBeNull();
        weapon.Keys.ShouldBe([blade.FormKey]);
        weapon[blade.FormKey].ShouldBe([master.ModKey]);
        session.Modlist.KeywordsUsedOn("Holotape").ShouldNotBeNull().ShouldBeEmpty();
    }

    [Fact]
    public void AppliesPreviewsExportsAndUndoes()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        var list = master.LeveledItems.AddNew("LItemArmor");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]")), new Edit(list.FormKey, new DistributeItem(r.FormKey))]);
        var session = new ProjectSession(data, Project.Of([]), tree.Path("project"), [new FakePatcher("t", [tag])]);
        var armor = session.Records.Kind("Armor");
        var summary = session.Records.Catalog(armor).Records.Single();
        session.Contexts(armor, [summary]).ShouldHaveSingleItem().Name.ShouldBe("Iron Cuirass");

        session.Do([new ApplyTrait("t:tag", [cuirass.FormKey])]).Edits.Count.ShouldBe(2);

        var layers = session.Layers(cuirass.FormKey, "Edits").Layers;
        var edited = layers.ShouldHaveSingleItem().Record.ShouldBeOfType<Armor>();
        edited.Name!.String.ShouldBe("Iron Cuirass [X]");
        var inspected = RecordInspector.Read(data, armor, summary, layers);
        inspected.Layers.ShouldBe(["Base.esm", "Project"]);
        inspected.Fields.Single(f => f.Name == "Name").SetBy.ShouldBe(1);
        session.Rename("Out");
        var result = ExportedTo.Folder(session, ExportFormat.Plugin, tree.Path("out"));
        result.Problems.ShouldBeEmpty();
        using (var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            written.LeveledItems.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!.Reference.FormKey.ShouldBe(cuirass.FormKey);
        }

        session.Undo().Edits.ShouldBeEmpty();
        session.CanRedo.ShouldBeTrue();
        session.Layers(cuirass.FormKey, "Edits").Layers.ShouldBeEmpty();
        session.Redo().Edits.Count.ShouldBe(2);
        session.Project.Actions(TestOrder.Plain).ShouldHaveSingleItem();
    }

    [Fact]
    public void PreviewsSeeRuntimeFrameworksAndTheProjectsEditsAndReportFailures()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        hood.Name = "Hood";
        var hooded = new KeywordForm(master.Keywords.AddNew("Hooded").FormKey);
        var layer = new FakeLayer(r => [new Edit(r.FormKey, new AddKeyword(hooded))], typeof(AddKeyword));
        IRecordPreview[] previews =
        [
            new FakePreview("Names", e => [new PreviewRow("Name", e.Name ?? ""), new PreviewRow("Hooded", e.KeywordRefs.Contains(hooded) ? "yes" : "no")]),
            new FakePreview("Silent", _ => []),
            new FakePreview("Broken", _ => throw new InvalidOperationException("bad")),
        ];
        var session = Open(tree, master, new FakePatcher("t", [], layers: [layer], previews: previews));
        session.Do([new AddRule(new Edit(hood.FormKey, new SetName("Cowl")))]);

        var shown = session.Previews(hood.FormKey);

        shown.Select(p => (p.Name, p.Error)).ShouldBe([("Names", null), ("Broken", new Failed("bad"))]);
        shown[0].Rows.ShouldBe([new PreviewRow("Name", "Cowl"), new PreviewRow("Hooded", "yes")]);
    }

    [Fact]
    public void OverviewGivesTheRecordAsFrameworksAndTheProjectLeaveItWithWhatPutEachKeywordThereOrTookItOff()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        hood.Name = "Hood";
        var hooded = master.Keywords.AddNew("Hooded");
        var warm = master.Keywords.AddNew("Warm");
        var cloth = master.Keywords.AddNew("Cloth");
        var rich = master.Keywords.AddNew("Rich");
        hood.Keywords = [hooded.ToLink(), warm.ToLink()];
        var layer = new FakeLayer(r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(cloth.FormKey))), new Edit(r.FormKey, new AddKeyword(new RuntimeKeyword("Unlisted")))], typeof(AddKeyword));
        var session = Open(tree, master, new FakePatcher("t", [], layers: [layer]));
        session.Do(
        [
            new AddRule(new Edit(hood.FormKey, new SetName("Cowl"))),
            new AddRule(new Edit(hood.FormKey, new RemoveKeyword(new KeywordForm(hooded.FormKey)))),
            new AddRule(new Edit(hood.FormKey, new AddKeyword(new KeywordForm(rich.FormKey)))),
        ]);
        var keywordKind = session.Records.Kind("Keyword");
        session.Contexts(keywordKind, session.Records.Catalog(keywordKind).Records.Where(r => r.FormKey == warm.FormKey));

        var overview = session.Overview(hood.FormKey)!;
        var keyword = session.Overview(warm.FormKey)!;

        (overview.Effective.RecordType, overview.Effective.EditorId, overview.Effective.Name).ShouldBe(("Armor", "Hood", "Cowl"));
        overview.Keywords.Select(k => (k.Form, k.EditorId, By: Who(k.By), RemovedBy: Who(k.RemovedBy))).ShouldBe(
        [
            (hooded.FormKey, "Hooded", null, "project"),
            (warm.FormKey, "Warm", null, null),
            (rich.FormKey, "Rich", "project", null),
            (cloth.FormKey, "Cloth", "Fake.dll", null),
            (null, "Unlisted", "Fake.dll", null),
        ]);
        (keyword.Effective.RecordType, keyword.Effective.EditorId, keyword.Keywords.Count).ShouldBe(("Keyword", "Warm", 0));
        session.Overview(new FormKey(master.ModKey, 0xFFF)).ShouldBeNull();

        static string? Who(EditOrigin? origin) => origin switch
        {
            RuntimeOrigin runtime => runtime.Framework,
            ProjectOrigin { ByHand: true } => "project",
            null => null,
            _ => origin.ToString(),
        };
    }

    [Fact]
    public void LayersNameTheKeywordsRuntimeFrameworksCreateTheSameInEveryLayer()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var kid = new FakeLayer(r => [new Edit(r.FormKey, new AddKeyword(new RuntimeKeyword("Unlisted")))], typeof(AddKeyword)) { Dll = "po3_KeywordItemDistributor.dll" };
        var skyPatcher = new FakeLayer(r => [new Edit(r.FormKey, new AddKeyword(new RuntimeKeyword("Second")))], typeof(AddKeyword)) { Dll = "SkyPatcher.dll" };
        var session = Open(tree, master, new FakePatcher("t", [], layers: [kid, skyPatcher]));
        session.Do([new AddRule(new Edit(hood.FormKey, new AddKeyword(new RuntimeKeyword("Third"))))]);
        var armor = session.Records.Kind("Armor");

        var layers = session.Layers(hood.FormKey, "Edits");
        var keywords = RecordInspector.Read(session.Records.Data, armor, session.Records.Catalog(armor).Records.Single(), layers.Layers, layers.KeywordName)
            .Fields.Single(f => f.Name == "Keywords").Children;

        layers.Layers.Count.ShouldBe(3);
        keywords.Select(k => k.Values.Skip(1).Select(v => v?.Split(' ')[0]).ToList()).ShouldBe(
        [
            ["Third", "Third", "Third"],
            [null, "Unlisted", "Unlisted"],
            [null, null, "Second"],
        ]);
        keywords.Select(k => k.Values[^1]).Distinct().Count().ShouldBe(3);
        keywords[0].Values.Skip(1).Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public void GroupsItemsByTheOutfitsThatListThemOrAreGivenThemByEdits()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var boots = master.Armors.AddNew("Boots");
        var hood = master.Armors.AddNew("Hood");
        master.Outfits.AddNew("GuardOutfit").Items = [boots.ToLink<IOutfitTargetGetter>()];
        var empty = master.Outfits.AddNew("EmptyOutfit");
        empty.Items = [];
        var session = Open(tree, master, new FakePatcher("t", []));

        var group = Outfits.Of(session).ShouldHaveSingleItem();

        group.Label.ShouldBe("GuardOutfit");
        group.Items.ShouldBe([boots.FormKey]);
        group.Items.ShouldNotContain(hood.FormKey);
        session.Do([new AddRule(new Edit(empty.FormKey, new DistributeItem(hood.FormKey)))]);
        Outfits.Of(session).Select(o => (o.Label, o.Items.Single())).ShouldBe([("EmptyOutfit", hood.FormKey), ("GuardOutfit", boots.FormKey)]);
        session.Undo();
        Outfits.Of(session).ShouldHaveSingleItem().Label.ShouldBe("GuardOutfit");
    }

    [Fact]
    public void ListedSlotsApplyRuntimeFrameworksAndTheProjectsEdits()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([32]) };
        var hood = master.Armors.AddNew("Hood");
        hood.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([30, 31]) };
        var layer = new FakeLayer(r => r.FormKey == hood.FormKey ? [new Edit(r.FormKey, new RemoveBipedSlot(31))] : [], typeof(RemoveBipedSlot));
        var session = Open(tree, master, new FakePatcher("t", [], layers: [layer]));
        var armor = session.Records.Kind("Armor");
        session.Do([new AddRule(new Edit(cuirass.FormKey, new AddBipedSlot(52)))]);

        var slots = session.SlotsListed(armor);

        slots[cuirass.FormKey]!.Order().ShouldBe([32, 52]);
        slots[hood.FormKey]!.Order().ShouldBe([30]);
        armor.Slotted.ShouldBeTrue();
        session.Records.Kind("Weapon").Slotted.ShouldBeFalse();
    }

    [Fact]
    public void FactsGiveEachRecordsKeywordsAsItsPluginsFrameworksAndTheProjectLeaveThemNamedByEditorIdEvenWhereTheLoadOrderLacksThem()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var warm = master.Keywords.AddNew("Warm");
        var rich = master.Keywords.AddNew("Rich");
        var fur = master.Armors.AddNew("Fur");
        fur.Keywords = [warm.ToLink(), rich.ToLink()];
        var hide = master.Armors.AddNew("Hide");
        var plain = master.Armors.AddNew("Plain");
        var layer = new FakeLayer(r => r.FormKey == hide.FormKey ? [new Edit(r.FormKey, new AddKeyword(new RuntimeKeyword("sakr_kwd_Distributed")))] : [], typeof(AddKeyword));
        var session = Open(tree, master, new FakePatcher("t", [], layers: [layer]));
        var armor = session.Records.Kind("Armor");
        session.Do(
        [
            new AddRule(new Edit(hide.FormKey, new AddKeyword(new RuntimeKeyword("PS_Made")))),
            new AddRule(new Edit(fur.FormKey, new RemoveKeyword(new KeywordForm(rich.FormKey)))),
        ]);

        var facts = session.FactsOn(armor, session.Catalog(armor).Records, TestContext.Current.CancellationToken);

        facts.Keywords[fur.FormKey].ShouldBe(["Warm"], ignoreOrder: true);
        facts.Keywords[hide.FormKey].ShouldBe(["sakr_kwd_Distributed", "PS_Made"], ignoreOrder: true);
        facts.Keywords[plain.FormKey].ShouldBeEmpty();
        facts.Frameworks[hide.FormKey].ShouldBe(["Fake.dll"]);
        facts.Frameworks[fur.FormKey].ShouldBeEmpty();
        session.Undo();
        session.FactsOn(armor, session.Catalog(armor).Records, TestContext.Current.CancellationToken).Keywords[fur.FormKey].ShouldBe(["Warm", "Rich"], ignoreOrder: true);
    }

    [Fact]
    public void FactsGiveEachRecordTheTraitsItHasFromThePluginAFrameworkOrAppliedAndOfferTheTraitsThatApply()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var sheer = master.Keywords.AddNew("Sheer");
        var veil = master.Armors.AddNew("Veil");
        veil.Keywords = [sheer.ToLink()];
        var gown = master.Armors.AddNew("Gown");
        var robe = master.Armors.AddNew("Robe");
        var plain = master.Armors.AddNew("Plain");
        var sheerTrait = new FakeTrait("sheer", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(sheer.FormKey)))], group: "Cloth",
            present: r => r.Keywords.Contains(sheer.FormKey), applies: r => r.RecordType == "Armor");
        // a Trait that cannot tell it is there counts where it is applied
        var tagTrait = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[T]"))], group: "Cloth", applies: r => r.RecordType == "Armor");
        var edge = new FakeTrait("edge", _ => [], group: "Blades", applies: r => r.RecordType == "Weapon");
        var layer = new FakeLayer(r => r.FormKey == gown.FormKey ? [new Edit(r.FormKey, new AddKeyword(new KeywordForm(sheer.FormKey)))] : [], typeof(AddKeyword));
        var session = Open(tree, master, new FakePatcher("t", [sheerTrait, tagTrait, edge], layers: [layer]));
        var armor = session.Records.Kind("Armor");
        var armors = session.Catalog(armor).Records;
        session.Do([new ApplyTrait("t:tag", [robe.FormKey])]);

        var facts = session.FactsOn(armor, armors, TestContext.Current.CancellationToken);

        facts.Applying.ShouldBe([new FactTrait("t:sheer", "sheer", "Cloth", "Cloth"), new FactTrait("t:tag", "tag", "Cloth", "Cloth")]);
        facts.Traits[veil.FormKey].ShouldBe(["t:sheer"]);
        facts.Traits[gown.FormKey].ShouldBe(["t:sheer"]);
        facts.Traits[robe.FormKey].ShouldBe(["t:tag"]);
        facts.Traits[plain.FormKey].ShouldBeEmpty();
        session.Do([new AddRule(new Edit(veil.FormKey, new RemoveKeyword(new KeywordForm(sheer.FormKey))))]);
        session.FactsOn(armor, armors, TestContext.Current.CancellationToken).Traits[veil.FormKey].ShouldBeEmpty();
    }

    [Fact]
    public void LayersRunInGameOrderEachHandedTheProjectsEditsAndWhatEarlierLayersDid()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var bare = new KeywordForm(master.Keywords.AddNew("Bare").FormKey);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([32]) };
        var skyPatcherRuns = 0;
        IEnumerable<Edit> SkyPatcher(IRecordContext r)
        {
            Interlocked.Increment(ref skyPatcherRuns);
            return r.Keywords.Contains(bare.FormKey) ? [new Edit(r.FormKey, new AddBipedSlot(52))] : [];
        }
        var skyPatcher = new FakeLayer(SkyPatcher, typeof(AddBipedSlot)) { Dll = "SkyPatcher.dll" };
        var kid = new FakeLayer(r => r.BipedSlots!.Contains(32) ? [] : [new Edit(r.FormKey, new AddKeyword(bare))], typeof(AddKeyword)) { Dll = "po3_KeywordItemDistributor.dll" };
        var session = Open(tree, master, new FakePatcher("t", [], layers: [skyPatcher, kid]));
        var armor = session.Records.Kind("Armor");
        var context = session.Contexts(armor, session.Records.Catalog(armor).Records).Single();
        IReadOnlyList<int> Slots() => [.. session.SlotsListed(armor)[cuirass.FormKey]!.Order()];

        session.Patchers.RuntimeLayers.ShouldBe([kid, skyPatcher]);
        Slots().ShouldBe([32]);
        session.Do([new AddRule(new Edit(cuirass.FormKey, new RemoveBipedSlot(32)))]);
        Slots().ShouldBe([52]);
        session.Baseline(context).Select(e => e.Edit).ShouldBe([new Edit(cuirass.FormKey, new AddKeyword(bare)), new Edit(cuirass.FormKey, new AddBipedSlot(52))]);
        var runs = skyPatcherRuns;
        Slots().ShouldBe([52]);
        skyPatcherRuns.ShouldBe(runs);
        session.Undo();
        Slots().ShouldBe([32]);
        session.Baseline(context).Select(e => e.Edit).ShouldBeEmpty();
    }

    [Fact]
    public void SlotsRunOnlyLayersThatChangeSlotsAndLayersKeepOnlyTheEditsTheyDeclare()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hooded = new KeywordForm(master.Keywords.AddNew("Hooded").FormKey);
        var hood = master.Armors.AddNew("Hood");
        hood.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([30, 31]) };
        var keywordRuns = 0;
        var keywords = new FakeLayer(r => { Interlocked.Increment(ref keywordRuns); return [new Edit(r.FormKey, new AddKeyword(hooded)), new Edit(r.FormKey, new RemoveBipedSlot(30))]; }, typeof(AddKeyword));
        var session = Open(tree, master, new FakePatcher("t", [], layers: [keywords]));
        var armor = session.Records.Kind("Armor");

        session.SlotsListed(armor)[hood.FormKey]!.Order().ShouldBe([30, 31]);
        keywordRuns.ShouldBe(0);

        var context = session.Contexts(armor, session.Records.Catalog(armor).Records).Single();
        session.Baseline(context).Select(e => e.Edit).ShouldBe([new Edit(hood.FormKey, new AddKeyword(hooded))]);
    }

    [Fact]
    public void ARecordTheProjectCreatesIsListedEditedThroughRulesAndGoesWithItsAction()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var session = Open(tree, master, new FakePatcher("t", []));
        var location = session.Records.Kind("Location");
        var key = new FormKey(ProjectRecords.Plugin, 0x800);
        var create = new CreateRecord("Location", key, "PS_Den");

        var replay = session.Do([create, new AddRule(new Edit(key, new SetName("The Den")))]);

        replay.Problems.ShouldBeEmpty();
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(key, new SetName("The Den"))]);
        StableAllocator.For(session.Project, GameRelease.SkyrimSE).GetNextFormKey().ShouldBe(new FormKey(ProjectRecords.Plugin, 1));
        var listed = session.Catalog(location).Records.ShouldHaveSingleItem();
        (listed.FormKey, listed.EditorId).ShouldBe((key, "PS_Den"));
        var context = session.Contexts(location, [listed]).ShouldHaveSingleItem();
        (context.RecordType, context.EditorId, context.Plugin).ShouldBe(("Location", "PS_Den", ProjectRecords.Plugin));
        session.Undo().Edits.ShouldBeEmpty();
        session.Catalog(location).Records.ShouldBeEmpty();
        session.Do([new CreateRecord("Cell", key, "PS_Cell")]).Problems.ShouldBe([new CannotCreate(key, "PS_Cell", "Cell")]);
    }

    [Fact]
    public async Task ASessionOnAModlistWhoseRecordTypesWereKeptReadsOnlyTheCatalogsOfThoseTypes()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var scroll = master.Scrolls.AddNew("FireScroll");
        master.Activators.AddNew("Lever");
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var options = SessionOptions.Default with { Caches = tree.Path("caches"), Modlist = Guid.NewGuid() };
        var project = Project.Of([new AddRule(new Edit(scroll.FormKey, new SetName("Flames")))]);
        List<ProjectSession> opened = [];
        ProjectSession Open()
        {
            var open = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), project, tree.Path("project"), [], options: options);
            opened.Add(open);
            return open;
        }
        var first = Open();
        first.Records.Catalogued.Select(k => k.Name).ShouldContain("Activator");

        first.KeepRecordTypes();
        var session = Open();

        session.Replay.Edits.Select(e => e.Edit.Target).ShouldBe([scroll.FormKey]);
        // the session reads keywords and, ahead of time, armor and weapons
        session.Records.Catalogued.Select(k => k.Name).ShouldBeSubsetOf(["Armor", "Keyword", "Scroll", "Weapon"]);
        Open().Records.Catalogued.Select(k => k.Name).ShouldNotContain("Activator");
        File.Exists(Path.Combine(tree.Path("caches"), options.Modlist.ToString("N"), "record-types.bin")).ShouldBeTrue();
        // each session writes its reference index into the caches in the background
        await Task.WhenAll(opened.Select(o => o.Records.ReferencesAsync()));
    }

    [Fact]
    public void ARecordsContextIsMadeOnceAndHandedBackOnEveryLaterAsk()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        master.Armors.AddNew("Helmet");
        var session = Open(tree, master, new FakePatcher("t", []));
        var armor = session.Records.Kind("Armor");
        var records = session.Catalog(armor).Records;

        var first = session.Contexts(armor, records.Take(1));
        var both = session.Contexts(armor, [.. records, records[0]]);

        both.Select(c => c.EditorId).ShouldBe(["Cuirass", "Helmet", "Cuirass"]);
        both[0].ShouldBeSameAs(first[0]);
        both[2].ShouldBeSameAs(first[0]);
        session.Contexts(armor, records)[1].ShouldBeSameAs(both[1]);
    }

    [Fact]
    public void ARuleOverARecordTypeChangesTheRecordsOfThatTypeTheProjectCreated()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cave = master.Locations.AddNew("Cave");
        var session = Open(tree, master, new FakePatcher("t", []));
        var den = new FormKey(ProjectRecords.Plugin, 0x800);

        var replay = session.Do([new CreateRecord("Location", den, "PS_Den"), new AddRule(new Rule(new RecordTypeIs("Location"), [new SetName("Somewhere")]))]);

        replay.Problems.ShouldBeEmpty();
        replay.Edits.Select(e => e.Edit.Target).ShouldBe([cave.FormKey, den], ignoreOrder: true);
    }

    [Fact]
    public void AProjectWithARuleOverTheTypeOfARecordItCreatesOpens()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cave = master.Locations.AddNew("Cave");
        var den = new FormKey(ProjectRecords.Plugin, 0x800);

        var session = Open(tree, master, Project.Of([new CreateRecord("Location", den, "PS_Den"), new AddRule(new Rule(new RecordTypeIs("Location"), [new SetName("Somewhere")]))]));

        session.Replay.Problems.ShouldBeEmpty();
        session.Replay.Edits.Select(e => e.Edit.Target).ShouldBe([cave.FormKey, den], ignoreOrder: true);
    }

    [Fact]
    public void APatcherWhoseTraitOrRecipeThrowsChangesNothingAndLeavesTheProjectWorking()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var broken = new FakePatcher(
            "bad",
            [new FakeTrait("boom", _ => throw new InvalidOperationException("trait"))],
            [new FakeRecipe("boom", _ => throw new InvalidOperationException("recipe"))]);
        var session = Open(tree, master, Project.Of([]), new FakePatcher("t", [tag]), broken);
        Edit tagged = new(cuirass.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"));

        var replay = session.Do([new ApplyTrait("bad:boom", [cuirass.FormKey]), new ApplyTrait("t:tag", [cuirass.FormKey])]);
        replay.Edits.Select(e => e.Edit).ShouldBe([tagged]);
        SuggestionStates.For(session.Patchers, session.Replay, [ListedRecord.Of(session, cuirass.FormKey)], session.Modlist, TestContext.Current.CancellationToken).ShouldBeEmpty();

        session.Undo().Edits.ShouldBeEmpty();
        session.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    }

    [Fact]
    public void ATraitARuleAppliesToEveryArmorShowsAmongEachOnesRulesAndUntickingItOnOneIsOneUndoStep()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        var boots = master.Armors.AddNew("IronBoots");
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var session = Open(tree, master, new FakePatcher("t", [tag]));
        var every = new Rule(new RecordTypeIs("Armor"), [new HasTrait("t:tag")]);
        var armor = session.Records.Kind("Armor");
        var contexts = session.Contexts(armor, session.Records.Catalog(armor).Records);

        session.Do([new AddRule(every)]).Traits.Keys.ShouldBe([cuirass.FormKey, boots.FormKey], ignoreOrder: true);
        contexts.ShouldAllBe(c => session.Rules(c).Any(r => r.Changes.Single().Change == new HasTrait("t:tag", null)));

        session.Do([new RemoveTrait("t:tag", [boots.FormKey])]).Traits.Keys.ShouldBe([cuirass.FormKey]);
        session.Project.Actions(TestOrder.Plain).ShouldBe([new AddRule(every), new AddRule(new Rule(new FormIs(boots.FormKey), [new NotTrait("t:tag")]))]);
        session.Undo().Traits.Keys.ShouldBe([cuirass.FormKey, boots.FormKey], ignoreOrder: true);
    }

    [Fact]
    public void TakingATraitOffOneRecordOfARuleNamingManyOverridesItForThatRecordInPlaceOfCopyingTheRule()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        List<FormKey> armors = [.. Enumerable.Range(0, 40).Select(i => master.Armors.AddNew($"Armor{i}").FormKey)];
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var session = Open(tree, master, new FakePatcher("t", [tag]));
        var many = new Rule(FormSets.Filter(armors), [new HasTrait("t:tag")]);
        session.Do([new AddRule(many)]);

        session.Do([new RemoveTrait("t:tag", [armors[3]])]).Traits.Keys.ShouldNotContain(armors[3]);

        session.Project.Actions(TestOrder.Plain).ShouldBe([new AddRule(many), new AddRule(new Rule(new FormIs(armors[3]), [new NotTrait("t:tag")]))]);
        session.Replay.Traits.Count.ShouldBe(39);
    }

    [Fact]
    public void TakingOffATraitThePluginGivesTakesOffItsKeywordAndUndoPutsItBack()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hooded = master.Keywords.AddNew("Hooded");
        var robe = master.Armors.AddNew("Robe");
        robe.Keywords = [hooded.ToLink()];
        var keyword = new KeywordForm(hooded.FormKey);
        var hood = new FakeTrait("hood", r => [new Edit(r.FormKey, new AddKeyword(keyword))], present: r => r.Keywords.Contains(hooded.FormKey));
        var session = Open(tree, master, new FakePatcher("t", [hood]));
        var armor = session.Records.Kind("Armor");
        bool Hooded() => session.Contexts(armor, session.Records.Catalog(armor).Records)
            .Any(c => TraitStates.For(session.Patchers, session.Replay, [c], session.Modlist, session.Baseline, TestContext.Current.CancellationToken).Single().Present > 0);
        Hooded().ShouldBeTrue();

        session.Do([new RemoveTrait("t:hood", [robe.FormKey])]);

        session.Project.Actions(TestOrder.Plain).ShouldBe([new AddRule(new Rule(new FormIs(robe.FormKey), [new RemoveKeyword(keyword)]))]);
        Hooded().ShouldBeFalse();
        session.Undo();
        Hooded().ShouldBeTrue();
    }

    [Fact]
    public void AChangeTellsItsGesturesResolvedThenItsRecordsReplayedAndUndoTellsOnlyTheReplay()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        List<FormKey> armors = [.. Enumerable.Range(0, 70).Select(i => master.Armors.AddNew($"Armor{i}").FormKey)];
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var mark = new FakeTrait("mark", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[M]"))]);
        var session = Open(tree, master, new FakePatcher("t", [tag, mark]));
        var told = new Changes();

        session.Do([new ApplyTrait("t:tag", armors), new ApplyTrait("t:mark", armors)], told).Traits.Count.ShouldBe(70);

        told.Told.ShouldBe(
        [
            new ChangeProgress(ChangeStage.Resolving, 0), new ChangeProgress(ChangeStage.Resolving, 0.5),
            new ChangeProgress(ChangeStage.Replaying, 0), new ChangeProgress(ChangeStage.Replaying, 64.0 / 70),
        ]);
        session.Do([new AddRule(new Rule(new FormIs(armors[0]), [new NotTrait("t:tag")]))]);
        told.Told.Clear();
        session.Undo(told);
        // only the record the undone rule named is replayed again
        told.Told.ShouldBe([new ChangeProgress(ChangeStage.Replaying, 0)]);
    }

    [Fact]
    public void ANewLocationIsCreatedNamedUnderItsParentWithTheCellsInItAndExportsSoAsOneUndoStep()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var hold = master.Locations.AddNew("Hold");
        var inn = new Cell(master) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        master.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 0,
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [inn] }],
        });
        var session = Open(tree, master, new FakePatcher("t", []));
        var cellKind = session.Records.Kind("Cell");
        var cells = session.Contexts(cellKind, session.Catalog(cellKind).Records);

        var step = NewLocations.Plan(session.Project, session.Modlist.Release, "PS_Inn", "The Inn", new Dictionary<RecordLink, FormKey> { [RecordLink.ParentLocation] = hold.FormKey }, cells, session.Hand, session.Writers);
        session.Do(step.Actions).Problems.ShouldBeEmpty();

        step.Skipped.ShouldBeEmpty();
        var created = session.Active!.Created.Single().Record;
        session.Replay.Edits.Select(e => e.Edit).ShouldBe(
        [
            new Edit(created, new SetName("The Inn")),
            new Edit(created, new SetLink(RecordLink.ParentLocation, hold.FormKey)),
            new Edit(inn.FormKey, new SetLink(RecordLink.Location, created)),
        ], ignoreOrder: true);
        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
        result.Problems.ShouldBeEmpty();
        using (var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            (patch.ModHeader.Author, patch.ModHeader.Description).ShouldBe((ProjectStamp.Author, ProjectStamp.Description(session.Project.Id)));
            var location = patch.Locations.ShouldHaveSingleItem();
            (location.EditorID, location.Name?.String, location.ParentLocation.FormKey).ShouldBe(("PS_Inn", "The Inn", hold.FormKey));
            patch.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem().Location.FormKey.ShouldBe(location.FormKey);
        }
        session.Undo().Edits.ShouldBeEmpty();
        session.Catalog(session.Records.Kind("Location")).Records.Select(r => r.FormKey).ShouldBe([hold.FormKey]);
    }

    [Fact]
    public void AnExportedPluginCreatesTheProjectsRecordsWithItsOwnFormKeysAndLinksToThem()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var list = master.FormLists.AddNew("Places");
        var session = Open(tree, master, new FakePatcher("t", []));
        var den = new FormKey(ProjectRecords.Plugin, 0x800);
        var hall = new FormKey(ProjectRecords.Plugin, den.ID + 1);
        session.Do(
        [
            new CreateRecord("Location", den, "PS_Den"),
            new CreateRecord("Location", hall, "PS_Hall"),
            new AddRule(new Edit(den, new SetName("The Den"))),
            new AddRule(new Edit(list.FormKey, new AddToFormList(hall))),
        ]).Problems.ShouldBeEmpty();

        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");

        result.Problems.ShouldBeEmpty();
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        patch.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([master.ModKey]);
        var locations = patch.Locations.ToDictionary(l => l.EditorID!);
        locations.Keys.ShouldBe(["PS_Den", "PS_Hall"], ignoreOrder: true);
        locations.Values.ShouldAllBe(l => l.FormKey.ModKey == patch.ModKey);
        locations["PS_Den"].Name!.String.ShouldBe("The Den");
        patch.FormLists.ShouldHaveSingleItem().Items.Select(i => i.FormKey).ShouldBe([locations["PS_Hall"].FormKey]);
    }

    [Fact]
    public void CreatedRecordsAndKeywordsAnExportDefinesTakeTheLowestFreeIdsInTheOrderTheProjectMadeThem()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        var session = Open(tree, master, new FakePatcher("t", []));
        var den = new FormKey(ProjectRecords.Plugin, 0x800);
        var hall = new FormKey(ProjectRecords.Plugin, den.ID + 1);
        session.Do(
        [
            new CreateRecord("Location", den, "PS_Den"),
            new CreateRecord("Location", hall, "PS_Hall"),
            new AddRule(new Edit(hall, new SetName("The Hall"))),
            new AddRule(new Edit(cuirass.FormKey, new AddKeyword(new RuntimeKeyword("PS_Fresh")))),
        ]).Problems.ShouldBeEmpty();

        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");

        result.Problems.ShouldBeEmpty();
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        patch.Locations.Select(l => (l.EditorID, l.FormKey)).ShouldBe([("PS_Den", new FormKey(patch.ModKey, 1)), ("PS_Hall", new FormKey(patch.ModKey, 2))], ignoreOrder: true);
        patch.Locations.Single(l => l.EditorID == "PS_Hall").Name!.String.ShouldBe("The Hall");
        patch.Keywords.ShouldHaveSingleItem().FormKey.ID.ShouldBe(3u);
    }

    [Fact]
    public void RemovingACreatedRecordTakesItAndTheLayersRulesOnItAloneOutAsOneUndoStepAndIsRefusedInALayerThatDoesNotCreateIt()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        var session = Open(tree, master, new FakePatcher("t", []));
        var den = new FormKey(ProjectRecords.Plugin, 0x800);
        var both = new Rule(new AnyOf([new FormIs(den), new FormIs(cuirass.FormKey)]), [new AddKeyword(new RuntimeKeyword("PS_Both"))]);
        session.Do([new CreateRecord("Location", den, "PS_Den"), new AddRule(new Edit(den, new SetName("Den"))), new AddRule(both)]);

        session.Do([new RemoveRecord(den)]);

        session.Active!.Created.ShouldBeEmpty();
        session.Active.Rules.ShouldBe([both]);
        session.Created.ShouldBeEmpty();
        session.Undo();
        session.Active!.Created.ShouldHaveSingleItem().Record.ShouldBe(den);
        session.Active.Rules.Count.ShouldBe(2);
        session.AddLayer(id => new RulesLayer(id, "Other", EspWriter.Id));
        Should.Throw<InvalidOperationException>(() => session.Do([new RemoveRecord(den)]));
        session.Project.Layers.Single(l => l.Id == Project.FirstLayer).Created.ShouldHaveSingleItem();
    }

    [Fact]
    public void PreviewingAnExportLeavesWhereTheProjectsFormsStandAsItWasAndOnlyARealExportPlacesThem()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var den = new FormKey(ProjectRecords.Plugin, 0x800);
        var session = Open(tree, master, Project.Of([new CreateRecord("Location", den, "PS_Den")]), new FakePatcher("t", []));
        session.Do([new AddRule(new Edit(den, new SetName("Den")))]);
        var saved = session.Project;

        ExportPreview.Of(session, ExportFormat.Plugin, new PluginLayout(Split: true)).Files.ShouldNotBeEmpty();
        ExportPreview.Of(session, ExportFormat.Plugin).Files.ShouldNotBeEmpty();

        session.Project.Ids.SameAs(IdRegistry.Empty).ShouldBeTrue();
        session.SameAs(saved).ShouldBeTrue();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();
        session.Project.Ids.Records.Keys.ShouldBe([0x800u]);
        session.Project.Ids.EditorIds.ShouldBe(new Dictionary<uint, string> { [0x800] = "PS_Den" });
        session.Undo();
        session.Project.Ids.Records.Keys.ShouldBe([0x800u]);
    }

    [Fact]
    public void ARecordIsHandedOutAsTheSameEffectiveRecordUntilItsOwnEditsChange()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var (cuirass, boots) = (master.Armors.AddNew("Cuirass"), master.Armors.AddNew("Boots"));
        var session = Open(tree, master, new FakePatcher("t", [new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[T]"))])]));
        var records = session.Resolved([cuirass.FormKey, boots.FormKey]);
        var cancel = TestContext.Current.CancellationToken;
        var first = session.Effective(records, cancel);

        session.Effective(records, cancel).ShouldBe(first);
        session.Do([new AddRule(new Edit(boots.FormKey, new SetName("Greaves")))]);
        var after = session.Effective(records, cancel);

        after[0].ShouldBeSameAs(first[0]);
        after[1].ShouldNotBeSameAs(first[1]);
        after[1].Name.ShouldBe("Greaves");
        static IEnumerable<string> Shown(IEnumerable<TraitState> states) =>
            states.Select(s => $"{s.Trait.QualifiedName} {string.Join(',', s.Records)} {string.Join(',', s.PresentOn.Order())}");
        Shown(session.TraitStates(records, cancel)).ShouldBe(Shown(TraitStates.For(session.Patchers, session.Replay, records, session.Modlist, session.Baseline, cancel)));
        session.TraitStates(records, cancel).ShouldNotBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AReplayFromSeveralEditsAgoIsLetGoWhileTheLayersBelowAreRead(bool activeOnTop)
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        var project = Project.Of([]);
        project = project with
        {
            Layers = [.. project.Layers, new RulesLayer("2", "Top", EspWriter.Id)],
            Stack = [new LayerItem(Project.FirstLayer), new LayerItem("2")],
        };
        var session = Open(tree, master, project, new FakePatcher("t", []));
        session.Activate(activeOnTop ? "2" : Project.FirstLayer);

        var first = Edited(session, cuirass.FormKey, "Name 0");
        for (var i = 1; i < 6; i++)
        {
            Edited(session, cuirass.FormKey, $"Name {i}");
        }
        await session.Settled();
        // work in the background after an edit holds its own replay until it ends
        for (var tries = 0; first.IsAlive && tries < 100; tries++)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        first.IsAlive.ShouldBeFalse();
        session.Undo();
        session.Replay.EditsOn[cuirass.FormKey].Select(e => e.Edit.Change).Last().ShouldBe(new SetName("Name 4"));
    }

    // the replay an edit in the active layer leaves, after the layers below it are read as suggestions read them
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference Edited(ProjectSession session, FormKey record, string name)
    {
        var replay = session.Do([new AddRule(new Edit(record, new SetName(name)))]);
        session.Suggest(session.Resolved([record]), TestContext.Current.CancellationToken);
        return new WeakReference(replay);
    }

    [Fact]
    public void ARecordMadeByHandNeverTakesTheIdOfOneADisabledLayerCreates()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var first = ProjectRecords.First(GameRelease.SkyrimSE, null);
        var off = new FormKey(ProjectRecords.Plugin, first);
        var high = new FormKey(ProjectRecords.Plugin, 0x800);
        var project = Project.Of([new CreateRecord("Location", off, "PS_Off"), new CreateRecord("Location", high, "PS_High")]);
        project = project with
        {
            Layers = [.. project.Layers, new RulesLayer("2", "Hand", EspWriter.Id)],
            Stack = [new LayerItem(Project.FirstLayer, Enabled: false), new LayerItem("2")],
        };
        var session = Open(tree, master, project, new FakePatcher("t", []));

        var (made, actions) = NewRecords.Plan(session.Project, session.Modlist.Release, "Location", "PS_Hand", null, new Dictionary<RecordLink, FormKey>());
        session.Do(actions).Problems.ShouldBeEmpty();
        session.Edit(p => p with { Stack = [new LayerItem(Project.FirstLayer), new LayerItem("2")] }).Problems.ShouldBeEmpty();

        made.ShouldNotBeOneOf(off, high);
        made.ShouldBe(new FormKey(ProjectRecords.Plugin, first + 1));
        session.Created.ShouldBe([off, high, made], ignoreOrder: true);
    }

    [Fact]
    public void ARecordMadeByHandAgainUnderAnEditorIdAnExportPlacedGetsItsOldPlaceBackAfterReopening()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var session = Open(tree, master, new FakePatcher("t", []));
        FormKey Make(ProjectSession on, string editorId)
        {
            var (record, actions) = NewRecords.Plan(on.Project, on.Modlist.Release, "Location", editorId, null, new Dictionary<RecordLink, FormKey>());
            on.Do(actions).Problems.ShouldBeEmpty();
            return record;
        }
        IReadOnlyDictionary<string, uint> Exported(ProjectSession from, string name)
        {
            from.ExportAs(ExportFormat.Plugin, tree.Path(name), "Out").Problems.ShouldBeEmpty();
            using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path($"{name}/Out.esp"), SkyrimRelease.SkyrimSE);
            return patch.Locations.ToDictionary(l => l.EditorID!, l => l.FormKey.ID);
        }
        var den = Make(session, "PS_Den");
        Make(session, "PS_Camp");
        var first = Exported(session, "first");
        session.Do([new RemoveRecord(den)]);
        Exported(session, "second").Keys.ShouldBe(["PS_Camp"]);
        var path = tree.Path("p.patchstudio");
        ProjectFolder.Create(path, session.Project);
        var reopened = Open(tree, master, ProjectFolder.Load(path).Unwrap().Project, new FakePatcher("t", []));

        var other = Make(reopened, "PS_Cave");
        var again = Make(reopened, "PS_Den");

        again.ShouldBe(den);
        other.ShouldNotBe(den);
        var third = Exported(reopened, "third");
        third["PS_Den"].ShouldBe(first["PS_Den"]);
        third["PS_Camp"].ShouldBe(first["PS_Camp"]);
        third["PS_Cave"].ShouldNotBeOneOf(first["PS_Den"], first["PS_Camp"]);
    }

    [Fact]
    public void ACreatedRecordKeepsItsIdAcrossExportsOneTakenOutLeavesItsIdRetiredUntilReclaimedAndNewOnesTakeTheLowestFree()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        FormKey Local(uint id) => new(ProjectRecords.Plugin, id);
        var session = Open(tree, master, Project.Of([new CreateRecord("Location", Local(0x800), "PS_Den"), new CreateRecord("Location", Local(0x801), "PS_Camp")]), new FakePatcher("t", []));
        IReadOnlyDictionary<string, uint> Exported(string name)
        {
            session.ExportAs(ExportFormat.Plugin, tree.Path(name), "Out").Problems.ShouldBeEmpty();
            using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path($"{name}/Out.esp"), SkyrimRelease.SkyrimSE);
            return patch.Locations.ToDictionary(l => l.EditorID!, l => l.FormKey.ID);
        }

        var first = Exported("first");
        session.Edit(p => p with { Layers = [.. p.Layers.Select(l => l with { Created = [.. l.Created.Where(c => c.Record != Local(0x800))] })] });
        session.Do([new CreateRecord("Location", Local(0x802), "PS_Cave")]);
        var second = Exported("second");
        session.ReclaimRetiredIds();
        session.Do([new CreateRecord("Location", Local(0x803), "PS_Hut")]);
        var third = Exported("third");

        first["PS_Camp"].ShouldBe(first["PS_Den"] + 1);
        first["PS_Den"].ShouldBe(1u);
        second.ShouldBe(new Dictionary<string, uint> { ["PS_Camp"] = first["PS_Camp"], ["PS_Cave"] = first["PS_Camp"] + 1 }, ignoreOrder: true);
        third.ShouldBe(new Dictionary<string, uint> { ["PS_Camp"] = first["PS_Camp"], ["PS_Cave"] = first["PS_Camp"] + 1, ["PS_Hut"] = first["PS_Den"] }, ignoreOrder: true);
        session.Project.Ids.Records.ShouldBe(new Dictionary<uint, PartId>
        {
            [0x801] = new(0, first["PS_Camp"]),
            [0x802] = new(0, first["PS_Camp"] + 1),
            [0x803] = new(0, first["PS_Den"]),
        }, ignoreOrder: true);
    }

    [Fact]
    public void AKeywordAnExportDefinesKeepsItsIdAcrossExportsAndSavesAsOthersComeAndGo()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        var session = Open(tree, master, new FakePatcher("t", []));
        IReadOnlyDictionary<string, uint> Exported(ProjectSession from, string name)
        {
            from.ExportAs(ExportFormat.Plugin, tree.Path(name), "Out").Problems.ShouldBeEmpty();
            using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path($"{name}/Out.esp"), SkyrimRelease.SkyrimSE);
            return patch.Keywords.ToDictionary(k => k.EditorID!, k => k.FormKey.ID);
        }
        var zed = new Edit(cuirass.FormKey, new AddKeyword(new RuntimeKeyword("PS_Zed")));
        session.Do([new AddRule(zed)]);

        var first = Exported(session, "first");
        session.Do([new AddRule(new Edit(cuirass.FormKey, new AddKeyword(new RuntimeKeyword("PS_Able"))))]);
        var second = Exported(session, "second");
        var path = tree.Path("p.patchstudio");
        ProjectFolder.Create(path, session.Project);
        var reopened = new ProjectSession(session.Records.Data, ProjectFolder.Load(path).Unwrap().Project, tree.Path("project"), [new FakePatcher("t", [])]);
        reopened.Do([new RemoveRule(Rule.For(zed))]);
        var third = Exported(reopened, "third");

        second["PS_Zed"].ShouldBe(first["PS_Zed"]);
        second["PS_Able"].ShouldNotBe(first["PS_Zed"]);
        session.Project.Ids.Keywords.ToDictionary(k => k.Key, k => k.Value.Id).ShouldBe(second, ignoreOrder: true);
        third.ShouldBe(new Dictionary<string, uint> { ["PS_Able"] = second["PS_Able"] });
    }

    [Fact]
    public void ALinkToACreatedRecordTheExportCannotFindIsClearedAndTheRestWritten()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var list = master.FormLists.AddNew("Places");
        var session = Open(tree, master, new FakePatcher("t", []));
        var gone = new FormKey(ProjectRecords.Plugin, 0x800);
        session.Do([new AddRule(new Edit(list.FormKey, new AddToFormList(gone))), new AddRule(new Edit(list.FormKey, new AddToFormList(master.Armors.Single().FormKey)))]);

        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");

        result.Problems.ShouldHaveSingleItem().ShouldBeOfType<FromWriter>().Problem.ShouldBeOfType<LinkCleared>();
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        patch.FormLists.ShouldHaveSingleItem().Items.Select(i => i.FormKey).ShouldBe([FormKey.Null, master.Armors.Single().FormKey]);
    }

    [Fact]
    public void AWriterThatCannotCreateRecordsIsNeverHandedEditsOnOrNamingThem()
    {
        var armor = FakeRecords.Armor("PlanArmor", "Cuirass");
        var created = new FormKey(ProjectRecords.Plugin, 0x800);
        var on = AppliedEdit.Manual(new Edit(created, new SetName("Den")));
        var naming = AppliedEdit.Manual(new Edit(armor.FormKey, new AddToFormList(created)));
        var plain = AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("Plate")));
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor, [created] = FakeRecords.Armor("PlanCreated", "Den") };

        var plan = ExportPlan.For([(new AnyWriter(), [on, naming, plain])], records);

        plan.Assignments.ShouldHaveSingleItem().Edits.ShouldBe([plain]);
        plan.Unexpressed.ShouldBe([on, naming]);
    }

    // writes the master, opens it as the only plugin and reads its armors
    [Fact]
    public void ALayerReadingAcrossRecordsSeesEveryOneAsTheProjectAndEarlierLayersLeaveItAndRunsAgainWhenAnyChanges()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var bare = new KeywordForm(master.Keywords.AddNew("Bare").FormKey);
        var chosen = new KeywordForm(master.Keywords.AddNew("Chosen").FormKey);
        var late = new KeywordForm(master.Keywords.AddNew("Late").FormKey);
        var cuirass = master.Armors.AddNew("Cuirass");
        var helmet = master.Armors.AddNew("Helmet");
        var list = master.FormLists.AddNew("List");
        var kid = new FakeLayer(r => r.RecordType == "Armor" ? [new Edit(r.FormKey, new AddKeyword(bare))] : [], typeof(AddKeyword)) { Dll = "po3_KeywordItemDistributor.dll" };
        var later = new FakeLayer(r => r.RecordType == "Armor" ? [new Edit(r.FormKey, new AddKeyword(late))] : [], typeof(AddKeyword)) { Dll = "SkyPatcher.dll" };
        FakeLayer? flm = null;
        IEnumerable<Edit> Collect(IRecordContext r) => r.RecordType != "FormList" ? [] : flm!.Records!.All("Armor")
            .Where(a => a.Keywords.Contains(bare.FormKey) && a.Keywords.Contains(chosen.FormKey) && !a.Keywords.Contains(late.FormKey))
            .Select(a => new Edit(r.FormKey, new AddToFormList(a.FormKey)));
        flm = new FakeLayer(Collect, typeof(AddToFormList)) { Dll = "Collector.dll", After = "po3_KeywordItemDistributor.dll", Reads = new HashSet<string> { "Armor" } };
        var session = Open(tree, master, new FakePatcher("t", [], layers: [later, flm, kid]));
        var lists = session.Records.Kind("FormList");
        var context = session.Contexts(lists, session.Records.Catalog(lists).Records).Single();
        IEnumerable<FormKey> Added() => session.Baseline(context).Select(e => e.Edit.Change).OfType<AddToFormList>().Select(a => a.Item);

        session.Patchers.RuntimeLayers.ShouldBe([kid, flm, later]);
        Added().ShouldBeEmpty();
        session.Do([new AddRule(new Edit(helmet.FormKey, new AddKeyword(chosen)))]);
        Added().ShouldBe([helmet.FormKey]);
        session.Do([new AddRule(new Edit(cuirass.FormKey, new AddKeyword(chosen)))]);
        Added().ShouldBe([cuirass.FormKey, helmet.FormKey], ignoreOrder: true);
        session.Undo();
        session.Undo();
        Added().ShouldBeEmpty();
        Should.Throw<ArgumentException>(() => flm.Records!.All("Weapon").ToList());
    }

    [Fact]
    public void ALayerReadingAcrossRecordsIsHandedTheSameObjectForARecordUntilItsEditsChange()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var chosen = new KeywordForm(master.Keywords.AddNew("Chosen").FormKey);
        var cuirass = master.Armors.AddNew("Cuirass");
        var helmet = master.Armors.AddNew("Helmet");
        master.FormLists.AddNew("List");
        var reader = new FakeLayer(_ => [], typeof(AddToFormList)) { Reads = new HashSet<string> { "Armor" } };
        var session = Open(tree, master, new FakePatcher("t", [], layers: [reader]));
        Dictionary<FormKey, IRecordContext> Read() => reader.Records!.All("Armor").ToDictionary(r => r.FormKey);
        var before = Read();
        var version = reader.Records!.Version;

        Read()[cuirass.FormKey].ShouldBeSameAs(before[cuirass.FormKey]);
        session.Do([new AddRule(new Edit(helmet.FormKey, new AddKeyword(chosen)))]);
        reader.Records.Version.ShouldNotBe(version);
        var after = Read();
        after[cuirass.FormKey].ShouldBeSameAs(before[cuirass.FormKey]);
        after[helmet.FormKey].ShouldNotBeSameAs(before[helmet.FormKey]);
        after[helmet.FormKey].Keywords.ShouldContain(chosen.FormKey);
    }

    [Fact]
    public async Task ARecordListedWhileTheProjectChangesIsListedAsTheProjectWasWhenAskedEvenWhereALayerReadsOtherRecords()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var sword = master.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        using var reading = new ManualResetEventSlim();
        using var changed = new ManualResetEventSlim();
        var hold = 0;
        FakeLayer? layer = null;
        IEnumerable<Edit> Named(IRecordContext r)
        {
            if (r.RecordType != "Armor")
            {
                return [];
            }
            if (Interlocked.Exchange(ref hold, 0) == 1)
            {
                reading.Set();
                changed.Wait(TestContext.Current.CancellationToken);
            }
            return [new Edit(r.FormKey, new SetName(string.Join(',', layer!.Records!.All("Weapon").Select(w => w.Name))))];
        }
        layer = new FakeLayer(Named, typeof(SetName)) { Reads = new HashSet<string> { "Weapon" } };
        var session = Open(tree, master, new FakePatcher("t", [], layers: [layer]));
        var armor = session.Records.Kind("Armor");
        var records = session.Catalog(armor).Records;
        hold = 1;

        var listing = Task.Run(() => session.Listed(armor, records), TestContext.Current.CancellationToken);
        reading.Wait(TestContext.Current.CancellationToken);
        session.Do([new AddRule(new Edit(sword.FormKey, new SetName("Blade")))]);
        changed.Set();

        (await listing.ConfigureAwait(true)).Single().Name.ShouldBe("Sword");
        session.Listed(armor, records).Single().Name.ShouldBe("Blade");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AllTypesListsRecordsWithAnEditAndOfTypesALayerCanRenameEachByItsOwnType(bool declared)
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        var sword = master.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        var coin = master.MiscItems.AddNew("Coin");
        coin.Name = "Coin";
        var tag = master.Keywords.AddNew("Tag");
        var layer = new FakeLayer(r => r.RecordType == "Armor" ? [new Edit(r.FormKey, new SetName("Renamed"))] : [], typeof(SetName))
        {
            Types = declared ? new HashSet<string> { "Armor" } : null,
        };
        var session = Open(tree, master, new FakePatcher("t", [], layers: [layer]));
        session.Do([new AddRule(new Edit(coin.FormKey, new SetName("Gold")))]);
        var all = RecordKinds.All("All");

        var listed = session.Listed(all, session.Catalog(all).Records).ToDictionary(c => c.FormKey, c => c.Name);

        (listed[cuirass.FormKey], listed[coin.FormKey]).ShouldBe(("Renamed", "Gold"));
        listed.ContainsKey(sword.FormKey).ShouldBe(!declared);
        listed.ContainsKey(tag.FormKey).ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheFiltersReadFactsOnlyOfTypesThatCanCarryKeywordsTakeATraitOrBeChangedByAFramework(bool declared)
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        var sword = master.Weapons.AddNew("Sword");
        var rock = master.Statics.AddNew("Rock");
        var music = master.MusicTypes.AddNew("Music");
        var layer = new FakeLayer(_ => [], typeof(AddKeyword)) { Types = declared ? new HashSet<string> { "Armor" } : null };
        var session = Open(tree, master, new FakePatcher("t", [new FakeTrait("music", _ => []) { RecordTypes = new HashSet<string> { "MusicType" } }], layers: [layer]));
        var all = RecordKinds.All("All");

        var facts = session.FactsOn(all, session.Catalog(all).Records, TestContext.Current.CancellationToken);

        facts.Keywords.Keys.ShouldContain(cuirass.FormKey);
        facts.Keywords.Keys.ShouldContain(sword.FormKey);
        facts.Keywords.Keys.ShouldContain(music.FormKey);
        facts.Keywords.ContainsKey(rock.FormKey).ShouldBe(!declared);
    }

    [Fact]
    public void TheFiltersReadAsThePluginsGiveThemTheKeywordsOfATypeNoTraitOrFrameworkTakesAndAsTheProjectLeavesThemOfOneItEdits()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var mark = master.Keywords.AddNew("Mark");
        var added = master.Keywords.AddNew("Added");
        var coin = master.MiscItems.AddNew("Coin");
        coin.Keywords = [mark.ToLink()];
        var gem = master.MiscItems.AddNew("Gem");
        var layer = new FakeLayer(_ => [], typeof(AddKeyword)) { Types = new HashSet<string> { "Armor" } };
        var session = Open(tree, master, new FakePatcher("t", [new FakeTrait("armor", _ => []) { RecordTypes = new HashSet<string> { "Armor" } }], layers: [layer]));
        session.Do([new AddRule(new Edit(gem.FormKey, new AddKeyword(new KeywordForm(added.FormKey))))]);
        var all = RecordKinds.All("All");

        var facts = session.FactsOn(all, session.Catalog(all).Records, TestContext.Current.CancellationToken);

        facts.Keywords[coin.FormKey].ShouldBe(["Mark"]);
        facts.Keywords[gem.FormKey].ShouldBe(["Added"]);
    }

    [Fact]
    public void AFrameworkWhoseFilesCannotBeReadFailsItsPatcherAtOpenAndTheOthersRun()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Hood");
        var (reads, broken) = (new ReadingPatcher("reads", fails: false), new ReadingPatcher("broken", fails: true));

        var session = Open(tree, master, Project.Of([]), reads, broken);

        (reads.Read, broken.Read).ShouldBe((1, 1));
        session.Frameworks.ShouldBe(["reads"]);
        session.Patchers.Failures.Select(f => f.Patcher.Id).ShouldBe(["broken"]);
        session.Writers.Select(w => w.Info.Id).ShouldNotContain("broken");
    }

    [Fact]
    public void ALayerThatCannotSayWhatItCannotReproduceFailsItsPatcherOnceAndTheOthersRunOn()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var asked = 0;
        var unreadable = new FakeLayer(_ => []) { Dll = "Unreadable.dll", Reported = () => throw new InvalidOperationException($"unreadable {++asked}") };
        var fine = new FakeLayer(_ => []) { Dll = "Fine.dll", Reported = () => ["a line it cannot reproduce"] };

        var session = Open(tree, master, Project.Of([]), new FakePatcher("bad", [], layers: [unreadable]), new FakePatcher("good", [], layers: [fine]));
        session.Do([new AddRule(new Edit(hood.FormKey, new SetName("Cowl")))]);

        var failure = session.Patchers.Failures.ShouldHaveSingleItem();
        failure.Patcher.Id.ShouldBe("bad");
        failure.Error.ShouldBe(new Failed("unreadable 1"));
        session.Frameworks.ShouldBe(["Fine.dll"]);
        session.BaselineProblems.Select(p => (p.Framework, string.Join("|", p.Reasons.Select(r => r.Text)))).ShouldBe([("Fine.dll", "a line it cannot reproduce")]);
        asked.ShouldBe(1);
    }

    [Fact]
    public void AChangeListsAgainOnlyTheRecordsItChangedUnlessAListedLayerReadsOthersOfATypeItChanged()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        var addon = master.ArmorAddons.AddNew("CuirassAA");
        master.Armors.AddNew("Boots");
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var session = Open(tree, master, new FakePatcher("t", [tag]));
        var armor = session.Records.Kind("Armor");
        using var other = new TempTree();
        var reading = new FakeLayer(r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[R]"))], typeof(AddNameTag)) { Reads = new HashSet<string> { "Armor" } };
        var read = Open(other, master, new FakePatcher("t", [tag], layers: [reading]));

        session.Relisted(armor, session.Do([new ApplyTrait("t:tag", [cuirass.FormKey])])).ShouldBe([cuirass.FormKey]);
        session.Relisted(armor, session.Do([new SetFlag(FlagKind.Done, [cuirass.FormKey])])).ShouldBe([cuirass.FormKey]);
        read.Relisted(armor, read.Do([new ApplyTrait("t:tag", [cuirass.FormKey])])).ShouldBeNull();
        session.Relisted(armor, session.Undo()).ShouldBe([cuirass.FormKey]);

        using var third = new TempTree();
        var addons = new FakeLayer(r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[A]"))], typeof(AddNameTag)) { Reads = new HashSet<string> { "ArmorAddon" } };
        var readsAddons = Open(third, master, new FakePatcher("t", [tag], layers: [addons]));
        readsAddons.Relisted(armor, readsAddons.Do([new ApplyTrait("t:tag", [cuirass.FormKey])])).ShouldBe([cuirass.FormKey]);
        readsAddons.Relisted(armor, readsAddons.Do([new SetFlag(FlagKind.Done, [addon.FormKey])])).ShouldBeNull();

        // a layer reading armors to change form lists changes no armor's name, unless a later listed layer reads form lists, and the list of every type shows form lists
        FakeLayer Lists() => new(_ => [], typeof(AddToFormList)) { Dll = "Lists.dll", Reads = new HashSet<string> { "Armor" }, ReadsChange = new HashSet<string> { "FormList" } };
        FakeLayer Naming(IReadOnlySet<string>? reads) =>
            new(r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[N]"))], typeof(AddNameTag)) { Dll = "Naming.dll", After = "Lists.dll", Reads = reads };
        using var fourth = new TempTree();
        var listsOnly = Open(fourth, master, new FakePatcher("t", [tag], layers: [Lists(), Naming(null)]));
        listsOnly.Relisted(armor, listsOnly.Do([new ApplyTrait("t:tag", [cuirass.FormKey])])).ShouldBe([cuirass.FormKey]);
        listsOnly.Relisted(RecordKinds.All("All"), listsOnly.Do([new SetFlag(FlagKind.Done, [cuirass.FormKey])])).ShouldBeNull();
        using var fifth = new TempTree();
        var namesFromLists = Open(fifth, master, new FakePatcher("t", [tag], layers: [Lists(), Naming(new HashSet<string> { "FormList" })]));
        namesFromLists.Relisted(armor, namesFromLists.Do([new ApplyTrait("t:tag", [cuirass.FormKey])])).ShouldBeNull();
    }

    [Fact]
    public void ATraitOfAPatcherWhoseFilesCannotBeReadIsMissingFromTheReplay()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var applied = new AddRule(new Rule(new FormIs(hood.FormKey), [new HasTrait("broken:tag")]));

        var session = Open(tree, master, Project.Of([applied]), new ReadingPatcher("broken", fails: true, [tag]));

        session.Replay.Edits.ShouldBeEmpty();
        session.Replay.Traits[hood.FormKey].Keys.ShouldBe(["broken:tag"]);
        session.Replay.Problems.ShouldBe([new TraitMissing("broken:tag")]);
    }

    [Fact]
    public void ARecordNoActionNamedUntilAChangeIsFoundForThatChangeAndAgainOnRedo()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("Sword");
        var session = Open(tree, master, Project.Of([]), new FakePatcher("p", []));
        var named = new AddRule(new Rule(new FormIs(sword.FormKey), [new SetName("Sword")]));

        session.Do([named]);
        session.Undo();
        session.Redo();

        session.Replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(sword.FormKey, new SetName("Sword"))]);
        session.Replay.Problems.ShouldBeEmpty();
        session.Actions.ShouldBe([named]);
    }

    [Fact]
    public void AChangeThatFailsLeavesTheHistoryAsItWasAndTheNextReplaysAsOpeningWould()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var fragile = new FragileTrait();
        var session = Open(tree, master, Project.Of([]), new FakePatcher("p", [fragile]));
        var named = new AddRule(new Rule(new FormIs(hood.FormKey), [new SetName("Hood")]));
        var tagged = new AddRule(new Rule(new FormIs(hood.FormKey), [new HasTrait("p:fragile")]));
        session.Do([named]);

        fragile.Failing = true;
        Should.Throw<InvalidOperationException>(() => session.Do([tagged]));
        fragile.Failing = false;
        session.Actions.ShouldBe([named]);
        (session.CanUndo, session.CanRedo).ShouldBe((true, false));

        session.Do([tagged]);
        session.Undo();
        fragile.Failing = true;
        Should.Throw<InvalidOperationException>(() => session.Redo());
        fragile.Failing = false;
        (session.CanUndo, session.CanRedo).ShouldBe((true, true));
        session.Redo();

        session.Actions.ShouldBe([named, tagged]);
        var reopened = Open(tree, master, Project.Of([named, tagged]), new FakePatcher("p", [fragile]));
        session.Replay.Edits.Select(e => e.Edit).ShouldBe(reopened.Replay.Edits.Select(e => e.Edit));
        session.Replay.Edits.Select(e => e.Edit).ShouldContain(new Edit(hood.FormKey, new AddNameTag(NameTagPosition.Suffix, "[F]")));
        session.Undo();
        session.Undo();
        session.Actions.ShouldBeEmpty();
        session.CanUndo.ShouldBeFalse();
    }

    [Fact]
    public void AChangeFailingAfterItsReplayLeavesARecordTheProjectCreatesToRulesForItsType()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Hood");
        var tagged = new AddRule(new Rule(new RecordTypeIs("Armor"), [new AddNameTag(NameTagPosition.Suffix, "[T]")]));
        var created = new CreateRecord("Armor", new FormKey(ProjectRecords.Plugin, 0x800), "MadeHood");
        var session = Open(tree, master, Project.Of([tagged]), new FakePatcher("p", []));
        session.Do([created]);
        var failing = true;
        session.Publishing = () =>
        {
            if (failing)
            {
                failing = false;
                throw new IOException("a plugin could not be read");
            }
        };

        Should.Throw<IOException>(() => session.Undo());
        var named = new AddRule(new Rule(new RecordTypeIs("Armor"), [new SetName("Named")]));
        session.Do([named]);

        session.Actions.ShouldBe([created, tagged, named]);
        var reopened = Open(tree, master, Project.Of([tagged, created, named]), new FakePatcher("p", []));
        session.Replay.Edits.Select(e => e.Edit).ShouldBe(reopened.Replay.Edits.Select(e => e.Edit), ignoreOrder: true);
        session.Replay.EditsOn[created.Record].Select(e => e.Edit.Change).ShouldBe([new AddNameTag(NameTagPosition.Suffix, "[T]"), new SetName("Named")]);
    }

    [Fact]
    public void TheSessionReplaysTheEnabledLayersInGameOrderAndRecordsIntoTheActiveOne()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var boots = master.Armors.AddNew("Boots");
        Rule Named(string name) => Rule.For(new Edit(hood.FormKey, new SetName(name)));
        var project = new Project(
            "P", null,
            [
                new RulesLayer("low", "Low", EspWriter.Id, [Named("Low")], []),
                new RulesLayer("high", "High", EspWriter.Id, [Named("High")], []),
                new RulesLayer("off", "Off", EspWriter.Id, [Named("Off")], []),
            ],
            [new LayerItem("low"), new FolderItem("f", "F", [new LayerItem("high"), new LayerItem("off", Enabled: false)])]);
        var session = Open(tree, master, project, new FakePatcher("p", []));
        session.Activate("low");
        session.CanUndo.ShouldBeFalse();

        session.Replay.EditsOn[hood.FormKey].Select(e => e.Edit.Change).Last().ShouldBe(new SetName("High"));
        session.Replay.Edits.Select(e => e.Edit.Change).ShouldNotContain(new SetName("Off"));
        var step = new AddRule(new Edit(boots.FormKey, new SetName("Boot")));
        session.Do([step]);

        var saved = session.Project;
        saved.Layers.Single(l => l.Id == "low").Rules.ShouldBe([Named("Low"), step.Rule]);
        saved.Layers.Single(l => l.Id == "high").Rules.ShouldBe([Named("High")]);
        saved.Layers.Single(l => l.Id == "off").Rules.ShouldBe([Named("Off")]);
        session.Actions.ShouldBe([new AddRule(Named("Low")), step, new AddRule(Named("High"))]);
        session.Undo();
        session.SameAs(project).ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => Open(tree, master, project with { Layers = [], Stack = [] }, new FakePatcher("p", [])).Do([step]));
    }

    [Fact]
    public void AGestureTakesRecordsBackOutOfTheActiveLayersRulesOnlyAndOverridesWhatALowerLayerGives()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var boots = master.Armors.AddNew("Boots");
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var lower = new Rule(new AnyOf([new FormIs(hood.FormKey), new FormIs(boots.FormKey)]), [new HasTrait("p:tag")]);
        var own = new Rule(new FormIs(boots.FormKey), [new HasTrait("p:tag")]);
        var project = new Project(
            "P", null, [new RulesLayer("low", "Low", EspWriter.Id, [lower], []), new RulesLayer("top", "Top", EspWriter.Id, [own], [])],
            [new LayerItem("low"), new LayerItem("top")]);
        var session = Open(tree, master, project, new FakePatcher("p", [tag]));

        session.Do([new RemoveTrait("p:tag", [hood.FormKey, boots.FormKey])]);

        var saved = session.Project;
        saved.Layers.Single(l => l.Id == "low").ShouldBe(project.Layers[0]);
        saved.Layers.Single(l => l.Id == "top").Rules.ShouldBe([new Rule(new AnyOf([new FormIs(hood.FormKey), new FormIs(boots.FormKey)]), [new NotTrait("p:tag")])]);
        session.Replay.Traits.GetValueOrDefault(hood.FormKey)?.ContainsKey("p:tag").ShouldNotBe(true);
        session.Replay.Traits.GetValueOrDefault(boots.FormKey)?.ContainsKey("p:tag").ShouldNotBe(true);
    }

    [Fact]
    public void TakingOutOrReplacingARuleTheActiveLayerDoesNotHoldIsRefusedAndChangesNothing()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var lower = Rule.For(new Edit(hood.FormKey, new SetName("Cowl")));
        var project = new Project(
            "P", null, [new RulesLayer("low", "Low", EspWriter.Id, [lower], []), new RulesLayer("top", "Top", EspWriter.Id)],
            [new LayerItem("low"), new LayerItem("top")]);
        var session = Open(tree, master, project, new FakePatcher("p", []));

        Should.Throw<InvalidOperationException>(() => session.Do([new RemoveRule(lower)]));
        Should.Throw<InvalidOperationException>(() => session.Do([new ReplaceRule(lower, [lower with { Changes = [new SetName("Hat")] }])]));

        session.SameAs(project).ShouldBeTrue();
        session.CanUndo.ShouldBeFalse();
        session.Replay.Edits.Select(e => e.Edit.Change).ShouldBe([new SetName("Cowl")]);
    }

    [Fact]
    public void DismissingASuggestionIsTheProjectsOwnStateNoLayersAndUndoTakesItBack()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var armor = default(RecordKind);
        var session = Open(tree, master, Project.Of([]), new FakePatcher("p", [new FakeTrait("tag", _ => [])]));
        armor = session.Records.Kind("Armor");
        session.Relisted(armor, session.Replay);

        var replay = session.Do([new DismissSuggestion("p:suggest", "p:tag", [hood.FormKey])]);

        session.Project.Layers.ShouldHaveSingleItem().Rules.ShouldBeEmpty();
        session.Project.Dismissals[hood.FormKey].ShouldBe(["p:tag"]);
        session.Relisted(armor, replay).ShouldBe([hood.FormKey]);
        session.Relisted(armor, session.Undo()).ShouldBe([hood.FormKey]);
        session.Project.Dismissals.ShouldBeEmpty();
    }

    [Fact]
    public void ASessionKeepsOnlyAsManyUndoStepsAsItsOptionsAllow()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.Of([]), tree.Path("project"), [], options: SessionOptions.Default with { UndoLimit = 2 });

        foreach (var name in new[] { "a", "b", "c" })
        {
            session.Do([new AddRule(new Edit(hood.FormKey, new SetName(name)))]);
        }
        session.Undo();
        session.Undo();

        session.CanUndo.ShouldBeFalse();
        session.Project.Layers.Single().Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("a")]);
    }

    [Fact]
    public void SuggestionsWithTheActiveLayerSwitchedOffSeeOnlyTheLayersBelowItInTheStack()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var patcher = new FakePatcher(
            "p", [new FakeKeywordTrait("low", master.Keywords.AddNew("SawLow").FormKey), new FakeKeywordTrait("other", master.Keywords.AddNew("SawOther").FormKey)],
            [new FakeRecipe("seen", r => [r.Name == "Low" ? "p:low" : "p:other"])]);
        var project = new Project(
            "P", null,
            [
                new RulesLayer("low", "Low", EspWriter.Id, [Rule.For(new Edit(hood.FormKey, new SetName("Low")))], []),
                new RulesLayer("off", "Off", EspWriter.Id),
                new RulesLayer("high", "High", EspWriter.Id, [Rule.For(new Edit(hood.FormKey, new SetName("High")))], []),
            ],
            [new LayerItem("low"), new LayerItem("off", Enabled: false), new LayerItem("high")]);
        var session = Open(tree, master, project, patcher);
        session.Activate("off");
        var context = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).Single();

        session.Suggest([context], TestContext.Current.CancellationToken).Select(s => s.Trait.QualifiedName).ShouldBe(["p:low"]);
    }

    [Fact]
    public void SuggestionsBelowTheTopSeeWhatFrameworksDoToTheRecordsAsTheLayersBelowLeaveThemAcrossRecordsToo()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var (hood, boots) = (master.Armors.AddNew("Hood"), master.Armors.AddNew("Boots"));
        var (x, y, z) = (master.Keywords.AddNew("FwX").FormKey, master.Keywords.AddNew("FwY").FormKey, master.Keywords.AddNew("FwZ").FormKey);
        var marks = new FakeLayer(r => r.Keywords.Contains(x) ? [new Edit(r.FormKey, new AddKeyword(new KeywordForm(y)))] : [], typeof(AddKeyword)) { Dll = "Marks.dll" };
        FakeLayer? across = null;
        across = new FakeLayer(
            r => r.FormKey == boots.FormKey && across!.Records!.All("Armor").Any(a => a.Keywords.Contains(x)) ? [new Edit(r.FormKey, new AddKeyword(new KeywordForm(z)))] : [],
            typeof(AddKeyword))
        {
            Dll = "Across.dll",
            After = "Marks.dll",
            Reads = new HashSet<string> { "Armor" },
        };
        var (sawY, sawZ) = (master.Keywords.AddNew("FwSawY").FormKey, master.Keywords.AddNew("FwSawZ").FormKey);
        var seen = new FakeRecipe("seen", r => [.. r.Keywords.Contains(y) ? ["t:y"] : Array.Empty<string>(), .. r.Keywords.Contains(z) ? ["t:z"] : Array.Empty<string>()]);
        var patcher = new FakePatcher("t", [new FakeKeywordTrait("y", sawY), new FakeKeywordTrait("z", sawZ)], [seen], layers: [marks, across]);
        var project = new Project(
            "P", null,
            [new RulesLayer("low", "Low", EspWriter.Id), new RulesLayer("high", "High", EspWriter.Id, [Rule.For(new Edit(hood.FormKey, new AddKeyword(new KeywordForm(x))))], [])],
            [new LayerItem("low"), new LayerItem("high")]);
        var session = Open(tree, master, project, patcher);
        var armors = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records);
        List<(string, FormKey)> Shown() =>
            [.. armors.SelectMany(a => session.Suggest([a], TestContext.Current.CancellationToken)).SelectMany(s => s.Records.Select(r => (s.Trait.QualifiedName, r))).Order()];
        Shown().ShouldBe([("t:y", hood.FormKey), ("t:z", boots.FormKey)]);

        session.Activate("low");

        Shown().ShouldBeEmpty();
        session.Activate("high");
        Shown().ShouldBe([("t:y", hood.FormKey), ("t:z", boots.FormKey)]);
    }

    [Fact]
    public void ASynthesisLayerStartsFromThePluginLayersBelowItEvenWhereALayerAboveAppliesATraitOfTheSameGroupAgain()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var (heavy, light) = (master.Keywords.AddNew("SynHeavy").FormKey, master.Keywords.AddNew("SynLight").FormKey);
        var patcher = new FakePatcher("p", [new FakeKeywordTrait("heavy", heavy, "weight"), new FakeKeywordTrait("light", light, "weight")]);
        var project = new Project(
            "P", null,
            [
                new RulesLayer("low", "Low", EspWriter.Id, [Rule.For(new Edit(hood.FormKey, new HasTrait("p:heavy")))], []),
                new RulesLayer("syn", "Synthesis", EspWriter.Id),
                new RulesLayer("high", "High", EspWriter.Id, [Rule.For(new Edit(hood.FormKey, new HasTrait("p:light")))], []),
            ],
            [new LayerItem("low"), new LayerItem("syn"), new LayerItem("high")]);
        var session = Open(tree, master, project, patcher);

        var below = session.PluginBelow("syn").Plugin;

        ((Mutagen.Bethesda.Skyrim.ISkyrimModGetter)below).Armors.Single().Keywords!.Select(k => k.FormKey).ShouldBe([heavy]);
    }

    [Fact]
    public void LayerOperationsAreUndoStepsTheReplayFollowsAndSuggestionsSeeOnlyThroughTheActiveLayer()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var patcher = new FakePatcher(
            "p", [tag, new FakeKeywordTrait("low", master.Keywords.AddNew("SawLow").FormKey), new FakeKeywordTrait("other", master.Keywords.AddNew("SawOther").FormKey)],
            [new FakeRecipe("seen", r => [r.Name == "Low" ? "p:low" : "p:other"])]);
        var session = Open(tree, master, Project.Of([new AddRule(new Edit(hood.FormKey, new SetName("Low")))]), patcher);
        var context = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).Single();
        string? Name() => EffectiveContext.Of(context, [.. session.Replay.EditsOn[hood.FormKey].Select(e => e.Edit)], session.Modlist).Name;

        session.AddLayer(_ => new RulesLayer("top", "Top", EspWriter.Id));
        session.Do([new AddRule(new Edit(hood.FormKey, new SetName("High"))), new ApplyTrait("p:tag", [hood.FormKey])]);
        Name().ShouldBe("High [X]");
        session.Activate(Project.FirstLayer);

        session.Suggest([context], TestContext.Current.CancellationToken).Select(s => s.Trait.QualifiedName).ShouldBe(["p:low"]);
        session.Edit(p => LayerOperations.MoveAbove(p, Project.FirstLayer, "top"));
        Name().ShouldBe("Low [X]");
        session.Edit(p => LayerOperations.SetEnabled(p, Project.FirstLayer, false));
        Name().ShouldBe("High [X]");
        session.Undo();
        session.Undo();
        Name().ShouldBe("High [X]");
        session.Project.Stack.Select(i => ((LayerItem)i).Layer).ShouldBe([Project.FirstLayer, "top"]);
        session.Undo();
        session.Undo();
        session.SameAs(Project.Of([new AddRule(new Edit(hood.FormKey, new SetName("Low")))])).ShouldBeTrue();
        Name().ShouldBe("Low");
        session.Redo();
        session.Project.Layers.Select(l => l.Id).ShouldBe([Project.FirstLayer, "top"]);
    }

    [Fact]
    public void TheSessionIsTheProjectItOpenedUntilAChangeAndAgainOnceItIsUndone()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        var named = new AddRule(new Rule(new FormIs(hood.FormKey), [new SetName("Hood")]));
        var opened = Project.Of([named]);
        var session = Open(tree, master, opened, new FakePatcher("p", []));

        session.SameAs(opened).ShouldBeTrue();
        session.Do([new SetFlag(FlagKind.Suspect, [hood.FormKey])]);
        session.SameAs(opened).ShouldBeFalse();
        session.Actions.ShouldBe([named]);
        session.Project.Flags.Keys.ShouldBe([hood.FormKey]);
        session.Replay.Rules.ShouldBe([named.Rule]);
        session.Undo();
        session.SameAs(opened).ShouldBeTrue();
        session.Actions.ShouldBe([named]);
    }

    // a Trait whose description cannot be read while failing, as a patcher's broken Trait would fail a replay
    private sealed class FragileTrait : ITrait
    {
        public bool Failing { get; set; }

        public TraitInfo Info => Failing ? throw new InvalidOperationException("unreadable Trait") : field ??= new("fragile", "fragile");

        public bool AppliesTo(IRecordContext record) => true;

        public IEnumerable<Edit> Expand(IRecordContext record) => [new Edit(record.FormKey, new AddNameTag(NameTagPosition.Suffix, "[F]"))];
    }

    private static ProjectSession Open(TempTree tree, SkyrimMod master, FakePatcher patcher) => Open(tree, master, Project.Of([]), patcher);

    private static ProjectSession Open(TempTree tree, SkyrimMod master, Project project, params IPatcher[] patchers)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        using var plugin = new MemoryStream();
        master.WriteToBinary(plugin);
        // a session opened before may be reading it, which Windows lets nothing write over
        if (!File.Exists(tree.Path($"{mods}/Base/Base.esm")) || !File.ReadAllBytes(tree.Path($"{mods}/Base/Base.esm")).AsSpan().SequenceEqual(plugin.ToArray()))
        {
            tree.File($"{mods}/Base/Base.esm", plugin.ToArray());
        }
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var session = new ProjectSession(data, project, tree.Path("project"), patchers);
        var armor = session.Records.Kind("Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);
        return session;
    }

    private sealed class AnyWriter : IWriter
    {
        public WriterInfo Info { get; } = new("any", "Any");

        public bool CanExpress(Edit edit, IRecordContext target) => true;

        public WriteResult Write(WriteRequest request) => new([], []);
    }

    private sealed class FakePreview(string name, Func<EffectiveContext, IReadOnlyList<PreviewRow>> show) : IRecordPreview
    {
        public PreviewInfo Info { get; } = new(name, new HashSet<string> { "Armor" });

        public IReadOnlyList<PreviewRow> Show(EffectiveContext effective) => show(effective);
    }

    private sealed class FakeLayer(Func<IRecordContext, IEnumerable<Edit>> expand, params Type[] edits) : IRuntimeLayer
    {
        public string Dll { get; init; } = "Fake.dll";

        public string? After { get; init; }

        public IReadOnlySet<string>? Reads { get; init; }

        public IReadOnlySet<string>? ReadsChange { get; init; }

        public IReadOnlySet<string>? Types { get; init; }

        public IRuntimeRecords? Records { get; private set; }

        public RuntimeLayerInfo Info => new(Dll, edits.ToHashSet(), new RuntimeStage(ExtenderMessage.SkseDataLoaded, Dll, After), Reads: Reads, ReadsChange: ReadsChange, Types: Types);

        public void Connect(IRuntimeRecords records) => Records = records;

        public Func<IReadOnlyList<string>> Reported { get; init; } = () => [];

        public IReadOnlyList<UnreadLines> Problems => [.. Reported().Select(t => new UnreadLines(UnreadKind.Unsupported, t, []))];

        public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => expand(record).Select(e => new RuntimeEdit(e, new RuleSource(Dll, 1)));
    }

    // counts how often its runtime layer's files are read, keeping what it read as the Kit's sessions do, and offers a writer named for it
    private sealed class ReadingPatcher(string id, bool fails, IReadOnlyList<ITrait>? traits = null) : IPatcher, IPatcherSession, IWriter
    {
        public int Read { get; private set; }

        public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

        public WriterInfo Info { get; } = new(id, id);

        public IReadOnlyList<ITrait> Traits => traits ?? [];

        public IReadOnlyList<IWriter> Writers => [this];

        public bool HasRuntimeLayers => true;

        public IReadOnlyList<IRuntimeLayer> RuntimeLayers => field ??= ReadLayers();

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(this);

        public bool CanExpress(Edit edit, IRecordContext target) => false;

        private IReadOnlyList<IRuntimeLayer> ReadLayers()
        {
            Read++;
            return fails ? throw new InvalidOperationException("unreadable") : [new FakeLayer(_ => []) { Dll = id }];
        }

        public WriteResult Write(WriteRequest request) => new([], []);
    }

    // reports as told, on the reporting thread
    private sealed class Changes : IProgress<ChangeProgress>
    {
        public List<ChangeProgress> Told { get; } = [];

        public void Report(ChangeProgress value) => Told.Add(value);
    }

    // reports as told, on the reporting thread
    private sealed class Steps : IProgress<OpenStage>
    {
        public List<OpenStage> Told { get; } = [];

        public void Report(OpenStage value) => Told.Add(value);
    }
}
