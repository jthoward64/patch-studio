// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Tests.Fakes;
using System.Reactive.Threading.Tasks;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Mutagen.Bethesda;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Inspection;
using Shouldly;

namespace PatchStudio.Tests.Inspection;

public sealed class InspectorViewModelTests
{
    private static FakeSubject Cuirass(IReadOnlyList<string> layers, IReadOnlyList<InspectedField> fields) =>
        new("Cuirass") { Inspected = () => Task.FromResult(new InspectedRecord(new FormKey(ModKey.FromFileName("Armory.esp"), 0x800), layers, fields)) };

    [Fact]
    public Task EachFieldShowsItsEffectiveValueAndWhatSetItAndEachLayersValueOnceOpened() => Headless.Run(async () =>
    {
        IReadOnlyList<string> layers = ["Armory.esp", "Patch.esp", "Edits"];
        InspectedField[] fields =
        [
            Field("Weight", ["30", "45", "45"], 1),
            Field("ArmorRating", ["20", "20", "20"], 0),
            new("Keywords", [null, null, null], [null, null, null], 2,
            [
                Field("[ArmorHeavy (06BBD2:Skyrim.esm)]", ["ArmorHeavy (06BBD2:Skyrim.esm)", "ArmorHeavy (06BBD2:Skyrim.esm)", "ArmorHeavy (06BBD2:Skyrim.esm)"], 0),
                Field("[Shiny (000800:Preview.esp)]", [null, null, "Shiny (000800:Preview.esp)"], 2),
            ]),
            new("BodyTemplate", [null, null, null], [null, null, null], 0, [Field("ArmorType", ["HeavyArmor", "HeavyArmor", "HeavyArmor"], 0), Field("FirstPersonFlags", ["Body", "Body", "Body"], 0)]),
        ];
        using var inspector = new InspectorViewModel { ChangedOnly = false, IsShown = true };

        inspector.Show(Cuirass(layers, fields));
        await Ui.Until(() => inspector.Rows.Count > 0, "the cuirass's fields").ConfigureAwait(true);

        Shown(inspector).ShouldBe(
        [
            (Strings.EditWeight, "45", "Patch.esp", true, false),
            (Strings.EditArmorRating, "20", "Armory.esp", false, false),
            ("Keywords", Formats.Format(Formats.InspectorEntries, 2), "Edits", true, false),
            ("ArmorHeavy (06BBD2:Skyrim.esm)", "ArmorHeavy (06BBD2:Skyrim.esm)", "Armory.esp", false, false),
            ("Shiny (000800:Preview.esp)", "Shiny (000800:Preview.esp)", "Edits", true, false),
            ("Body template", "HeavyArmor; Body", "Armory.esp", false, false),
            ("Armor type", "HeavyArmor", "Armory.esp", false, false),
            ("First person flags", "Body", "Armory.esp", false, false),
        ]);
        inspector.Rows[0].ExpandTip.ShouldBe(Strings.InspectorToggleLayers);
        inspector.Rows[2].ExpandTip.ShouldBe(Strings.InspectorToggleFields);

        inspector.Rows[0].Toggle.Execute().Subscribe();

        Shown(inspector).Take(4).ShouldBe(
        [
            (Strings.EditWeight, "45", "Patch.esp", true, false),
            ("Armory.esp", "30", null, false, true),
            ("Patch.esp", "45", null, true, true),
            ("Edits", "45", null, false, true),
        ]);
        inspector.Rows.Skip(1).Take(3).Select(r => r.Overridden).ShouldBe([true, false, false]);
        inspector.Rows[0].Overridden.ShouldBeFalse();
        inspector.Rows[5].Toggle.Execute().Subscribe();
        Shown(inspector).Select(r => r.Name).Skip(5).Take(2).ShouldBe(["Keywords", "Body template"]);
    });

