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
    public void RoundTripsEveryActionAndEdit()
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
            new IgnoreRuleFiles(["Data/SKSE/Plugins/SkyPatcher/armor/Mod/a.ini", "Heavy_KID.ini"]),
        ];
        var id = Guid.NewGuid();

        var formats = new Dictionary<EditType, string>
        {
            [new EditType(nameof(AddKeyword), "Armor")] = "skypatcher",
            [new EditType(EditType.Name, "Weapon")] = "kid",
        };

        var recordTypes = new Dictionary<FormKey, string> { [Cuirass] = "Armor", [List] = "LeveledItem" };

        ProjectFile.Save(path, new Project(id, actions) { Formats = formats, RecordTypes = recordTypes, PluginsOnly = true });
        var loaded = ProjectFile.Load(path).Unwrap();

        loaded.ReadOnly.ShouldBeFalse();
        loaded.Project.ModlistId.ShouldBe(id);
        loaded.Project.Actions.Select(Describe).ShouldBe(actions.Select(Describe));
        loaded.Project.Formats.ShouldBe(formats, ignoreOrder: true);
        loaded.Project.SameAs(loaded.Project with { Formats = new Dictionary<EditType, string>(formats) }).ShouldBeTrue();
        loaded.Project.SameAs(loaded.Project with { Formats = new Dictionary<EditType, string>() }).ShouldBeFalse();
        loaded.Project.PluginsOnly.ShouldBeTrue();
        loaded.Project.SameAs(loaded.Project with { PluginsOnly = false }).ShouldBeFalse();
        loaded.Project.RecordTypes.ShouldBe(recordTypes, ignoreOrder: true);
        loaded.Project.SameAs(loaded.Project with { RecordTypes = new Dictionary<FormKey, string>() }).ShouldBeTrue();
    }

    [Fact]
    public void NewerFilesAreReadOnlyAndSkipWhatTheyCannotRead()
    {
        using var tree = new TempTree();
        var id = Guid.NewGuid();
        var path = tree.File("new.patchstudio", $"""
            <project xmlns="urn:patchstudio:project" version="9"><modlist id="{id}"/>
              <actions><setFlag flag="Done"><record>000801:Base.esm</record></setFlag><future/></actions>
            </project>
            """);

        var loaded = ProjectFile.Load(path).Unwrap();

        loaded.ReadOnly.ShouldBeTrue();
        loaded.Project.Actions.Select(Describe).ShouldBe([Describe(new SetFlag(FlagKind.Done, [Cuirass]))]);
        Should.Throw<ProblemException>(() => ProjectFile.Save(path, loaded.Project)).Problem.ShouldBeOfType<WrittenByNewer>();
    }

    [Fact]
    public void FormatsAndKeywordIdsThatDoNotReadAreSkippedAndTheFirstOfARepeatKept()
    {
        using var tree = new TempTree();
        var id = Guid.NewGuid();
        var newer = tree.File("new.patchstudio", $"""
            <project xmlns="urn:patchstudio:project" version="9"><modlist id="{id}"/><actions/>
              <formats><format kind="Keywords" recordType="Armor" writer="kid"/><format kind="Keywords" recordType="Armor" writer="esp"/><format kind="Names"/></formats>
              <keywordIds><keyword editorId="PS_Tag" id="FFFFFF"/><keyword editorId="ps_tag" id="FFFFFE"/><keyword editorId="PS_Bad" id="xyz"/><keyword id="000001"/></keywordIds>
            </project>
            """);
        var current = tree.File("now.patchstudio", $"""
            <project xmlns="urn:patchstudio:project" version="0"><modlist id="{id}"/><actions/>
              <keywordIds><keyword editorId="PS_Tag" id="FFFFFF"/><keyword editorId="ps_tag" id="FFFFFE"/></keywordIds>
            </project>
            """);

        var loaded = ProjectFile.Load(newer).Unwrap().Project;

        loaded.Formats.ShouldBe(new Dictionary<EditType, string> { [new EditType("Keywords", "Armor")] = "kid" });
        loaded.KeywordIds.ShouldBe(new Dictionary<string, uint> { ["PS_Tag"] = 0xFFFFFF });
        ProjectFile.Load(current).Unwrap().Project.KeywordIds.ShouldBe(new Dictionary<string, uint> { ["PS_Tag"] = 0xFFFFFF });
    }

    [Theory]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0"><modlist id="not-a-guid"/><actions/></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0"/>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0"><modlist id="0f8fad5b-d9cb-469f-a165-70867728950e"/><actions><addRule><form form="000801:Base.esm"/><changes><hasTrait trait="noqualifier"/></changes></addRule></actions></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0"><modlist id="0f8fad5b-d9cb-469f-a165-70867728950e"/><actions><addEdit><addKeyword target="000801:Base.esm"/></addEdit></actions></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="0"><modlist id="0f8fad5b-d9cb-469f-a165-70867728950e"/><actions/><formats><format kind="AddKeyword" recordType="Armor" writer="kid"/><format kind="AddKeyword" recordType="Armor" writer="okt"/></formats></project>""")]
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

        ProjectFile.Save(path, new Project(Guid.NewGuid(), actions));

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
        IgnoreRuleFiles a => $"ignore {string.Join(',', a.Files)}",
    };

    private static string Describe(Rule rule) =>
        $"{rule.Source} {(rule.Filter is AnyOf any ? $"any of {string.Join(',', any.Filters)}" : rule.Filter.ToString())} {string.Join(',', rule.Changes)}";
}
