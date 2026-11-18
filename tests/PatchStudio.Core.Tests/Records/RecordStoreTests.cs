// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Exceptions;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordStoreTests
{
    [Fact]
    public void LeavesOutARecordMutagenCannotCopyAndKeepsTheRest()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var good = master.Armors.AddNew("Good");
        var broken = master.Armors.AddNew("Broken");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
        // as Mutagen fails on a Fallout 4 object template property it does not read
        var store = new RecordStore(data, r => r.FormKey == broken.FormKey ? throw RecordException.Enrich(new NotImplementedException(), r) : r.DeepCopy());

        var records = store.Get(armor, RecordCatalog.Read(data, armor).Records);

        records.Keys.ShouldBe([good.FormKey]);
    }

    [Fact]
    public void ReadsARecordItCannotCopyOnce()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Good");
        var broken = master.Armors.AddNew("Broken");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
        var tries = 0;
        var store = new RecordStore(data, r =>
        {
            if (r.FormKey != broken.FormKey)
            {
                return r.DeepCopy();
            }
            Interlocked.Increment(ref tries);
            throw RecordException.Enrich(new NotImplementedException(), r);
        });
        var records = RecordCatalog.Read(data, armor).Records;

        store.Get(armor, records);
        store.Get(armor, records);

        tries.ShouldBe(1);
    }
}