    [Fact]
    public Task ASearchPicksRowsButSummariesCountTheWholeFieldAndARemovedEntrySaysWhatItWas() => Headless.Run(async () =>
    {
        IReadOnlyList<string> layers = ["Armory.esp", "Edits"];
        InspectedField[] fields =
        [
            new("Keywords", [null, null], [null, null], 1,
            [
                Field("[ArmorHeavy (06BBD2:Skyrim.esm)]", ["ArmorHeavy (06BBD2:Skyrim.esm)", null], 1),
                Field("[Shiny (000800:Preview.esp)]", ["Shiny (000800:Preview.esp)", "Shiny (000800:Preview.esp)"], 0),
                Field("[Warm (000801:Preview.esp)]", ["Warm (000801:Preview.esp)", "Warm (000801:Preview.esp)"], 0),
            ]),
            new("BodyTemplate", [null, null], [null, null], 0, [Field("ArmorType", ["HeavyArmor", "HeavyArmor"], 0), Field("FirstPersonFlags", ["Body", "Body"], 0)]),
        ];
        using var inspector = new InspectorViewModel { ChangedOnly = false, IsShown = true };

        inspector.Show(Cuirass(layers, fields));
        await Ui.Until(() => inspector.Rows.Count > 0, "the cuirass's fields").ConfigureAwait(true);
        Shown(inspector)[1].ShouldBe(("ArmorHeavy (06BBD2:Skyrim.esm)", Formats.Format(Formats.InspectorRemoved, "ArmorHeavy (06BBD2:Skyrim.esm)"), "Edits", true, false));

        inspector.Search = "Shiny";
        await Ui.Until(() => inspector.Rows.Count == 2, "only the matching keyword", () => string.Join(" / ", Shown(inspector))).ConfigureAwait(true);
        Shown(inspector).ShouldBe(
        [
            ("Keywords", Formats.Format(Formats.InspectorEntries, 2), "Edits", true, false),
            ("Shiny (000800:Preview.esp)", "Shiny (000800:Preview.esp)", "Armory.esp", false, false),
        ]);

        inspector.Search = "first person";
        await Ui.Until(() => inspector.Rows.Count > 0 && inspector.Rows[0].Name == "Body template", "only the matching flag", () => string.Join(" / ", Shown(inspector))).ConfigureAwait(true);
        Shown(inspector).Select(r => (r.Name, r.Value)).ShouldBe([("Body template", "HeavyArmor; Body"), ("First person flags", "Body")]);
    });

    [Fact]
    public Task AnEmptyListSaysWhyNothingIsShown() => Headless.Run(async () =>
    {
        IReadOnlyList<string> layers = ["Armory.esp"];
        using var inspector = new InspectorViewModel
        {
            IsShown = true,
        };

        inspector.Show(Cuirass(layers, [Field("ArmorRating", [.. layers.Select(_ => "30")], 0)]));
        await Ui.Until(() => inspector.Empty is not null, "why nothing is shown").ConfigureAwait(true);
        inspector.Empty.ShouldBe(Formats.Format(Formats.InspectorOnlyOneLayer, "Armory.esp"));

        layers = ["Armory.esp", "Patch.esp"];
        inspector.Show(Cuirass(layers, [Field("ArmorRating", [.. layers.Select(_ => "30")], 0)]));
        await Ui.Until(() => inspector.Empty == Formats.Format(Formats.InspectorNothingChanged, "Armory.esp"), "nothing changed after the origin", () => $"{inspector.Empty}").ConfigureAwait(true);

        inspector.ChangedOnly = false;
        await Ui.Until(() => inspector.Rows.Count == 1, "every field").ConfigureAwait(true);
        inspector.Empty.ShouldBeNull();

        inspector.Search = "nothing like it";
        await Ui.Until(() => inspector.Empty == Formats.Format(Formats.InspectorNoMatch, "nothing like it"), "no match", () => $"{inspector.Empty}").ConfigureAwait(true);
        inspector.Search = Strings.EditArmorRating.ToUpperInvariant();
        await Ui.Until(() => inspector.Rows.Count == 1, "a match by the name shown").ConfigureAwait(true);
    });

    [Fact]
    public Task SomethingThatIsNoRecordIsSaidToHaveNoFields() => Headless.Run(async () =>
    {
        using var inspector = new InspectorViewModel { IsShown = true };
        inspector.Show(Cuirass(["Armory.esp"], [Field("Weight", ["30"], 0)]));
        await Ui.Until(() => inspector.Status is null, "the cuirass").ConfigureAwait(true);

        inspector.Show(new FakeSubject("Dress") { Inspected = () => Task.FromResult<InspectedRecord>(null!) });
        await Ui.Until(() => inspector.Empty == Strings.InspectorNoRecord, "the outfit", () => $"{inspector.Empty}").ConfigureAwait(true);

        inspector.Rows.ShouldBeEmpty();
        inspector.Show(null);
        await Ui.Until(() => inspector.Empty is null, "nothing in focus").ConfigureAwait(true);
    });

    [Fact]
    public Task ReadsNothingWhileHiddenThenOnlyTheLatestRecordOnceShown() => Headless.Run(async () =>
    {
        var read = new List<string>();
        using var inspector = new InspectorViewModel();
        FakeSubject Piece(string name) => new(name)
        {
            Inspected = () =>
            {
                read.Add(name);
                return Task.FromResult(new InspectedRecord(new FormKey(ModKey.FromFileName("Armory.esp"), 0x800), ["Armory.esp"], []));
            },
        };

        inspector.Show(Piece("Cuirass"));
        inspector.Show(Piece("Boots"));
        read.ShouldBeEmpty();
        inspector.IsShown = true;
        await Ui.Until(() => read.Count > 0, "the shown inspector's read").ConfigureAwait(true);

        read.ShouldBe(["Boots"]);
    });

