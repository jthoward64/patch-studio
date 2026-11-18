// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Spid;

public sealed class SpidWriterTests
{
    [Fact]
    public void WritesSanitizedLinesFilteredToTheNpcs()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var undead = master.Keywords.AddNew("ActorTypeUndead");
        var a = master.Npcs.AddNew("A");
        var b = master.Npcs.AddNew("B");
        var sword = master.Weapons.AddNew("Sword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new Edit(b.FormKey, new AddKeyword(new KeywordForm(undead.FormKey))),
            new Edit(a.FormKey, new AddKeyword(new KeywordForm(undead.FormKey))),
            new Edit(a.FormKey, new DistributeItem(sword.FormKey, Count: 2)),
            new Edit(b.FormKey, new AddKeyword(new RuntimeKeyword("PS_Cursed"))),
        ];
        var records = new IRecordContext[] { modlist.Context(a), modlist.Context(b) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        static string Tilde(FormKey k) => $"0x{k.ID:X}~Skyrim.esm";

        writer.CanExpress(new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("PS_Cursed"))), records[a.FormKey]).ShouldBeTrue();
        writer.CanExpress(new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("Two Words"))), records[a.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("0x800"))), records[a.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Out")).Files.ShouldBe(["Out_DISTR.ini"]);

        output.Lines("Out_DISTR.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"Item = {Tilde(sword.FormKey)}|NONE|{Tilde(a.FormKey)}|NONE|NONE|2",
            $"Keyword = ActorTypeUndead|NONE|{Tilde(a.FormKey)},{Tilde(b.FormKey)}",
            $"Keyword = PS_Cursed|NONE|{Tilde(b.FormKey)}",
        ]);
    }
}
