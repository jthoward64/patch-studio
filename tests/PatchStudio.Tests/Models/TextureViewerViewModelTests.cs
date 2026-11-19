// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class TextureViewerViewModelTests
{
    private static readonly RecordKind Armor = new(typeof(IArmorGetter), "Armor", "ARMO");

    [Fact]
    public Task OpensATextureAskedForBeforeThePanelReadsTheRecordAndAfter() => Headless.Run(async () =>
    {
        var model = new ModelInfo(new ModelFile(ModelPart.Model, "a.nif"), [new NifShape("Body", ["textures/a.dds", "textures/b.dds"], null)], null);
        using var texture = new TextureViewerViewModel((_, _) => Task.FromResult<IReadOnlyList<ModelInfo>>([model]), _ => Task.FromResult<DdsImage?>(null));

        texture.Show(Armor, new RecordSummary(new FormKey(ModKey.FromFileName("Armory.esp"), 1), "Cuirass", null, []));
        texture.Open("Textures/B.dds");
        texture.IsShown = true;
        await Ui.Until(() => texture.Paths.Count == 2, "the record's textures").ConfigureAwait(true);
        texture.Selected.ShouldBe("textures/b.dds");

        texture.Open("textures/a.dds");
        texture.Selected.ShouldBe("textures/a.dds");
    });
}
