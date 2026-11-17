// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using System.Reactive.Threading.Tasks;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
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

        project.Project.Actions.ShouldBe([new ApplyTrait("fis:Armor", [project.Records.Rows.Single().Record.FormKey])], Actions.Comparer);
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldContain(new AddNameTag(project.Records.Rows.Single().Record.FormKey, NameTagPosition.Prefix, "[Armor]"));
        await Ui.Until(() => Picked(project, "Tab") == "Apparel" && Picked(project, "Group") == "Armor", "the picks to show the record's tag").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty, "the tag to be undone").ConfigureAwait(true);
        project.Session.Replay.Edits.ShouldBeEmpty();
        await Ui.Until(() => Picked(project, "Group") == "None", "the group to show the record has no tag", () => $"group {Picked(project, "Group")}").ConfigureAwait(true);
        Picked(project, "Tab").ShouldBe("Apparel");
    });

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
        return Modlist.Discovered("Test", new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n")));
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
          </tags>
        </TagConfiguration>
        """;

    private const string Categories = """
        <?xml version="1.0" ?>
        <TagCategories>
          <taggroups>
            <taggroup id="pistols" name="«Pistols»" tags="Pistol" />
            <taggroup id="armors" name="«Armor»" tags="Armor,VaultSuit,LegL" />
          </taggroups>
          <container>
            <tab id="con_weapons" src="WEAPONS" name="«Weapons»" taggroups="pistols" />
            <tab id="con_apparel" src="APPAREL" name="«Apparel»" taggroups="armors" />
          </container>
        </TagCategories>
        """;
}
