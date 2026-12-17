// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using PatchStudio.Tests.Fakes;
using PatchStudio.ViewModels.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class TextureViewerViewModelTests
{
    [Fact]
    public Task OpensATextureAskedForBeforeThePanelReadsTheRecordAndAfter() => Headless.Run(async () =>
    {
        var model = new ModelInfo(new ModelFile(ModelPart.Model, "a.nif"), [new NifShape("Body", ["textures/a.dds", "textures/b.dds"], null)], null);
        using var texture = new TextureViewerViewModel(_ => Task.FromResult<DdsImage?>(null));

        texture.Show(new FakeSubject("Cuirass") { Models = [model] });
        texture.Open("Textures/B.dds");
        texture.IsShown = true;
        await Ui.Until(() => texture.Paths.Count == 2, "the record's textures").ConfigureAwait(true);
        texture.Selected.ShouldBe("textures/b.dds");

        texture.Open("textures/a.dds");
        texture.Selected.ShouldBe("textures/a.dds");
    });

    [Fact]
    public Task ATexturePickedOpensTheNextRecordsTextureOfTheSameKind() => Headless.Run(async () =>
    {
        static ModelInfo Model(string name) => new(new ModelFile(ModelPart.Model, $"{name}.nif"), [new NifShape("Body", [$"textures/{name}.dds", $"textures/{name}_n.dds"], null)], null);
        using var texture = new TextureViewerViewModel(_ => Task.FromResult<DdsImage?>(null));
        texture.IsShown = true;
        texture.Show(new FakeSubject("iron") { Models = [Model("iron")] });
        await Ui.Until(() => texture.Paths.Count == 2, "the iron textures").ConfigureAwait(true);
        texture.Selected.ShouldBe("textures/iron.dds");

        texture.Selected = "textures/iron_n.dds";
        texture.Show(new FakeSubject("steel") { Models = [Model("steel")] });
        await Ui.Until(() => texture.Selected == "textures/steel_n.dds", "the steel normal map", () => $"{texture.Selected}").ConfigureAwait(true);
    });

    [Theory]
    [InlineData("textures/iron_n.dds", "N")]
    [InlineData("Textures\\Iron\\Cuirass_MSN.DDS", "MSN")]
    [InlineData("textures/iron.dds", "")]
    [InlineData("textures/body_1.dds", "")]
    [InlineData("textures/iron_cuirass.dds", "")]
    public void ATexturesKindIsTheShortLetterSuffixOfItsName(string path, string kind) => TextureKinds.Of(path).ShouldBe(kind);
}
