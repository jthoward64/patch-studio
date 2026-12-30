// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using Shouldly;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class MergedListsTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Loot = ModKey.FromFileName("Loot.esp");
    private static readonly ModKey Npcs = ModKey.FromFileName("Npcs.esp");
    private static readonly ModKey Lower = ModKey.FromFileName("Lower.esp");

    private static readonly MergedList[] Merged =
    [
        new(new FormKey(Base, 0x10), "LeveledItem", Loot, [new(new FormKey(Base, 0x20), Lower)], []),
        new(new FormKey(Base, 0x11), "Container", Loot, [], []),
        new(new FormKey(Base, 0x12), "Npc", Npcs, [new(new FormKey(Base, 0x21), Lower)], [new(new FormKey(Base, 0x22), Loot)]),
    ];

    private static readonly ProjectLayer Layer = new("m", "Merged Lists", "esp", true, GeneratorKind.MergedLists);

    [Fact]
    public void EachWinningPluginIsAWarningListingItsRecordsAndOfferingAMergedListsLayer()
    {
        var result = Run(Merged, null);

        result.Text.ShouldBe("Some leveled lists, containers or NPC inventories lose changes because a later plugin overrides them.");
        result.Findings.Select(f => (f.Code, ((PatcherText)f.Problem).Text, f.Action)).ShouldBe(
        [
            ("ListsUnmerged", "Loot.esp overrides leveled lists, containers or NPC inventories and drops other plugins' changes (2). A Merged Lists layer combines them as Wrye Bash does.",
                new AddGeneratedLayer(GeneratorKind.MergedLists)),
            ("ListsUnmerged", "Npcs.esp overrides leveled lists, containers or NPC inventories and drops other plugins' changes (1). A Merged Lists layer combines them as Wrye Bash does.",
                new AddGeneratedLayer(GeneratorKind.MergedLists)),
        ]);
        result.Findings[0].Subjects.ShouldBe([new PluginSubject(Loot), new RecordSubject(new FormKey(Base, 0x10), "LeveledItem"), new RecordSubject(new FormKey(Base, 0x11), "Container")]);
        result.Findings[1].Subjects.ShouldBe([new PluginSubject(Npcs), new RecordSubject(new FormKey(Base, 0x12), "Npc")]);
    }

    [Fact]
    public void EachRecordTellsTheEntriesItLosesOrKeepsWithTheirPluginOrThatOnlyTheirSettingsDiffer()
    {
        var result = Run(Merged, null);

        result.Findings[0].Details.ShouldBe(
        [
            new EntryDropped(new RecordSubject(new FormKey(Base, 0x10), "LeveledItem"), new FormKey(Base, 0x20), Lower),
            new EntriesDiffer(new RecordSubject(new FormKey(Base, 0x11), "Container")),
        ]);
        var npc = new RecordSubject(new FormKey(Base, 0x12), "Npc");
        result.Findings[1].Details.ShouldBe([new EntryDropped(npc, new FormKey(Base, 0x21), Lower), new EntryKept(npc, new FormKey(Base, 0x22), Loot)]);
    }

    [Fact]
    public void AnEnabledMergedListsLayerQuietsItButADisabledOneDoesNot()
    {
        var layered = Run(Merged, [Layer]);
        (layered.Findings.Count, layered.Text).ShouldBe((0, "The project merges leveled lists, containers and NPC inventories in a Merged Lists layer."));

        Run(Merged, [Layer with { Enabled = false }]).Findings.Count.ShouldBe(2);
    }

    [Fact]
    public void WithNothingToMergeItIsOk()
    {
        var result = Run([], []);
        (result.Findings.Count, result.Text).ShouldBe((0, "Every leveled list, container and NPC inventory keeps the changes of each plugin that edits it."));
    }

    private static HealthResult Run(IReadOnlyList<MergedList> merged, IReadOnlyList<ProjectLayer>? layers)
    {
        var modlist = new Merging(merged);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "merges");
        check.Live.ShouldBeTrue();
        return check.RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject(layers)));
    }

    private sealed class Merging(IReadOnlyList<MergedList> merged)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(Base, Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override IReadOnlyList<MergedList> MergedLists() => merged;
    }

}
