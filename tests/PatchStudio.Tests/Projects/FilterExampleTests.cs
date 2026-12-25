// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class FilterExampleTests
{
    private static readonly string[] Typed = ["-trait:sakr", "race:human", "-only:acc", "trait:fis"];

    [Fact]
    public Task ArmorsMissingSakrTraitsThatFitHumansAndAreNotOnlyAccessoriesWithFisTraitsAreFoundByFourChipsPickedOrTypedAsTheProjectLeavesThem() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(Wardrobe(tree, out var belted));
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 6 && records.Rows.All(r => r.BipedSlots is not null), "the armors and their slots").ConfigureAwait(true);

        await Chips.Add(records, FilterKinds.Traits, "SAKR", negated: true).ConfigureAwait(true);
        await Chips.Add(records, FilterKinds.Race, "Human (HumanRace)").ConfigureAwait(true);
        await Chips.Add(records, FilterKinds.UsesOnly, Strings.SlotGroupAccessories, negated: true).ConfigureAwait(true);
        await Chips.Add(records, FilterKinds.Traits, "FIS").ConfigureAwait(true);

        records.Filters.Chips.Select(c => (c.Text, c.IsNegated)).ShouldBe(
        [
            ("Lacks Traits from: SAKR", true),
            ("Fits Race: Human (HumanRace)", false),
            ($"Also Uses Other Slots: {Strings.SlotGroupAccessories}", true),
            ("Has Traits from: FIS", false),
        ]);
        await Chips.Shows(project, "the human armors, not only accessories, tagged for FIS and without SAKR", "[Armor] Field Coat", "[Armor] Belted Coat").ConfigureAwait(true);

        foreach (var chip in records.Filters.Chips.ToList())
        {
            records.Filters.Remove(chip);
        }
        await Chips.Shows(project, "every armor with no chips", "[Armor] Field Coat", "[Armor] Sakr Coat", "Plain Coat", "[Armor] Mutant Coat", "[Armor] Ring", "[Armor] Belted Coat")
            .ConfigureAwait(true);
        var filtered = 0;
        records.PropertyChanged += (_, e) => filtered += e.PropertyName == nameof(records.NoneListed) ? 1 : 0;
        records.Search = "-only:acc";
        await Ui.Until(() => filtered > 0, "the list filtered again once typing pauses").ConfigureAwait(true);
        records.Rows.Count.ShouldBe(6);
        foreach (var typed in Typed)
        {
            records.Search = typed;
            await records.SubmitSearch().ConfigureAwait(true);
            records.Search.ShouldBeEmpty();
        }
        records.Filters.Chips.Select(c => c.Text).ShouldBe(["Lacks Traits from: SAKR", "Fits Race: Human (HumanRace)", $"Also Uses Other Slots: {Strings.SlotGroupAccessories}", "Has Traits from: FIS"]);
        await Chips.Shows(project, "the same armors from the typed filters", "[Armor] Field Coat", "[Armor] Belted Coat").ConfigureAwait(true);

        await project.Act.Execute([new ApplyTrait("sakr:sakr_kwd_armorTopFull", [belted])]).ToTask().ConfigureAwait(true);
        await Chips.Shows(project, "the belted coat given a SAKR keyword by the project", "[Armor] Field Coat").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Chips.Shows(project, "the belted coat without it again", "[Armor] Field Coat", "[Armor] Belted Coat").ConfigureAwait(true);
    });

    // a Fallout 4 game folder with FIS's tag configuration, a SAKR keyword, and six armors each failing one chip but two
    private static Modlist Wardrobe(TempTree tree, out FormKey belted)
    {
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        var human = gear.Races.AddNew("HumanRace");
        human.Name = "Human";
        var mutant = gear.Races.AddNew("SuperMutantRace");
        mutant.Name = "Super Mutant";
        var top = gear.Keywords.AddNew("sakr_kwd_armorTopFull");
        Armor("FieldCoat", "[Armor] Field Coat", human, [33]);
        Armor("SakrCoat", "[Armor] Sakr Coat", human, [33]).Keywords = [top.ToLink<IKeywordGetter>()];
        Armor("PlainCoat", "Plain Coat", human, [33]);
        Armor("MutantCoat", "[Armor] Mutant Coat", mutant, [33]);
        Armor("Ring", "[Armor] Ring", human, [50]);
        belted = Armor("BeltedCoat", "[Armor] Belted Coat", human, [33, 54]).FormKey;
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        tree.File("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml", Main);
        tree.File("game/Data/Interface/ItemSorter/FIS/FIS Categories.xml", Categories);
        return Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n")));

        Armor Armor(string editorId, string name, Race race, int[] slots)
        {
            var addon = gear.ArmorAddons.AddNew(editorId + "AA");
            addon.Race.SetTo(race);
            var armor = gear.Armors.AddNew(editorId);
            armor.Name = name;
            armor.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of(slots) };
            armor.Armatures.Add(new ArmorAddonModel { ArmorAddon = new FormLinkNullable<IArmorAddonGetter>(addon.FormKey) });
            return armor;
        }
    }

    private const string Main = """
        <?xml version="1.0"?>
        <TagConfiguration>
          <config tagWrapper="SQUARE_BRACKET" />
          <uses>
            <tagCategories path="ItemSorter/FIS/FIS Categories.xml" />
          </uses>
          <tags iconLibraryFile="FallUI_IconLib.swf">
            <tag keyword="Armor" icon="M8r.Armor" />
          </tags>
        </TagConfiguration>
        """;

    private const string Categories = """
        <?xml version="1.0" ?>
        <TagCategories>
          <taggroups>
            <taggroup id="armors" name="«Armor»" tags="Armor" />
          </taggroups>
          <container>
            <tab id="con_apparel" src="APPAREL" name="«Apparel»" taggroups="armors" />
          </container>
        </TagCategories>
        """;
}
