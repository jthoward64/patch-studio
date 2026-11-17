// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ManualEditsTests
{
    [Fact]
    public void MakesAnEditPerChangeAndSkipsWhatNoWriterCanExpress()
    {
        var armor = FakeRecords.Armor("ManualArmor", "Cuirass");
        var writer = new EspWriter(GameRelease.SkyrimSE, null!, Mutagen.Bethesda.Strings.Language.English);
        var request = new EditRequest("Plate", "", "[H]", new Dictionary<RecordField, double> { [RecordField.Weight] = 12, [RecordField.Damage] = 3 });

        var step = ManualEdits.For([armor], request, [writer]);

        step.Actions.ShouldBe(
        [
            new AddManualEdit(new SetName(armor.FormKey, "Plate")),
            new AddManualEdit(new AddNameTag(armor.FormKey, NameTagPosition.Suffix, "[H]")),
            new AddManualEdit(new SetField(armor.FormKey, RecordField.Weight, 12)),
        ]);
        step.Skipped.ShouldBe(1);
        var replay = ProjectReplay.Replay(step.Actions, PatcherSessions.Open([], null!), _ => armor);
        ManualEdits.Clear(replay, new HashSet<Mutagen.Bethesda.Plugins.FormKey> { armor.FormKey }).Count.ShouldBe(3);
    }
}
