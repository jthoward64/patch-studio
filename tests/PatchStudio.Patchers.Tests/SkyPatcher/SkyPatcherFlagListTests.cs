// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherFlagListTests
{
    private const string Root = "SKSE/Plugins/SkyPatcher";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AMagicEffectSetsItsFlagsBeforeRemovingThemAndAnNpcRemovesBeforeSettingEachNameInAnyCase()
    {
        var fire = _master.MagicEffects.AddNew("FireDamage");
        var guard = _master.Npcs.AddNew("Guard");
        guard.Configuration.Flags = NpcConfiguration.Flag.Unique;
        var (modlist, layer) = Layer(
            ("magicEffect", $"filterByMgefs={Pipe(fire)}:setFlags=PowerAffectsMagnitude,hideinui,unknown:removeFlags=HideInUI"),
            ("npc", $"filterByNpcs={Pipe(guard)}:setFlags=DoesntAffectStealthMeter,unique:removeFlags=Unique,IsGhost"));

        Of(modlist, layer, fire).ShouldBe([new SetRecordFlag(RecordFlagKind.PowerAffectsMagnitude, true)]);
        Of(modlist, layer, guard).ShouldBe([new SetRecordFlag(RecordFlagKind.DoesntAffectStealthMeter, true)]);
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void AnNpcFlagNoChangeHereSetsCarriesItsKeyWhole()
    {
        var guard = _master.Npcs.AddNew("Guard");
        var (modlist, layer) = Layer(("npc", $"filterByNpcs={Pipe(guard)}:setFlags=female,essential:removeFlags=respawn"));

        Of(modlist, layer, guard).ShouldBeEmpty();
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("(setFlags)");
    }

    private (TestModlist Modlist, IRuntimeLayer Layer) Layer(params (string Folder, string Line)[] files)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = "[Patcher]\niEnableNPCPatching=1\niEnableMagicEffectPatching=1\n";
        foreach (var (folder, line) in files)
        {
            modlist.Files[$"{Root}/{folder}/a.ini"] = line;
        }
        return (modlist, BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem());
    }

    private static IEnumerable<Change> Of(TestModlist modlist, IRuntimeLayer layer, IMajorRecordGetter record) =>
        layer.ExpandDeclared(modlist.Context(record)).Select(e => e.Change).Where(c => c is not FrameworkAction);

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";
}
