// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Projects;
using PatchStudio.Previsibine;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Previsibine;

/// <summary>Previs layers added and rebuilt from the Layers panel, with previsibine run for real on a small Fallout 4 game.</summary>
public sealed class PrevisRunnerTests
{
    [Fact]
    public Task APrevisLayerIsAddedForTheProjectsCellsAndBuiltAgainForEveryCellOnceItsSettingSaysSo() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(Interiors(tree, out var hall, out var den));
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.PrevisCache = tree.Path("cache");
        await project.Act.Execute([new AddRule(new Edit(hall, new SetName("Great Hall")))]).ToTask().ConfigureAwait(true);
        var answers = new Queue<PrevisCells?>([PrevisCells.Project, null, PrevisCells.All]);
        List<(bool Adding, PrevisCells Cells)> shown = [];
        using var asking = project.AskPrevis.RegisterHandler(context =>
        {
            shown.Add((context.Input.Saving.Adding, context.Input.Cells));
            var answer = answers.Dequeue();
            (context.Input.AllCells, context.Input.ProjectCells) = (answer == PrevisCells.All, answer == PrevisCells.Project);
            context.SetOutput(answer is not null);
        });
        using var keeping = project.AskRerunKeep.RegisterHandler(context => context.SetOutput(true));
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsPrevis);
        RulesLayer Layer() => project.Session!.Project.Layers.Single(l => l.Id == Found()!.Id);
        string Problems() => string.Join("; ", project.Problems);

        project.Layers.OffersPrevis.ShouldBeTrue();
        await project.Layers.AddPrevis.Execute().ToTask().ConfigureAwait(true);
        if (Problems().Contains("no GPU", StringComparison.Ordinal))
        {
            Assert.Skip(Problems());
        }
        await Ui.Until(() => Found() is not null, "the layer", Problems).ConfigureAwait(true);

        (Found()!.Name, Layer().Run!.Settings[PrevisTool.CellsSetting]).ShouldBe((Strings.PrevisName, "Project"));
        Layer().Files.List.Keys.ShouldContain($"vis/fallout4.esm/{hall.ID:x8}.uvd");
        Layer().Files.List.Keys.ShouldNotContain($"vis/fallout4.esm/{den.ID:x8}.uvd");
        project.Session!.StalenessOf(Found()!.Id).Stale.ShouldBeFalse();

        var run = Layer().Run;
        await project.Layers.SetCells.Execute(Found()!).ToTask().ConfigureAwait(true);
        Layer().Run.ShouldBeSameAs(run);

        await project.Layers.SetCells.Execute(Found()!).ToTask().ConfigureAwait(true);
        Problems().ShouldBeEmpty();
        Layer().Run!.Settings[PrevisTool.CellsSetting].ShouldBe("All");
        Layer().Files.List.Keys.ShouldContain($"vis/fallout4.esm/{den.ID:x8}.uvd");
        shown.ShouldBe([(true, PrevisCells.Project), (false, PrevisCells.Project), (false, PrevisCells.Project)]);
    });

    [Fact]
    public Task OnlyFallout4OffersAPrevisLayer() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);

        project.Layers.OffersPrevis.ShouldBeFalse();
    });

    // Fallout4.esm with a hall holding a chair and an empty den
    private static Modlist Interiors(TempTree tree, out FormKey hall, out FormKey den)
    {
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var chair = new Furniture(game) { EditorID = "Chair", Model = new Model { File = "Furniture\\Chair.nif" } };
        game.Furniture.Add(chair);
        var hallCell = new Cell(game) { EditorID = "Hall", Name = "Hall", Flags = Cell.Flag.IsInteriorCell };
        hallCell.Temporary.Add(new PlacedObject(game) { Base = chair.ToNullableLink<IPlaceableObjectGetter>() });
        var denCell = new Cell(game) { EditorID = "Den", Flags = Cell.Flag.IsInteriorCell };
        game.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [hallCell, denCell] }] });
        tree.Dir("game/Data");
        game.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        (hall, den) = (hallCell.FormKey, denCell.FormKey);
        return Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "")));
    }
}
