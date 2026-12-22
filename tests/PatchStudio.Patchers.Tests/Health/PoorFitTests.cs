// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using Shouldly;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class PoorFitTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Skyrim.esm");

    private static readonly FormKey Cuirass = new(Base, 0x800), Boots = new(Base, 0x801), Robe = new(Base, 0x802);

    [Fact]
    public void ArmorsTheBodyShowsThroughAreInformationByModAndSexOfferingBodySlideForUnbuiltMeshesTheWearerAloneWears()
    {
        var builds = new BodySlideBuilds(["Output"], [], [], [], [])
        {
            BuiltMeshes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "meshes/armor/boots_1.nif" },
            Builders = new Dictionary<string, IReadOnlyList<BodySlideSet>>(StringComparer.OrdinalIgnoreCase)
            {
                ["meshes/armor/cuirass_1.nif"] = [new("a.osp", "Cuirass"), new("b.osp", "Cuirass Too")],
                ["meshes/armor/boots_1.nif"] = [new("a.osp", "Boots")],
                ["meshes/armor/both.nif"] = [new("a.osp", "Both")],
            },
        };
        PoorFitArmor[] armors =
        [
            new(Cuirass, MaleFemaleGender.Female, "Armors", ["Meshes/armor/cuirass_1.nif"], []),
            new(Boots, MaleFemaleGender.Female, "Armors", ["Meshes/armor/boots_1.nif"], []),
            new(Robe, MaleFemaleGender.Female, "Robes", ["Meshes/clothes/robe_1.nif"], []),
            new(Cuirass, MaleFemaleGender.Male, "Armors", ["Meshes/armor/both.nif"], ["Meshes/armor/both.nif"]),
        ];

        var result = Run(armors, builds);

        result.Text.ShouldBe("Some armors show the naked body through, as where they were made for another body.");
        result.Findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text, f.Action is ChooseOutfits)).ShouldBe(
        [
            (HealthLevel.Info, "PoorFitWomen", "Women's meshes of 2 armors from Armors show the naked body through. 2 BodySlide outfits build their meshes to your body.",
                true),
            (HealthLevel.Info, "PoorFitWomen", "Women's meshes of 1 armors from Robes show the naked body through.", false),
            (HealthLevel.Info, "PoorFitMen", "Men's meshes of 1 armors from Armors show the naked body through.", false),
        ]);
        ((ChooseOutfits)result.Findings[0].Action!).Outfits.ShouldBe([new("a.osp", "Cuirass"), new("b.osp", "Cuirass Too")]);
        result.Findings[0].Subjects.ShouldBe([new ModSubject("Armors"), new RecordSubject(Cuirass, "Armor"), new RecordSubject(Boots, "Armor")]);
    }

    [Fact]
    public void ItSaysWhenMeshShapeIsOffOrNothingFitsPoorly()
    {
        Run(null, null).ShouldSatisfyAllConditions(
            r => r.Text.ShouldBe("Mesh shape checks are off, so armor fit is not measured."), r => r.Findings.ShouldBeEmpty());
        Run([], null).Text.ShouldBe("No armor shows the naked body through.");
    }

    private static HealthResult Run(IReadOnlyList<PoorFitArmor>? armors, BodySlideBuilds? builds)
    {
        var modlist = new Building(builds);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "poorfit");
        (check.Live, check.Info.Thorough).ShouldBe((false, true));
        return check.RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject(poorFit: armors), Thorough: true));
    }

    private sealed class Building(BodySlideBuilds? built)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(Base, Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override BodySlideBuilds? BodySlideBuilds() => built;
    }
}
