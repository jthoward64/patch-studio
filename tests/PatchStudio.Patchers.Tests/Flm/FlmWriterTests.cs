// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Flm;

public sealed class FlmWriterTests
{
    [Fact]
    public void WritesAdditionsPerFormList()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var list = master.FormLists.AddNew("List");
        var a = master.Armors.AddNew("A");
        var b = master.Armors.AddNew("B");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("flm", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits = [new Edit(list.FormKey, new AddToFormList(b.FormKey)), new Edit(list.FormKey, new AddToFormList(a.FormKey))];
        var records = new Dictionary<FormKey, IRecordContext> { [list.FormKey] = modlist.Context(list) };
        using var output = new TempTree();

        writer.CanExpress(edits[0], records[list.FormKey]).ShouldBeTrue();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out")).Files.ShouldBe(["Out_FLM.ini"]);

        output.Lines("Out_FLM.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"FormList = 0x{list.FormKey.ID:X}~Skyrim.esm|0x{a.FormKey.ID:X}~Skyrim.esm, 0x{b.FormKey.ID:X}~Skyrim.esm",
        ]);
    }

    [Fact]
    public void WritesAPairAddedTogetherOnceAsItsPairKeyAndAPairOfOtherListsAsPlainAdditions()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var seeds = master.FormLists.AddNew("flPlanterPlantableItem");
        var plants = master.FormLists.AddNew("flPlanterPlantedFlora");
        var other = master.FormLists.AddNew("Other");
        var seed = master.Ingredients.AddNew("Seed");
        var plant = master.Florae.AddNew("Plant");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("flm", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new Edit(plants.FormKey, new AddToFormList(plant.FormKey, new FormListEntry(seeds.FormKey, seed.FormKey))),
            new Edit(seeds.FormKey, new AddToFormList(seed.FormKey, new FormListEntry(plants.FormKey, plant.FormKey))),
            new Edit(other.FormKey, new AddToFormList(seed.FormKey, new FormListEntry(plants.FormKey, plant.FormKey))),
        ];
        var records = new[] { seeds, plants, other }.ToDictionary(l => l.FormKey, modlist.Context);
        using var output = new TempTree();

        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        output.Lines("Out_FLM.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"Plant = 0x{seed.FormKey.ID:X}~Skyrim.esm|0x{plant.FormKey.ID:X}~Skyrim.esm",
            $"FormList = 0x{other.FormKey.ID:X}~Skyrim.esm|0x{seed.FormKey.ID:X}~Skyrim.esm",
        ]);
    }
}
