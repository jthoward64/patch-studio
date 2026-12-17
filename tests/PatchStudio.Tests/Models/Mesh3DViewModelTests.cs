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
            (_, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, _, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            () => sex, new Orbit());
        mesh.IsShown = true;

        mesh.Show(Armor, Record("Both", 1));
        await Ui.Until(() => Shows(mesh, Female), "the female mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        sex = MaleFemaleGender.Male;
        mesh.Show(Armor, Record("Both", 2));
        await Ui.Until(() => Shows(mesh, Male), "the male mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        mesh.HasChoice.ShouldBeTrue();
        mesh.Only.ShouldBeNull();
        mesh.Show(Armor, Record("Ground", 3));
        await Ui.Until(() => Shows(mesh, Ground), "the only mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        mesh.HasChoice.ShouldBeFalse();
        mesh.Only.ShouldNotBeNull().Files.ShouldBe([Ground]);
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
            (_, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, _, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            () => sex, new Orbit());
        mesh.IsShown = true;

        mesh.Show(Armor, Record("Wig", 1));
        await Ui.Until(() => Shows(mesh, wig), "the worn wig though no man's is worn", () => $"{mesh.Selected}").ConfigureAwait(true);
        sex = MaleFemaleGender.Female;
        mesh.Show(Armor, Record("Wig", 2));
        await Ui.Until(() => Shows(mesh, wig), "the worn wig", () => $"{mesh.Selected}").ConfigureAwait(true);
    });

    [Fact]
    public Task ARecordBuiltFromTheSameMeshAsTheOneBeforeIsDrawnAgainWithItsOwnRaysAndTheWorkClears() => Headless.Run(async () =>
    {
        var cast = new List<string>();
        using var mesh = new Mesh3DViewModel(
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([Female]),
            (_, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, record, _) =>
            {
                cast.Add(record.EditorId!);
                return Task.FromResult<IReadOnlyList<RenderPart>>([]);
            },
            () => MaleFemaleGender.Female, new Orbit());
        mesh.ShowRays = true;
        mesh.IsShown = true;

        mesh.Show(Armor, Record("First", 1));
        await Ui.Until(() => cast.Count == 1 && !mesh.Working, "the first record drawn").ConfigureAwait(true);
        mesh.Show(Armor, Record("Second", 2));

        await Ui.Until(() => cast.Count == 2 && !mesh.Working, "the second record drawn", () => string.Join(", ", cast)).ConfigureAwait(true);
        cast.ShouldBe(["First", "Second"]);
    });

    [Fact]
    public Task WithoutMeshShapeThereAreNoRaysToShowAndOnlyTheMeshIsDrawn() => Headless.Run(async () =>
    {
        var part = new RenderPart(null!, null!, null);
        using var mesh = new Mesh3DViewModel(
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([Female]),
            (_, _) => Task.FromResult<IReadOnlyList<RenderPart>>([part]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            null,
            () => MaleFemaleGender.Female, new Orbit());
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
            (_, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, _, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;

        mesh.Show(Armor, Record("Both", 1));
        await Ui.Until(() => Shows(mesh, Female), "the female mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        mesh.IsWorn.ShouldBeTrue();
        mesh.CanShowRays.ShouldBeTrue();
        mesh.Selected = Of(mesh, Ground);
        mesh.IsWorn.ShouldBeFalse();
        mesh.CanShowRays.ShouldBeFalse();
        mesh.Show(Armor, Record("Ground", 2));
        await Ui.Until(() => mesh.Files.Count == 1, "the ground mesh alone", () => $"{mesh.Files.Count}").ConfigureAwait(true);
        mesh.IsWorn.ShouldBeFalse();
        mesh.CanShowRays.ShouldBeFalse();
    });

    [Fact]
    public Task AMeshPickedStaysPickedThroughARecordWithoutOneLikeItAndOnTheNextThatHasOne() => Headless.Run(async () =>
    {
        var khajiitFemale = Female with { Path = "khajiit_f.nif", Race = "KhajiitRace" };
        var files = new Dictionary<string, IReadOnlyList<ModelFile>>
        {
            ["Both"] = [Male, Female],
            ["Ground"] = [Ground],
            ["Races"] = [Female with { Race = "NordRace" }, khajiitFemale],
            ["MoreRaces"] = [Female with { Race = "NordRace" }, khajiitFemale with { Path = "other.nif" }],
        };
        using var mesh = new Mesh3DViewModel(
            (_, record) => Task.FromResult(files[record.EditorId!]),
            (_, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            null,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;
        mesh.Show(Armor, Record("Both", 1));
        await Ui.Until(() => Shows(mesh, Female), "the preview sex's mesh").ConfigureAwait(true);
        mesh.Choice.ShouldBeNull();

        mesh.Selected = Of(mesh, Male);
        mesh.Show(Armor, Record("Ground", 2));
        await Ui.Until(() => Shows(mesh, Ground), "the ground mesh, all there is").ConfigureAwait(true);
        mesh.Choice.ShouldBe(MeshChoice.Of(Male));
        mesh.Show(Armor, Record("Both", 3));
        await Ui.Until(() => Shows(mesh, Male), "the male mesh again", () => $"{mesh.Selected}").ConfigureAwait(true);

        mesh.Show(Armor, Record("Races", 4));
        await Ui.Until(() => mesh.Files.Count == 2 && mesh.Selected?.Files[0].Path == "female.nif", "a woman's mesh, there being no man's").ConfigureAwait(true);
        mesh.Selected = Of(mesh, khajiitFemale);
        mesh.Show(Armor, Record("MoreRaces", 5));
        await Ui.Until(() => mesh.Selected?.Files[0].Path == "other.nif", "the Khajiit mesh again", () => $"{mesh.Selected}").ConfigureAwait(true);
    });

    [Fact]
    public void LinkedViewsShareOneCameraAndOneUnlinkedKeepsWhereItWasThenGoesItsOwnWay()
    {
        var linked = new Orbit();
        Mesh3DViewModel View() => new(
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<RenderPart>>([]),
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            null,
            () => MaleFemaleGender.Female,
            linked);
        using var first = View();
        using var second = View();
        using var apart = View();

        first.LinkCamera = second.LinkCamera = true;
        first.Orbit.Yaw = 90;
        second.Orbit.Zoom = 0.5f;
        second.Orbit.Pan = new(0.25f, -0.5f);

        second.Orbit.ShouldBeSameAs(first.Orbit);
        (first.Orbit.Yaw, first.Orbit.Zoom, first.Orbit.Pan).ShouldBe((90, 0.5f, new(0.25f, -0.5f)));
        (apart.Orbit.Yaw, apart.Orbit.Zoom, apart.Orbit.Pan).ShouldBe((210, 1, System.Numerics.Vector2.Zero));
        second.LinkCamera = false;
        (second.Orbit.Yaw, second.Orbit.Zoom, second.Orbit.Pan).ShouldBe((90, 0.5f, new(0.25f, -0.5f)));
        first.Orbit.Yaw = 10;
        second.Orbit.Yaw.ShouldBe(90);
    }

    [Fact]
    public Task MeshesTheRecordPutsOnOneWearerAreOneChoiceDrawnTogetherAndAnotherRacesAreNamedForIt() => Headless.Run(async () =>
    {
        var armor = new ModelFile(ModelPart.Addon, "armors/ursine_1.nif", Sex: MaleFemaleGender.Female) { Addon = "UrsineAA", Worn = true };
        var bra = new ModelFile(ModelPart.Addon, "bra/ursine_1.nif", Sex: MaleFemaleGender.Female) { Addon = "UrsineBraAA", Worn = true };
        var khajiit = new ModelFile(ModelPart.Addon, "ursine_khajiit_0.nif", Sex: MaleFemaleGender.Male) { Addon = "UrsineAA", Race = "KhajiitRace" };
        var drawn = new List<string>();
        using var mesh = new Mesh3DViewModel(
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([armor, bra, khajiit, Ground]),
            (f, _) =>
            {
                lock (drawn)
                {
                    drawn.Add(f.Path);
                }
                return Task.FromResult<IReadOnlyList<RenderPart>>([]);
            },
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            null,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;

        mesh.Show(Armor, Record("UrsineBra", 1));

        await Ui.Until(() => mesh.Selected is not null && !mesh.Working, "the worn meshes drawn").ConfigureAwait(true);
        mesh.Choices.Select(g => g.Label).ShouldBe([Resources.Strings.SexFemale, Resources.Punctuation.Qualified(Resources.Strings.SexMale, "Khajiit"), Resources.Strings.ModelGround]);
        mesh.Selected!.Files.ShouldBe([armor, bra]);
        drawn.ShouldBe(["armors/ursine_1.nif", "bra/ursine_1.nif"], ignoreOrder: true);
    });

    [Fact]
    public Task RenderingSkinDrawsAgainAskingForSkinsOwnTextures() => Headless.Run(async () =>
    {
        var asked = new List<bool>();
        using var mesh = new Mesh3DViewModel(
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([Female]),
            (_, skin) =>
            {
                lock (asked)
                {
                    asked.Add(skin);
                }
                return Task.FromResult<IReadOnlyList<RenderPart>>([]);
            },
            (_, _) => Task.FromResult<IReadOnlyList<ModelFile>>([]),
            null,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;
        mesh.Show(Armor, Record("Plate", 1));
        await Ui.Until(() => asked.Count == 1 && !mesh.Working, "drawn with the pattern").ConfigureAwait(true);

        mesh.ShowSkin = true;

        await Ui.Until(() => asked.Count == 2 && !mesh.Working, "drawn again").ConfigureAwait(true);
        asked.ShouldBe([false, true]);
    });

    private static bool Shows(Mesh3DViewModel mesh, ModelFile file) => mesh.Selected?.Files is [var only] && only == file;

    private static MeshGroup Of(Mesh3DViewModel mesh, ModelFile file) => mesh.Choices.Single(g => g.Files.Contains(file));

    private static RecordSummary Record(string editorId, uint id) => new(new FormKey(ModKey.FromFileName("Armory.esp"), id), editorId, null, []);
}
