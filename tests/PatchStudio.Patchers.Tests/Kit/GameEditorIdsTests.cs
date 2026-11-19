// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records;
using PatchStudio.Patchers.Kit;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class GameEditorIdsTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _patch = new(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void WithTweaksANameAnOverrideDroppedStillFindsItsFormAndOfTwoFormsSharingANameTheEarlierWins()
    {
        var spell = _master.Spells.AddNew("ConjureDremoraLord");
        var boots = _master.Armors.AddNew("ArmorStormcloakBoots");
        _patch.Spells.GetOrAddAsOverride(spell).EditorID = "ODN_ConjureDremoraLord";
        _patch.Armors.AddNew("ArmorStormcloakBoots");
        var modlist = Tweaked(new TestModlist(GameRelease.SkyrimSE, _master, _patch));

        var ids = new GameEditorIds(modlist);

        ids.Find("ConjureDremoraLord").ShouldBe(spell.FormKey);
        ids.Find("odn_conjuredremoralord").ShouldBe(spell.FormKey);
        ids.Find("ArmorStormcloakBoots").ShouldBe(boots.FormKey);
        ids.Find("Missing").ShouldBeNull();
    }

    [Fact]
    public void WithoutTweaksOnlyTheTypesTheGameKeepsAreFoundEvenWhenAnotherTypeTookTheNameFirst()
    {
        _master.Spells.AddNew("FireBolt");
        _master.MiscItems.AddNew("NordRace");
        var race = _patch.Races.AddNew("NordRace");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _patch);

        var ids = new GameEditorIds(modlist);

        ids.Find("FireBolt").ShouldBeNull();
        ids.Find("NordRace").ShouldBe(race.FormKey);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("[Fixes]\nbLoadEditorIDs = false", false)]
    [InlineData("[fixes]\nBLOADEDITORIDS = Off", false)]
    [InlineData("[Fixes]\nbLoadEditorIDs = maybe", true)]
    [InlineData("[Fixes]\nbLoadEditorIDs =", true)]
    [InlineData("[Fixes]\nbLoadEditorIDs = 1\nbLoadEditorIDs = 0", false)]
    [InlineData("[Fixes]\nLoad EditorIDs = 0", false)]
    [InlineData("[Fixes]\nLoad EditorIDs = 0\nbLoadEditorIDs = 1", false)]
    [InlineData("[Fixes]\nbDistantRefLoadCrash = true\nLoad EditorIDs = 0", true)]
    public void ReadsTweaksLoadEditorIdsSwitchAsTweaksDoes(string? ini, bool loads)
    {
        var spell = _master.Spells.AddNew("FireBolt");
        var modlist = Tweaked(new TestModlist(GameRelease.SkyrimSE, _master));
        if (ini is not null)
        {
            modlist.Files["SKSE/Plugins/po3_Tweaks.ini"] = ini;
        }

        new GameEditorIds(modlist).Find("FireBolt").ShouldBe(loads ? spell.FormKey : null);
    }

    [Fact]
    public void Fallout4FindsTheFirstFormOfAnyType()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        var misc = master.MiscItems.AddNew("Shared");
        master.Weapons.AddNew("Shared");

        new GameEditorIds(new TestModlist(GameRelease.Fallout4, master)).Find("Shared").ShouldBe(misc.FormKey);
    }

    [Fact]
    public void EveryTypeNamedForSkyrimsMapIsASkyrimRecordType() =>
        GameEditorIds.SkyrimTypes(tweaks: true).Except(RecordKinds.For(GameRelease.SkyrimSE).Select(k => k.Name)).ShouldBeEmpty();

    [Theory]
    [InlineData(null, true, true)]
    [InlineData("", false, false)]
    [InlineData("yes", false, true)]
    [InlineData("1x", false, true)]
    [InlineData("No", true, false)]
    [InlineData("on", false, true)]
    [InlineData("OFF", true, false)]
    [InlineData("o", true, true)]
    [InlineData(" true", false, false)]
    public void ReadsABoolAsSimpleIniDoes(string? value, bool fallback, bool expected) => SimpleIniBool.Read(value, fallback).ShouldBe(expected);

    private static TestModlist Tweaked(TestModlist modlist)
    {
        modlist.Binary[Po3Tweaks.Path] = [];
        return modlist;
    }
}
