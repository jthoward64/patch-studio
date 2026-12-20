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

    private static readonly MergedList[] Merged =
    [
        new(new FormKey(Base, 0x10), "LeveledItem", Loot, [new FormKey(Base, 0x20)], []),
        new(new FormKey(Base, 0x11), "Container", Loot, [new FormKey(Base, 0x21)], []),
        new(new FormKey(Base, 0x12), "Npc", Npcs, [], [new FormKey(Base, 0x22)]),
    ];

    private static readonly ProjectLayer Layer = new("m", "Merged Lists", "esp", true, GeneratorKind.MergedLists);

    [Fact]
    public void EachWinningPluginIsAWarningListingItsRecordsAndOfferingAMergedListsLayer()
    {
        var result = Run(Merged, null);

        result.Text.ShouldBe("Some leveled lists, containers or NPC inventories lose what one plugin adds or takes out to another that wins them.");
        result.Findings.Select(f => (f.Code, ((PatcherText)f.Problem).Text, f.Action)).ShouldBe(
        [
            ("ListsUnmerged", "Loot.esp wins leveled lists, containers or NPC inventories other plugins also change, without what they add or take out (2). A Merged Lists layer merges them as Wrye Bash does.",
                new AddGeneratedLayer(GeneratorKind.MergedLists)),
            ("ListsUnmerged", "Npcs.esp wins leveled lists, containers or NPC inventories other plugins also change, without what they add or take out (1). A Merged Lists layer merges them as Wrye Bash does.",
                new AddGeneratedLayer(GeneratorKind.MergedLists)),
        ]);
        result.Findings[0].Subjects.ShouldBe([new PluginSubject(Loot), new RecordSubject(new FormKey(Base, 0x10), "LeveledItem"), new RecordSubject(new FormKey(Base, 0x11), "Container")]);
        result.Findings[1].Subjects.ShouldBe([new PluginSubject(Npcs), new RecordSubject(new FormKey(Base, 0x12), "Npc")]);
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
        (result.Findings.Count, result.Text).ShouldBe((0, "Every leveled list, container and NPC inventory two or more plugins change keeps what each of them adds or takes out."));
    }

    private static HealthResult Run(IReadOnlyList<MergedList> merged, IReadOnlyList<ProjectLayer>? layers)
    {
        var modlist = new Merging(merged);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "merges");
        check.Live.ShouldBeTrue();
        return check.Run(new HealthAsk(modlist, new FakeMachine(), layers is null ? null : new View(layers)));
    }

    private sealed class Merging(IReadOnlyList<MergedList> merged)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(Base, Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override IReadOnlyList<MergedList> MergedLists() => merged;
    }

    private sealed class View(IReadOnlyList<ProjectLayer> layers) : IProjectView
    {
        public IReadOnlyList<ProjectLayer> Layers => layers;

        public IReadOnlyList<ProjectProblem> Problems => [];

        public Staleness StalenessOf(string layer) => Staleness.Fresh;
    }
}
