// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.BodySlide;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.BodySlide;

/// <summary>The main window while a BodySlide layer is active: the modlist's outfits, and what the layer has built of them.</summary>
public sealed class OutfitWorkspaceTests
{
    private static readonly OutfitId Earlier = new("earlier.osp", "Dress");
    private static readonly OutfitId Later = new("later.osp", "Dress");

    [Fact]
    public Task ChangesApplyAtOnceAddUpAndAreUndoneOneByOne() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        var (list, editor) = await Added(project).ConfigureAwait(true);
        list.Rows.Select(r => (r.Name, r.Groups)).ShouldBe([("Boots", Punctuation.List("All", "Shoes")), ("Dress", "All"), ("Dress", "All")]);
        editor.Problems.ShouldBeEmpty();

        // made before the first is applied
        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        editor.Preset = editor.Presets.Single(p => p.Label == "Slim");
        editor.Morphs = true;
        await Ui.Until(() => editor.Morphs, "the changes").ConfigureAwait(true);

        var choices = Choices(project);
        (choices.Groups.Single(), choices.Preset!.Name, choices.Morphs).ShouldBe(("All", "Slim", true));
        editor.Summary.ShouldBe(Formats.Format(Formats.BodySlideSummary, 1));
        list.Rows.Select(r => (r.InLayer, r.IsTied)).ShouldBe([(true, false), (true, true), (true, true)]);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        (editor.Morphs, editor.Preset?.Label).ShouldBe((false, "Slim"));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        editor.Preset.ShouldBeNull();
        editor.Problems.ShouldBe([Strings.BodySlideNoPreset]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        editor.Groups.ShouldAllBe(g => !g.IsChosen);
        list.Rows.ShouldAllBe(r => !r.InLayer && !r.IsTied);
    });

    [Fact]
    public Task OutfitsAreFoundByNameGroupPresetLayerAndConflict() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        var (list, editor) = await Added(project).ConfigureAwait(true);
        FacetSection Section(FilterKind kind) => list.Filters.Flyout.Sections.Single(s => s.Kind == kind);
        FilterOffer Offer(FilterKind kind, string name)
        {
            Chips.Choose(list.Filters, kind);
            return Section(kind).Values.Single(v => v.Offer.Name == name).Offer;
        }
        IEnumerable<string> Files() => list.Rows.Select(r => r.File).Order(StringComparer.Ordinal);

        var wide = Offer(OutfitFilterKinds.Preset, "Wide");
        (list.Filters.CountOf(wide).Left, list.Filters.CountOf(Offer(OutfitFilterKinds.Preset, "Slim")).Left).ShouldBe((1, 3));
        list.Filters.Set(wide, FacetState.Include);
        Files().ShouldBe(["boots.osp"]);
        list.Filters.CountOf(Offer(OutfitFilterKinds.Group, "All")).Left.ShouldBe(1);
        list.Filters.Set(wide, FacetState.Exclude);
        Files().ShouldBe(["earlier.osp", "later.osp"]);
        list.Filters.Chips.Single().Text.ShouldBe($"{Strings.OutfitNotSupports}: Wide");
        list.Filters.Set(wide, FacetState.Off);

        list.Filters.Set(Offer(OutfitFilterKinds.Group, "Shoes"), FacetState.Exclude);
        Files().ShouldBe(["earlier.osp", "later.osp"]);
        await list.Filters.ClearAll.Execute().ToTask().ConfigureAwait(true);
        Section(OutfitFilterKinds.Tied).HasValues.ShouldBeFalse();
        Chips.Choose(list.Filters, OutfitFilterKinds.Tied);
        list.Filters.Flyout.Rows.Cast<FacetValue>().Select(v => (v.Label, v.IsEmpty)).ShouldBe([(Strings.OutfitInLayer, true), (Strings.OutfitTied, true)]);
        list.Filters.Flyout.Entries.Select(e => (e.Title, e.IsEmpty)).ShouldBe([(Strings.FacetStatus, true), (Strings.BodySlideGroups, false), (Strings.OutfitPresets, false)]);

        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        await Ui.Until(() => editor.HasConflicts, "the conflict").ConfigureAwait(true);
        list.Filters.Set(Offer(OutfitFilterKinds.Tied, ""), FacetState.Include);
        Files().ShouldBe(["earlier.osp", "later.osp"]);
        // the filter follows the layer
        await editor.SettleTies.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Rows.Count == 0, "the conflict settled").ConfigureAwait(true);
        await list.Filters.ClearAll.Execute().ToTask().ConfigureAwait(true);
        list.Filters.Set(Offer(OutfitFilterKinds.InLayer, ""), FacetState.Include);
        Files().ShouldBe(["boots.osp", "later.osp"]);
        await list.Filters.ClearAll.Execute().ToTask().ConfigureAwait(true);

        list.Search = "EARL";
        await Ui.Until(() => list.Rows.Count == 1, "the search").ConfigureAwait(true);
        Files().ShouldBe(["earlier.osp"]);
        list.Summary.ShouldBe(Formats.Format(Formats.OutfitsSummary, 1));
    });

    [Fact]
    public Task SelectedOutfitsWinTheConflictsTheyAreInAndLeaveWithTheirGroup() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        var (list, editor) = await Added(project).ConfigureAwait(true);
        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        await Ui.Until(() => editor.HasConflicts, "the conflict").ConfigureAwait(true);
        OutfitRow Row(OutfitId id) => list.Rows.Single(r => r.Outfit.Id == id);

        list.SelectedRows = [Row(Earlier), Row(Later)];
        list.CanPick(null).ShouldBeFalse();
        list.SelectedRows = [list.Rows[0], Row(Earlier)];
        list.CanPick(null).ShouldBeTrue();
        await list.PickInConflicts.Execute(null).ToTask().ConfigureAwait(true);
        await Ui.Until(() => !editor.HasConflicts, "the conflict settled").ConfigureAwait(true);
        Choices(project).Outfits.ShouldBe([Earlier]);
        (Row(Earlier).InLayer, Row(Later).InLayer).ShouldBe((true, false));
        list.CanPick(null).ShouldBeFalse();

        // a row outside the selection is acted on alone
        await list.PickInConflicts.Execute(Row(Later)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Row(Later).InLayer, "the other picked").ConfigureAwait(true);
        Choices(project).Outfits.ShouldBe([Later]);

        editor.Groups.Single(g => g.Name == "All").IsChosen = false;
        await Ui.Until(() => Choices(project).Groups.Count == 0, "the group left out").ConfigureAwait(true);
        Choices(project).Outfits.ShouldBeEmpty();
    });

    [Fact]
    public Task TheGroupsShownNarrowToThePresetsAndAreChosenOrLeftInOneStep() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        var (_, editor) = await Added(project).ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 900, Content = new ProjectView { DataContext = project } };
        window.Show();
        T? Find<T>(string name)
            where T : Control => window.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);
        string[] Listed() => [.. Find<ListBox>("Groups")!.GetVisualDescendants().OfType<CheckBox>().Select(c => (string)c.Content!)];
        void Press(string button) => Find<Button>(button)!.Command!.Execute(null);
        await Ui.Until(() => Find<ListBox>("Groups") is not null && Listed().Length == 2, "the groups").ConfigureAwait(true);
        var only = Find<CheckBox>("OnlySupported")!;
        only.IsEffectivelyEnabled.ShouldBeFalse();

        editor.Preset = editor.Presets.Single(p => p.Label == "Wide");
        await Ui.Until(() => only.IsEffectivelyEnabled, "the preset").ConfigureAwait(true);
        Listed().ShouldBe(["All", "Shoes"]);
        only.IsChecked = true;
        await Ui.Until(() => Listed() is ["Shoes"], "the groups of Wide").ConfigureAwait(true);
        Press("ChooseShown");
        await Ui.Until(() => Choices(project).Groups.SetEquals(["Shoes"]), "the groups shown chosen").ConfigureAwait(true);

        // the narrowing follows the preset
        editor.Preset = editor.Presets.Single(p => p.Label == "Slim");
        await Ui.Until(() => Listed() is ["All"], "the groups of Slim").ConfigureAwait(true);
        Press("LeaveShown");
        only.IsChecked = false;
        await Ui.Until(() => Listed().Length == 2, "every group").ConfigureAwait(true);
        Choices(project).Groups.ShouldBe(["Shoes"]);

        Press("LeaveShown");
        await Ui.Until(() => Choices(project).Groups.Count == 0, "no group").ConfigureAwait(true);
        Press("ChooseShown");
        await Ui.Until(() => Choices(project).Groups.Count == 2, "every group chosen").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        Choices(project).Groups.ShouldBeEmpty();

        editor.GroupSearch = "sho";
        Press("ChooseShown");
        await Ui.Until(() => Choices(project).Groups.SetEquals(["Shoes"]), "only the group found chosen").ConfigureAwait(true);
        errors.Logged.Where(e => !e.Contains("DockCapability", StringComparison.Ordinal)).Distinct().ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task AShiftClickGivesTheGroupsListedUpToItItsNewChoiceInOneStep() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        var groups = string.Concat("ABCDEF".Select(g => $"""<Group name="{g}{(g == 'C' ? "" : " x")}"><Member name="Boots"/></Group>"""));
        game.Files("Earlier", "CalienteTools/BodySlide/SliderGroups/g.xml", $"<SliderGroups>{groups}</SliderGroups>");
        using var project = ProjectSetup.Open(game.Write());
        var (_, editor) = await Added(project).ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 900, Content = new ProjectView { DataContext = project } };
        window.Show();
        CheckBox? Box(string name) => window.GetVisualDescendants().OfType<LayerOutfitsView>().SingleOrDefault()?.GetVisualDescendants().OfType<CheckBox>().FirstOrDefault(c => Equals(c.Content, name));
        async Task Click(string name, RawInputModifiers keys, params string[] chosen)
        {
            await Ui.Until(() => Box(name) is not null && !project.Busy!.Working, "the group").ConfigureAwait(true);
            var at = Box(name)!.TranslatePoint(new Point(10, 10), window)!.Value;
            window.MouseDown(at, MouseButton.Left, keys);
            window.MouseUp(at, MouseButton.Left, keys);
            await Ui.Until(() => Choices(project).Groups.SetEquals(chosen), $"{keys} {name}", () => string.Join(", ", Choices(project).Groups)).ConfigureAwait(true);
            foreach (var row in editor.Groups)
            {
                Box(row.Name)!.IsChecked.ShouldBe(chosen.Contains(row.Name), row.Name);
            }
        }

        await Click("B x", RawInputModifiers.Shift, "B x").ConfigureAwait(true);
        await Click("E x", RawInputModifiers.Shift, "B x", "C", "D x", "E x").ConfigureAwait(true);
        await Click("D x", RawInputModifiers.Shift, "B x", "C").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        Choices(project).Groups.Count.ShouldBe(4);
        await Click("F x", RawInputModifiers.None, "B x", "C", "D x", "E x", "F x").ConfigureAwait(true);
        await Click("F x", RawInputModifiers.None, "B x", "C", "D x", "E x").ConfigureAwait(true);

        // one the search hides stays as it is
        editor.GroupSearch = "x";
        await Click("A x", RawInputModifiers.None, "A x", "B x", "C", "D x", "E x").ConfigureAwait(true);
        await Click("E x", RawInputModifiers.Shift, "C").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task APickedConflictStaysToBeChangedAndItsOutfitIsSelectedAndShownInThePreset() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        var (list, editor) = await Added(project).ConfigureAwait(true);
        (editor.HasShared, editor.AllSettled).ShouldBe((false, false));
        editor.Preset = editor.Presets.Single(p => p.Label == "Slim");
        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        await Ui.Until(() => editor.HasConflicts, "the conflict").ConfigureAwait(true);
        var row = editor.Conflicts.ShouldHaveSingleItem();
        row.Picked.ShouldBeNull();
        await editor.Find.Execute(row).ToTask().ConfigureAwait(true);
        list.SelectedRows.Select(r => r.File).ShouldBe(["earlier.osp", "later.osp"], ignoreOrder: true);

        foreach (var pick in new[] { Earlier, Later, Earlier })
        {
            row.Picked = row.Outfits.Single(o => o.Id == pick);
            await Ui.Until(() => Choices(project).Outfits.SetEquals([pick]) && row.Picked?.Id == pick, "the pick").ConfigureAwait(true);
            editor.Conflicts.ShouldHaveSingleItem().ShouldBeSameAs(row);
            (editor.HasConflicts, editor.AllSettled, editor.ConflictsTitle).ShouldBe((false, true, Strings.BodySlideConflicts));
            (list.Selected!.Outfit.Id, list.SelectedRows.Count).ShouldBe((pick, 1));
            project.Workspaces!.Current.Focused!.Look.ShouldNotBeNull();
        }
        // the one it was picked over is shown as it would be built
        list.Selected = list.Rows.Single(r => r.File == "later.osp");
        list.Selected.InLayer.ShouldBeFalse();
        project.Workspaces!.Current.Focused!.Look.ShouldBeOfType<ViewModels.Workspaces.OutfitLook>().Settings.Preset.ShouldBe(Choices(project).Preset);
        await editor.Find.Execute(row).ToTask().ConfigureAwait(true);
        list.Selected.Outfit.Id.ShouldBe(Earlier);

        editor.OnlyUnsettled = true;
        editor.Conflicts.ShouldBeEmpty();
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        row.Picked!.Id.ShouldBe(Later);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        editor.Conflicts.ShouldBe([row]);
        editor.HasConflicts.ShouldBeTrue();
    });

    [Fact]
    public Task ManyConflictsAreResolvedByBodyAndPhysicsInOneStepAndTheRestLeft() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = BodySlideGame.Make();
        static string Sets(params (string Name, string Output)[] sets) => $"""<SliderSetInfo version="1">{string.Concat(sets.Select(s =>
            $"""<SliderSet name="{s.Name}"><DataFolder>S</DataFolder><SourceFile>s.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>{s.Output}</OutputFile><Shape target="S">S</Shape></SliderSet>"""))}</SliderSetInfo>""";
        game.Files("Earlier", "CalienteTools/BodySlide/SliderSets/one.osp", Sets(("3BA Hat", "hat"), ("3BA Hat (Physics)", "hat"), ("3BA Gloves", "gloves"), ("HIMBO Shirt", "shirt"), ("HIMBO Shirt 2", "shirt")));
        game.Files("Later", "CalienteTools/BodySlide/SliderSets/two.osp", Sets(("CBBE Hat", "hat"), ("CBBE Gloves", "gloves")));
        using var project = ProjectSetup.Open(game.Write());
        var (_, editor) = await Added(project).ConfigureAwait(true);
        var window = new Window { Width = 400, Height = 300, Content = new TieRuleView { DataContext = editor.Rule } };
        window.Show();
        foreach (var body in editor.Bodies)
        {
            body.IsChosen = true;
        }
        await Ui.Until(() => editor.Conflicts.Count == 3, "the conflicts").ConfigureAwait(true);
        var rule = editor.Rule;
        rule.Bodies.Select(b => b.Label).ShouldBe([Strings.BodySlideAny, "3BA", "CBBE", "HIMBO"]);
        rule.Summary.ShouldBe(Formats.Format(Formats.BodySlideResolves, 2, 3));

        rule.Body = rule.Bodies.Single(b => b.Body == BodyType.ThreeBA);
        rule.Summary.ShouldBe(Formats.Format(Formats.BodySlideResolves, 1, 3));
        rule.Physics = rule.PhysicsOptions.Single(p => p.Physics == true);
        rule.Summary.ShouldBe(Formats.Format(Formats.BodySlideResolves, 2, 3));
        await rule.Resolve.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => editor.Conflicts.Count(r => r.Picked is null) == 1, "the conflicts resolved").ConfigureAwait(true);
        Choices(project).Outfits.Select(o => o.Name).ShouldBe(["3BA Hat (Physics)", "3BA Gloves"], ignoreOrder: true);
        (rule.Body!.Body, rule.CanResolve, rule.Summary).ShouldBe((BodyType.ThreeBA, false, Formats.Format(Formats.BodySlideResolves, 0, 1)));

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => editor.Conflicts.All(r => r.Picked is null), "the picks undone").ConfigureAwait(true);
        rule.CanResolve.ShouldBeTrue();
        errors.Logged.Where(e => !e.Contains("DockCapability", StringComparison.Ordinal)).Distinct().ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task ScrollingThroughConflictsPicksNothingAndShowsEachPick() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = BodySlideGame.Make();
        static string Sets(string kind) => $"""<SliderSetInfo version="1">{string.Concat(Enumerable.Range(0, 60).Select(i =>
            $"""<SliderSet name="{kind} {i:00}"><DataFolder>S</DataFolder><SourceFile>s.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>many{i:00}</OutputFile><Shape target="S">S</Shape></SliderSet>"""))}</SliderSetInfo>""";
        game.Files("Earlier", "CalienteTools/BodySlide/SliderSets/one.osp", Sets("One"));
        game.Files("Later", "CalienteTools/BodySlide/SliderSets/two.osp", Sets("Two"));
        game.Files("Later", "CalienteTools/BodySlide/SliderGroups/many.xml",
            $"""<SliderGroups><Group name="Many">{string.Concat(Enumerable.Range(0, 60).Select(i => $"""<Member name="One {i:00}"/><Member name="Two {i:00}"/>"""))}</Group></SliderGroups>""");
        using var project = ProjectSetup.Open(game.Write());
        var (list, editor) = await Added(project).ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 700, Content = new ProjectView { DataContext = project } };
        window.Show();
        T? Find<T>(string name)
            where T : Control => window.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);
        await Ui.Until(() => Find<TabControl>("Tabs") is not null, "the view").ConfigureAwait(true);
        editor.Groups.Single(g => g.Name == "Many").IsChosen = true;
        await Ui.Until(() => editor.Conflicts.Count == 60, "the conflicts").ConfigureAwait(true);
        // every third left unsettled
        foreach (var row in editor.Conflicts.Where((_, i) => i % 3 != 0))
        {
            row.Picked = row.Outfits[editor.Conflicts.ToList().IndexOf(row) % 2];
        }
        await Ui.Until(() => Choices(project).Outfits.Count == 40, "the picks").ConfigureAwait(true);
        list.Selected = null;
        var before = Choices(project);
        Find<TabControl>("Tabs")!.SelectedIndex = 1;
        List<ComboBox> Boxes() => [.. Find<ListBox>("Conflicts")!.GetVisualDescendants().OfType<ComboBox>().Where(b => b.IsEffectivelyVisible && b.DataContext is TieRow)];
        await Ui.Until(() => Find<ListBox>("Conflicts") is not null && Boxes().Count > 0, "the conflicts listed").ConfigureAwait(true);
        var seen = new HashSet<TieRow>();
        foreach (var at in Enumerable.Range(0, 60).Concat(Enumerable.Range(0, 60).Reverse()))
        {
            Find<ListBox>("Conflicts")!.ScrollIntoView(at);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            foreach (var box in Boxes())
            {
                var row = (TieRow)box.DataContext!;
                box.SelectedItem.ShouldBe(row.Picked, row.Output);
                seen.Add(row);
            }
        }
        seen.Count.ShouldBe(60);
        Choices(project).ShouldBe(before);
        list.Selected.ShouldBeNull();

        var shown = Boxes().Select(b => (TieRow)b.DataContext!).First(r => r.Picked is not null);
        var button = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Find" && b.DataContext == shown);
        button.Command!.Execute(button.CommandParameter);
        await Ui.Until(() => Equals((Find<DataGrid>("Outfits")!.SelectedItem as OutfitRow)?.Outfit, shown.Picked), "the outfit selected").ConfigureAwait(true);
        errors.Logged.Where(e => !e.Contains("DockCapability", StringComparison.Ordinal)).Distinct().ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task BodyTypesAreChosenApartFromTheGroupsAndHaveOutfitsNoGroupHas() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        string[] names = ["CBBE Hat", "CBBE Gloves", "HIMBO Shirt"];
        game.Files("Later", "CalienteTools/BodySlide/SliderSets/more.osp", $"""<SliderSetInfo version="1">{string.Concat(names.Select(n =>
            $"""<SliderSet name="{n}"><DataFolder>S</DataFolder><SourceFile>s.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>{n}</OutputFile><Shape target="S">S</Shape></SliderSet>"""))}</SliderSetInfo>""");
        using var project = ProjectSetup.Open(game.Write());
        var (list, editor) = await Added(project).ConfigureAwait(true);
        editor.Bodies.Select(b => (b.Name, b.Count, b.IsChosen)).ShouldBe([("CBBE", 2, false), ("HIMBO", 1, false)]);
        var cbbe = editor.Bodies[0];

        cbbe.IsChosen = true;
        await Ui.Until(() => cbbe.IsChosen && list.Rows.Count(r => r.InLayer) == 2, "the body type chosen").ConfigureAwait(true);
        Choices(project).Bodies.ShouldBe([BodyType.Cbbe]);
        Choices(project).Groups.ShouldBeEmpty();
        editor.Bodies[0].ShouldBeSameAs(cbbe);
        list.Rows.Where(r => r.InLayer).Select(r => r.Outfit.Id.Name).ShouldBe(["CBBE Hat", "CBBE Gloves"], ignoreOrder: true);
        await editor.LeaveShown.Execute().ToTask().ConfigureAwait(true);
        cbbe.IsChosen.ShouldBeTrue();

        list.Selected = list.Rows.Single(r => r.Outfit.Id.Name == "HIMBO Shirt");
        (await project.Workspaces!.Current.Focused!.PreviewAsync().ConfigureAwait(true)).Shown.Single().Rows.ShouldContain(r => r.Label == Strings.OutfitBody && r.Value == "HIMBO");
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !cbbe.IsChosen, "the choice undone").ConfigureAwait(true);
    });

    [Fact]
    public Task EachLayerShowsItsOwnChoicesAndARecordLayerTheRecords() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        var (list, editor) = await Added(project).ConfigureAwait(true);
        var first = project.Session!.ActiveLayer;
        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        await Ui.Until(() => editor.HasConflicts, "the first layer's group").ConfigureAwait(true);

        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);
        project.Session!.ActiveLayer.ShouldNotBe(first);
        editor.HasConflicts.ShouldBeFalse();
        editor.Groups.ShouldAllBe(g => !g.IsChosen);
        editor.Groups.Single(g => g.Name == "Shoes").IsChosen = true;
        await Ui.Until(() => list.Rows.Count(r => r.InLayer) == 1, "the second layer's group").ConfigureAwait(true);

        await project.ActivateAsync(first!).ConfigureAwait(true);
        editor.Groups.Where(g => g.IsChosen).Select(g => g.Name).ShouldBe(["All"]);
        list.Rows.Count(r => r.InLayer).ShouldBe(3);

        await project.ActivateAsync(project.Session!.Project.Layers.First(l => l.Settings is not OutfitChoices).Id).ConfigureAwait(true);
        project.Workspaces!.Current.List.ShouldBeSameAs(project.Records);
    });

    [Fact]
    public Task TheSidePanelsShowTheOutfitInFocus() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        File.Copy(Path.Combine(AppContext.BaseDirectory, "assets/skyrimse/outfits/guard/cuirassf_1.nif"), game.Tree.Path("MO2/mods/Earlier/CalienteTools/BodySlide/ShapeData/S/s.nif"), overwrite: true);
        using var project = ProjectSetup.Open(game.Write());
        var (list, _) = await Added(project).ConfigureAwait(true);
        (project.Inspector!.IsShown, project.Previews!.IsShown) = (true, true);

        list.Selected = list.Rows.Single(r => r.Name == "Boots");

        await Ui.Until(() => project.Previews.Previews.Count == 1, "the outfit's card", () => $"{project.Previews.Message}").ConfigureAwait(true);
        project.Previews.Message.ShouldBeNull();
        await Ui.Until(() => project.Inspector.Empty == Strings.InspectorNoRecord, "no fields").ConfigureAwait(true);
        project.Inspector.Title.ShouldBe("Boots  boots.osp");
        var subject = project.Workspaces!.Current.Focused!;
        var card = (await subject.PreviewAsync().ConfigureAwait(true)).Shown.Single();
        card.Rows.Select(r => (r.Label, r.Value)).ShouldContain((Strings.BodySlideZaps, "Laces"));
        card.Rows.Select(r => (r.Label, r.Value)).ShouldContain((Strings.OutfitPresets, Punctuation.List("Slim", "Wide")));
        var model = (await subject.ModelsAsync().ConfigureAwait(true)).Single();
        model.Error.ShouldBeNull();
        model.Shapes.ShouldNotBeEmpty();
        (await subject.MeshesAsync().ConfigureAwait(true)).Single().Path.ShouldBe(model.File.Path);
        subject.In(project.Session!)!.Key.ShouldBe(subject.Key);
    });

    [Fact]
    public Task AReadOnlyProjectShowsItsLayerAndChangesNothing() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        var modlist = game.Write();
        var layer = new RulesLayer("outfits", "Outfits", Core.Export.EspWriter.Id) { Settings = OutfitChoices.None with { Groups = new HashSet<string> { "All" } } };
        var plain = Project.New("Test", ModlistIdentity.Of(modlist, modlist.Source.ReadGame()!.Value, "Test"));
        using var project = ProjectSetup.Open(modlist, readOnly: true, project: LayerOperations.Add(plain, layer, plain.Layers[0].Id));
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.ActivateAsync("outfits").ConfigureAwait(true);
        var editor = project.Workspaces!.Current.Editor.ShouldBeOfType<LayerOutfitsViewModel>();
        await Ui.Until(() => editor.HasConflicts, "the layer shown").ConfigureAwait(true);

        editor.CanChange.ShouldBeFalse();
        var list = (OutfitListViewModel)project.Workspaces.Current.List;
        list.CanPick(list.Rows.First(r => r.IsTied)).ShouldBeFalse();
    });

    [Fact]
    public Task TheViewsShowTheLayerSelectSeveralOutfitsAndStepThroughThem() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        var (list, editor) = await Added(project).ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 900, Content = new ProjectView { DataContext = project } };
        window.Show();
        T? Find<T>(string name)
            where T : Control => window.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);
        bool Shown<T>(string items)
            where T : Control => Find<ItemsControl>(items)?.GetVisualDescendants().OfType<T>().Any() == true;
        await Ui.Until(() => Find<DataGrid>("Outfits") is not null && Shown<CheckBox>("Groups"), "the BodySlide view").ConfigureAwait(true);

        Find<ItemsControl>("Groups")!.GetVisualDescendants().OfType<CheckBox>().First(c => Equals(c.Content, "All")).IsChecked = true;
        await Ui.Until(() => editor.HasConflicts, "the group chosen").ConfigureAwait(true);
        var view = window.GetVisualDescendants().OfType<LayerOutfitsView>().Single();
        view.FindControl<TextBox>("GroupSearch")!.Text = "sho";
        editor.Groups.Select(g => g.Name).ShouldBe(["Shoes"]);

        var grid = Find<DataGrid>("Outfits")!;
        await Ui.Until(() => grid.GetVisualDescendants().OfType<TextBlock>().Count(t => t.Name == "Tied" && t.IsVisible) == 2, "the tied outfits marked").ConfigureAwait(true);
        grid.SelectedItem = list.Rows[1];
        grid.SelectedItems.Add(list.Rows[2]);
        list.SelectedRows.ShouldBe([list.Rows[1], list.Rows[2]], ignoreOrder: true);
        list.Selected = list.Rows[0];
        grid.SelectedItem.ShouldBeSameAs(list.Rows[0]);
        await list.SelectNext.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => ReferenceEquals(list.Selected, list.Rows[1]), "the step", () => $"{list.Rows.IndexOf(list.Selected!)}").ConfigureAwait(true);
        list.SelectedRows.ShouldBe([list.Rows[1]]);

        Find<TabControl>("Tabs")!.SelectedIndex = 1;
        await Ui.Until(() => Shown<ComboBox>("Conflicts"), "the conflict").ConfigureAwait(true);
        Find<ItemsControl>("Conflicts")!.GetVisualDescendants().OfType<ComboBox>().Single().SelectedIndex = 0;
        await Ui.Until(() => !editor.HasConflicts, "the conflict settled").ConfigureAwait(true);
        Choices(project).Outfits.Count.ShouldBe(1);
        errors.Logged.Where(e => !e.Contains("DockCapability", StringComparison.Ordinal)).Distinct().ShouldBeEmpty();
        window.Close();
    });

    private static OutfitChoices Choices(ProjectViewModel project) => (OutfitChoices)project.Session!.Project.Layers.Single(l => l.Settings is OutfitChoices).Settings!;

    // a new BodySlide layer, its outfits read
    private static async Task<(OutfitListViewModel List, LayerOutfitsViewModel Editor)> Added(ProjectViewModel project)
    {
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);
        var workspace = project.Workspaces!.Current;
        var editor = workspace.Editor.ShouldBeOfType<LayerOutfitsViewModel>();
        await Ui.Until(() => editor.CanChange, "the outfits read").ConfigureAwait(true);
        return ((OutfitListViewModel)workspace.List, editor);
    }
}
