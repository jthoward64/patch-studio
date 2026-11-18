// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ModlistContextTests
{
    [Fact]
    public void ResolvesKeywordsFilesAndWinningRecordCopies()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        cuirass.Keywords = [heavy.ToLink()];
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Name = "Rusty Cuirass";
        tree.Dir($"{mods}/Patch");
        patch.WriteToBinary(tree.Path($"{mods}/Patch/Patch.esp"));
        tree.File($"{mods}/Patch/SKSE/Plugins/Rules/a.json", "{}");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n"));
        var kinds = RecordKinds.For(GameRelease.SkyrimSE).ToDictionary(k => k.Name);

        var modlist = new ModlistContext(data, RecordCatalog.Read(data, kinds["Keyword"]));
        var armors = RecordCatalog.Read(data, kinds["Armor"]);
        var records = new RecordStore(data).Get(kinds["Armor"], armors.Records);

        modlist.Release.ShouldBe(GameRelease.SkyrimSE);
        modlist.IsActive(ModKey.FromFileName("Patch.esp")).ShouldBeTrue();
        modlist.ActivePlugin("PATCH.ESP").ShouldBe(ModKey.FromFileName("Patch.esp"));
        modlist.ActivePlugin("Missing.esp").ShouldBeNull();
        modlist.FindKeyword("armorheavy").ShouldBe(heavy.FormKey);
        modlist.KeywordEditorId(heavy.FormKey).ShouldBe("ArmorHeavy");
        modlist.FindKeyword("Missing").ShouldBeNull();
        modlist.FilesUnder("SKSE/Plugins/Rules").ShouldHaveSingleItem().ShouldBe("SKSE/Plugins/Rules/a.json", StringCompareShould.IgnoreCase);
        using (var reader = new StreamReader(modlist.OpenFile("SKSE\\Plugins\\Rules\\A.JSON")!))
        {
            reader.ReadToEnd().ShouldBe("{}");
        }
        var copy = records.ShouldHaveSingleItem().Value.ShouldBeOfType<Armor>();
        copy.Name!.String.ShouldBe("Rusty Cuirass");
        var context = modlist.ContextOf(copy, kinds["Armor"], ModKey.FromFileName("Patch.esp"));
        context.HasKeyword("ArmorHeavy").ShouldBeTrue();
        context.RecordType.ShouldBe("Armor");
    }
}
