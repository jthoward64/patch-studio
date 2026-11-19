// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class ArmorRacesTests
{
    [Fact]
    public void AnArmorIsBuiltForItsAddonsRacesAndAnAddonForItsOwn()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var nord = master.Races.AddNew("NordRace");
        nord.Name = "Nord";
        var khajiit = master.Races.AddNew("KhajiitRace");
        var argonian = master.Races.AddNew("ArgonianRace");
        argonian.Name = "Argonian";
        var human = master.ArmorAddons.AddNew("HumanAA");
        human.Race.SetTo(nord);
        human.AdditionalRaces.Add(khajiit);
        var lizard = master.ArmorAddons.AddNew("LizardAA");
        lizard.Race.SetTo(argonian);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Armature.Add(human);
        cuirass.Armature.Add(lizard);
        var ring = master.Armors.AddNew("Ring");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var records = new RecordResolver(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), RecordKinds.For(GameRelease.SkyrimSE));
        var armor = records.Kind("Armor");
        var addon = records.Kind("ArmorAddon");

        var armors = ArmorRaces.Of(records, armor, records.Catalog(armor).Records);
        var addons = ArmorRaces.Of(records, addon, records.Catalog(addon).Records);

        armors.ByRecord[cuirass.FormKey].ShouldBe([nord.FormKey, khajiit.FormKey, argonian.FormKey], ignoreOrder: true);
        armors.ByRecord[ring.FormKey].ShouldBeEmpty();
        armors.Races.Values.Select(r => (r.EditorId, r.Name)).ShouldBe([("NordRace", "Nord"), ("KhajiitRace", null), ("ArgonianRace", "Argonian")], ignoreOrder: true);
        addons.ByRecord[lizard.FormKey].ShouldBe([argonian.FormKey]);
        armor.Raced.ShouldBeTrue();
        records.Kind("Weapon").Raced.ShouldBeFalse();
    }
}
