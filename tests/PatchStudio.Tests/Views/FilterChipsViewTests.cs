// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>The chips over the record list: what they say, the editor each opens, and the one line they keep to.</summary>
public sealed class FilterChipsViewTests
{
    private static readonly string[] Marks = ["Mark01", "Mark02", "Mark03"];

    [Fact]
    public Task AChipsEditorTakesItsValuesAnyAllOrNoneOfThemAndKeepsTheLast() => Headless.Run(async () =>
    {
        using var game = Marked();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, view) = await Shown(project, 1400).ConfigureAwait(true);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Keyword, "Mark02").ConfigureAwait(true), FacetState.Include);
        await Chips.Shows(project, "those with the keyword", "Armor 1", "Armor 2").ConfigureAwait(true);
        var edit = Edit(view, 0);
        await Ui.Until(() => edit.IsEffectivelyVisible, "the arrow").ConfigureAwait(true);
        var editor = Open(edit);
        var values = (ChipEditor)editor.DataContext!;
        await Ui.Until(() => Labels(values).Count == 3, "every keyword").ConfigureAwait(true);

        // the value taken first, then the most held
        Labels(values).ShouldBe(["Mark02", "Mark01", "Mark03"]);
        var taken = await Box(editor, "Mark02").ConfigureAwait(true);
        (taken.IsChecked, taken.IsEnabled).ShouldBe((true, false));
        values.Rows.Cast<ChipValue>().First().Tip.ShouldBe(Strings.ChipLastValue);

        Click(await Box(editor, "Mark03").ConfigureAwait(true));
        var chip = records.Filters.Chips.ShouldHaveSingleItem();
        (chip.Text, chip.ShortText).ShouldBe(("Has Keyword: Mark02 or Mark03", "Has Keyword: Mark02 +1"));
        await Ui.Until(() => Equals(Flip(view, 0).Content, chip.ShortText) && taken.IsEnabled, "the chip short, its first value free to go").ConfigureAwait(true);
        ((string)ToolTip.GetTip(Flip(view, 0))!).ShouldStartWith(chip.Text);
        // nothing moved
        Labels(values).ShouldBe(["Mark02", "Mark01", "Mark03"]);

        editor.FindControl<RadioButton>("All")!.IsChecked = true;
        await Chips.Shows(project, "those with both", "Armor 1").ConfigureAwait(true);
        editor.FindControl<RadioButton>("Without")!.IsChecked = true;
        await Chips.Shows(project, "those with neither", "Armor 3").ConfigureAwait(true);
        // the chip clicked turns the editor's choice too
        Flip(view, 0).Command!.Execute(null);
        await Ui.Until(() => editor.FindControl<RadioButton>("All")!.IsChecked == true, "all of them again").ConfigureAwait(true);
        editor.FindControl<RadioButton>("With")!.IsChecked = true;
        await Chips.Shows(project, "those with either", "Armor 1", "Armor 2").ConfigureAwait(true);

        Click(taken);
        await Chips.Shows(project, "those with the one left", "Armor 1").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Has Keyword: Mark03");
        editor.FindControl<TextBox>("ValueSearch")!.Text = "mark01";
        await Ui.Until(() => Labels(values).SequenceEqual(["Mark01"]), "the value searched for").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task AValueTickedInOneChipLeavesTheOtherOfItsKind() => Headless.Run(async () =>
    {
        using var game = Marked();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, view) = await Shown(project, 1400).ConfigureAwait(true);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Keyword, "Mark01").ConfigureAwait(true), FacetState.Include);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Keyword, "Mark03").ConfigureAwait(true), FacetState.Exclude);
        await Chips.Shows(project, "those with one and not the other", "Armor 2", "Armor 3").ConfigureAwait(true);
        var editor = Open(Edit(view, 0));

        Click(await Box(editor, "Mark03").ConfigureAwait(true));

        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Has Keyword: Mark01 or Mark03");
        window.Close();
    });

    [Fact]
    public Task ChipsWithNothingToChooseFromHaveNoArrow() => Headless.Run(async () =>
    {
        using var game = Marked();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, view) = await Shown(project, 1400).ConfigureAwait(true);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Named, "").ConfigureAwait(true), FacetState.Include);
        records.Filters.NarrowToSameMeshes([records.Rows[0]]);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Plugin, "Armory.esp").ConfigureAwait(true), FacetState.Include);
        await Ui.Until(() => Shows(view).Count() == 3, "the chips").ConfigureAwait(true);

        Shows(view).Select((_, i) => Edit(view, i).IsVisible).ShouldBe([false, false, true]);
        window.Close();
    });

    [Fact]
    public Task AValueASavedFilterNamesThatNoRecordHasCanBeTakenOff() => Headless.Run(async () =>
    {
        using var game = Marked();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, view) = await Shown(project, 1400).ConfigureAwait(true);
        var plugin = await Chips.Offered(records, FilterKinds.Plugin, "Armory.esp").ConfigureAwait(true);
        records.Filters.Apply(new SavedFilter("Saved", [new SavedChip(FilterKinds.Plugin.Id, false, [plugin.ToSaved(), new SavedValue("Gone.esp", "Gone.esp")], false)], false, false));
        await Ui.Until(() => records.Filters.Chips.Single().Missing is not null, "the plugin missed").ConfigureAwait(true);
        var editor = Open(Edit(view, 0));

        Click(await Box(editor, "Gone.esp").ConfigureAwait(true));

        var chip = records.Filters.Chips.ShouldHaveSingleItem();
        (chip.Text, chip.Missing).ShouldBe(("Defined in: Armory.esp", null));
        window.Close();
    });

    [Fact]
    public Task ChipsKeepToOneLineAndTheRestShowOnAsk() => Headless.Run(async () =>
    {
        using var game = Marked();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, view) = await Shown(project, 1400).ConfigureAwait(true);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Keyword, "Mark01").ConfigureAwait(true), FacetState.Include);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Plugin, "Armory.esp").ConfigureAwait(true), FacetState.Include);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Named, "").ConfigureAwait(true), FacetState.Include);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Playable, "").ConfigureAwait(true), FacetState.Include);
        var chips = Strip(view);
        await Ui.Until(() => Shows(view).Count() == 4, "the chips").ConfigureAwait(true);
        chips.More.IsVisible.ShouldBeFalse();
        var height = chips.Bounds.Height;

        window.Width = 420;
        await Ui.Until(() => chips.More.IsVisible, "some chips out of room").ConfigureAwait(true);
        chips.Bounds.Height.ShouldBe(height);
        var hidden = chips.Hidden.Count;
        hidden.ShouldBeInRange(1, 3);
        chips.More.Content.ShouldBe(Formats.Format(Formats.ChipsMore, hidden));
        // those that show are the first and stay clear of the button
        chips.Hidden.ShouldBe(records.Filters.Chips.TakeLast(hidden));
        var last = Shows(view).ElementAt(3 - hidden);
        last.TranslatePoint(new(last.Bounds.Width, 0), chips)!.Value.X.ShouldBeLessThanOrEqualTo(chips.More.Bounds.X);

        chips.More.Flyout!.ShowAt(chips.More);
        await Ui.Until(() => chips.HiddenChips.GetVisualDescendants().OfType<Chip>().Count() == hidden, "the rest of the chips").ConfigureAwait(true);
        chips.HiddenChips.GetVisualDescendants().OfType<Chip>().Last().RemoveCommand!.Execute(null);
        await Ui.Until(() => records.Filters.Chips.Count == 3 && chips.Hidden.Count == hidden - 1, "one removed from there").ConfigureAwait(true);

        window.Width = 1400;
        await Ui.Until(() => !chips.More.IsVisible && chips.Hidden.Count == 0, "room for all again").ConfigureAwait(true);
        chips.More.Flyout.IsOpen.ShouldBeFalse();
        window.Close();
    });

    // Mark01 on three armors, Mark02 on two, Mark03 on one
    private static SkyrimMo2 Marked()
    {
        var game = new SkyrimMo2(Marks);
        var armory = game.Mod("Armory");
        for (var i = 1; i <= 3; i++)
        {
            var armor = armory.Armors.AddNew($"Armor{i}");
            armor.Name = $"Armor {i}";
            armor.Keywords = [.. Marks.Take(4 - i).Select(n => game.Keyword(n).ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>())];
        }
        return game;
    }

    private static async Task<(RecordListViewModel Records, Window Window, RecordListView View)> Shown(ProjectViewModel project, double width)
    {
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var view = new RecordListView { DataContext = project.Records };
        var window = new Window { Width = width, Height = 700, Content = view };
        window.Show();
        return (project.Records!, window, view);
    }

    private static FilterChipsView Strip(RecordListView view) => view.FindControl<FilterChipsView>("Chips")!;

    private static IEnumerable<Chip> Shows(RecordListView view) => Strip(view).FilterChips.GetVisualDescendants().OfType<Chip>();

    private static Button Edit(RecordListView view, int chip) => Named(view, chip, "Edit");

    private static Button Flip(RecordListView view, int chip) => Named(view, chip, "Flip");

    private static Button Named(RecordListView view, int chip, string name)
    {
        view.UpdateLayout();
        return Shows(view).ElementAt(chip).GetVisualDescendants().OfType<Button>().Single(b => b.Name == name);
    }

    private static ChipEditorView Open(Button edit)
    {
        var flyout = (Flyout)edit.Flyout!;
        flyout.ShowAt(edit);
        return (ChipEditorView)flyout.Content!;
    }

    private static List<string> Labels(ChipEditor editor) => [.. editor.Rows.OfType<ChipValue>().Select(v => v.Label)];

    private static async Task<CheckBox> Box(ChipEditorView editor, string label)
    {
        CheckBox? Find() => editor.GetVisualDescendants().OfType<CheckBox>().FirstOrDefault(b => b.DataContext is ChipValue v && v.Label == label);
        await Ui.Until(() => Find() is not null, $"{label} shown").ConfigureAwait(true);
        return Find()!;
    }

    // a click as a screen reader makes it
    private static void Click(ToggleButton box) => ((IToggleProvider)ControlAutomationPeer.CreatePeerForElement(box)).Toggle();
}
