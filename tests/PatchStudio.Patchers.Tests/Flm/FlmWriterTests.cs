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
        var writer = Patchers.Open("flm", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits = [new AddToFormList(list.FormKey, b.FormKey), new AddToFormList(list.FormKey, a.FormKey)];
        var records = new Dictionary<FormKey, IRecordContext> { [list.FormKey] = modlist.Context(list) };
        using var output = new TempDirectory();

        writer.CanExpress(edits[0], records[list.FormKey]).ShouldBeTrue();
        writer.Write(new WriteRequest(edits, records, modlist, output.Path, "Out")).Files.ShouldBe(["Out_FLM.ini"]);

        output.Lines("Out_FLM.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"FormList = 0x{list.FormKey.ID:X}~Skyrim.esm|0x{a.FormKey.ID:X}~Skyrim.esm, 0x{b.FormKey.ID:X}~Skyrim.esm",
        ]);
    }
}
