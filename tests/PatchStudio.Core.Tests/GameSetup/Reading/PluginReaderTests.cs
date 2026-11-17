// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Strings;
using PatchStudio.Core.GameSetup;
using PatchStudio.Core.GameSetup.Reading;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.Reading;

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
}
