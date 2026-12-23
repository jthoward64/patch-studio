// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Resources;
using PatchStudio.Tests.Fakes;
using PatchStudio.ViewModels.Models;
using PatchStudio.Views.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class Mesh3DViewModelTests
{
    private static readonly ModelFile Male = new(ModelPart.Addon, "male.nif", Sex: MaleFemaleGender.Male) { Addon = "CuirassAA" };
    private static readonly ModelFile Female = new(ModelPart.Addon, "female.nif", Sex: MaleFemaleGender.Female) { Addon = "CuirassAA" };
    private static readonly ModelFile Ground = new(ModelPart.Ground, "ground.nif");

    [Fact]
    public Task DrawsTheMeshOfTheSexChosenAsEachRecordIsShownOrTheFirstWhenNoneIsOfItAndOffersAChoiceOnlyBetweenSeveral() => Headless.Run(async () =>
    {
        var sex = MaleFemaleGender.Female;
        var files = new Dictionary<string, IReadOnlyList<ModelFile>> { ["Both"] = [Male, Female], ["Ground"] = [Ground] };
        using var mesh = new Mesh3DViewModel(
            true,
            () => sex, new Orbit());
        mesh.IsShown = true;

        mesh.Show(new FakeSubject("Both") { Meshes = files["Both"] });
        await Ui.Until(() => Shows(mesh, Female), "the female mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        sex = MaleFemaleGender.Male;
        mesh.Show(new FakeSubject("Both") { Meshes = files["Both"] });
        await Ui.Until(() => Shows(mesh, Male), "the male mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        mesh.HasChoice.ShouldBeTrue();
        mesh.Only.ShouldBeNull();
        mesh.Show(new FakeSubject("Ground") { Meshes = files["Ground"] });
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
            true,
            () => sex, new Orbit());
        mesh.IsShown = true;

        mesh.Show(new FakeSubject("Wig") { Meshes = [wig, helmetMale, helmetFemale] });
        await Ui.Until(() => Shows(mesh, wig), "the worn wig though no man's is worn", () => $"{mesh.Selected}").ConfigureAwait(true);
        sex = MaleFemaleGender.Female;
        mesh.Show(new FakeSubject("Wig") { Meshes = [wig, helmetMale, helmetFemale] });
        await Ui.Until(() => Shows(mesh, wig), "the worn wig", () => $"{mesh.Selected}").ConfigureAwait(true);
    });

    [Fact]
    public Task ARecordBuiltFromTheSameMeshAsTheOneBeforeIsDrawnAgainWithItsOwnRaysAndTheWorkClears() => Headless.Run(async () =>
    {
        var cast = new List<string>();
        using var mesh = new Mesh3DViewModel(
            true,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.ShowRays = true;
        mesh.IsShown = true;

        mesh.Show(new FakeSubject("First") { Meshes = [Female], Cast = cast.Add });
        await Ui.Until(() => cast.Count == 1 && !mesh.Working, "the first record drawn").ConfigureAwait(true);
        mesh.Show(new FakeSubject("Second") { Meshes = [Female], Cast = cast.Add });

        await Ui.Until(() => cast.Count == 2 && !mesh.Working, "the second record drawn", () => string.Join(", ", cast)).ConfigureAwait(true);
        cast.ShouldBe(["First", "Second"]);
    });

    [Fact]
    public Task AnNpcsHeadIsDrawnOverItsBodyAtItsOwnWeightWithNoRaysToShow() => Headless.Run(async () =>
    {
        var head = new ModelFile(ModelPart.Head, "head.nif", Sex: MaleFemaleGender.Female) { Weight = 30 };
        var body = new ModelFile(ModelPart.Addon, "body_1.nif", Sex: MaleFemaleGender.Female) { Addon = "NakedTorso", LowPath = "body_0.nif" };
        var drawn = new System.Collections.Concurrent.ConcurrentQueue<string>();
        var cast = new List<string>();
        using var mesh = new Mesh3DViewModel(
            true,
            () => MaleFemaleGender.Male, new Orbit());
        mesh.ShowRays = true;
        mesh.IsShown = true;

        mesh.Show(new FakeSubject("Lydia") { Meshes = [head], Body = [body], Drawn = (f, _) => { drawn.Enqueue(f.Path); return []; }, Cast = cast.Add });
        await Ui.Until(() => drawn.Contains("body_1.nif") && !mesh.Working, "the head and its body drawn", () => string.Join(", ", drawn)).ConfigureAwait(true);

        drawn.ShouldContain("head.nif");
        mesh.Selected.ShouldNotBeNull().Label.ShouldBe(Strings.ModelHead);
        (mesh.IsWorn, mesh.CanShowRays, mesh.CanShowBody, mesh.HasWeights, mesh.Weight).ShouldBe((false, false, true, true, 30));
        cast.ShouldBeEmpty();
        mesh.ShowBody = false;
        mesh.HasWeights.ShouldBeFalse();
    });

    [Fact]
    public Task TheMeshShownStaysAsItIsInTheViewUntilTheNextRecordsIsDrawn() => Headless.Run(async () =>
    {
        static RenderPart Part(string name, float height) => new(new MeshPart(name, new[] { 0, 0, height }, ReadOnlyMemory<float>.Empty, ReadOnlyMemory<float>.Empty, ReadOnlyMemory<uint>.Empty, null!), null, null);
        static FakeSubject Worn(string name, float? weight = null) => new(name)
        {
            Meshes = [new(ModelPart.Addon, $"{name}_1.nif", Sex: MaleFemaleGender.Female) { Addon = name, LowPath = $"{name}_0.nif", Weight = weight }, Ground],
            Drawn = (f, _) => [Part(name, f.Path.EndsWith("_0.nif", StringComparison.Ordinal) ? 10 : 30)],
        };
        using var mesh = new Mesh3DViewModel(
            false,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;
        var window = new Window { Width = 500, Height = 700, Content = new Mesh3DView { DataContext = mesh } };
        window.Show();
        mesh.Show(Worn("Dress"));
        await Ui.Until(() => mesh.Parts.Count == 1 && !mesh.Working, "the first drawn").ConfigureAwait(true);
        List<(string Name, float Height)?> drawn = [];
        mesh.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(mesh.Parts))
            {
                drawn.Add(mesh.Parts.Count == 0 ? null : (mesh.Parts[0].Part.Name, mesh.Parts[0].Part.Positions.Span[2]));
            }
        };

        mesh.Show(Worn("Robe", weight: 50));
        await Ui.Until(() => drawn.Count > 0 && !mesh.Working, "the next drawn").ConfigureAwait(true);
        drawn.ShouldBe([("Robe", 20)]);
        (mesh.KeepsView, mesh.Selected?.Files[0].Addon).ShouldBe((false, "Robe"));

        mesh.Show(new FakeSubject("Nothing"));
        await Ui.Until(() => mesh.Parts.Count == 0 && !mesh.Working, "one without meshes").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task WithoutMeshShapeThereAreNoRaysToShowAndOnlyTheMeshIsDrawn() => Headless.Run(async () =>
    {
        var part = new RenderPart(null!, null!, null);
        using var mesh = new Mesh3DViewModel(
            false,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;

        mesh.CanShowRays.ShouldBeFalse();
        mesh.ShowRays = true;
        mesh.Show(new FakeSubject("Both") { Meshes = [Female], Drawn = (_, _) => [part] });
        await Ui.Until(() => mesh.Parts.Count > 0, "the mesh drawn", () => $"{mesh.Parts.Count}").ConfigureAwait(true);
        mesh.Parts.ShouldBe([part]);
    });

    [Fact]
    public Task OffersTheBodyAndRaysOnlyWhileAWornMeshIsDrawn() => Headless.Run(async () =>
    {
        var files = new Dictionary<string, IReadOnlyList<ModelFile>> { ["Both"] = [Male, Female, Ground], ["Ground"] = [Ground] };
        using var mesh = new Mesh3DViewModel(
            true,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;

        mesh.Show(new FakeSubject("Both") { Meshes = files["Both"] });
        await Ui.Until(() => Shows(mesh, Female), "the female mesh", () => $"{mesh.Selected}").ConfigureAwait(true);
        mesh.IsWorn.ShouldBeTrue();
        mesh.CanShowRays.ShouldBeTrue();
        mesh.Selected = Of(mesh, Ground);
        mesh.IsWorn.ShouldBeFalse();
        mesh.CanShowRays.ShouldBeFalse();
        mesh.Show(new FakeSubject("Ground") { Meshes = files["Ground"] });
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
            false,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;
        mesh.Show(new FakeSubject("Both") { Meshes = files["Both"] });
        await Ui.Until(() => Shows(mesh, Female), "the preview sex's mesh").ConfigureAwait(true);
        mesh.Choice.ShouldBeNull();

        mesh.Selected = Of(mesh, Male);
        mesh.Show(new FakeSubject("Ground") { Meshes = files["Ground"] });
        await Ui.Until(() => Shows(mesh, Ground), "the ground mesh, all there is").ConfigureAwait(true);
        mesh.Choice.ShouldBe(MeshChoice.Of(Male));
        mesh.Show(new FakeSubject("Both") { Meshes = files["Both"] });
        await Ui.Until(() => Shows(mesh, Male), "the male mesh again", () => $"{mesh.Selected}").ConfigureAwait(true);

        mesh.Show(new FakeSubject("Races") { Meshes = files["Races"] });
        await Ui.Until(() => mesh.Files.Count == 2 && mesh.Selected?.Files[0].Path == "female.nif", "a woman's mesh, there being no man's").ConfigureAwait(true);
        mesh.Selected = Of(mesh, khajiitFemale);
        mesh.Show(new FakeSubject("MoreRaces") { Meshes = files["MoreRaces"] });
        await Ui.Until(() => mesh.Selected?.Files[0].Path == "other.nif", "the Khajiit mesh again", () => $"{mesh.Selected}").ConfigureAwait(true);
    });

    [Fact]
    public void LinkedViewsShareOneCameraAndOneUnlinkedKeepsWhereItWasThenGoesItsOwnWay()
    {
        var linked = new Orbit();
        Mesh3DViewModel View() => new(
            false,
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
            false,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;

        mesh.Show(new FakeSubject("UrsineBra") { Meshes = [armor, bra, khajiit, Ground], Drawn = (f, _) => { drawn.Add(f.Path); return []; } });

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
            false,
            () => MaleFemaleGender.Female, new Orbit());
        mesh.IsShown = true;
        mesh.Show(new FakeSubject("Plate") { Meshes = [Female], Drawn = (_, skin) => { asked.Add(skin); return []; } });
        await Ui.Until(() => asked.Count == 1 && !mesh.Working, "drawn with the pattern").ConfigureAwait(true);

        mesh.ShowSkin = true;

        await Ui.Until(() => asked.Count == 2 && !mesh.Working, "drawn again").ConfigureAwait(true);
        asked.ShouldBe([false, true]);
    });

    [Fact]
    public Task ASubjectThatLooksOtherwiseIsDrawnAgainWithTheCameraWhereItIsAtTheWeightChosen() => Headless.Run(async () =>
    {
        ModelFile dress = new(ModelPart.Model, "dress_1.nif") { LowPath = "dress_0.nif" };
        static RenderPart Part(float height) => new(new MeshPart("Dress", new[] { 0, 0, height }, ReadOnlyMemory<float>.Empty, ReadOnlyMemory<float>.Empty, ReadOnlyMemory<uint>.Empty, null!), null, null);
        FakeSubject Dress(string name, int look) => new(name) { Look = look, Meshes = [dress], Drawn = (f, _) => [Part(f.Path == "dress_0.nif" ? 10 : 30)] };
        using var mesh = new Mesh3DViewModel(false, () => MaleFemaleGender.Female, new Orbit()) { IsShown = true };
        async Task<bool> KeepsAfter(Action act)
        {
            var before = mesh.Parts;
            act();
            await Ui.Until(() => !ReferenceEquals(mesh.Parts, before), "drawn again").ConfigureAwait(true);
            return mesh.KeepsView;
        }

        (await KeepsAfter(() => mesh.Show(Dress("Dress", 1))).ConfigureAwait(true)).ShouldBeFalse();
        float Height() => mesh.Parts.Single().Part.Positions.Span[2];
        (mesh.HasChoice, mesh.HasWeights, mesh.Weight, Height()).ShouldBe((false, true, 100, 30));
        (await KeepsAfter(() => mesh.Show(Dress("Dress", 2))).ConfigureAwait(true)).ShouldBeTrue();
        (await KeepsAfter(() => mesh.Weight = 25).ConfigureAwait(true)).ShouldBeTrue();
        Height().ShouldBe(15);
        (await KeepsAfter(() => mesh.Show(Dress("Boots", 2))).ConfigureAwait(true)).ShouldBeFalse();
        (mesh.Weight, Height()).ShouldBe((25, 15));
        mesh.Show(new FakeSubject("Ground") { Meshes = [Ground] });
        await Ui.Until(() => Shows(mesh, Ground), "a mesh of one weight").ConfigureAwait(true);
        mesh.HasWeights.ShouldBeFalse();
    });

    private static bool Shows(Mesh3DViewModel mesh, ModelFile file) => mesh.Selected?.Files is [var only] && only == file;

    private static MeshGroup Of(Mesh3DViewModel mesh, ModelFile file) => mesh.Choices.Single(g => g.Files.Contains(file));
}
