// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class DirtyEditsTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Fallout4.esm");
    private static readonly ModKey Houses = ModKey.FromFileName("Houses.esp");
    private static readonly FormKey Floor = new(Base, 0x10);
    private static readonly FormKey Yard = new(Base, 0x11);
    private static readonly FormKey Chair = new(Base, 0x20);
    private static readonly RecordSubject Door = new(new FormKey(Base, 0x21), "PlacedObject");

    [Fact]
    public void APluginsDeletedNavmeshesAreAFindingOfTheirOwnWithWhatStillPointsAtThem()
    {
        var modlist = new Dirty(
            [new(Houses, Floor, "NavigationMesh"), new(Houses, Chair, "PlacedObject"), new(Houses, Yard, "NavigationMesh")],
            [new(Houses, Floor, [Door]), new(Houses, Yard, [Door])]);

        var findings = Run(modlist);

        findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text)).ShouldBe(
        [
            (HealthLevel.Warning, "DeletedNavmeshes",
                "Houses.esp deletes navmeshes of its masters (2), which can break the game where characters use them. Restore them from the plugin that adds them, or use a patch that restores them. Cleaning the plugin in xEdit does not restore navmeshes. Records that still point to them: 1, listed after the navmeshes."),
            (HealthLevel.Warning, "DeletedRecords",
                "Houses.esp deletes records of its masters (1). If another plugin still uses a deleted record, the game can break. Cleaning the plugin in xEdit restores deleted placed records and disables them instead."),
        ]);
        findings[0].Subjects.ShouldBe([new PluginSubject(Houses), new RecordSubject(Floor, "NavigationMesh"), new RecordSubject(Yard, "NavigationMesh"), Door]);
        findings[1].Subjects.ShouldBe([new PluginSubject(Houses), new RecordSubject(Chair, "PlacedObject")]);
    }

    [Fact]
    public void ANavmeshBroughtBackStaysAmongTheDeletedRecordsAndOneNothingPointsAtSaysNoMore()
    {
        Run(new Dirty([new(Houses, Floor, "NavigationMesh")], [])).ShouldHaveSingleItem().Code.ShouldBe("DeletedRecords");
        ((PatcherText)Run(new Dirty([new(Houses, Floor, "NavigationMesh")], [new(Houses, Floor, [])])).ShouldHaveSingleItem().Problem).Text.ShouldEndWith("does not restore navmeshes.", Case.Sensitive);
    }

    private static IReadOnlyList<Finding> Run(Dirty modlist) =>
        BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "dirty").RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject())).Findings;

    private sealed class Dirty(IReadOnlyList<DeletedRecord> deleted, IReadOnlyList<DeletedNavmesh> navmeshes)
        : ForwardedModlist(new TestModlist(GameRelease.Fallout4, new Fallout4.Fallout4Mod(Base, Fallout4.Fallout4Release.Fallout4)))
    {
        public override IReadOnlyList<DeletedRecord> DeletedRecords() => deleted;

        public override IReadOnlyList<DeletedNavmesh> DeletedNavmeshes() => navmeshes;
    }
}
