// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherWriterTests
{
    [Fact]
    public void WritesOneLinePerRecordWithSkyPatchersShapesUnderTheGroupInAFileNamedForThePatchedPlugin()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var light = master.Keywords.AddNew("ArmorLight");
        var helmet = master.Armors.AddNew("Helmet");
        helmet.Name = "Helmet";
        helmet.Keywords = [heavy.ToLink()];
        var list = master.LeveledItems.AddNew("LL");
        var outfit = master.Outfits.AddNew("Outfit");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableArmorPatching=1\niEnableLeveledListPatching=2\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        static string Pipe(FormKey k) => $"Skyrim.esm|{k.ID:X}";
        Edit[] edits =
        [
            new RemoveKeyword(helmet.FormKey, new KeywordForm(heavy.FormKey)),
            new AddKeyword(helmet.FormKey, new KeywordForm(light.FormKey)),
            new AddNameTag(helmet.FormKey, NameTagPosition.Prefix, "[L]"),
            new DistributeItem(list.FormKey, helmet.FormKey, 3, 1),
            new DistributeItem(outfit.FormKey, helmet.FormKey),
        ];
        var records = new IRecordContext[] { modlist.Context(helmet), modlist.Context(list), modlist.Context(outfit) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new SetName(helmet.FormKey, "Helm: Steel"), records[helmet.FormKey]).ShouldBeFalse();
        var result = writer.Write(new WriteRequest(edits, records, modlist, output.Root, "SLA - Skyrim", "SLA", master.ModKey));
        var ungrouped = writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Out"));

        const string Root = "SKSE/Plugins/SkyPatcher";
        result.Files.ShouldBe([$"{Root}/armor/SLA/Skyrim.esm.ini", $"{Root}/leveledList/SLA/Skyrim.esm.ini", $"{Root}/outfit/SLA/Skyrim.esm.ini"]);
        result.Problems.ShouldHaveSingleItem().ShouldStartWith("outfit: iEnableOutfitPatching");
        ungrouped.Files.ShouldBeEmpty();
        ungrouped.Problems.ShouldBe(["SkyPatcher writes a file per group and patched plugin"]);
        output.Lines($"{Root}/armor/SLA/Skyrim.esm.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"filterByArmors={Pipe(helmet.FormKey)}:keywordsToAdd={Pipe(light.FormKey)}:keywordsToRemove={Pipe(heavy.FormKey)}:fullName=~[L] Helmet~",
        ]);
        output.Lines($"{Root}/leveledList/SLA/Skyrim.esm.ini").Skip(1).ShouldBe([$"filterByLLs={Pipe(list.FormKey)}:addToLLs={Pipe(helmet.FormKey)}~3~1"]);
        output.Lines($"{Root}/outfit/SLA/Skyrim.esm.ini").Skip(1).ShouldBe([$"filterByOutfits={Pipe(outfit.FormKey)}:formsToAdd={Pipe(helmet.FormKey)}"]);
    }
}
