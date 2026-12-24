// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Tests.Fakes;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Previews;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Previews;
using Shouldly;

namespace PatchStudio.Tests.Previews;

public sealed class PreviewsViewModelTests
{
    [Fact]
    public Task SkyUIsPreviewFollowsTheProjectsChangesBeforeAnyExport() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorMaterialIron");
        game.Mod("SkyUI_SE");
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.LightArmor, FirstPersonFlags = BipedObjectFlag.Body };
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        project.Previews!.IsShown = true;
        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await Shows(project, "Other").ConfigureAwait(true);
        Rows(project).ShouldBe(["Weight class=Light", "Slot=Body", "Material=Other", "Icon=lightarmor_body"]);
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorMaterialIron", [cuirass.FormKey])]).ToTask().ConfigureAwait(true);
        await Shows(project, "Iron").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Shows(project, "Other").ConfigureAwait(true);
    });

    [Fact]
    public Task WheelersPreviewDrawsAnSvgIconAndSaysWhichCannotBeDrawn() => Headless.Run(async () =>
    {
        const string icons = "SKSE/Plugins/Wheeler/resources/icons_custom/";
        using var game = new SkyrimMo2("ArmorHelmet", "ArmorGauntlets");
        game.Files("Wheeler", "SKSE/Plugins/wheeler.dll", "");
        game.Files("Wheeler", icons + "KWD_ArmorHelmet.svg", """<svg width="4" height="2"><rect width="4" height="2" fill="red"/></svg>""");
        game.Files("Wheeler", icons + "KWD_ArmorGauntlets.svg", "not an SVG");
        var armors = game.Mod("Armory").Armors;
        armors.AddNew("ArmorHelmet").Keywords = [game.Keyword("ArmorHelmet").ToLink<IKeywordGetter>()];
        armors.AddNew("ArmorGauntlets").Keywords = [game.Keyword("ArmorGauntlets").ToLink<IKeywordGetter>()];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armor to be listed").ConfigureAwait(true);
        project.Previews!.IsShown = true;
        IconViewModel? Icon(string file) => project.Previews.Previews.Where(p => p.Name == "Wheeler").SelectMany(p => p.Rows).SingleOrDefault(r => r.Row.Value == file)?.Icon;

        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Record.EditorId == "ArmorHelmet"));
        await Ui.Until(() => Icon("KWD_ArmorHelmet.svg")?.Svg is not null, "the helmet's icon").ConfigureAwait(true);
        var view = new IconView { DataContext = Icon("KWD_ArmorHelmet.svg") };
        var window = new Window { Width = 40, Height = 40, Content = view };
        window.Show();
        await Ui.Until(() => view.GetVisualDescendants().OfType<Image>().Any(i => i.Source?.Size == new Avalonia.Size(128, 64)), "the picture to be shown").ConfigureAwait(true);
        window.Close();

        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Record.EditorId == "ArmorGauntlets"));
        await Ui.Until(() => Icon("KWD_ArmorGauntlets.svg")?.Error is not null, "the broken icon's problem").ConfigureAwait(true);
        Icon("KWD_ArmorGauntlets.svg")!.Error.ShouldBe(Strings.ProblemNotSvg);
    });

    [Fact]
    public Task SaysItIsWorkingFromAReadUntilItsAnswer() => Headless.Run(async () =>
    {
        var answer = new TaskCompletionSource<RecordPreviews>();
        using var previews = new PreviewsViewModel(new IconFiles(_ => Task.FromResult<SwfMovie?>(null), _ => Task.FromResult<Svg.SvgPicture?>(null)))
        {
            IsShown = true,
        };
        previews.Working.ShouldBeFalse();

        previews.Show(new FakeSubject("Cuirass") { Previewed = () => answer.Task });
        previews.Working.ShouldBeTrue();
        answer.SetResult(new RecordPreviews(Covered: true, []));

        await Ui.Until(() => !previews.Working, "the answer to end the work").ConfigureAwait(true);
        previews.Message.ShouldBe(Strings.PreviewsNone);
    });

    [Fact]
    public Task SaysNoPatcherPreviewsTheKindWhenNoneInstalledShowsIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        project.Previews!.IsShown = true;
        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await Ui.Until(() => project.Previews.Message == Strings.PreviewsNoneForKind, "no patcher to preview armor", () => $"{project.Previews.Message}").ConfigureAwait(true);
        project.Previews.Previews.Select(p => p.Name).ShouldBe([Strings.PreviewRecord]);
    });

    [Fact]
    public Task EveryRecordShowsWhatItIsWhereItComesFromWhatMattersAndEachKeywordWithWhatPutItThereOrTookItOff() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "VendorItemArmor");
        var cuirass = game.Mod("Armory").Armors.AddNew("SteelCuirass");
        (cuirass.Name, cuirass.Weight, cuirass.Value, cuirass.ArmorRating) = ("Steel Cuirass", 30, 125, 40);
        cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        cuirass.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorHeavy")), new FormLink<IKeywordGetter>(game.Keyword("VendorItemArmor"))];
        game.Mod("Patch").Armors.GetOrAddAsOverride(cuirass).Value = 200;
        game.Files("Rules", "A_KID.ini", "Keyword = Shiny|Armor\n");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the cuirass to be listed").ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Edit(cuirass.FormKey, new RemoveKeyword(new KeywordForm(game.Keyword("VendorItemArmor")))))]).ToTask().ConfigureAwait(true);
        project.Previews!.IsShown = true;

        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await Ui.Until(() => Keywords(project).Count > 0 && Keywords(project)[^1].Value == "Shiny", "the cuirass's keywords", () => string.Join(" / ", Keywords(project))).ConfigureAwait(true);
        project.Previews.Previews[0].Description.ShouldBe(Strings.PreviewRecordDescription);
        Card(project).ShouldBe(
        [
            new(Strings.PreviewRecordType, "Armor"),
            new(Strings.PreviewRecordName, "Steel Cuirass"),
            new(Strings.PreviewRecordEditorId, "SteelCuirass"),
            new(Strings.PreviewRecordFormId, cuirass.FormKey.ToString()),
            new(Strings.PreviewRecordDefinedIn, "Armory.esp"),
            new(Strings.PreviewRecordLastChangedIn, "Patch.esp", Formats.Format(Formats.PreviewRecordPlugins, 2)),
            new(Strings.PreviewRecordSlots, SlotNames.Of(GameCategory.Skyrim, 32)),
            new(Strings.PreviewRecordArmorType, Strings.ItemTypeHeavyArmor),
            new(RecordLabels.Field(RecordField.ArmorRating), "40"),
            new(RecordLabels.Field(RecordField.Weight), "30"),
            new(RecordLabels.Field(RecordField.Value), "200"),
        ]);
        project.Previews.Previews[^1].Name.ShouldBe(Strings.PreviewRecordKeywords);
        Keywords(project).ShouldBe(
        [
            new("", "ArmorHeavy", "Patch.esp"),
            new("", "VendorItemArmor", Formats.Format(Formats.EntryRemovedBy, Strings.RulesProject)),
            new("", "Shiny", "Keyword Item Distributor (KID), Rules, A_KID.ini:1"),
        ]);
    });

    [Fact]
    public Task AnNpcNoPatcherPreviewsStillShowsItsRecordWithItsRace() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var nord = game.Master.Races.AddNew("NordRace");
        nord.Name = "Nord";
        var lydia = game.Mod("Followers").Npcs.AddNew("Lydia");
        lydia.Name = "Lydia";
        lydia.Race.SetTo(nord);
        using var project = ProjectSetup.Open(game.Write(), kind: "Npc");
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "Lydia to be listed").ConfigureAwait(true);
        project.Previews!.IsShown = true;

        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await Ui.Until(() => project.Previews.Message == Strings.PreviewsNoneForKind && Card(project).Count > 0, "Lydia's card", () => string.Join(" / ", Card(project))).ConfigureAwait(true);
        Card(project).ShouldContain(new PreviewRow(Strings.PreviewRecordType, "Npc"));
        Card(project).ShouldContain(new PreviewRow(Strings.PreviewRecordName, "Lydia"));
        Card(project).Single(r => r.Label == RecordLabels.Link(RecordLink.Race)).Value.ShouldContain("Nord");
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task SaysWhetherNothingShownIsTheRecordOrItsKind(bool covered) => Headless.Run(async () =>
    {
        using var previews = new PreviewsViewModel(
            new IconFiles(_ => Task.FromResult<SwfMovie?>(null), _ => Task.FromResult<Svg.SvgPicture?>(null)));
        previews.IsShown = true;

        previews.Show(new FakeSubject("Cuirass") { Previewed = () => Task.FromResult(new RecordPreviews(covered, [])) });
        var expected = covered ? Strings.PreviewsNone : Strings.PreviewsNoneForKind;
        await Ui.Until(() => previews.Message == expected, expected, () => $"{previews.Message}").ConfigureAwait(true);
    });

    // SkyUI's preview showing that material
    private static Task Shows(ProjectViewModel project, string material) =>
        Ui.Until(() => Rows(project).Contains($"Material={material}"), $"the material to show {material}", () => string.Join("; ", Rows(project)));

    private static List<PreviewRow> Card(ProjectViewModel project) =>
        [.. project.Previews!.Previews.Take(1).Where(p => p.Name == Strings.PreviewRecord).SelectMany(p => p.Rows).Select(r => r.Row)];

    private static List<PreviewRow> Keywords(ProjectViewModel project) =>
        [.. project.Previews!.Previews.Where(p => p.Name == Strings.PreviewRecordKeywords).SelectMany(p => p.Rows).Select(r => r.Row)];

    private static List<string> Rows(ProjectViewModel project) =>
        [.. project.Previews!.Previews.Where(p => p.Name == "SkyUI").SelectMany(p => p.Rows).Select(r => $"{r.Row.Label}={r.Row.Value}")];
}
