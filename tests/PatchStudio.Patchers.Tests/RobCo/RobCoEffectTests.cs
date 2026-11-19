// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.RobCo;

/// <summary>RobCo Patcher's ingestible effect filters and changes (object_alch.cpp).</summary>
public sealed class RobCoEffectTests
{
    private const string Root = "F4SE/Plugins/RobCo_Patcher";

    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly TestModlist _modlist;

    public RobCoEffectTests()
    {
        _modlist = new TestModlist(GameRelease.Fallout4, _master);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableIngestiblePatching=1\n";
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private static Effect Effect(IMagicEffectGetter effect, float magnitude) => new() { BaseEffect = effect.ToNullableLink(), Data = new EffectData { Magnitude = magnitude } };

    private IReadOnlyList<Change> Changes(IMajorRecordGetter record) =>
        [.. BuiltPatchers.Open("robco", _modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(_modlist.Context(record)).Select(e => e.Change)];

    [Fact]
    public void IngestiblesClearRemoveAndChangeEffectsMatchedByTheirEffectsAsEarlierLinesLeaveThemWhileAddingStaysAsWritten()
    {
        var heal = _master.MagicEffects.AddNew("Heal");
        var rads = _master.MagicEffects.AddNew("Rads");
        var stimpak = _master.Ingestibles.AddNew("Stimpak");
        stimpak.Effects.AddRange([Effect(heal, 10), Effect(rads, 5)]);
        var jet = _master.Ingestibles.AddNew("Jet");
        jet.Effects.Add(Effect(rads, 5));
        var buffout = _master.Ingestibles.AddNew("Buffout");
        buffout.Effects.Add(Effect(heal, 1));
        const string Unresolved = "Fallout4.esm|FFFFFE";
        _modlist.Files[$"{Root}/ingestible/a.ini"] = string.Join('\n',
            $"filterByAlchs={Pipe(stimpak)}:clear=no:mgefsToRemove={Pipe(rads)}:mgefsToAdd={Pipe(rads)}~1~1~1:mgefsToChange={Pipe(heal)}~20~null~3,{Pipe(heal)}~NULL~1~1,{Pipe(heal)}~1~1",
            $"filterByMgefs={Pipe(rads)},{Unresolved}:clear=yes",
            $"filterByMgefs={Pipe(rads)}:filterByMgefsExcluded={Pipe(heal)}:clear=Yes",
            $"filterByMgefsOr={Unresolved},{Pipe(heal)}:mgefsToChange={Pipe(heal)}~null~7~null");

        Changes(stimpak).ShouldBe([new RemoveEffect(rads.FormKey), new SetEffectValues(heal.FormKey, 20, 3, null), new SetEffectValues(heal.FormKey, null, null, 7)]);
        Changes(jet).ShouldBe([new ClearEffects()]);
        Changes(buffout).ShouldBe([new SetEffectValues(heal.FormKey, null, null, 7)]);
        BuiltPatchers.Open("robco", _modlist).RuntimeLayers.ShouldHaveSingleItem().Matches(_modlist.Context(stimpak)).First().Changes.Select(c => c.Change)
            .ShouldContain(new FrameworkAction("robco", "mgefsToAdd", $"{Pipe(rads)}~1~1~1"));
    }
}
