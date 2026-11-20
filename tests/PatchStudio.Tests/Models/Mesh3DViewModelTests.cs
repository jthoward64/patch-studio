// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class Mesh3DViewModelTests
{
    private static readonly RecordKind Armor = new(typeof(IArmorGetter), "Armor", "ARMO");
    private static readonly ModelFile Male = new(ModelPart.Addon, "male.nif", Sex: MaleFemaleGender.Male) { Addon = "CuirassAA" };
    private static readonly ModelFile Female = new(ModelPart.Addon, "female.nif", Sex: MaleFemaleGender.Female) { Addon = "CuirassAA" };
    private static readonly ModelFile Ground = new(ModelPart.Ground, "ground.nif");

    [Fact]
    public Task DrawsTheMeshOfTheSexChosenAsEachRecordIsShownOrTheFirstWhenNoneIsOfItAndOffersAChoiceOnlyBetweenSeveral() => Headless.Run(async () =>
    {
        var sex = MaleFemaleGender.Female;
        var files = new Dictionary<string, IReadOnlyList<ModelFile>> { ["Both"] = [Male, Female], ["Ground"] = [Ground] };
        using var mesh = new Mesh3DViewModel(
            (_, record) => Task.FromResult(files[record.EditorId!]),
            _ => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, _, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            () => sex);
        mesh.IsShown = true;

        mesh.Show(Armor, Record("Both", 1));
        await Ui.Until(() => mesh.Selected == Female, "the female mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        sex = MaleFemaleGender.Male;
        mesh.Show(Armor, Record("Both", 2));
        await Ui.Until(() => mesh.Selected == Male, "the male mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        mesh.HasChoice.ShouldBeTrue();
        mesh.Only.ShouldBeNull();
        mesh.Show(Armor, Record("Ground", 3));
        await Ui.Until(() => mesh.Selected == Ground, "the only mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        mesh.HasChoice.ShouldBeFalse();
        mesh.Only.ShouldBe(Ground);
    });

    [Fact]
    public Task DrawsTheWornMeshOverAnotherRacesOfTheSexChosenAndTheWornOneOfThatSexWhereThereIsOne() => Headless.Run(async () =>
    {
        var wig = new ModelFile(ModelPart.Addon, "wig.nif", Sex: MaleFemaleGender.Female) { Addon = "WigAA", Worn = true };
        var helmetMale = new ModelFile(ModelPart.Addon, "helmetorc_m.nif", Sex: MaleFemaleGender.Male) { Addon = "HelmetOrcAA" };
        var helmetFemale = new ModelFile(ModelPart.Addon, "helmetorc_f.nif", Sex: MaleFemaleGender.Female) { Addon = "HelmetOrcAA" };
        var sex = MaleFemaleGender.Male;
        using var mesh = new Mesh3DViewModel(
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([wig, helmetMale, helmetFemale]),
            _ => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, _, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            () => sex);
        mesh.IsShown = true;

        mesh.Show(Armor, Record("Wig", 1));
        await Ui.Until(() => mesh.Selected == wig, "the worn wig though no man's is worn", () => $"{mesh.Selected}").ConfigureAwait(true);
        sex = MaleFemaleGender.Female;
        mesh.Show(Armor, Record("Wig", 2));
        await Ui.Until(() => mesh.Selected == wig, "the worn wig", () => $"{mesh.Selected}").ConfigureAwait(true);
    });

    [Fact]
    public Task ARecordBuiltFromTheSameMeshAsTheOneBeforeIsDrawnAgainWithItsOwnRaysAndTheWorkClears() => Headless.Run(async () =>
    {
        var cast = new List<string>();
        using var mesh = new Mesh3DViewModel(
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([Female]),
            _ => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, record, _) =>
            {
                cast.Add(record.EditorId!);
                return Task.FromResult<IReadOnlyList<RenderPart>>([]);
            },
            () => MaleFemaleGender.Female);
        mesh.ShowRays = true;
        mesh.IsShown = true;

        mesh.Show(Armor, Record("First", 1));
        await Ui.Until(() => cast.Count == 1 && !mesh.Working, "the first record drawn").ConfigureAwait(true);
        mesh.Show(Armor, Record("Second", 2));

        await Ui.Until(() => cast.Count == 2 && !mesh.Working, "the second record drawn", () => string.Join(", ", cast)).ConfigureAwait(true);
        cast.ShouldBe(["First", "Second"]);
    });

    [Fact]
    public Task WithoutCoverageThereAreNoRaysToShowAndOnlyTheMeshIsDrawn() => Headless.Run(async () =>
    {
        var part = new RenderPart(null!, null!, null);
        using var mesh = new Mesh3DViewModel(
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([Female]),
            _ => Task.FromResult<IReadOnlyList<RenderPart>>([part]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            null,
            () => MaleFemaleGender.Female);
        mesh.IsShown = true;

        mesh.CanShowRays.ShouldBeFalse();
        mesh.ShowRays = true;
        mesh.Show(Armor, Record("Both", 1));
        await Ui.Until(() => mesh.Parts.Count > 0, "the mesh drawn", () => $"{mesh.Parts.Count}").ConfigureAwait(true);
        mesh.Parts.ShouldBe([part]);
    });

    [Fact]
    public Task OffersTheBodyAndRaysOnlyWhileAWornMeshIsDrawn() => Headless.Run(async () =>
    {
        var files = new Dictionary<string, IReadOnlyList<ModelFile>> { ["Both"] = [Male, Female, Ground], ["Ground"] = [Ground] };
        using var mesh = new Mesh3DViewModel(
            (_, record) => Task.FromResult(files[record.EditorId!]),
            _ => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, _, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            () => MaleFemaleGender.Female);
        mesh.IsShown = true;

        mesh.Show(Armor, Record("Both", 1));
        await Ui.Until(() => mesh.Selected == Female, "the female mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        mesh.IsWorn.ShouldBeTrue();
        mesh.CanShowRays.ShouldBeTrue();
        mesh.Selected = Ground;
        mesh.IsWorn.ShouldBeFalse();
        mesh.CanShowRays.ShouldBeFalse();
        mesh.Show(Armor, Record("Ground", 2));
        await Ui.Until(() => mesh.Files.Count == 1, "the ground mesh alone", () => $"{mesh.Files.Count}").ConfigureAwait(true);
        mesh.IsWorn.ShouldBeFalse();
        mesh.CanShowRays.ShouldBeFalse();
    });

    private static RecordSummary Record(string editorId, uint id) => new(new FormKey(ModKey.FromFileName("Armory.esp"), id), editorId, null, []);
}
