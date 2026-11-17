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
        var writer = Patchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new AddKeyword(b.FormKey, new KeywordForm(undead.FormKey)),
            new AddKeyword(a.FormKey, new KeywordForm(undead.FormKey)),
            new DistributeItem(a.FormKey, sword.FormKey, Count: 2),
        ];
        var records = new IRecordContext[] { modlist.Context(a), modlist.Context(b) }.ToDictionary(r => r.FormKey);
        using var output = new TempDirectory();
        static string Tilde(FormKey k) => $"0x{k.ID:X}~Skyrim.esm";

        writer.CanExpress(new AddKeyword(a.FormKey, new RuntimeKeyword("Unknown")), records[a.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, output.Path, "Out")).Files.ShouldBe(["Out_DISTR.ini"]);

        output.Lines("Out_DISTR.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"Item = {Tilde(sword.FormKey)}|NONE|{Tilde(a.FormKey)}|NONE|NONE|2",
            $"Keyword = ActorTypeUndead|NONE|{Tilde(a.FormKey)},{Tilde(b.FormKey)}",
        ]);
    }
}
