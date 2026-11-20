// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class RecordListFilterTests
{
    private static readonly string[] SlotNames = ["32 Body", "33 Hands", "37 Feet", "Head"];

    [Fact]
    public Task PickingAnOfferAddsAChipThatClickingTurnsAroundAndTheCrossTakesOffAndChipsWrapWhenNarrow() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        game.Mod("Wardrobe").Armors.AddNew("Boots").Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var records = project.Records!;
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        var add = view.FindControl<SearchComboBox>("AddFilter")!;
        var chips = view.FindControl<ItemsControl>("FilterChips")!;
        window.Show();
        await Ui.Until(() => view.Bounds.Width > 0 && Chips.Offer(records, FilterKinds.Plugin, "Wardrobe.esp") is not null, "the list laid out with its offers").ConfigureAwait(true);
        chips.IsVisible.ShouldBeFalse();

        add.SelectedItem = Chips.Offer(records, FilterKinds.Plugin, "Wardrobe.esp");
        await Ui.Until(() => Chip(view) is not null, "the plugin chip shown").ConfigureAwait(true);
        await Ui.Until(() => add.SelectedItem is null, "Add Filter cleared for the next pick").ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Boots"]), "the chip to narrow the list").ConfigureAwait(true);
        var chip = Chip(view)!;
        var flip = chip.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Flip");
        flip.Content.ShouldBe("Base Plugin: Wardrobe.esp");
        chip.IsNegated.ShouldBeFalse();

        Press(flip);
        await Ui.Until(() => chip.IsNegated && Equals(flip.Content, "Not Base Plugin: Wardrobe.esp"), "the chip turned around").ConfigureAwait(true);
        chip.Classes.Contains(":negated").ShouldBeTrue();
        chip.GetVisualDescendants().OfType<Viewbox>().Single(v => v.Name == "PART_Negated").IsVisible.ShouldBeTrue();
        ToolTip.GetTip(flip).ShouldBe(Strings.ChipFlipToWith);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Cuirass"]), "the rest shown").ConfigureAwait(true);

        foreach (var name in SlotNames)
        {
            add.SelectedItem = Chips.Offer(records, FilterKinds.Uses, name);
        }
        window.Width = 480;
        await Ui.Until(() => chips.Bounds.Height > chip.Bounds.Height * 1.5, "the chips to wrap onto another line", () => $"{chips.Bounds.Height}").ConfigureAwait(true);
        chips.Bounds.Width.ShouldBeLessThanOrEqualTo(480);

        Press(chip.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_Remove"));
        records.Filters.Chips.Count.ShouldBe(4);
        records.Filters.Chips.ShouldAllBe(c => c.Kind == FilterKinds.Uses);
        window.Close();
    });

    [Fact]
    public Task NarrowingToTheSelectionsMeshesFromTheViewOptionsAddsAChipNamingItThatTheCrossTakesOff() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var records = project.Records!;
        ProjectSetup.Select(project, records.Rows.Single());
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        window.Show();
        var options = (MenuFlyout)view.FindControl<DropDownButton>("ViewOptions")!.Flyout!;
        var narrow = options.Items.OfType<MenuItem>().Single(i => Equals(i.Header, Strings.RecordsSameMeshes));

        narrow.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Ui.Until(() => Chip(view) is not null, "the same meshes chip shown").ConfigureAwait(true);
        var flip = Chip(view)!.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Flip");
        flip.Content.ShouldBe(Formats.Format(Formats.RecordsSameMeshesAs, "Cuirass"));
        flip.IsHitTestVisible.ShouldBeFalse();
        Chip(view)!.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Values").IsVisible.ShouldBeFalse();
        Press(Chip(view)!.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_Remove"));
        records.Filters.Chips.ShouldBeEmpty();
        await Ui.Until(() => Chip(view) is null, "the chip gone").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task TypingAKindAndValueIntoTheSearchAndPressingEnterAddsItsChipAndClearsTheSearch() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        game.Mod("Wardrobe").Armors.AddNew("Boots").Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var records = project.Records!;
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        var search = view.FindControl<TextBox>("Search")!;
        window.Show();
        await Ui.Until(() => Chips.Offer(records, FilterKinds.Plugin, "Wardrobe.esp") is not null, "the plugins offered").ConfigureAwait(true);

        search.Text = "-plugin:wardrobe";
        search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });

        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Not Base Plugin: Wardrobe.esp");
        await Ui.Until(() => string.IsNullOrEmpty(search.Text), "the search cleared").ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Cuirass"]), "the chip to narrow the list").ConfigureAwait(true);
        search.Text = "boots";
        search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        search.Text.ShouldBe("boots");
        records.Filters.Chips.Count.ShouldBe(1);
        window.Close();
    });

    // what a click runs
    private static void Press(Button button) => button.Command!.Execute(button.CommandParameter);

    private static Chip? Chip(RecordListView view) => view.FindControl<ItemsControl>("FilterChips")!.GetVisualDescendants().OfType<Chip>().FirstOrDefault();
}
