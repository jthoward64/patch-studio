// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Tests.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class RuntimeConflictsTests
{
    [Fact]
    public void FlagsPluginEditsARuntimeFrameworkUndoes()
    {
        var armor = FakeRecords.Armor("ConflictArmor", "Hood");
        var keyword = new KeywordForm(FakeRecords.Keyword("ConflictKeyword"));
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var esp = new EspWriter(GameRelease.SkyrimSE, null!, Mutagen.Bethesda.Strings.Language.English);
        AppliedEdit[] edits =
        [
            new(new RemoveKeyword(armor.FormKey, keyword), new ManualOrigin()),
            new(new SetField(armor.FormKey, RecordField.Weight, 1), new ManualOrigin()),
        ];
        var plan = ExportPlan.Make(edits, [esp], records);

        var conflicts = RuntimeConflicts.Find(plan, _ => [new AddKeyword(armor.FormKey, keyword)], records);

        conflicts.ShouldHaveSingleItem().ShouldBe("Hood: a runtime framework adds the keyword back, so the plugin's keyword removal does not last");
    }
}
