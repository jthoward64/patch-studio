// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Sets;
using Shouldly;
using static PatchStudio.Core.Tests.Records.SetArmors;

namespace PatchStudio.Core.Tests.Records;

public sealed class OutfitJoinTests
{
    [Fact]
    public void AnOutfitJoinedToAWornOneMakesItPickItsOwnPiecesOrTheOthersAndAnotherJoinedLaterIsOneMoreEvenPick()
    {
        using var tree = new TempTree();
        var wardrobe = new SkyrimMod(ModKey.FromFileName("Wardrobe.esp"), SkyrimRelease.SkyrimSE);
        var cuirass = Piece(wardrobe, "ArmorBanditCuirass", "Bandit Armor", "armor/bandit/cuirass.nif", 32);
        var boots = Piece(wardrobe, "ArmorBanditBoots", "Bandit Boots", "armor/bandit/boots.nif", 37);
        var hood = Piece(wardrobe, "LeatherHood", "Leather Hood", "armor/leather/hood.nif", 31);
        var armor = Piece(wardrobe, "LeatherArmor", "Leather Armor", "armor/leather/armor.nif", 32);
        var plate = Piece(wardrobe, "SteelPlateArmor", "Steel Plate Armor", "armor/steelplate/armor.nif", 32);
        var bandit = wardrobe.Outfits.AddNew("BanditOutfit");
        bandit.Items = [cuirass.ToLink<IOutfitTargetGetter>(), boots.ToLink<IOutfitTargetGetter>()];
        var session = new ProjectSession(Data(tree, wardrobe), Project.Of([]), tree.Path("project"), []);
        var (made, actions) = OutfitRecords.Plan(session.Project, session.Modlist.Release,
            [Outfit("LeatherOutfit", hood, armor), Outfit("SteelOutfit", plate)], null, _ => null);
        session.Do(actions).Problems.ShouldBeEmpty();
        FormKey? Made(string editorId) => session.Project.Layers.SelectMany(l => l.Created).FirstOrDefault(c => c.EditorId == editorId)?.Record;
        var useAll = new HashSet<FormKey>();

        var join = OutfitJoin.Plan(session.Project, session.Modlist.Release, new WornOutfit(bandit.FormKey, "BanditOutfit", [cuirass.FormKey, boots.FormKey]),
            new WornOutfit(made[0], "LeatherOutfit", [hood.FormKey, armor.FormKey]), Made, useAll.Contains);
        session.Do(join).Problems.ShouldBeEmpty();
        var alternatives = Made(OutfitJoin.Alternatives("BanditOutfit"))!.Value;
        session.Do(OutfitJoin.Plan(session.Project, session.Modlist.Release, new WornOutfit(bandit.FormKey, "BanditOutfit", [alternatives]),
            new WornOutfit(made[1], "SteelOutfit", [plate.FormKey]), Made, useAll.Contains)).Problems.ShouldBeEmpty();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();

        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var names = new[] { cuirass, boots, hood, armor, plate }.ToDictionary(a => a.FormKey, a => a.EditorID!);
        foreach (var record in patch.LeveledItems.Cast<IMajorRecordGetter>().Concat(patch.Outfits))
        {
            names[record.FormKey] = record.EditorID!;
        }
        var outfits = patch.Outfits.ToDictionary(o => o.EditorID!, o => o.Items!.Select(i => names[i.FormKey]).ToList());
        var lists = patch.LeveledItems.ToDictionary(l => l.EditorID!);
        string[] Entries(string list) => [.. lists[list].Entries!.Select(e => names[e.Data!.Reference.FormKey])];
        bool GivesAll(string list) => lists[list].Flags.HasFlag(LeveledItem.Flag.UseAll);

        outfits["BanditOutfit"].ShouldBe(["BanditOutfitAlternatives"]);
        Entries("BanditOutfitAlternatives").ShouldBe(["BanditOutfitOwn", "LeatherOutfitAll", "SteelOutfitAll"]);
        GivesAll("BanditOutfitAlternatives").ShouldBeFalse();
        Entries("BanditOutfitOwn").ShouldBe(["ArmorBanditCuirass", "ArmorBanditBoots"]);
        GivesAll("BanditOutfitOwn").ShouldBeTrue();
        Entries("LeatherOutfitAll").ShouldBe(["LeatherHood", "LeatherArmor"]);
        GivesAll("LeatherOutfitAll").ShouldBeTrue();
        outfits["LeatherOutfit"].ShouldBe(["LeatherOutfitAll"]);
        outfits["SteelOutfit"].ShouldBe(["SteelOutfitAll"]);
    }
}
