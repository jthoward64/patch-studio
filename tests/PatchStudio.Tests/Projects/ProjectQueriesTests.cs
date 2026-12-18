// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp.Blocks;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ProjectQueriesTests
{
    [Fact]
    public async Task AMeshDrawnAgainGivesTheSamePartsAsBeforeWithoutReadingItAgain()
    {
        using var game = new SkyrimMo2();
        var modlist = game.Write();
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), game.Tree.Path("project"), []), TestContext.Current.CancellationToken);
        var queries = new ProjectQueries(() => Task.FromResult(session));
        var file = new ModelFile(ModelPart.Model, "armor/missing.nif");

        var first = await queries.DrawAsync(file);
        var again = await queries.DrawAsync(file with { });

        first.ShouldBeEmpty();
        again.ShouldBeSameAs(first);
    }

    [Fact]
    public async Task AShapeTheGameDoesNotDrawIsNotDrawnAndEveryOtherIs()
    {
        using var game = new SkyrimMo2();
        var nif = NifFiles.Load(new MemoryStream(await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "assets", "skyrimse", "outfits", "guard", "cuirassf_1.nif"), TestContext.Current.CancellationToken)));
        var shapes = nif.GetShapes().ToList();
        var hidden = shapes.First(s => nif.GetShader(s) is BSLightingShaderProperty);
        ((BSLightingShaderProperty)nif.GetShader(hidden)!).Alpha = 0;
        using (var saved = new MemoryStream())
        {
            nif.Save(saved);
            game.Tree.File("game/Data/meshes/armor/helper.nif", saved.ToArray());
        }
        var modlist = game.Write();
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), game.Tree.Path("project"), []), TestContext.Current.CancellationToken);
        var queries = new ProjectQueries(() => Task.FromResult(session));

        var drawn = await queries.DrawAsync(new ModelFile(ModelPart.Model, "meshes/armor/helper.nif"));

        drawn.Select(p => p.Part.Name).ShouldBe(shapes.Where(s => s != hidden).Select(s => s.Name!.String), ignoreOrder: true);
    }

    [Fact]
    public async Task SkinIsDrawnWithAPatternUnlessItsOwnTexturesAreAskedFor()
    {
        using var game = new SkyrimMo2();
        game.Tree.File("game/Data/meshes/armor/guard.nif", await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "assets", "skyrimse", "outfits", "guard", "cuirassf_1.nif"), TestContext.Current.CancellationToken));
        var modlist = game.Write();
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), game.Tree.Path("project"), []), TestContext.Current.CancellationToken);
        var queries = new ProjectQueries(() => Task.FromResult(session));
        var file = new ModelFile(ModelPart.Model, "meshes/armor/guard.nif");

        var pattern = await queries.DrawAsync(file);
        var own = await queries.DrawAsync(file, skin: true);

        pattern.Single(p => p.Part.Shape.Skin).Diffuse.ShouldNotBeNull();
        // the test game has no body texture, so asked for its own the skin is drawn untextured
        own.Single(p => p.Part.Shape.Skin).Diffuse.ShouldBeNull();
        own.Where(p => !p.Part.Shape.Skin).Select(p => p.Part.Name).ShouldBe(pattern.Where(p => !p.Part.Shape.Skin).Select(p => p.Part.Name));
        (await queries.DrawAsync(file, skin: true)).ShouldBeSameAs(own);
    }
}
