// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests;

/// <summary>Rule files carry negative numbers with an ASCII minus whatever the culture writes one with.</summary>
public sealed class RuleNumbersCultureTests
{
    [Fact]
    public void RobCoWritesANegativeNpcItemCountWithAnAsciiMinusAndRefusesWhatItsListsSkip() => InSwedish(() =>
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var gun = master.Weapons.AddNew("Gun");
        var list = master.LeveledItems.AddNew("LL");
        var chest = master.Containers.AddNew("Chest");
        var raider = master.Npcs.AddNew("Raider");
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableLeveledListPatching=1\niEnableNPCPatching=1\n";
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits = [new Edit(raider.FormKey, new DistributeItem(gun.FormKey, Count: -4))];
        Edit[] refused =
        [
            new Edit(list.FormKey, new DistributeItem(gun.FormKey, -5)),
            new Edit(list.FormKey, new DistributeItem(gun.FormKey, Count: -2)),
            new Edit(chest.FormKey, new DistributeItem(gun.FormKey, Count: -3)),
        ];
        var records = new Fallout4MajorRecord[] { list, chest, raider }.Select(modlist.Context).ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        static string Pipe(FormKey key) => $"Fallout4.esm|{key.ID:X}";

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        refused.ShouldAllBe(e => !writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "SAKR"));

        const string Root = "F4SE/Plugins/RobCo_Patcher";
        output.Lines($"{Root}/npc/SAKR/Fallout4.esm.ini").Skip(1).ShouldBe([$"filterByNpcs={Pipe(raider.FormKey)}:objectsToAdd={Pipe(gun.FormKey)}=-4"]);
    });

    [Fact]
    public void SkyPatcherWritesANegativeFactionRankWithAnAsciiMinusAndRefusesWhatItsListsSkip() => InSwedish(() =>
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var helmet = master.Armors.AddNew("Helmet");
        var list = master.LeveledItems.AddNew("LL");
        var chest = master.Containers.AddNew("Chest");
        var guard = master.Npcs.AddNew("Guard");
        var guild = master.Factions.AddNew("Guild");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableLeveledListPatching=1\niEnableNPCPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits = [new Edit(guard.FormKey, new AddEntry(RecordList.Factions, guild.FormKey, -1))];
        Edit[] refused =
        [
            new Edit(list.FormKey, new DistributeItem(helmet.FormKey, -3)),
            new Edit(list.FormKey, new DistributeItem(helmet.FormKey, Count: -1)),
            new Edit(chest.FormKey, new DistributeItem(helmet.FormKey, Count: 0)),
        ];
        var records = new IRecordContext[] { modlist.Context(list), modlist.Context(chest), modlist.Context(guard) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        static string Pipe(FormKey k) => $"Skyrim.esm|{k.ID:X}";

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        refused.ShouldAllBe(e => !writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "SLA"));

        const string Root = "SKSE/Plugins/SkyPatcher";
        output.Lines($"{Root}/npc/SLA/Skyrim.esm.ini").Skip(1).ShouldBe([$"filterByNpcs={Pipe(guard.FormKey)}:factionsToAdd={Pipe(guild.FormKey)}=-1"]);
    });

    [Fact]
    public void SpidWritesANegativeItemCountWithAnAsciiMinus() => InSwedish(() =>
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var a = master.Npcs.AddNew("A");
        var sword = master.Weapons.AddNew("Sword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits = [new Edit(a.FormKey, new DistributeItem(sword.FormKey, Count: -2))];
        var records = new IRecordContext[] { modlist.Context(a) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        static string Tilde(FormKey k) => $"0x{k.ID:X}~Skyrim.esm";

        writer.CanExpress(edits[0], records[a.FormKey]).ShouldBeTrue();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        output.Lines("Out_DISTR.ini").Skip(1).ShouldBe([$"Item = {Tilde(sword.FormKey)}|NONE|{Tilde(a.FormKey)}|NONE|NONE|-2"]);
    });

    // Swedish writes its minus as U+2212
    private static void InSwedish(Action test)
    {
        var was = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
        try
        {
            CultureInfo.CurrentCulture.NumberFormat.NegativeSign.ShouldBe("−");
            test();
        }
        finally
        {
            CultureInfo.CurrentCulture = was;
        }
    }
}
