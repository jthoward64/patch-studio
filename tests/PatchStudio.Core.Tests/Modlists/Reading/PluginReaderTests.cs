// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Strings;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Reading;

public sealed class PluginReaderTests
{
    [Theory]
    [InlineData("ENGLISH", Language.English, "Iron Cuirass")]
    [InlineData("GERMAN", Language.German, "Eisenkürass")]
    public void OpensPluginsWithStringsInTheGamesLanguage(string configured, Language language, string name)
    {
        using var tree = new TempTree();
        var key = ModKey.FromFileName("Localized.esp");
        var mod = new SkyrimMod(key, SkyrimRelease.SkyrimSE) { UsingLocalization = true };
        var armor = mod.Armors.AddNew("IronCuirass");
        armor.Name = new TranslatedString(Language.English, "Iron Cuirass");
        armor.Name.Set(Language.German, "Eisenkürass");
        tree.Dir("build");
        mod.WriteToBinary(tree.Path("build/Localized.esp"));
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Plugin");
        File.Copy(tree.Path("build/Localized.esp"), tree.Path($"{mods}/Plugin/Localized.esp"));
        tree.Dir($"{mods}/Translation/Strings");
        foreach (var strings in Directory.GetFiles(tree.Path("build/Strings")))
        {
            File.Copy(strings, tree.Path($"{mods}/Translation/Strings/{Path.GetFileName(strings)}"));
        }
        tree.File("game/Skyrim_Default.ini", $"[General]\nsLanguage={configured}\n");

        var reader = new PluginReader(GameData.Load(TestAmethyst.Profile(tree, "+Translation\n+Plugin\n")));
        using var plugin = reader.Open(key);

        reader.Language.ShouldBe(language);
        ((ISkyrimModGetter)plugin).Armors.ShouldHaveSingleItem().Name?.String.ShouldBe(name);
    }

    [Fact]
    public void HeadersListEveryRecordNestedOrNotAndARepeatedFormKeyAsOftenAsThePluginHasIt()
    {
        using var tree = new TempTree();
        var key = ModKey.FromFileName("Meadow.esp");
        var mod = new SkyrimMod(key, SkyrimRelease.SkyrimSE);
        var first = mod.Grasses.AddNew("FirstGrass");
        var second = mod.Grasses.AddNew("SecondGrass");
        var list = mod.LeveledItems.AddNew("Loot");
        var topic = mod.DialogTopics.AddNew("Greeting");
        var response = new DialogResponses(mod);
        topic.Responses.Add(response);
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Meadow");
        var path = tree.Path($"{mods}/Meadow/Meadow.esp");
        mod.WriteToBinary(path);
        // the second grass's header written with the first's FormID, as some broken plugins carry
        var bytes = File.ReadAllBytes(path);
        var header = Enumerable.Range(0, bytes.Length - 16).Single(i =>
            bytes.AsSpan(i, 4).SequenceEqual("GRAS"u8) && BitConverter.ToUInt32(bytes, i + 12) == second.FormKey.ID);
        BitConverter.GetBytes(first.FormKey.ID).CopyTo(bytes, header + 12);
        File.WriteAllBytes(path, bytes);

        var headers = new PluginReader(GameData.Load(TestAmethyst.Profile(tree, "+Meadow\n"))).Headers(key);

        headers.Select(h => (h.FormKey, h.Type.ToString())).ShouldBe(
            [(first.FormKey, "GRAS"), (first.FormKey, "GRAS"), (list.FormKey, "LVLI"), (topic.FormKey, "DIAL"), (response.FormKey, "INFO")], ignoreOrder: true);
    }

    [Fact]
    public void ReadersOverTheSameGameDataShareOneDataFolder()
    {
        using var tree = new TempTree();
        var key = ModKey.FromFileName("Armory.esp");
        var mod = new SkyrimMod(key, SkyrimRelease.SkyrimSE);
        mod.Armors.AddNew("IronCuirass");
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Armory");
        mod.WriteToBinary(tree.Path($"{mods}/Armory/Armory.esp"));
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Armory\n"));

        var first = new PluginReader(data);
        var second = new PluginReader(data);
        using var fromFirst = first.Open(key);
        using var fromSecond = second.Open(key);

        second.Parameters.FileSystem.ShouldBeSameAs(first.Parameters.FileSystem);
        ((ISkyrimModGetter)fromFirst).Armors.ShouldHaveSingleItem().EditorID.ShouldBe("IronCuirass");
        ((ISkyrimModGetter)fromSecond).Armors.ShouldHaveSingleItem().EditorID.ShouldBe("IronCuirass");
    }
}
