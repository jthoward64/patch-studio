// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class DfReadBackTests
{
    [Fact]
    public void DescriptionsReadBackAsTheSameDescriptionsAboveAnInstalledLineForTheSameForm()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var plate = master.Armors.AddNew("Plate");
        var coin = master.MiscItems.AddNew("Coin");
        var tome = master.Books.AddNew("Tome");
        TestModlist Modlist()
        {
            var modlist = new TestModlist(GameRelease.SkyrimSE, master);
            modlist.Binary["SKSE/Plugins/DescriptionFramework.dll"] = [];
            modlist.Files["A_DESC.ini"] = $"0x{plate.FormKey.ID:X}~Skyrim.esm|Installed|7";
            return modlist;
        }
        (IMajorRecordGetter, Change)[] edits =
        [
            (plate, new SetDescription("Mine")),
            (coin, new SetDescription("Shiny, round; \"old\"")),
            (tome, new SetDescription("Ünïcode ✓")),
        ];
        var readBack = new WriterReadBack("df", Modlist);

        readBack.Write(edits);

        readBack.ShouldExpandAsWritten(edits);
    }
}
