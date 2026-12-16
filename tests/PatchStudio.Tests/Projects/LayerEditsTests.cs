// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>A layer's Edits on records of every type, shown from the layers panel and following the layer while shown.</summary>
public sealed class LayerEditsTests
{
    [Fact]
    public Task ShowingALayersEditsListsThemOnEveryTypeFollowsTheLayerAndTakesBackOneMadeByHand() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = Armor(armory, "Plate");
        var mail = Armor(armory, "Mail");
        var sword = armory.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count > 0, "the records listed").ConfigureAwait(true);
        var hand = project.Session!.Project.Layers.Single();
        await Rename(project, plate, "Plate").ConfigureAwait(true);
        await Rename(project, sword.FormKey, "Sword").ConfigureAwait(true);
        await project.Layers.Add.Execute(project.Layers.Targets[0]).ToTask().ConfigureAwait(true);
        await Rename(project, mail, "Mail").ConfigureAwait(true);

        LayerEditsWindow? window = null;
        var closed = new TaskCompletionSource();
        using var handler = project.ShowLayerEdits.RegisterHandler(async context =>
        {
            window = new LayerEditsWindow(context.Input);
            window.Show();
            await closed.Task.ConfigureAwait(true);
            window.Close();
            context.SetOutput(Unit.Default);
        });
        var shown = project.Layers.ShowEdits.Execute(Row(project, hand.Id)).ToTask();
        await Ui.Until(() => window is not null && Values(Edits(window)) == "Plate Edited,Sword Edited", "the hand layer's armor and weapon Edits").ConfigureAwait(true);
        window!.Title.ShouldBe(Formats.Format(Formats.LayerEditsTitle, hand.Name));
        var list = Edits(window);
        list.OffersTraits.ShouldBeFalse();
        window.GetVisualDescendants().OfType<DataGrid>().Single().ItemsSource.ShouldBeSameAs(list.Rows);

        await project.Layers.Activate.Execute(Row(project, hand.Id)).ToTask().ConfigureAwait(true);
        await Rename(project, mail, "Mail again").ConfigureAwait(true);
        await Ui.Until(() => Values(list) == "Mail again Edited,Plate Edited,Sword Edited", "the Edit made in the layer since").ConfigureAwait(true);

        list.SelectedRows = [list.Rows.Single(r => r.Value == "Sword Edited")];
        await list.Remove.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Values(list) == "Mail again Edited,Plate Edited", "the sword's Edit taken back").ConfigureAwait(true);
        project.Session!.Replay.EditsOn[sword.FormKey].ShouldBeEmpty();

        closed.SetResult();
        await shown.ConfigureAwait(true);
    });

    [Fact]
    public Task ALayerWhoseEditALayerAboveDecidesAgainSaysSoOnItsRowUntilThatEditGoes() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = Armor(game.Mod("Armory"), "Plate");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count > 0, "the records listed").ConfigureAwait(true);
        var hand = project.Session!.Project.Layers.Single();
        await Rename(project, plate, "Low").ConfigureAwait(true);
        await project.Layers.Add.Execute(project.Layers.Targets[0]).ToTask().ConfigureAwait(true);

        await Rename(project, plate, "High").ConfigureAwait(true);

        await Ui.Until(() => Row(project, hand.Id).Unused == Formats.Format(Formats.LayersOverriddenEdits, 1), "the hand layer's name Edit decided again above").ConfigureAwait(true);
        var above = project.Session!.Project.ActiveLayer!;
        Row(project, above).HasUnused.ShouldBeFalse();

        await project.Undo.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => !Row(project, hand.Id).HasUnused, "nothing left unused").ConfigureAwait(true);
    });

    [Fact]
    public Task AHandEditInALayerNotActiveIsReadOnlyThereNamingTheLayerAndShowTraitDoesNotRunInALayersList() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = Armor(game.Mod("Armory"), "Plate");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count > 0, "the records listed").ConfigureAwait(true);
        var hand = project.Session!.Project.Layers.Single();
        await Rename(project, plate, "Plate").ConfigureAwait(true);
        await project.Layers.Add.Execute(project.Layers.Targets[0]).ToTask().ConfigureAwait(true);

        LayerEditsWindow? window = null;
        var closed = new TaskCompletionSource();
        using var handler = project.ShowLayerEdits.RegisterHandler(async context =>
        {
            window = new LayerEditsWindow(context.Input);
            window.Show();
            await closed.Task.ConfigureAwait(true);
            window.Close();
            context.SetOutput(Unit.Default);
        });
        var shown = project.Layers.ShowEdits.Execute(Row(project, hand.Id)).ToTask();
        await Ui.Until(() => window is not null && Values(Edits(window)) == "Plate Edited", "the hand layer's Edit").ConfigureAwait(true);
        var list = Edits(window!);
        var row = list.Rows.Single();

        (row.IsManual, row.IsTyped, row.Tip).ShouldBe((false, false, Formats.Format(Formats.EditsInOtherLayer, hand.Name)));
        list.SelectedRows = [row];
        (await list.Remove.CanExecute.FirstAsync()).ShouldBeFalse();
        (await list.Edit.CanExecute.FirstAsync()).ShouldBeFalse();
        (await list.ShowTrait.CanExecute.FirstAsync()).ShouldBeFalse();

        closed.SetResult();
        await shown.ConfigureAwait(true);
    });

    [Fact]
    public Task SettingAValueOnARecordWithAHandEditInALayerBelowAddsItToTheActiveLayerAndLeavesTheOneBelow() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = Armor(game.Mod("Armory"), "Plate");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count > 0, "the records listed").ConfigureAwait(true);
        var hand = project.Session!.Project.Layers.Single();
        await Rename(project, plate, "Low").ConfigureAwait(true);
        await project.Layers.Add.Execute(project.Layers.Targets[0]).ToTask().ConfigureAwait(true);
        var session = project.Session!;
        var above = session.Project.ActiveLayer!;

        var step = ManualEdits.SetName(session.Contexts(session.Records.Kind("Armor"), [project.Records!.Rows.Single().Record]), session.Hand, "High", session.Writers);
        await project.Act.Execute(step.Actions).ToTask().ConfigureAwait(true);

        session.Project.Layers.Single(l => l.Id == hand.Id).Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("Low Edited")]);
        session.Project.Layers.Single(l => l.Id == above).Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("High")]);
        ManualEdits.Clear(session.Hand, new HashSet<FormKey> { plate }).ShouldBe([new RemoveRule(session.Project.Layers.Single(l => l.Id == above).Rules.Single())]);
    });

    private static EditsViewModel Edits(LayerEditsWindow window) => (EditsViewModel)window.GetVisualDescendants().OfType<EditsView>().Single().DataContext!;

    private static string Values(EditsViewModel list) => string.Join(",", list.Rows.Select(r => r.Value).Order(StringComparer.Ordinal));

    private static FormKey Armor(SkyrimMod mod, string name)
    {
        var armor = mod.Armors.AddNew(name);
        armor.Name = name;
        return armor.FormKey;
    }

    private static Task<Unit> Rename(ProjectViewModel project, FormKey record, string name) =>
        project.Act.Execute([new AddRule(new Edit(record, new SetName(name + " Edited")))]).ToTask();

    private static LayerRow Row(ProjectViewModel project, string layer) =>
        project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.Id == layer);
}
