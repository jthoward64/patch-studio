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
    public Task GuessingTheTabThenPickingAGroupAppliesItsTagAndUndoClearsTheGroupButKeepsTheTab() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => TraitTree.Choice(project.Traits!, "Tab") is not null, "FIS's tab choice").ConfigureAwait(true);
        var tab = TraitTree.Choice(project.Traits!, "Tab")!;
        tab.Dropdown.Options.Select(o => o.Label).ShouldBe(["None", "Weapons", "Apparel"]);

        await tab.Dropdown.Sidecar!.Pick.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Picked(project, "Group") is not null, "the guessed tab's groups").ConfigureAwait(true);
        Picked(project, "Tab").ShouldBe("Apparel");
        project.IsDirty.ShouldBeFalse();
        var group = TraitTree.Choice(project.Traits!, "Group")!.Dropdown;
        group.Selected = group.Options.Single(o => o.Label == "Armor");
        await Ui.Until(() => project.IsDirty, "the group's tag to be applied").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBe([Actions.Applied("fis:Armor", project.Records.Rows.Single().Record.FormKey)], Actions.Comparer);
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldContain(new Edit(project.Records.Rows.Single().Record.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Armor]")));
        await Ui.Until(() => Picked(project, "Tab") == "Apparel" && Picked(project, "Group") == "Armor", "the picks to show the record's tag").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty, "the tag to be undone").ConfigureAwait(true);
        project.Session.Replay.Edits.ShouldBeEmpty();
        await Ui.Until(() => Picked(project, "Group") == "None", "the group to show the record has no tag", () => $"group {Picked(project, "Group")}").ConfigureAwait(true);
        Picked(project, "Tab").ShouldBe("Apparel");
    });

    [Fact]
    public Task PickingATabOfOneTagAppliesItAndShowsItAloneInADisabledDropdown() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await Pick(project, "Tab", "Weapons").ConfigureAwait(true);
        await Ui.Until(() => project.IsDirty && TraitTree.Select(project.Traits!, "[Pistol]")?.Selected?.Label == "[Pistol]", "the tab's one tag to be applied and shown").ConfigureAwait(true);

        var record = project.Records.Rows.Single().Record.FormKey;
        project.Project.Actions(TestOrder.Plain).ShouldBe([Actions.Applied("fis:Pistol", record)], Actions.Comparer);
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldContain(new Edit(record, new AddNameTag(NameTagPosition.Prefix, "[Pistol]")));
        TraitTree.Choice(project.Traits!, "Group").ShouldBeNull();
        var tag = TraitTree.Select(project.Traits!, "[Pistol]")!;
        tag.IsEnabled.ShouldBeFalse();
        tag.Options.Select(o => o.Label).ShouldBe(["None", "[Pistol]"]);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty, "the tag to be undone").ConfigureAwait(true);
        project.Session.Replay.Edits.ShouldBeEmpty();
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

        await Ui.Until(() => Picked(project, "Tab") == "Ammo", "the tag under the Ammo tab", () => $"tab {Picked(project, "Tab")}").ConfigureAwait(true);
    });

    [Fact]
    public Task APairsLeftListLeadsTheNameAndSwapExchangesThem() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await HoldBothSlots(project).ConfigureAwait(true);

        // FallUI reads only the first tag in a name, so the left list's tag leads
        Tags(project).ShouldBe(["[LegL]", "[SetLeather]"]);
        await Pair(project).Swap.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Pair(project).Left?.Name == "Sets" && Tags(project).SequenceEqual(["[SetLeather]", "[LegL]"]), "the slots to swap", () => string.Join(" ", Tags(project))).ConfigureAwait(true);
    });

    [Fact]
    public Task SwapPressedAsAPickIsShownActsOnTheSlotsThePickLeft() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(FisModlist(tree, "Field Coat"));
        await HoldBothSlots(project).ConfigureAwait(true);
        Tags(project).ShouldBe(["[LegL]", "[SetLeather]"]);
        var pair = Pair(project);

        await AtRelease.Run(
            project,
            () => pair.Second.Selected = pair.Second.Options.Single(o => o.Label == "None"),
            () =>
            {
                if (((ICommand)pair.Swap).CanExecute(null))
                {
                    ((ICommand)pair.Swap).Execute(null);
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
        await Ui.Until(() => Dropdowns().Count >= 5, "the choices and the pair on screen", () => $"{Dropdowns().Count} shown").ConfigureAwait(true);

        Dropdowns().ShouldAllBe(p => p.GetAutomationControlType() == AutomationControlType.ComboBox);
        Dropdowns().Select(p => p.GetName()).ShouldBe(["Tab", "Group", "Subgroup", "Parts", "Sets"], ignoreOrder: true);
        var names = window.GetVisualDescendants().OfType<SearchComboBox>().Where(c => c.IsEffectivelyVisible).Select(c => (c, ControlAutomationPeer.CreatePeerForElement(c).GetName())).ToList();
        names.Where(n => string.IsNullOrEmpty(n.Item2)).Select(n => n.c.DataContext?.GetType().Name).ShouldBeEmpty();
        window.Close();
    });

    // the armor tagged from both lists, the second list's tag first
    private static async Task HoldBothSlots(ProjectViewModel project)
    {
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Pick(project, "Tab", "Apparel").ConfigureAwait(true);
        await Pick(project, "Group", "Armor").ConfigureAwait(true);
        await Ui.Until(() => project.IsDirty, "the group's tag").ConfigureAwait(true);
        await Pick(project, "Subgroup", "Sets & Parts").ConfigureAwait(true);
        await Ui.Until(() => TraitTree.FirstPair(project.Traits!) is not null, "the pair").ConfigureAwait(true);
        (Pair(project).Left?.Name, Pair(project).Right?.Name).ShouldBe(("Sets", "Parts"));
        Pair(project).Second.Selected = Pair(project).Second.Options.Single(o => o.Label == "[LegL]");
        await Ui.Until(() => Pair(project).Left?.Name == "Parts", "the list picked first to take the first slot").ConfigureAwait(true);
        Pair(project).First.Selected = Pair(project).First.Options.Single(o => o.Label == "[SetLeather]");
        await Ui.Until(
            () => Tags(project).Count == 2 && !project.Busy!.Working && !project.Traits!.Working && ((ICommand)Pair(project).Swap).CanExecute(null),
            "the pair to show both slots' tags",
            () => string.Join(" ", Tags(project))).ConfigureAwait(true);
    }

    private static ViewModels.Traits.Layout.TraitPairViewModel Pair(ProjectViewModel project) => TraitTree.FirstPair(project.Traits!)!;

    // the prefix tags the project gives the armor, in the order they are written
    private static List<string> Tags(ProjectViewModel project) =>
        [.. project.Session!.Replay.Edits.Select(e => e.Edit.Change).OfType<AddNameTag>().Select(t => t.Text)];

    private static async Task Pick(ProjectViewModel project, string choice, string label)
    {
        await Ui.Until(() => TraitTree.Choice(project.Traits!, choice) is not null, $"the {choice} choice").ConfigureAwait(true);
        var dropdown = TraitTree.Choice(project.Traits!, choice)!.Dropdown;
        dropdown.Selected = dropdown.Options.Single(o => o.Label == label);
    }

    private static string? Picked(ProjectViewModel project, string choice) => TraitTree.Choice(project.Traits!, choice)?.Dropdown.Selected?.Label;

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
