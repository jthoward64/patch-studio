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