    [Fact]
    public Task ARealArmorShowsWhatItsPluginsAndARuntimeFrameworkLeaveAndWhoSetEach() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorHeavy"))];
        game.Mod("Patch").Armors.GetOrAddAsOverride(plate).Weight = 40;
        game.Files("Rules", "A_KID.ini", "Keyword = Shiny|Armor\n");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        var inspector = project.Inspector!;
        inspector.IsShown = true;

        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await Ui.Until(() => inspector.Rows.Any(r => r.Value.StartsWith("Shiny", StringComparison.Ordinal)), "the plate's fields", () => string.Join(" / ", Shown(inspector))).ConfigureAwait(true);
        var rows = Shown(inspector);
        rows.ShouldContain((Strings.EditWeight, "40", "Patch.esp", true, false));
        rows.ShouldContain(("Keywords", Formats.Format(Formats.InspectorEntries, 2), "Keyword Item Distributor (KID)", true, false));
        rows.ShouldContain(($"ArmorHeavy ({game.Keyword("ArmorHeavy")})", $"ArmorHeavy ({game.Keyword("ArmorHeavy")})", "Armory.esp", false, false));
        rows.Single(r => r.Value.StartsWith("Shiny (", StringComparison.Ordinal)).SetBy.ShouldBe("Keyword Item Distributor (KID)");
        rows.ShouldNotContain(r => r.Name == "Major record flags raw");
    });

    [Fact]
    public Task AnEditToARecordAFrameworkReadsShowsAgainWhatTheFrameworkGivesTheFocusedRecord() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var people = game.Mod("People");
        var tagged = people.Keywords.AddNew("RaceTagged");
        var race = people.Races.AddNew("NordRace");
        var guard = people.Npcs.AddNew("Guard");
        guard.Race.SetTo(race);
        game.Files("Rules", "A_DISTR.ini", "Keyword = PS_Tagged|RaceTagged\n");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project").ConfigureAwait(true);
        var records = project.Records!;
        records.Kind = records.Kinds.Single(k => k.Name == "Npc");
        await Ui.Until(() => records.Rows.Count == 1, "the guard to be listed").ConfigureAwait(true);
        var inspector = project.Inspector!;
        (inspector.IsShown, inspector.ChangedOnly) = (true, false);
        ProjectSetup.Select(project, records.Rows.Single());
        await Ui.Until(() => inspector.Rows.Count > 0, "the guard's fields").ConfigureAwait(true);
        inspector.Rows.ShouldNotContain(r => r.Value.StartsWith("PS_Tagged", StringComparison.Ordinal));

        await project.Act.Execute([new AddRule(new Rule(new FormIs(race.FormKey), [new AddKeyword(new KeywordForm(tagged.FormKey))]))]).ToTask().ConfigureAwait(true);

        await Ui.Until(() => inspector.Rows.Any(r => r.Value.StartsWith("PS_Tagged", StringComparison.Ordinal)), "SPID's keyword on the guard", () => string.Join(" / ", Shown(inspector)))
            .ConfigureAwait(true);
    });

    [Fact]
    public Task ALayerThatOnlyAddsToAValueLeavesTheValueBeforeItCountingAndOneThatSetsItStrikesItOut() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("Plate");
        (plate.Name, plate.Weight) = ("Plate", 30);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Rule(new FormIs(plate.FormKey), [new AddToField(RecordField.Weight, 5)]))]).ToTask().ConfigureAwait(true);
        var inspector = project.Inspector!;
        (inspector.IsShown, inspector.ChangedOnly) = (true, false);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => Weight(inspector) is { Value: "35" }, "the plate's weight with the Edit", () => string.Join(" / ", Shown(inspector))).ConfigureAwait(true);
        Weight(inspector)!.Toggle.Execute().Subscribe();

        Layers(inspector).ShouldBe([("Armory.esp", "30", false), (project.Session!.Project.Layers.Single().Name, "35", false)]);

        await project.Layers.Add.Execute(project.Layers.Targets[0]).ToTask().ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Rule(new FormIs(plate.FormKey), [new SetField(RecordField.Weight, 9)]))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Weight(inspector) is { Value: "9" } && Layers(inspector).Count == 3, "the plate's weight set above", () => string.Join(" / ", Shown(inspector)))
            .ConfigureAwait(true);

        Layers(inspector).Select(l => l.Overridden).ShouldBe([true, true, false]);
    });

    private static InspectorRowViewModel? Weight(InspectorViewModel inspector) => inspector.Rows.FirstOrDefault(r => r.Name == Strings.EditWeight && !r.IsLayer);

    private static List<(string Name, string Value, bool Overridden)> Layers(InspectorViewModel inspector) =>
        [.. inspector.Rows.SkipWhile(r => r != Weight(inspector)).Skip(1).TakeWhile(r => r.IsLayer).Select(r => (r.Name, r.Value, r.Overridden))];

    private static InspectedField Field(string name, string?[] values, int setBy) => new(name, values, [.. values.Select(_ => (Problem?)null)], setBy, []);

    private static List<(string Name, string Value, string? SetBy, bool Changed, bool IsLayer)> Shown(InspectorViewModel inspector) =>
        [.. inspector.Rows.Select(r => (r.Name, r.Value, r.SetBy, r.Changed, r.IsLayer))];
}
