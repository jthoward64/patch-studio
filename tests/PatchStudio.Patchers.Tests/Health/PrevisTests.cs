// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class PrevisTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Fallout4.esm");
    private static readonly ModKey Houses = ModKey.FromFileName("Houses.esp");
    private static readonly ModKey Quiet = ModKey.FromFileName("Quiet.esp");
    private static readonly ModKey Tiny = ModKey.FromFileName("Tiny.esl");
    private static readonly FormKey Hall = new(Base, 0x10);
    private static readonly FormKey Den = new(Base, 0x11);

    private static readonly PrevisFault[] Faults =
    [
        new(Hall, PrevisFaultKind.TurnedOffByGame, Houses, new FormKey(Base, 0x20)),
        new(Den, PrevisFaultKind.MeshMissing, Houses, Mesh: "meshes/precombined/00000011_0000abcd_oc.nif"),
        new(Den, PrevisFaultKind.Moved, Houses, new FormKey(Base, 0x21)),
        new(Den, PrevisFaultKind.DeletedInPrevis, Houses, new FormKey(Base, 0x22)),
        new(Hall, PrevisFaultKind.PrevisTurnedOff, Quiet),
        new(new FormKey(Tiny, 0x800), PrevisFaultKind.LightPlugin, Tiny),
        new(Den, PrevisFaultKind.PrevisTurnedOff, Tiny),
    ];

    private static readonly ProjectLayer Layer = new("p", "Precombines and Previs", "esp", true, Tool: ToolKind.Previsibine);

    [Fact]
    public void APluginBreakingPrecombinesIsAProblemNamingItsCellsAndWhatBreaksThemOfferingAPrevisLayer()
    {
        var result = Run(Faults, []);

        result.Text.ShouldBe("Some plugins break or turn off cells' precombined meshes or previs.");
        result.Findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text, f.Action)).ShouldBe(
        [
            (HealthLevel.Problem, "PrevisBroken",
                "Houses.esp breaks the precombined meshes or previs of cells (2): precombines the game turns off, missing meshes, changed combined references, deleted references still in previs. To rebuild them, use a Precombines and Previs layer set to \"Cells the load order breaks\".",
                new AddToolLayer(ToolKind.Previsibine)),
            (HealthLevel.Warning, "PrevisTurnedOff", "Quiet.esp turns off the precombined meshes or previs of cells (1): previs turned off. This may be intentional.", null),
            (HealthLevel.Warning, "PrevisLightPlugin", "Tiny.esl is a light plugin with precombined meshes for cells it adds (1). The game may not load them.", null),
            (HealthLevel.Warning, "PrevisTurnedOff", "Tiny.esl turns off the precombined meshes or previs of cells (1): previs turned off. This may be intentional.", null),
        ]);
        result.Findings[0].Subjects.ShouldBe([new PluginSubject(Houses), new RecordSubject(Hall, "Cell"), new RecordSubject(Den, "Cell")]);
    }

    [Theory]
    [InlineData(PrevisFaultKind.PrevisMissing, "missing previs files")]
    [InlineData(PrevisFaultKind.PrevisOlder, "outdated previs")]
    [InlineData(PrevisFaultKind.PrevisForOther, "outdated previs")]
    [InlineData(PrevisFaultKind.LandAfterPrevis, "outdated previs")]
    [InlineData(PrevisFaultKind.PrevisFromBelow, "previs references from an earlier plugin")]
    public void PrevisThatNoLongerFitsItsCellsIsAProblemAPrevisLayerFixes(PrevisFaultKind kind, string named)
    {
        var finding = Run([new(Hall, kind, Houses)], []).Findings.ShouldHaveSingleItem();

        (finding.Level, finding.Code, finding.Action).ShouldBe((HealthLevel.Problem, "PrevisBroken", new AddToolLayer(ToolKind.Previsibine)));
        ((PatcherText)finding.Problem).Text.ShouldContain($"(1): {named}. ");
    }

    [Fact]
    public void ObjectsOutsideCombinedMeshesAreWorthKnowingWithTheWorstCellFirstAndNothingBroken()
    {
        var result = Run([new(Hall, PrevisFaultKind.Uncombined, Houses, Count: 120), new(Den, PrevisFaultKind.Uncombined, Houses, Count: 300)], []);

        result.Text.ShouldBe("No plugin breaks or turns off precombined meshes or previs.");
        var finding = result.Findings.ShouldHaveSingleItem();
        (finding.Level, finding.Code, finding.Action).ShouldBe((HealthLevel.Info, "PrevisUncombined", null));
        ((PatcherText)finding.Problem).Text.ShouldBe(
            "Houses.esp adds objects that are not in the precombined meshes of their cells (2), up to 300 in one cell. The game draws each object separately, which costs performance. Rebuilding the cells' precombines combines them.");
        finding.Subjects.ShouldBe([new PluginSubject(Houses), new RecordSubject(Den, "Cell"), new RecordSubject(Hall, "Cell")]);
    }

    [Fact]
    public void WithAnEnabledPrevisLayerTheFixIsItsBrokenCellsSetting()
    {
        Run(Faults, [Layer]).Findings[0].Action.ShouldBe(new OpenLayerSettings("p", "BrokenCells"));
        Run(Faults, [Layer with { Enabled = false }]).Findings[0].Action.ShouldBe(new AddToolLayer(ToolKind.Previsibine));
    }

    [Fact]
    public void WithNoFaultItIsOk()
    {
        var result = Run([], []);

        (result.Findings.Count, result.Text).ShouldBe((0, "No plugin breaks or turns off precombined meshes or previs."));
    }

    private static HealthResult Run(IReadOnlyList<PrevisFault> faults, IReadOnlyList<ProjectLayer> layers)
    {
        var modlist = new Faulty(faults);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "previs");
        check.Live.ShouldBeFalse();
        return check.Run(new HealthAsk(modlist, new FakeMachine(), new FakeProject(layers)));
    }

    private sealed class Faulty(IReadOnlyList<PrevisFault> faults)
        : ForwardedModlist(new TestModlist(GameRelease.Fallout4, new Fallout4.Fallout4Mod(Base, Fallout4.Fallout4Release.Fallout4)))
    {
        public override IReadOnlyList<PrevisFault> PrevisFaults() => faults;
    }
}
