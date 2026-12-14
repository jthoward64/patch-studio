// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class ProjectFileTests
{
    private static readonly FormKey Cuirass = FormKey.Factory("000801:Base.esm");
    private static readonly FormKey Boots = FormKey.Factory("000802:Base.esm");
    private static readonly FormKey Heavy = FormKey.Factory("06BBD2:Skyrim.esm");
    private static readonly FormKey List = FormKey.Factory("000803:Lists.esp");

    [Fact]
    public void RoundTripsEveryLayerWithItsActionsTheStackAndTheSettings()
    {
        using var tree = new TempTree();
        var path = tree.Path("Armor" + ProjectFile.Extension);
        ProjectAction[] actions =
        [
            new AddRule(new Rule(new AnyOf([new FormIs(Cuirass), new FormIs(Boots)]), [new HasTrait("vanilla:heavy")])),
            new AddRule(new Rule(new FormIs(Cuirass), [new HasTrait("outfit:AND_Bra", "outfit:suggest")])),
            new AddRule(new Rule(new AnyOf([new FormIs(Cuirass), new FormIs(Boots)]), [new SuppressSuggestion("outfit:AND_Thong")])),
            new ReplaceRule(
                new Rule(new AnyOf([new FormIs(Cuirass), new FormIs(Boots)]), [new HasTrait("vanilla:heavy")]),
                [new Rule(new FormIs(Cuirass), [new HasTrait("vanilla:heavy")]), new Rule(new FormIs(Boots), [new NotTrait("vanilla:heavy")])]),
            new AddRule(new Edit(Cuirass, new AddKeyword(new KeywordForm(Heavy)))),
            new AddRule(new Edit(Cuirass, new AddKeyword(new RuntimeKeyword("SLA_Helmet")))),
            new AddRule(new Edit(Boots, new RemoveKeyword(new KeywordForm(Heavy)))),
            new AddRule(new Edit(Cuirass, new SetName("Rusty <Cuirass> & \"more\""))),
            new AddRule(new Edit(Cuirass, new AddNameTag(NameTagPosition.Suffix, "[H]"))),
            new AddRule(new Edit(List, new AddNamingRuleEntry(1, "[Pistol] & <x>", [new RuntimeKeyword("FIS_Tag2_Pistol")]))),
            new AddRule(new Edit(List, new AddNamingRuleEntry(0, "[Heavy]", [new KeywordForm(Heavy)]))),
            new AddRule(new Edit(List, new AddNamingRuleEntry(0, "[Any]", [new KeywordForm(Heavy), new RuntimeKeyword("Made")], Order: -2))),
            new AddRule(new Edit(List, new AddNamingRuleEntry(0, "[All]", [], Order: 1))),
            new AddRule(new Edit(Cuirass, new RenameObjectTemplates("Kellogg's <Pistol>", "[Pistol] Kellogg's <Pistol>"))),
            new AddRule(new Edit(Cuirass, new SetField(RecordField.Weight, 12.25))),
            new AddRule(new Edit(List, new DistributeItem(Cuirass, 5, 2))),
            new AddRule(new Edit(List, new AddToFormList(Boots))),
            new RemoveRule(new Edit(Cuirass, new SetField(RecordField.Weight, 12.25))),
            new CreateRecord("Location", FormKey.Factory("000800:PatchStudioProject.esp"), "PS_Den"),
            new SetFlag(FlagKind.Suspect, [Cuirass, Boots]),
            new SetFlag(FlagKind.None, [Boots]),
            new AddRule(new Rule(new RecordTypeIs("Armor"), [new AddKeyword(new KeywordForm(Heavy))], new RuleSource("Data/SKSE/Plugins/SkyPatcher/armor/Mod/a.ini", 3))),
        ];
        RulesLayer[] layers =
        [
            new("a1", "Hand <edits> & \"more\"", EspWriter.Id, actions[..^1]),
            new("k2", "Keywords", "kid", [actions[^1]]),
            new("off", "Off", EspWriter.Id, []),
        ];
        var project = new Project(
            "Armor & <Co>", new ModlistIdentity(Mutagen.Bethesda.GameRelease.SkyrimSE, ModlistManager.Mo2, "Default", "Skyrim Main", "Skyrim: Main"),
            layers, [new LayerItem("a1"), new FolderItem("Rules", [new LayerItem("k2"), new LayerItem("off", Enabled: false)])], "k2")
        {
            OutputNames = new Dictionary<string, string> { [EspWriter.Id] = "Armor Patch", ["kid"] = "Armor" },
            PluginAnchor = ModKey.FromFileName("Lists.esp"),
            LowerRange = false,
            KeywordIds = new Dictionary<string, uint> { ["PS_Tag"] = 0x801 },
        };

        ProjectFile.Save(path, project);
        var loaded = ProjectFile.Load(path).Unwrap();

        loaded.ReadOnly.ShouldBeFalse();
        loaded.Project.SameAs(project with { Layers = loaded.Project.Layers }).ShouldBeTrue();
        loaded.Project.Layers.Select(l => (l.Id, l.Name, l.Target, string.Join('|', l.Actions.Select(Describe))))
            .ShouldBe(layers.Select(l => (l.Id, l.Name, l.Target, string.Join('|', l.Actions.Select(Describe)))), ignoreOrder: true);
        loaded.Project.Actions.Select(Describe).ShouldBe(actions.Select(Describe));
        loaded.Project.Enabled.Select(l => l.Id).ShouldBe(["a1", "k2"]);
        loaded.Project.Active.ShouldNotBeNull().Target.ShouldBe("kid");
        Project[] different =
        [
            project with { Name = "Other" },
            project with { Modlist = null },
            project with { ActiveLayer = "a1" },
            project with { PluginAnchor = null },
            project with { LowerRange = null },
            project with { OutputNames = new Dictionary<string, string>() },
            project with { KeywordIds = new Dictionary<string, uint>() },
            project with { Stack = [new LayerItem("a1"), new LayerItem("k2"), new LayerItem("off", Enabled: false)] },
            project with { Layers = [layers[0], layers[1] with { Target = "spid" }, layers[2]] },
            project with { Layers = [layers[0] with { Actions = actions[..^2] }, layers[1], layers[2]] },
        ];
        different.ShouldAllBe(d => !project.SameAs(d));
    }

    [Fact]
    public void NewerFilesAreReadOnlyAndSkipWhatTheyCannotRead()
    {
        using var tree = new TempTree();
        var path = tree.File("new.patchstudio", """
            <project xmlns="urn:patchstudio:project" version="9" name="New"><modlist release="FutureGame" manager="Mo2" name="Next"/>
              <stack><layer id="1"/><future/></stack>
              <layers><layer id="1" name="L" target="esp"><actions><setFlag flag="Done"><record>000801:Base.esm</record></setFlag><future/></actions></layer><layer/></layers>
            </project>
            """);

        var loaded = ProjectFile.Load(path).Unwrap();

        loaded.ReadOnly.ShouldBeTrue();
        loaded.Project.Modlist.ShouldBeNull();
        loaded.Project.Stack.ShouldBe([new LayerItem("1")]);
        loaded.Project.Actions.Select(Describe).ShouldBe([Describe(new SetFlag(FlagKind.Done, [Cuirass]))]);
        Should.Throw<ProblemException>(() => ProjectFile.Save(path, loaded.Project)).Problem.ShouldBeOfType<WrittenByNewer>();
    }

    [Fact]
    public void OutputsKeywordIdsAndLayersThatDoNotReadAreSkippedAndTheFirstOfARepeatKept()
    {
        using var tree = new TempTree();
        var newer = tree.File("new.patchstudio", """
            <project xmlns="urn:patchstudio:project" version="9" name="New">
              <outputs><output target="kid" name="First"/><output target="kid" name="Second"/><output name="NoTarget"/></outputs>
              <stack/>
              <layers><layer id="1" name="A" target="esp"><actions/></layer><layer id="1" name="B" target="esp"><actions/></layer></layers>
              <keywordIds><keyword editorId="PS_Tag" id="FFFFFF"/><keyword editorId="ps_tag" id="FFFFFE"/><keyword editorId="PS_Bad" id="xyz"/><keyword id="000001"/></keywordIds>
            </project>
            """);
        var current = tree.File("now.patchstudio", """
            <project xmlns="urn:patchstudio:project" version="0" name="Now"><stack/><layers/>
              <keywordIds><keyword editorId="PS_Tag" id="FFFFFF"/><keyword editorId="ps_tag" id="FFFFFE"/></keywordIds>
            </project>
            """);

        var loaded = ProjectFile.Load(newer).Unwrap().Project;

        loaded.OutputNames.ShouldBe(new Dictionary<string, string> { ["kid"] = "First" });
        loaded.Layers.ShouldHaveSingleItem().Name.ShouldBe("A");
        loaded.KeywordIds.ShouldBe(new Dictionary<string, uint> { ["PS_Tag"] = 0xFFFFFF });
        ProjectFile.Load(current).Unwrap().Project.KeywordIds.ShouldBe(new Dictionary<string, uint> { ["PS_Tag"] = 0xFFFFFF });
    }

    [Theory]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0" name="P"><modlist release="NotAGame" manager="Mo2" name="M"/><stack/><layers/></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0" name="P"/>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0"><stack/><layers/></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0" name="P"><stack/><layers><layer id="1" name="L" target="esp"><actions><addRule><form form="000801:Base.esm"/><changes><hasTrait trait="noqualifier"/></changes></addRule></actions></layer></layers></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0" name="P"><stack/><layers><layer id="1" name="L" target="esp"><actions><addEdit><addKeyword target="000801:Base.esm"/></addEdit></actions></layer></layers></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0" name="P"><stack/><layers><layer id="1" name="A" target="esp"><actions/></layer><layer id="1" name="B" target="esp"><actions/></layer></layers></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0" name="P"><outputs><output target="kid" name="A"/><output target="kid" name="B"/></outputs><stack/><layers/></project>""")]
    [InlineData("""<modlists xmlns="urn:patchstudio:modlists" version="0"/>""")]
    public void RejectsWhatIsNotAProject(string xml)
    {
        using var tree = new TempTree();

        ProjectFile.Load(tree.File("bad.patchstudio", xml)).Problem.ShouldNotBeNull();
    }

    [Fact]
    public void RoundTripsARuleWithEveryFilterAndChange()
    {
        using var tree = new TempTree();
        var path = tree.Path("Rules" + ProjectFile.Extension);
        var rule = new Rule(
            new AllOf(
            [
                new RecordTypeIs("Armor"),
                new AnyOf([new FormIs(Cuirass), new DefinedIn("Base.esm", TextCase.AsciiInsensitive), new IsDeleted()]),
                new Negated(new HasKeyword(new RuntimeKeyword("SLA_Bra"))),
                new EffectHasKeyword(new KeywordForm(Heavy)),
                new TextMatches(TextSource.KeywordEditorIds, TextMatch.Contains, "Iron <&>", TextCase.Exact),
                new InRange(RecordField.Weight, null, 12.5),
                new InRange(RecordField.Value, 3, null),
                new HasBipedSlot(32),
                new InList(RecordList.Factions, Heavy),
                new LinksTo(RecordLink.Class, Boots),
                new TraitIs(RecordTrait.ArmorType, "HeavyArmor"),
                new Chance(12.5),
                new FrameworkFilter("skypatcher", "filterByModels", "a\\b.nif"),
                new LinkedRecord(RecordLink.Race, "Race", new HasKeyword(new KeywordForm(Heavy))),
                new AllOf([]),
                new AnyOf([]),
            ]),
            [
                new AddKeyword(new KeywordForm(Heavy)),
                new RemoveKeyword(new RuntimeKeyword("SLA_Bra")),
                new SetName("Plate"),
                new SetDescription("Worn by \"the\" <guard>\nof Whiterun"),
                new AddNameTag(NameTagPosition.Prefix, "[H]"),
                new SetField(RecordField.Weight, 1.5),
                new AddToField(RecordField.Value, -3),
                new MultiplyField(RecordField.ArmorRating, 1.25),
                new SetLink(RecordLink.Location, Boots),
                new SetLink(RecordLink.Location, null),
                new SetLink(RecordLink.ParentLocation, Boots),
                new SetLink(RecordLink.Ammo, Boots),
                new SetLink(RecordLink.SkyRegion, null),
                new SetLink(RecordLink.AttachPoint, Heavy),
                new AddAttachParentSlot(Heavy),
                new AddObjectModProperty(new ObjectModProperty("Ammo", ObjectModValueType.FormInt, ObjectModFunction.Set, Form: Boots)),
                new RemoveObjectModProperty(new ObjectModProperty("AttackDamage", ObjectModValueType.Number, ObjectModFunction.MultAndAdd, 0.25, 0.5)),
                new SwapObjectModPropertyForm(Boots, Heavy),
                new ReplaceLinks(Boots, Heavy),
                new DropObjectModProperties("Ammo"),
                new DropObjectModProperties(null, Boots),
                new DropObjectModProperties(null, Heavy, Pair: true),
                new AddEffect(Boots, 0.1f, 5, -2, First: true),
                new AddEffect(Heavy, 25, 0, 60),
                new RemoveEffect(Boots),
                new ClearEffects(),
                new SetEffectValues(Boots, null, 15, null, 1.7f),
                new SetEffectValues(null, 3.33f, null, 300),
                new AddToEffectValues(Heavy, -1.5f, null, 10),
                new SetIngredient(Boots, 3),
                new RemoveIngredient(Heavy),
                new AddCondition(new RecordCondition("GetGlobalValue", Boots, "GreaterThanOrEqualTo", null, Heavy, Or: true), First: true),
                new AddCondition(new RecordCondition("GetCurrentTime", null, "LessThan", 6.5)),
                new RemoveCondition(new RecordCondition("HasPerk", Heavy, "EqualTo", 1)),
                new RemoveAttachParentSlot(Boots),
                new SetRecordFlag(RecordFlagKind.PublicArea, true),
                new SetRecordFlag(RecordFlagKind.ShowSky, false),
                new SetField(RecordField.WaterHeight, -10.5),
                new SetField(RecordField.ActionPointCost, 25),
                new AddBipedSlot(52),
                new RemoveBipedSlot(61),
                new DistributeItem(Boots, 1, 2),
                new DistributeItem(Boots, 3, 1, Once: true, ChanceNone: 25),
                new RemoveItem(Boots),
                new RemoveItem(Boots, 2, 5, 1, null),
                new RemoveItem(Boots, First: true),
                new ClearItems(),
                new AddToFormList(Boots),
                new AddToFormList(Boots, new FormListEntry(List, Heavy)),
                new RemoveFromFormList(Boots),
                new AddEntry(RecordList.Factions, Boots, 2),
                new RemoveEntry(RecordList.Spells, Boots),
                new FrameworkAction("robco", "fullName", "~Plate~"),
                new HasTrait("sakr:Heavy"),
                new HasTrait("sakr:Heavy", "sakr:Armor"),
                new NotTrait("sakr:Heavy"),
                new SuppressSuggestion("sakr:Heavy"),
            ]);
        ProjectAction[] actions = [new AddRule(rule), new RemoveRule(rule)];

        ProjectFile.Save(path, Project.Of(actions));

        ProjectFile.Load(path).Unwrap().Project.Actions.ShouldBe(actions);
    }

    // actions hold lists, so compare their contents rather than the records
    private static string Describe(ProjectAction action) => action switch
    {
        AddRule a => $"add {Describe(a.Rule)}",
        RemoveRule a => $"undo {Describe(a.Rule)}",
        CreateRecord a => $"create {a.RecordType} {a.Record} {a.EditorId}",
        ReplaceRule a => $"replace {Describe(a.Old)} with {string.Join(';', a.New.Select(Describe))}",
        ApplyTrait or RemoveTrait or DismissSuggestion or RestoreKeyword => throw new System.Diagnostics.UnreachableException(),
        SetFlag a => $"flag {a.Flag} {string.Join(',', a.Records)}",
    };

    private static string Describe(Rule rule) =>
        $"{rule.Source} {(rule.Filter is AnyOf any ? $"any of {string.Join(',', any.Filters)}" : rule.Filter.ToString())} {string.Join(',', rule.Changes)}";
}
