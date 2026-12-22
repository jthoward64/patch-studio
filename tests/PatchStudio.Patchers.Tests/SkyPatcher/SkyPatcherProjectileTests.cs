// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherProjectileTests
{
    private const string Root = "SKSE/Plugins/SkyPatcher";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AProjectilesSpeedRangeAndGravityAreSetThenMultipliedAndAmmoTakesANewProjectileOfThatTypeOnly()
    {
        var arrow = _master.Projectiles.AddNew("ArrowProjectile");
        arrow.Speed = 5000;
        arrow.Range = 100;
        arrow.Gravity = 0.3f;
        var bolt = _master.Projectiles.AddNew("BoltProjectile");
        var quiver = _master.Ammunitions.AddNew("IronArrow");
        var bundle = _master.Ammunitions.AddNew("SteelArrow");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = "[Patcher]\niEnableProjectilePatching=1\niEnableAmmoPatching=1\n";
        modlist.Files[$"{Root}/projectile/a.ini"] = $"filterByProjectiles={Pipe(arrow)}:speedMult=2:range=3000:gravity=0.5:gravityMult=0.5:sound=x";
        modlist.Files[$"{Root}/ammo/a.ini"] = string.Join('\n',
            $"filterByAmmos={Pipe(quiver)}:setNewProjectile={Pipe(bolt)}:speed=9",
            $"filterByAmmos={Pipe(bundle)}:setNewProjectile={Pipe(quiver)}");
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        IEnumerable<Change> Of(IMajorRecordGetter record) => layer.ExpandDeclared(modlist.Context(record)).Select(e => e.Change).Where(c => c is not FrameworkAction);

        Of(arrow).ShouldBe(
            [new SetField(RecordField.ProjectileSpeed, 10000), new SetField(RecordField.ProjectileRange, 3000), new SetField(RecordField.Gravity, 0.25)],
            ignoreOrder: true);
        Of(quiver).ShouldBe([new SetLink(RecordLink.Projectile, bolt.FormKey)]);
        Of(bundle).ShouldBeEmpty();
        layer.Problems.Select(p => p.Text).ShouldBe(
        [
            $"unsupported actions (sound); not applied: 1 lines, such as {Root}/projectile/a.ini:1",
            $"unsupported actions (speed); not applied: 1 lines, such as {Root}/ammo/a.ini:1",
        ], ignoreOrder: true);
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";
}
