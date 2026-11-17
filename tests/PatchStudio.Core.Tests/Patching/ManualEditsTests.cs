// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ManualEditsTests
{
    private static readonly EspWriter Writer = new(GameRelease.SkyrimSE, null!, Mutagen.Bethesda.Strings.Language.English);

    [Fact]
    public void SettingAFieldReplacesTheRecordsManualValueAndSkipsARecordNoWriterCanExpressItOn()
    {
        var armor = FakeRecords.Armor("ManualReplace", "Cuirass");
        var replay = Replay(armor, new SetField(armor.FormKey, RecordField.Weight, 10));

        var weight = ManualEdits.SetField([armor], replay, RecordField.Weight, 12, [Writer]);

        weight.Actions.ShouldBe(
        [
            new RemoveManualEdit(new SetField(armor.FormKey, RecordField.Weight, 10)),
            new AddManualEdit(new SetField(armor.FormKey, RecordField.Weight, 12)),
        ]);
        weight.Skipped.ShouldBe(0);
        var damage = ManualEdits.SetField([armor], replay, RecordField.Damage, 3, [Writer]);
        (damage.Actions.Count, damage.Skipped).ShouldBe((0, 1));
    }

    [Fact]
    public void ClearingANameOrTagTakesBackOnlyThatManualEdit()
    {
        var armor = FakeRecords.Armor("ManualClear", "Cuirass");
        var replay = Replay(armor, new SetName(armor.FormKey, "Plate"), new AddNameTag(armor.FormKey, NameTagPosition.Prefix, "[H]"));

        ManualEdits.SetName([armor], replay, null, [Writer]).Actions.ShouldBe([new RemoveManualEdit(new SetName(armor.FormKey, "Plate"))]);
        ManualEdits.SetTag([armor], replay, NameTagPosition.Suffix, null, [Writer]).Actions.ShouldBeEmpty();
        ManualEdits.Clear(replay, new HashSet<Mutagen.Bethesda.Plugins.FormKey> { armor.FormKey }).Count.ShouldBe(2);
    }

    [Fact]
    public void KnowsWhatTheSelectionHoldsWithTheProjectsEditsApplied()
    {
        var plate = FakeRecords.Armor("ManualStatePlate", "Plate");
        var helmet = FakeRecords.Armor("ManualStateHelmet", "Helmet");
        ((Armor)plate.Record).Weight = 30;
        ((Armor)helmet.Record).Weight = 5;
        ((Armor)plate.Record).Value = 100;
        ((Armor)helmet.Record).Value = 100;
        var replay = ProjectReplay.Replay(
            [new AddManualEdit(new SetField(helmet.FormKey, RecordField.Weight, 30)), new AddManualEdit(new AddNameTag(plate.FormKey, NameTagPosition.Prefix, "[H]"))],
            PatcherSessions.Open([], null!),
            r => r == plate.FormKey ? plate : helmet);

        var state = ManualEdits.State([plate, helmet], replay, GameRelease.SkyrimSE);

        state.Names.ShouldBe(["Plate", "Helmet"], ignoreOrder: true);
        state.Prefixes.ShouldBe(["[H]", null], ignoreOrder: true);
        state.Suffixes.ShouldBe([null]);
        state.Fields[RecordField.Weight].ShouldBe([30]);
        state.Fields[RecordField.Value].ShouldBe([100]);
        state.Fields.ContainsKey(RecordField.Damage).ShouldBeFalse();
    }

    private static ReplayResult Replay(Contract.IRecordContext record, params Edit[] edits) =>
        ProjectReplay.Replay([.. edits.Select(e => new AddManualEdit(e))], PatcherSessions.Open([], null!), _ => record);
}
