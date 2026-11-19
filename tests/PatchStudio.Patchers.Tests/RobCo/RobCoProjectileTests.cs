// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.RobCo;

public sealed class RobCoProjectileTests
{
    private const string Root = "F4SE/Plugins/RobCo_Patcher";

    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);

    [Fact]
    public void AmmoTakesANewProjectileOfThatTypeOnlyAndNullNamesNone()
    {
        var laser = _master.Projectiles.AddNew("LaserProjectile");
        var round = _master.Ammunitions.AddNew("Ammo10mm");
        var cell = _master.Ammunitions.AddNew("AmmoFusionCell");
        var shell = _master.Ammunitions.AddNew("AmmoShotgunShell");
        var modlist = new TestModlist(GameRelease.Fallout4, _master);
        modlist.Files[$"{Root}.ini"] = "[Patcher]\niEnableAmmoPatching=1\n";
        modlist.Files[$"{Root}/ammo/a.ini"] = string.Join('\n',
            $"filterByAmmos={Pipe(round)}:setNewProjectile={Pipe(laser)}",
            $"filterByAmmos={Pipe(cell)}:setNewProjectile={Pipe(shell)}",
            $"filterByAmmos={Pipe(shell)}:setNewProjectile=null");
        var layer = BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem();
        IEnumerable<Change> Of(IMajorRecordGetter record) => layer.ExpandDeclared(modlist.Context(record)).Select(e => e.Change);

        Of(round).ShouldBe([new SetLink(RecordLink.Projectile, laser.FormKey)]);
        Of(cell).ShouldBeEmpty();
        Of(shell).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";
}
