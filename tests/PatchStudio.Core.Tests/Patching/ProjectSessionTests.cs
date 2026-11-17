// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ProjectSessionTests
{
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
        var tag = new FakeTrait("tag", r => [new AddNameTag(r.FormKey, NameTagPosition.Suffix, "[X]"), new DistributeItem(list.FormKey, r.FormKey)]);
        var session = new ProjectSession(data, new Project(Guid.Empty, []), [new FakePatcher("t", [tag])]);
        var armor = session.Records.Kinds.Single(k => k.Name == "Armor");
        var summary = session.Records.Catalog(armor).Records.Single();
        session.Contexts(armor, [summary]).ShouldHaveSingleItem().Name.ShouldBe("Iron Cuirass");

        session.Do([new ApplyTrait("t:tag", [cuirass.FormKey])]).Edits.Count.ShouldBe(2);

        var layers = session.Layers(cuirass.FormKey, "Runtime", "Edits");
        var edited = layers.ShouldHaveSingleItem().Record.ShouldBeOfType<Armor>();
        edited.Name!.String.ShouldBe("Iron Cuirass [X]");
        var inspected = RecordInspector.Read(data, armor, summary, layers);
        inspected.Layers.ShouldBe(["Base.esm", "Edits"]);
        inspected.Fields.Single(f => f.Name == "Name").SetBy.ShouldBe(1);
        var result = session.Export(ExportPresets.Plugin, tree.Path("out"), "Out");
        result.Problems.ShouldBeEmpty();
        using (var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            written.LeveledItems.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!.Reference.FormKey.ShouldBe(cuirass.FormKey);
        }

        session.Undo().Edits.ShouldBeEmpty();
        session.CanRedo.ShouldBeTrue();
        session.Layers(cuirass.FormKey, "Runtime", "Edits").ShouldBeEmpty();
        session.Redo().Edits.Count.ShouldBe(2);
        session.Project.Actions.ShouldHaveSingleItem();
    }

    [Fact]
    public void WarnsOfRuntimeConflictsWhenTheBaselineIsHidden()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var keyword = new KeywordForm(master.Keywords.AddNew("Hooded").FormKey);
        var hood = master.Armors.AddNew("Hood");
        hood.Name = "Hood";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var layer = new FakeLayer(r => [new AddKeyword(r.FormKey, keyword)]);
        var session = new ProjectSession(data, new Project(Guid.Empty, []), [new FakePatcher("t", [], layers: [layer])]);
        var armor = session.Records.Kinds.Single(k => k.Name == "Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);
        session.Do([new AddManualEdit(new RemoveKeyword(hood.FormKey, keyword))]);

        session.UseBaseline = false;

        session.RuntimeConflicts(session.Plan(ExportPresets.Plugin)).ShouldHaveSingleItem();
    }

    private sealed class FakeLayer(Func<IRecordContext, IEnumerable<Edit>> expand) : IRuntimeLayer
    {
        public RuntimeLayerInfo Info { get; } = new("Fake");

        public IReadOnlyList<string> Problems => [];

        public IEnumerable<Edit> Expand(IRecordContext record) => expand(record);
    }
}
