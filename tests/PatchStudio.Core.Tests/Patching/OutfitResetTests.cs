// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class OutfitResetTests
{
    [Fact]
    public void ResettingTakesTheTraitOffInEveryLayerMadeByHandAsOneStepAndNamesTheGeneratedLayersKeepingIt()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var (hood, boots, tag) = (master.Armors.AddNew("Hood").FormKey, master.Armors.AddNew("Boots").FormKey, master.Keywords.AddNew("Tag").FormKey);
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var tagged = new Rule(FormSets.Filter([hood, boots]), [new HasTrait("t:tag")]);
        Rule For(FormKey record, Change change) => new(new FormIs(record), [change]);
        RulesLayer[] layers =
        [
            new("low", "Low", EspWriter.Id, [tagged], []),
            new("run", "Run", EspWriter.Id, [For(hood, new AddKeyword(new KeywordForm(tag)))], []) { Run = LayerRun.Imported("import:plugin", new Dictionary<string, object>()) },
            new("masked", "Masked", EspWriter.Id, [For(hood, new HasTrait("t:tag"))], [])
            {
                Run = LayerRun.Imported("import:plugin", new Dictionary<string, object>()), Mask = [new MaskEntry(hood)],
            },
            new("high", "High", EspWriter.Id, [new Rule(new FormIs(hood), [new HasTrait("t:tag"), new SetName("Cowl")])], []),
        ];
        var session = new ProjectSession(
            GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), new Project("P", null, layers, [.. layers.Select(l => new LayerItem(l.Id))]), tree.Path("project"),
            [new FakePatcher("t", [new FakeKeywordTrait("tag", tag)])]);
        session.Activate("high");
        var kind = session.Records.Kind("Armor");
        var records = session.Contexts(kind, session.Records.Catalog(kind).Records.Where(r => r.FormKey == hood));

        var reset = OutfitReset.Of(session, session.Project, records, new HashSet<string> { "t:tag" });
        session.Edit(reset.Apply);

        reset.Kept.Select(l => l.Id).ShouldBe(["run"]);
        IReadOnlyList<Rule> In(string layer) => session.Project.Layers.Single(l => l.Id == layer).Rules;
        RuleScope.Forms(In("low").ShouldHaveSingleItem().Filter).ShouldBe([boots]);
        In("high").ShouldHaveSingleItem().Changes.ShouldBe([new SetName("Cowl")]);
        session.Replay.Traits.Keys.ShouldBe([boots]);
        session.Undo();
        In("low").ShouldBe([tagged]);
        In("high").ShouldHaveSingleItem().Changes.Count.ShouldBe(2);
    }
}
