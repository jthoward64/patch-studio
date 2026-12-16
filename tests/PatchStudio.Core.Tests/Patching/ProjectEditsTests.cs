// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ProjectEditsTests
{
    private static readonly FormKey Robe = FormKey.Factory("000801:Armory.esp");
    private static readonly FormKey Boots = FormKey.Factory("000802:Armory.esp");
    private static readonly FormKey Hood = FormKey.Factory("000803:Armory.esp");

    [Fact]
    public void EveryEnabledHandMadeLayerNamingTheRecordIsClearedAndALayerMadeByARunKeepsItsRulesAndIsNamedUnlessItMasksTheRecord()
    {
        var named = new Rule(FormSets.Filter([Robe]), [new SetName("Fine Robe")]);
        var both = new Rule(FormSets.Filter([Robe, Boots]), [new SetName("Pair")]);
        var broad = new Rule(new RecordTypeIs("Armor"), [new SetName("Any")]);
        var run = LayerRun.Imported("import:plugin", new Dictionary<string, object>());
        RulesLayer[] layers =
        [
            new("a", "Hand A", EspWriter.Id, [named, broad], []),
            new("b", "Hand B", EspWriter.Id, [both], []),
            new("off", "Disabled", EspWriter.Id, [named], []),
            new("g", "Imported", EspWriter.Id, [named], []) { Run = run },
            new("m", "Masked", EspWriter.Id, [named], []) { Run = run, Mask = [new MaskEntry(Robe)] },
        ];
        var project = new Project(
            "P", null, layers, [new LayerItem("a"), new LayerItem("b"), new LayerItem("off", Enabled: false), new LayerItem("g"), new LayerItem("m")], "g");
        var order = new LayerOrder([]);

        var cleared = ProjectEdits.Clear(project, order, [Robe]);

        cleared.Taken.Select(t => t.Layer).ShouldBe(["a", "b"]);
        cleared.Kept.Select(l => l.Id).ShouldBe(["g"]);
        var after = cleared.Apply(project);
        Layer(after, "a").Rules.ShouldBe([broad]);
        var narrowed = Layer(after, "b").Rules.ShouldHaveSingleItem();
        RuleScope.Forms(narrowed.Filter).ShouldBe([Boots]);
        narrowed.Changes.ShouldBe(both.Changes);
        foreach (var untouched in new[] { "off", "g", "m" })
        {
            Layer(after, untouched).ShouldBe(Layer(project, untouched));
        }
        ProjectEdits.Clear(project, order, [Hood]).ShouldSatisfyAllConditions(c => c.Taken.ShouldBeEmpty(), c => c.Kept.ShouldBeEmpty());
    }

    private static RulesLayer Layer(Project project, string id) => project.Layers.Single(l => l.Id == id);
}
