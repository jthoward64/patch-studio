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

public sealed class RegressionsTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Lower = ModKey.FromFileName("Lower.esp");
    private static readonly ModKey Patch = ModKey.FromFileName("Patch.esp");
    private static readonly ModKey Other = ModKey.FromFileName("Other.esp");

    private static readonly RegressedRecord[] Regressed =
    [
        new(new FormKey(Base, 0x10), "Cell", Patch, [new("Music", "Music", Lower), new("PublicArea", "Public area", Lower)]),
        new(new FormKey(Base, 0x11), "Cell", Patch, [new("Music", "Music", Lower), new("Regions", "Regions", Lower)]),
        new(new FormKey(Base, 0x12), "Cell", Other, [new("SomethingNew", "SomethingNew", Lower)]),
    ];

    [Fact]
    public void EachWinningPluginIsAWarningNamingTheFieldsItPutsBackOnceAndOfferingARestoredFieldsLayer()
    {
        var result = Run(Regressed, null);

        result.Text.ShouldBe("Some winning plugins put back fields that lower plugins changed on purpose.");
        result.Findings.Select(f => (f.Code, ((PatcherText)f.Problem).Text, f.Action)).ShouldBe(
        [
            ("FieldsRegressed", "Patch.esp wins records and puts back fields lower plugins changed on purpose (2): Music, Public area, Regions. A Restored Fields layer gives them back.",
                new AddGeneratedLayer(GeneratorKind.RestoredFields)),
            ("FieldsRegressed", "Other.esp wins records and puts back fields lower plugins changed on purpose (1): SomethingNew. A Restored Fields layer gives them back.",
                new AddGeneratedLayer(GeneratorKind.RestoredFields)),
        ]);
        result.Findings[0].Subjects.ShouldBe([new PluginSubject(Patch), new RecordSubject(new FormKey(Base, 0x10), "Cell"), new RecordSubject(new FormKey(Base, 0x11), "Cell")]);
    }

    [Fact]
    public void FieldsWhoseSetterLacksTheirTagAreInformationBesideTheWarningForTaggedOnes()
    {
        var result = Run([new(new FormKey(Base, 0x10), "Cell", Patch, [new("Music", "Music", Lower, Tagged: true), new("Regions", "Regions", Other, Tagged: false)])], null);

        result.Findings.Select(f => (f.Level, ((PatcherText)f.Problem).Text)).ShouldBe(
        [
            (HealthLevel.Warning, "Patch.esp wins records and puts back fields lower plugins changed on purpose (1): Music. A Restored Fields layer gives them back."),
            (HealthLevel.Info, "Patch.esp wins records and puts back fields lower plugins changed on purpose (1): Regions. A Restored Fields layer gives them back."),
        ]);
        Run([new(new FormKey(Base, 0x10), "Cell", Patch, [new("Regions", "Regions", Other, Tagged: false)])], null).Level.ShouldBe(HealthLevel.Info);
    }

    [Fact]
    public void PastFiveFieldsTheTextSaysHowManyMore()
    {
        var fields = new[] { "Music", "Regions", "Water", "Lighting", "Location", "ImageSpace", "AcousticSpace" };
        var result = Run([new(new FormKey(Base, 0x10), "Cell", Patch, [.. fields.Select(f => new RegressedField(f, f, Lower))])], null);

        ((PatcherText)result.Findings.Single().Problem).Text.ShouldBe(
            "Patch.esp wins records and puts back fields lower plugins changed on purpose (1): Music, Regions, Water, Lighting, Location and 2 more. A Restored Fields layer gives them back.");
    }

    [Fact]
    public void AnEnabledRestoredFieldsLayerQuietsItAndWithNothingFoundItIsOk()
    {
        var layered = Run(Regressed, [new ProjectLayer("r", "Restored Fields", "esp", true, GeneratorKind.RestoredFields)]);
        (layered.Findings.Count, layered.Text).ShouldBe((0, "The project gives back the fields winning plugins put back in a Restored Fields layer."));
        Run(Regressed, [new ProjectLayer("m", "Merged Lists", "esp", true, GeneratorKind.MergedLists)]).Findings.Count.ShouldBe(2);

        var clean = Run([], []);
        (clean.Findings.Count, clean.Text).ShouldBe((0, "No winning plugin puts back a field a lower plugin changed on purpose."));
    }

    private static HealthResult Run(IReadOnlyList<RegressedRecord> regressed, IReadOnlyList<ProjectLayer>? layers)
    {
        var modlist = new Regressing(regressed);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "regressions");
        check.Live.ShouldBeTrue();
        return check.Run(new HealthAsk(modlist, new FakeMachine(), layers is null ? null : new View(layers)));
    }

    private sealed class Regressing(IReadOnlyList<RegressedRecord> regressed)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(Base, Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override IReadOnlyList<RegressedRecord> Regressions() => regressed;
    }

    private sealed class View(IReadOnlyList<ProjectLayer> layers) : IProjectView
    {
        public IReadOnlyList<ProjectLayer> Layers => layers;

        public IReadOnlyList<ProjectProblem> Problems => [];

        public Staleness StalenessOf(string layer) => Staleness.Fresh;
    }
}
