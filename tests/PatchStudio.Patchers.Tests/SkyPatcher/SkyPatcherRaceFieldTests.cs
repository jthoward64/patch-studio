// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherRaceFieldTests
{
    private const string Root = "SKSE/Plugins/SkyPatcher";

    [Fact]
    public void ARacesNumbersAreSetThenMultipliedItsHeightsWeightsAndMovementSetAndAnUnreadableNumberChangesNothing()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var nord = master.Races.AddNew("NordRace");
        nord.UnarmedReach = 100;
        nord.Regen[BasicStat.Stamina] = 5;
        nord.Height = new GenderedItem<float>(1, 1);
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files[$"{Root}.ini"] = "[Patcher]\niEnableRacePatching=1\n";
        modlist.Files[$"{Root}/race/a.ini"] =
            $"filterByRaces={Pipe(nord)}:reachUnarmedMult=1.5:startingHealth=80:startingHealthMult=2:regenStaminaMult=2:heightFemale=0.97:accelerationAngularRate=0.5:aimAngleTolerance=x:skin=null";
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(nord)).Select(e => e.Change).Where(c => c is not FrameworkAction).ShouldBe(
        [
            new SetField(RecordField.UnarmedReach, 150), new SetField(RecordField.StartingHealth, 160), new SetField(RecordField.StaminaRegen, 10),
            new SetField(RecordField.FemaleHeight, 0.97), new SetField(RecordField.AngularAccelerationRate, 0.5),
        ], ignoreOrder: true);
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("(skin)");
    }

    private static string Pipe(Race record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";
}
