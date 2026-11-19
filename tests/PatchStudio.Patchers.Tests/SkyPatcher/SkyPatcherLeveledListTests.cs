// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherLeveledListTests
{
    private const string Folder = "SKSE/Plugins/SkyPatcher/leveledList";

    [Fact]
    public void WritesAnItemGivenALeveledNpcListAsSkyPatcherReadsItBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var bandit = master.Npcs.AddNew("Bandit");
        var list = master.LeveledNpcs.AddNew("LCharBandit");
        var modlist = Modlist(master);
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new Dictionary<FormKey, IRecordContext> { [list.FormKey] = modlist.Context(list) };
        Edit[] edits = [new Edit(list.FormKey, new DistributeItem(bandit.FormKey, 5, 2))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Bandits", "Bandits", master.ModKey)).Problems.ShouldBeEmpty();

        const string File = $"{Folder}/Bandits/Skyrim.esm.ini";
        output.Lines(File).Skip(1).ShouldBe([$"filterByLLNPCs={Pipe(list.FormKey)}:addToLLs={Pipe(bandit.FormKey)}~5~2"]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        Changes(modlist, list).ShouldBe([edits[0].Change]);
    }

    private static TestModlist Modlist(SkyrimMod master)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableLeveledListPatching=1\n";
        return modlist;
    }

    // what the installed rules do to the record, in order
    private static IEnumerable<Change> Changes(TestModlist modlist, ISkyrimMajorRecordGetter record) =>
        BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(modlist.Context(record)).Select(e => e.Change);

    private static string Pipe(FormKey key) => $"Skyrim.esm|{key.ID:X}";
}
