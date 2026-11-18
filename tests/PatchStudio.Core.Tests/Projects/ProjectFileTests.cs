// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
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
            new ApplyTrait("vanilla:heavy", [Cuirass, Boots]),
            new ApplyTrait("outfit:AND_Bra", [Cuirass], "outfit:suggest"),
            new DismissSuggestion("outfit:suggest", "outfit:AND_Thong", [Cuirass, Boots]),
            new RemoveTrait("vanilla:heavy", [Boots]),
            new ApplyRecipe("vanilla:byName", [Cuirass]),
            new AddManualEdit(new Edit(Cuirass, new AddKeyword(new KeywordForm(Heavy)))),
            new AddManualEdit(new Edit(Cuirass, new AddKeyword(new RuntimeKeyword("SLA_Helmet")))),
            new AddManualEdit(new Edit(Boots, new RemoveKeyword(new KeywordForm(Heavy)))),
            new AddManualEdit(new Edit(Cuirass, new SetName("Rusty <Cuirass> & \"more\""))),
            new AddManualEdit(new Edit(Cuirass, new AddNameTag(NameTagPosition.Suffix, "[H]"))),
            new AddManualEdit(new Edit(Cuirass, new SetField(RecordField.Weight, 12.25))),
            new AddManualEdit(new Edit(List, new DistributeItem(Cuirass, 5, 2))),
            new AddManualEdit(new Edit(List, new AddToFormList(Boots))),
            new RemoveManualEdit(new Edit(Cuirass, new SetField(RecordField.Weight, 12.25))),
            new SetFlag(FlagKind.Suspect, [Cuirass, Boots]),
            new SetFlag(FlagKind.None, [Boots]),
        ];
        var id = Guid.NewGuid();

        var formats = new Dictionary<EditType, string>
        {
            [new EditType(nameof(AddKeyword), "Armor")] = "skypatcher",
            [new EditType(EditType.Name, "Weapon")] = "kid",
        };

        ProjectFile.Save(path, new Project(id, actions) { Formats = formats });
        var loaded = ProjectFile.Load(path);

        loaded.ReadOnly.ShouldBeFalse();
        loaded.Project.ModlistId.ShouldBe(id);
        loaded.Project.Actions.Select(Describe).ShouldBe(actions.Select(Describe));
        loaded.Project.Formats.ShouldBe(formats, ignoreOrder: true);
        loaded.Project.SameAs(loaded.Project with { Formats = new Dictionary<EditType, string>(formats) }).ShouldBeTrue();
        loaded.Project.SameAs(loaded.Project with { Formats = new Dictionary<EditType, string>() }).ShouldBeFalse();
    }

    [Fact]
    public void VersionOneFilesMigrate()
    {
        using var tree = new TempTree();
        var id = Guid.NewGuid();
        var path = tree.File("old.patchstudio", $"""<project xmlns="urn:patchstudio:project" version="1"><modlist id="{id}"/></project>""");

        var loaded = ProjectFile.Load(path);

        loaded.Project.ModlistId.ShouldBe(id);
        loaded.Project.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void NewerFilesAreReadOnlyAndSkipWhatTheyCannotRead()
    {
        using var tree = new TempTree();
        var id = Guid.NewGuid();
        var path = tree.File("new.patchstudio", $"""
            <project xmlns="urn:patchstudio:project" version="9"><modlist id="{id}"/>
              <actions><applyTrait trait="a:b"><record>000801:Base.esm</record></applyTrait><future/></actions>
            </project>
            """);

        var loaded = ProjectFile.Load(path);

        loaded.ReadOnly.ShouldBeTrue();
        loaded.Project.Actions.Select(Describe).ShouldBe([Describe(new ApplyTrait("a:b", [Cuirass]))]);
        Should.Throw<InvalidOperationException>(() => ProjectFile.Save(path, loaded.Project));
    }

    [Theory]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="2"><modlist id="not-a-guid"/><actions/></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="2"/>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="2"><modlist id="0f8fad5b-d9cb-469f-a165-70867728950e"/><actions><applyTrait trait="noqualifier"><record>000801:Base.esm</record></applyTrait></actions></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="2"><modlist id="0f8fad5b-d9cb-469f-a165-70867728950e"/><actions><addEdit><addKeyword target="000801:Base.esm"/></addEdit></actions></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="2"><modlist id="0f8fad5b-d9cb-469f-a165-70867728950e"/><actions/><formats><format kind="AddKeyword" recordType="Armor" writer="kid"/><format kind="AddKeyword" recordType="Armor" writer="okt"/></formats></project>""")]
    [InlineData("""<modlists xmlns="urn:patchstudio:modlists" version="1"/>""")]
    public void RejectsWhatIsNotAProject(string xml)
    {
        using var tree = new TempTree();

        Should.Throw<InvalidDataException>(() => ProjectFile.Load(tree.File("bad.patchstudio", xml)));
    }

    // actions hold lists, so compare their contents rather than the records
    private static string Describe(ProjectAction action) => action switch
    {
        ApplyTrait a => $"apply {a.Trait} {string.Join(',', a.Records)} {a.Recipe}",
        RemoveTrait a => $"remove {a.Trait} {string.Join(',', a.Records)}",
        ApplyRecipe a => $"recipe {a.Recipe} {string.Join(',', a.Records)}",
        AddManualEdit a => $"add {a.Edit}",
        RemoveManualEdit a => $"undo {a.Edit}",
        DismissSuggestion a => $"dismiss {a.Recipe} {a.Trait} {string.Join(',', a.Records)}",
        SetFlag a => $"flag {a.Flag} {string.Join(',', a.Records)}",
    };
}
