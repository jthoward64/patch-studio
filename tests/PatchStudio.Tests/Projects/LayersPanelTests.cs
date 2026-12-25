// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Settings;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class LayersPanelTests
{
    [Fact]
    public Task ThePanelListsTheSectionsTopFirstAddsALayerOfATypeActiveAndSwitchesOneOff() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass").FormKey;
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers!;

        Shown(layers).ShouldBe([$"{Strings.WriterPlugin}: Test*"]);
        layers.Targets.Select(t => t.Target).ShouldContain("kid");
        layers.Targets[0].ShouldBe(new LayerTarget(EspWriter.Id, Strings.WriterPlugin));

        await layers.Add.Execute(layers.Targets.Single(t => t.Target == "kid")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => layers.Sections.Count == 2, "the KID section").ConfigureAwait(true);
        Shown(layers).ShouldBe(["Keyword Item Distributor (KID): Keyword Item Distributor (KID)*", $"{Strings.WriterPlugin}: Test"]);
        await project.Act.Execute([new AddRule(new Edit(cuirass, new AddKeyword(new RuntimeKeyword("PS_Tag"))))]).ToTask().ConfigureAwait(true);
        project.Session!.Replay.Written.ShouldHaveSingleItem();

        Row(layers, "kid").IsEnabled = false;
        await Ui.Until(() => !Row(layers, "kid").IsEnabled, "the KID layer off").ConfigureAwait(true);
        project.Session.Replay.Written.ShouldBeEmpty();
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Row(layers, "kid").IsEnabled, "the KID layer on again").ConfigureAwait(true);
        await layers.Activate.Execute(Row(layers, EspWriter.Id)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Row(layers, EspWriter.Id).IsActive, "the plugin layer active").ConfigureAwait(true);
    });

    [Fact]
    public Task AnInstalledFrameworkHasASectionWhoseHeaderAddsALayerOfItsType() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        game.Files("KID", "SKSE/Plugins/po3_KeywordItemDistributor.dll", "");
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers;
        await Ui.Until(() => layers.Sections.Count == 2, "the KID section").ConfigureAwait(true);
        var kid = layers.Sections.Single(s => s.Target == "kid");
        kid.Children.OfType<LayerRow>().ShouldBeEmpty();
        layers.Sections.Single(s => s.Target == EspWriter.Id).Adds.ShouldNotBeNull();

        await layers.Add.Execute(kid.Adds.ShouldNotBeNull()).ToTask().ConfigureAwait(true);

        await Ui.Until(() => layers.Sections.Single(s => s.Target == "kid").Children.OfType<LayerRow>().Any(l => l.IsActive), "the new KID layer, active")
            .ConfigureAwait(true);
    });

    [Fact]
    public Task InstalledFilesFoundForAnEarlierListOfSectionsGoUnderTheirOwnSectionAndTheLatestListIsShown() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        game.Files("KID", "SKSE/Plugins/po3_KeywordItemDistributor.dll", "");
        game.Files("KID", "Fixes_KID.ini", "Keyword = PS_Fixed|Armor");
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers;
        var session = project.Session!;
        IReadOnlyList<InstalledRow> InstalledOf(string target) => [.. layers.Sections.Single(s => s.Target == target).Children.OfType<InstalledRow>()];
        await Ui.Until(() => layers.Sections.Any(s => s.Target == "kid") && InstalledOf("kid").Count > 0, "KID's installed file").ConfigureAwait(true);
        // the SPID section shown once, so its installed files are known
        session.AddLayer(_ => new RulesLayer("spid", "spid", "spid"));
        layers.Refresh();
        await Ui.Until(() => layers.Sections.Any(s => s.Target == "spid"), "the SPID section").ConfigureAwait(true);
        await layers.InstalledFound.ConfigureAwait(true);
        session.Edit(p => LayerOperations.Delete(p, "spid"));
        session.Edit(p => p with { PluginsOnly = true });
        await session.Settled().ConfigureAwait(true);

        layers.Refresh();
        var earlier = layers.InstalledFound;
        session.AddLayer(_ => new RulesLayer("spid", "spid", "spid"));
        layers.Refresh();
        await Task.WhenAll(earlier, layers.InstalledFound).ConfigureAwait(true);
        await Ui.Until(() => InstalledOf("kid").Count == 0, "KID's installed file hidden").ConfigureAwait(true);

        InstalledOf("spid").ShouldBeEmpty();
        InstalledOf(EspWriter.Id).ShouldContain(r => r.Name == Strings.LayersLoadOrder);
    });

    [Fact]
    public Task TheLayersAreListedWhileAChangeOnAWorkerAddsAndDeletesOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = await Opened(game).ConfigureAwait(true);
        var session = project.Session!;
        var changes = Task.Run(() =>
        {
            for (var i = 0; i < 300; i++)
            {
                session.AddLayer(_ => new RulesLayer("second", "Second", EspWriter.Id));
                session.Edit(p => LayerOperations.Delete(p, "second"));
            }
        });

        while (!changes.IsCompleted)
        {
            project.Layers.Refresh();
        }

        await changes.ConfigureAwait(true);
        project.Layers.Refresh();
        Plugin(project.Layers).ShouldHaveSingleItem();
    });

    [Fact]
    public Task LayersMoveWithinTheirSectionAreRenamedAndDeletedEachAsOneUndoStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers!;
        using var named = layers.AskName.RegisterHandler(c =>
        {
            c.Input.Text = "Tweaks";
            c.SetOutput(true);
        });
        await layers.Add.Execute(layers.Targets[0]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers).Count == 2, "a second plugin layer").ConfigureAwait(true);
        var added = Plugin(layers)[0];

        await layers.MoveDown.Execute(added).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers)[^1].Id == added.Id, "the new layer below").ConfigureAwait(true);
        await layers.MoveDown.Execute(Plugin(layers)[^1]).ToTask().ConfigureAwait(true);
        Plugin(layers)[^1].Id.ShouldBe(added.Id);
        await layers.Rename.Execute(Plugin(layers)[^1]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers)[^1].Name == "Tweaks", "the layer renamed").ConfigureAwait(true);
        await layers.Delete.Execute(Plugin(layers)[^1]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers).Count == 1, "the layer gone").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers).Count == 2 && Plugin(layers)[^1].Name == "Tweaks", "the layer back").ConfigureAwait(true);
    });

    [Fact]
    public Task ChangingTypeAsksFirstWhenItMovesRulesAndSplitsThemIntoALayerThatHoldsThemAsOneUndoStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass").FormKey;
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers!;
        await project.Act.Execute([new AddRule(new Edit(cuirass, new AddKeyword(new RuntimeKeyword("PS_Tag")))), new AddRule(new Edit(cuirass, new SetName("Plate")))])
            .ToTask().ConfigureAwait(true);
        var answers = new Queue<bool>([false, true]);
        Confirmation? asked = null;
        using var handler = layers.AskRetype.RegisterHandler(c =>
        {
            asked = c.Input;
            c.SetOutput(answers.Dequeue());
        });
        var kid = layers.Targets.Single(t => t.Target == "kid");

        await layers.Retype.Execute((Row(layers, EspWriter.Id), kid)).ToTask().ConfigureAwait(true);
        project.Session!.Project.Layers.ShouldHaveSingleItem().Target.ShouldBe(EspWriter.Id);
        await layers.Retype.Execute((Row(layers, EspWriter.Id), kid)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => layers.Sections.Count == 2, "the layer split").ConfigureAwait(true);

        asked.ShouldNotBeNull().Text.ShouldBe(Formats.Format(Formats.LayersRetypeIntro, kid.Name, 1, 0, Strings.WriterPlugin));
        var session = project.Session;
        session.Project.Layers.Select(l => (l.Target, l.Rules.Count)).ShouldBe([("kid", 1), (EspWriter.Id, 1)], ignoreOrder: true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => layers.Sections.Count == 1, "the split undone").ConfigureAwait(true);
        session.Project.Layers.ShouldHaveSingleItem().Rules.Count.ShouldBe(2);
    });

    [Fact]
    public Task AFolderWrapsALayerIsRenamedAndRemovedLeavingTheLayer() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers!;
        var names = new Queue<string>(["Mine", "Ours"]);
        using var named = layers.AskName.RegisterHandler(c =>
        {
            c.Input.Text = names.Dequeue();
            c.SetOutput(true);
        });

        await layers.NewFolder.Execute(Row(layers, EspWriter.Id)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => layers.Sections[0].Children.OfType<FolderRow>().Any(), "the folder").ConfigureAwait(true);
        var folder = layers.Sections[0].Children.OfType<FolderRow>().Single();
        folder.Name.ShouldBe("Mine");
        folder.Children.OfType<LayerRow>().ShouldHaveSingleItem();
        await layers.RenameFolder.Execute(folder).ToTask().ConfigureAwait(true);
        await Ui.Until(() => layers.Sections[0].Children.OfType<FolderRow>().SingleOrDefault()?.Name == "Ours", "the folder renamed").ConfigureAwait(true);
        await layers.RemoveFolder.Execute(layers.Sections[0].Children.OfType<FolderRow>().Single()).ToTask().ConfigureAwait(true);
        await Ui.Until(() => !layers.Sections[0].Children.OfType<FolderRow>().Any(), "the folder gone").ConfigureAwait(true);
        layers.Sections[0].Children.OfType<LayerRow>().ShouldHaveSingleItem();
    });

    [Fact]
    public Task TheProjectPageRenamesTheProjectNamesATargetsFileSetsTheLowerRangeAndReadsPluginsOnly() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers!;
        await layers.Add.Execute(layers.Targets.Single(t => t.Target == "kid")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => layers.Sections.Count == 2, "the KID section").ConfigureAwait(true);
        var page = new ProjectSettingsViewModel(project);

        page.IsDirty.ShouldBeFalse();
        page.Outputs.Select(o => o.Target).ShouldBe([EspWriter.Id, "kid"]);
        page.Retired.ShouldBe(Strings.SettingsNoRetiredIds);
        page.Name = "Armory Patch";
        page.Outputs.Single(o => o.Target == "kid").Name = "Armory Keywords";
        page.LowerRange = page.LowerRanges.Single(c => c.Allowed == false);
        page.ReadsConfigs.ShouldBeTrue();
        page.PluginsOnly = true;
        page.ReadsConfigs.ShouldBeFalse();
        page.OutfitPrefix = " PS_ ";
        page.IsDirty.ShouldBeTrue();
        page.Apply().ShouldBeNull();
        page.IsDirty.ShouldBeFalse();
        page.PluginsOnly = false;
        page.IsDirty.ShouldBeTrue();
        page.PluginsOnly = true;
        page.IsDirty.ShouldBeFalse();

        await Ui.Until(() => project.Session!.Project.PluginsOnly, "the settings applied").ConfigureAwait(true);
        project.DisplayName.ShouldBe("Armory Patch");
        var settled = project.Session!.Project;
        (settled.OutputName("kid"), settled.OutputName(EspWriter.Id), settled.LowerRange, settled.PluginsOnly, settled.OutfitPrefix).ShouldBe(("Armory Keywords", "Armory Patch", false, true, "PS_"));
        project.Session.Frameworks.ShouldNotBeEmpty();
        new ProjectSettingsViewModel(project) { Name = " " }.Apply().ShouldBe(Strings.SettingsProjectNameMissing);
        new ProjectSettingsViewModel(project) { OutfitPrefix = "PS-" }.Apply().ShouldBe(Strings.SettingsOutfitPrefixInvalid);
    });

    [Fact]
    public Task TheLoadOrderStartsClosedAndEveryRowStaysAsLeftWhenALayerIsRenamed() => Headless.Run(async () =>
    {
        using var errors = PatchStudio.Tests.Views.BindingErrors.Capture();
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers!;
        var names = new Queue<string>(["Tweaks", "Fixes"]);
        using var named = layers.AskName.RegisterHandler(c =>
        {
            c.Input.Text = names.Dequeue();
            c.SetOutput(true);
        });
        var panel = new Window { Content = new LayersView { DataContext = layers }, Width = 400, Height = 600 };
        panel.Show();
        await Ui.Until(() => Item(panel, LoadOrder(layers)) is not null, "the load order on screen").ConfigureAwait(true);
        Item(panel, LoadOrder(layers))!.IsExpanded.ShouldBeFalse();
        Item(panel, layers.Sections[0])!.IsExpanded.ShouldBeTrue();

        Item(panel, LoadOrder(layers))!.IsExpanded = true;
        await layers.Rename.Execute(Row(layers, EspWriter.Id)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Row(layers, EspWriter.Id).Name == "Tweaks" && Item(panel, LoadOrder(layers)) is not null, "the layer renamed").ConfigureAwait(true);
        Item(panel, LoadOrder(layers))!.IsExpanded.ShouldBeTrue();
        panel.GetVisualDescendants().OfType<TreeViewItem>().ShouldContain(i => i.DataContext is InstalledFileRow);

        Control Part(TreeViewItem item, string name) => item.GetVisualDescendants().OfType<Control>().First(c => c.Name == name);
        var section = Item(panel, layers.Sections[0])!;
        var layer = Item(panel, LoadOrder(layers))!;
        Part(section, "PART_ExpandCollapseChevron").IsVisible.ShouldBeFalse();
        Part(layer, "PART_Header").TranslatePoint(default, panel)!.Value.X.ShouldBe(Part(section, "PART_Header").TranslatePoint(default, panel)!.Value.X);

        section.GetVisualDescendants().OfType<ToggleButton>().Single(b => b.Name == "SectionHeader").IsChecked = false;
        section.IsExpanded.ShouldBeFalse();
        await layers.Rename.Execute(Row(layers, EspWriter.Id)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Row(layers, EspWriter.Id).Name == "Fixes" && Item(panel, layers.Sections[0]) is not null, "the layer renamed again").ConfigureAwait(true);
        Item(panel, layers.Sections[0])!.IsExpanded.ShouldBeFalse();
        panel.Close();

        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task DoubleClickingALayerMakesItActiveAndItsCheckBoxOnlySwitchesIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers;
        await layers.Add.Execute(layers.Targets[0]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers).Count == 2, "the second layer").ConfigureAwait(true);
        var lower = Plugin(layers)[1].Id;
        var panel = new Window { Content = new LayersView { DataContext = layers }, Width = 400, Height = 600 };
        TextBlock NameOf(int layer) => Item(panel, Plugin(layers)[layer])!.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == Plugin(layers)[layer].Name);
        panel.Show();
        await Ui.Until(() => Item(panel, Plugin(layers)[1]) is { Bounds.Height: > 0 }, "the row on screen").ConfigureAwait(true);

        var box = Item(panel, Plugin(layers)[0])!.GetVisualDescendants().OfType<CheckBox>().First();
        (NameOf(0).TranslatePoint(default, panel)!.Value.X - box.TranslatePoint(new Point(box.Bounds.Width, 0), panel)!.Value.X).ShouldBeGreaterThanOrEqualTo(4);

        // a run's first click can take longer than a double click may
        Click(panel, NameOf(0));
        DoubleClick(panel, NameOf(1));
        await Ui.Until(() => Plugin(layers)[1].IsActive, "the lower layer active").ConfigureAwait(true);
        project.Session!.ActiveLayer.ShouldBe(lower);

        await Ui.Until(() => Item(panel, Plugin(layers)[0]) is { Bounds.Height: > 0 }, "the upper row on screen").ConfigureAwait(true);
        var before = project.Session.LatestStep;
        DoubleClick(panel, Item(panel, Plugin(layers)[0])!.GetVisualDescendants().OfType<CheckBox>().First());
        await Ui.Until(() => project.Session.LatestStep != before, "the upper layer switched").ConfigureAwait(true);
        await layers.Activate.IsExecuting.FirstAsync(running => !running).ToTask().ConfigureAwait(true);
        project.Session.ActiveLayer.ShouldBe(lower);
        panel.Close();
    });

    private static void DoubleClick(Window panel, Control on) => Click(panel, on, times: 2);

    private static void Click(Window panel, Control on, int times = 1)
    {
        var at = on.TranslatePoint(new Point(on.Bounds.Width / 2, on.Bounds.Height / 2), panel)!.Value;
        for (var i = 0; i < times; i++)
        {
            panel.MouseDown(at, MouseButton.Left);
            panel.MouseUp(at, MouseButton.Left);
        }
    }

    [Fact]
    public Task ALayerDroppedOnARowOfItsSectionMovesAboveBelowOrIntoItAndAnotherSectionRefusesIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = await Opened(game).ConfigureAwait(true);
        var layers = project.Layers!;
        using var named = layers.AskName.RegisterHandler(c => c.SetOutput(true));
        await layers.Add.Execute(layers.Targets[0]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers).Count == 2, "a second plugin layer").ConfigureAwait(true);
        await layers.Add.Execute(layers.Targets.Single(t => t.Target == "kid")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => layers.Sections.Count == 2, "the KID section").ConfigureAwait(true);
        var (upper, lower) = (Plugin(layers)[0].Id, Plugin(layers)[1].Id);
        var panel = new Window { Content = new LayersView { DataContext = layers }, Width = 400, Height = 600 };
        panel.Show();

        await Drop(panel, upper, () => Plugin(layers)[1], fromBottom: true).ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers)[^1].Id == upper, "the layer below").ConfigureAwait(true);
        await Drop(panel, upper, () => Plugin(layers)[0]).ConfigureAwait(true);
        await Ui.Until(() => Plugin(layers)[0].Id == upper, "the layer above").ConfigureAwait(true);

        await Drop(panel, upper, () => Row(layers, "kid")).ConfigureAwait(true);
        await project.Session!.Settled().ConfigureAwait(true);
        Plugin(layers).Select(l => l.Id).ShouldBe([upper, lower]);

        await layers.NewFolder.Execute(Plugin(layers)[1]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Folder(layers) is not null, "the folder").ConfigureAwait(true);
        await Drop(panel, upper, () => Folder(layers)!).ConfigureAwait(true);
        await Ui.Until(() => Folder(layers)!.Children.OfType<LayerRow>().Any(l => l.Id == upper), "the layer in the folder").ConfigureAwait(true);
        panel.Close();
    });

    // the layer dragged onto the row near its top or bottom edge and let go
    private static async Task Drop(Window panel, string layer, Func<LayerTreeRow> onto, bool fromBottom = false)
    {
        await Ui.Until(() => Item(panel, onto()) is { Bounds.Height: > 0 }, "the row on screen").ConfigureAwait(true);
        var item = Item(panel, onto())!;
        var at = item.TranslatePoint(new Point(item.Bounds.Width / 2, fromBottom ? item.Bounds.Height - 4 : 4), panel)!.Value;
        using var data = new DataTransfer();
        data.Add(DataTransferItem.Create(DataFormat.CreateStringApplicationFormat("PatchStudio.Layer"), layer));
        foreach (var type in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop })
        {
            panel.DragDrop(at, type, data, DragDropEffects.Move);
        }
    }

    private static FolderRow? Folder(LayersViewModel layers) =>
        layers.Sections.Single(s => s.Target == EspWriter.Id).Children.OfType<FolderRow>().SingleOrDefault();

    private static InstalledRow? LoadOrder(LayersViewModel layers) =>
        layers.Sections.Single(s => s.Target == EspWriter.Id).Children.OfType<InstalledRow>().SingleOrDefault(r => r.Name == Strings.LayersLoadOrder);

    private static TreeViewItem? Item(Window panel, LayerTreeRow? row) =>
        row is null ? null : panel.GetVisualDescendants().OfType<TreeViewItem>().FirstOrDefault(i => ReferenceEquals(i.DataContext, row));

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game)
    {
        var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Layers.Sections.Count > 0, "the project and its layers").ConfigureAwait(true);
        return project;
    }

    // each section's layers as "section: layer", the active one marked
    private static IReadOnlyList<string> Shown(LayersViewModel layers) =>
        [.. layers.Sections.SelectMany(s => s.Children.OfType<LayerRow>().Select(l => $"{s.Name}: {l.Name}{(l.IsActive ? "*" : "")}"))];

    private static LayerRow Row(LayersViewModel layers, string target) => layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().First(l => l.Target == target);

    private static List<LayerRow> Plugin(LayersViewModel layers) => [.. layers.Sections.Single(s => s.Target == EspWriter.Id).Children.OfType<LayerRow>()];
}
