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

public sealed class FaceGenTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Eyes = ModKey.FromFileName("Eyes.esp");
    private static readonly FormKey Lydia = new(Base, 0x10);
    private static readonly FormKey Faendal = new(Base, 0x11);
    private static readonly FormKey Camilla = new(Base, 0x12);
    private static readonly FormKey Gone = new(Eyes, 0x800);

    private static readonly FaceGenMismatch[] Mismatched =
    [
        new(Lydia, Eyes, "FaceGen Pack", [new("EyesB", "Eyes", false, ["EyesA"]), new("MouthDefault", "Mouth", true, [])], [], 0),
        new(Faendal, Eyes, "FaceGen Pack", [new("EyesB", "Eyes", false, ["EyesA"])], [Gone], 1),
        new(Camilla, Base, "Broken Faces", [], [], 0, Unreadable: true),
    ];

    [Fact]
    public void EachFaceGenModIsAWarningListingItsNpcsAndThePartsItsMeshesLackOfferingTheNpcAppearanceLayer()
    {
        var result = Run(Mismatched, [new ProjectLayer("faces", "NPC Appearance", "esp", true, GeneratorKind.NpcAppearance)]);

        result.Text.ShouldBe("Some NPCs' FaceGen meshes were made for other head parts, so the game draws them with dark faces.");
        result.Findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text)).ShouldBe(
        [
            (HealthLevel.Warning, "Mismatched",
                $"2 NPCs take head parts that FaceGen Pack's FaceGen meshes have no shape of: EyesB in place of EyesA, MouthDefault, {Gone}, which no plugin gives, an empty head part link."),
            (HealthLevel.Warning, "Unreadable", "1 FaceGen meshes from Broken Faces do not read."),
        ]);
        result.Findings.Select(f => f.Action).OfType<OpenNpcAppearance>().Select(a => (a.Layer, string.Join(' ', a.Npcs))).ShouldBe(
            [("faces", $"{Lydia} {Faendal}"), ("faces", $"{Camilla}")]);
        result.Findings[0].Subjects.ShouldBe([new ModSubject("FaceGen Pack"), new RecordSubject(Lydia, "Npc"), new RecordSubject(Faendal, "Npc")]);
    }

    [Fact]
    public void WithNoNpcAppearanceLayerNothingIsOfferedAndWithNothingFoundItIsOk()
    {
        Run(Mismatched, [new ProjectLayer("m", "Merged Lists", "esp", true, GeneratorKind.MergedLists)]).Findings.ShouldAllBe(f => f.Action == null);
        Run(Mismatched, null).Findings.ShouldAllBe(f => f.Action == null);

        var clean = Run([], []);
        (clean.Findings.Count, clean.Text).ShouldBe((0, "Every NPC's FaceGen mesh has its head parts."));
    }

    [Fact]
    public void PluginsWhoseRecordsDoNotReadAreInformationBesideAnAllClearNamingThem()
    {
        var result = Run([], null, [Eyes]);

        (result.Level, result.Text).ShouldBe((HealthLevel.Info, "Every NPC's FaceGen mesh has its head parts."));
        var finding = result.Findings.Single();
        (finding.Code, ((PatcherText)finding.Problem).Text).ShouldBe(
            ("PluginsUnreadable", "NPCs, head parts or races in Eyes.esp cannot be read, so the check takes a lower plugin's version of those records instead."));
        finding.Subjects.ShouldBe([new PluginSubject(Eyes)]);
        Run(Mismatched, null, [Eyes]).Findings.Select(f => f.Level).ShouldBe([HealthLevel.Warning, HealthLevel.Warning, HealthLevel.Info]);
    }

    private static HealthResult Run(IReadOnlyList<FaceGenMismatch> mismatched, IReadOnlyList<ProjectLayer>? layers, IReadOnlyList<ModKey>? unreadable = null)
    {
        var modlist = new Mismatching(mismatched, unreadable ?? []);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "facegen");
        (check.Live, check.Info.Thorough).ShouldBe((false, true));
        return check.Run(new HealthAsk(modlist, new FakeMachine(), layers is null ? null : new View(layers)));
    }

    private sealed class Mismatching(IReadOnlyList<FaceGenMismatch> mismatched, IReadOnlyList<ModKey> unreadable)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(Base, Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override FaceGenReading FaceGen() => new(mismatched, unreadable);
    }

    private sealed class View(IReadOnlyList<ProjectLayer> layers) : IProjectView
    {
        public IReadOnlyList<ProjectLayer> Layers => layers;

        public IReadOnlyList<ProjectProblem> Problems => [];

        public Staleness StalenessOf(string layer) => Staleness.Fresh;
    }
}
