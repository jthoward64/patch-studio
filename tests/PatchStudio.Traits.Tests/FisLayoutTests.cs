// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using System.Reactive.Threading.Tasks;
using System.Windows.Input;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits.Layout;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class FisLayoutTests
{
    [Fact]
    public Task GuessingTheTabThenPickingATagAppliesItAndUndoClearsTheTagButKeepsTheTab() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => TraitTree.Choice(project.Traits!, "Tab") is not null, "FIS's tab choice").ConfigureAwait(true);
        var tab = TraitTree.Choice(project.Traits!, "Tab")!;
        tab.Dropdown.Options.Select(o => o.Label).ShouldBe(["None", "Weapons", "Apparel", "All"]);
        TraitTree.SelectNamed(project.Traits!, "Tag").ShouldBeNull();

        await tab.Dropdown.Sidecar!.Pick.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Tag(project) is not null, "the guessed tab's tags").ConfigureAwait(true);
        PickedTab(project).ShouldBe("Apparel");
        project.IsDirty.ShouldBeFalse();
        Tag(project)!.Options.Select(o => (o.Section, o.Label)).ShouldBe(
            [(null, "None"), ("Armor", "[Armor]"), ("Armor", "[VaultSuit]"), ("Armor: Sets", "[SetLeather]"), ("Armor: Parts", "[LegL]")]);
        Pick(Tag(project)!, "[Armor]");
        await Ui.Until(() => project.IsDirty, "the tag to be applied").ConfigureAwait(true);

        var record = project.Records.Rows.Single().Record.FormKey;
        project.Project.Actions(TestOrder.Plain).ShouldBe([Actions.Applied("fis:Armor", record)], Actions.Comparer);
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldContain(new Edit(record, new AddNameTag(NameTagPosition.Prefix, "[Armor]")));
        await Ui.Until(() => PickedTab(project) == "Apparel" && Tag(project)?.Selected?.Label == "[Armor]", "the picks to show the record's tag").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty, "the tag to be undone").ConfigureAwait(true);
        project.Session.Replay.Edits.ShouldBeEmpty();
        await Ui.Until(() => Tag(project)?.Selected?.Label == "None", "the record to show no tag", () => $"tag {Tag(project)?.Selected?.Label}").ConfigureAwait(true);
        PickedTab(project).ShouldBe("Apparel");
    });

    [Fact]
    public Task ATagPickedFromAnotherTabThanItsOwnStaysShownThere() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await PickTab(project, "All").ConfigureAwait(true);
        await Ui.Until(() => Tag(project) is not null, "every tag").ConfigureAwait(true);
        Tag(project)!.Options.Select(o => o.Section).Distinct().ShouldBe([null, "Pistols (Weapons)", "Armor (Apparel)", "Armor: Sets (Apparel)", "Armor: Parts (Apparel)"]);
        Pick(Tag(project)!, "[LegL]");
        await Ui.Until(() => project.IsDirty && Tags(project).Count == 1 && !project.Busy!.Working && !project.Traits!.Working, "the tag to be applied").ConfigureAwait(true);

        (PickedTab(project), Tag(project)!.Selected!.Label).ShouldBe(("All", "[LegL]"));
    });

    [Fact]
    public Task ATagTwoTabsListShowsUnderTheTabFittingTheRecordsType() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        gear.Ammunitions.AddNew("Ammo40mm").Name = "[Ammo] 40mm Grenade Round";
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        tree.File("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml", Main.Replace("<tags iconLibraryFile=\"FallUI_IconLib.swf\">", "<tags iconLibraryFile=\"FallUI_IconLib.swf\"><tag keyword=\"Ammo\" icon=\"M8r.Ammo\" />", StringComparison.Ordinal));
        tree.File("game/Data/Interface/ItemSorter/FIS/FIS Categories.xml", AmmoTwiceCategories);
        using var project = ProjectSetup.Open(Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n"))));
        await Ui.Until(() => project.Session is not null && project.Records is not null, "the project").ConfigureAwait(true);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Ammunition");
        await Ui.Until(() => project.Records.Rows.Count == 1, "the ammunition to be listed").ConfigureAwait(true);

        ProjectSetup.Select(project, project.Records.Rows.Single());

        await Ui.Until(() => PickedTab(project) == "Ammo", "the tag under the Ammo tab", () => $"tab {PickedTab(project)}").ConfigureAwait(true);
    });

    [Fact]
    public Task TheSecondTagFollowsTheFirstInTheNameAndSwapExchangesThem() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await HoldBothSlots(project).ConfigureAwait(true);

        Tags(project).ShouldBe(["[SetLeather]", "[LegL]"]);
        (Tag(project)!.Selected!.Label, Second(project)!.Selected!.Label).ShouldBe(("[SetLeather]", "[LegL]"));
        await Second(project)!.Sidecar!.Pick.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(
            () => Tags(project).SequenceEqual(["[LegL]", "[SetLeather]"]) && Tag(project)!.Selected!.Label == "[LegL]" && Second(project)!.Selected!.Label == "[SetLeather]",
            "the slots to swap",
            () => string.Join(" ", Tags(project))).ConfigureAwait(true);
    });

    [Fact]
    public Task SwapPressedAsAPickIsShownActsOnTheSlotsThePickLeft() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await HoldBothSlots(project).ConfigureAwait(true);
        var (second, swap) = (Second(project)!, (ICommand)Second(project)!.Sidecar!.Pick);

        await AtRelease.Run(
            project,
            () => Pick(second, "None"),
            () =>
            {
                if (swap.CanExecute(null))
                {
                    swap.Execute(null);
                }
            }).ConfigureAwait(true);

        Tags(project).ShouldBe(["[SetLeather]"]);
    });

    [Fact]
    public Task EveryDropdownOfTheTraitsIsAComboBoxNamedByItsFieldOrSide() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await HoldBothSlots(project).ConfigureAwait(true);
        var window = new Window { Width = 800, Height = 900, Content = new TraitsView { DataContext = project.Traits } };
        window.Show();
        List<AutomationPeer> Dropdowns() =>
        [
            .. window.GetVisualDescendants().OfType<SearchComboBox>().Where(c => c.IsEffectivelyVisible && c.DataContext is TraitDropdownViewModel)
                .Select(ControlAutomationPeer.CreatePeerForElement),
        ];
        await Ui.Until(() => Dropdowns().Count >= 3, "the tab and both tags on screen", () => $"{Dropdowns().Count} shown").ConfigureAwait(true);

        Dropdowns().ShouldAllBe(p => p.GetAutomationControlType() == AutomationControlType.ComboBox);
        Dropdowns().Select(p => p.GetName()).ShouldBe(["Tab", "Tag", "Second tag"]);
        var names = window.GetVisualDescendants().OfType<SearchComboBox>().Where(c => c.IsEffectivelyVisible).Select(c => (c, ControlAutomationPeer.CreatePeerForElement(c).GetName())).ToList();
        names.Where(n => string.IsNullOrEmpty(n.Item2)).Select(n => n.c.DataContext?.GetType().Name).ShouldBeEmpty();
        window.Close();
    });

    // the armor with a set's tag and a part's after it
    private static async Task HoldBothSlots(ProjectViewModel project)
    {
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await PickTab(project, "Apparel").ConfigureAwait(true);
        await Ui.Until(() => Second(project) is not null, "both tags").ConfigureAwait(true);
        Second(project)!.IsEnabled.ShouldBeFalse();
        Pick(Tag(project)!, "[SetLeather]");
        await Ui.Until(() => Second(project)!.IsEnabled, "the second tag to open up").ConfigureAwait(true);
        ((ICommand)Second(project)!.Sidecar!.Pick).CanExecute(null).ShouldBeFalse();
        Pick(Second(project)!, "[LegL]");
        await Ui.Until(
            () => Tags(project).Count == 2 && !project.Busy!.Working && !project.Traits!.Working && ((ICommand)Second(project)!.Sidecar!.Pick).CanExecute(null),
            "both slots' tags to show",
            () => string.Join(" ", Tags(project))).ConfigureAwait(true);
    }

    private static TraitDropdownViewModel? Tag(ProjectViewModel project) => TraitTree.SelectNamed(project.Traits!, "Tag")?.Dropdown;

    private static TraitDropdownViewModel? Second(ProjectViewModel project) => TraitTree.SelectNamed(project.Traits!, "Second tag")?.Dropdown;

    // the prefix tags the project gives the armor, in the order they are written
    private static List<string> Tags(ProjectViewModel project) =>
        [.. project.Session!.Replay.Edits.Select(e => e.Edit.Change).OfType<AddNameTag>().Select(t => t.Text)];

    private static async Task PickTab(ProjectViewModel project, string label)
    {
        await Ui.Until(() => TraitTree.Choice(project.Traits!, "Tab") is not null, "the tab choice").ConfigureAwait(true);
        Pick(TraitTree.Choice(project.Traits!, "Tab")!.Dropdown, label);
    }

    private static void Pick(TraitDropdownViewModel dropdown, string label) => dropdown.Selected = dropdown.Options.Single(o => o.Label == label);

    private static string? PickedTab(ProjectViewModel project) => TraitTree.Choice(project.Traits!, "Tab")?.Dropdown.Selected?.Label;

    // a Fallout 4 game folder with FIS's tag configuration and one untagged armor
    private static Modlist FisModlist(TempTree tree, string armorName)
    {
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        gear.Armors.AddNew("FieldCoat").Name = armorName;
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        tree.File("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml", Main);
        tree.File("game/Data/Interface/ItemSorter/FIS/FIS Categories.xml", Categories);
        return Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n")));
    }

    private const string Main = """
        <?xml version="1.0"?>
        <TagConfiguration>
          <config tagWrapper="SQUARE_BRACKET" />
          <uses>
            <tagCategories path="ItemSorter/FIS/FIS Categories.xml" />
          </uses>
          <tags iconLibraryFile="FallUI_IconLib.swf">
            <tag keyword="Pistol" icon="M8r.Pistol" />
            <tag keyword="Armor" icon="M8r.Armor" />
            <tag keyword="VaultSuit" icon="M8r.VaultSuit" />
            <tag keyword="LegL" icon="M8r.LegL" />
            <tag keyword="SetLeather" icon="M8r.SetLeather" />
          </tags>
        </TagConfiguration>
        """;

    // FIS's own file lists Ammo among the grenades too
    private const string AmmoTwiceCategories = """
        <?xml version="1.0" ?>
        <TagCategories>
          <taggroups>
            <taggroup id="grenades" name="«Grenades»" tags="Pistol,Ammo" />
            <taggroup id="ammo_other" name="«Other»" tags="Ammo" />
          </taggroups>
          <container>
            <tab id="con_weapons" src="WEAPONS" name="«Weapons»" taggroups="grenades" />
            <tab id="con_ammo" src="AMMO" name="«Ammo»" taggroups="ammo_other" />
          </container>
        </TagCategories>
        """;

    private const string Categories = """
        <?xml version="1.0" ?>
        <TagCategories>
          <taggroups>
            <taggroup id="pistols" name="«Pistols»" tags="Pistol" />
            <taggroup id="armors" name="«Armor»" tags="Armor,VaultSuit,SetLeather,LegL" />
          </taggroups>
          <container>
            <tab id="con_weapons" src="WEAPONS" name="«Weapons»" taggroups="pistols" />
            <tab id="con_apparel" src="APPAREL" name="«Apparel»" taggroups="armors" />
          </container>
        </TagCategories>
        """;
}
