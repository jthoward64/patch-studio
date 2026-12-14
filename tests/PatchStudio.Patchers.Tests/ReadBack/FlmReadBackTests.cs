// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class FlmReadBackTests
{
    [Fact]
    public void AdditionsAndPlanterPairsReadBackAsTheSameAdditions()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var mod = new SkyrimMod(ModKey.FromFileName("Mod.esp"), SkyrimRelease.SkyrimSE);
        var seeds = master.FormLists.AddNew("flPlanterPlantableItem");
        var plants = master.FormLists.AddNew("flPlanterPlantedFlora");
        var list = mod.FormLists.AddNew("List");
        var seed = master.Ingredients.AddNew("Seed");
        var plant = master.Florae.AddNew("Plant");
        var armor = mod.Armors.AddNew("Plate");
        (IMajorRecordGetter, Change)[] edits =
        [
            (list, new AddToFormList(armor.FormKey)),
            (list, new AddToFormList(seed.FormKey)),
            (plants, new AddToFormList(plant.FormKey, new FormListEntry(seeds.FormKey, seed.FormKey))),
            (seeds, new AddToFormList(seed.FormKey, new FormListEntry(plants.FormKey, plant.FormKey))),
        ];
        TestModlist Modlist()
        {
            var modlist = new TestModlist(GameRelease.SkyrimSE, master, mod);
            modlist.Binary[Po3Tweaks.Path] = [];
            return modlist;
        }
        var readBack = new WriterReadBack("flm", Modlist);

        readBack.Write(edits);

        readBack.ShouldExpandAsWritten(edits, after => new TestRecords(after, seeds, plants, list));
    }
}
