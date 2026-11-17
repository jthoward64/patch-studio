// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup;
using PatchStudio.Core.GameSetup.Archives;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.Archives;

public sealed class ArchiveIndexTests
{
    [Fact]
    public void LaterArchiveWinsAndUnreadableIsReported()
    {
        var layer = new DataLayer(DataLayerKind.Game, "/data", null, new SamePath());
        DataFile Archive(string name) => new(name, layer, name);
        var low = Archive("low.bsa");
        var high = Archive("high.bsa");
        var broken = Archive("broken.bsa");
        var contents = new Dictionary<DataFile, IReadOnlyList<string>?>
        {
            [low] = [@"Meshes\a.nif", "textures/t.dds"],
            [broken] = null,
            [high] = ["meshes/A.NIF"],
        };

        var index = ArchiveIndex.Build([low, broken, high], a => contents[a]);

        index.TryGet("meshes/a.nif", out var mesh).ShouldBeTrue();
        mesh.Archive.ShouldBe(high);
        index.TryGet(@"TEXTURES\t.dds", out var texture).ShouldBeTrue();
        texture.Archive.ShouldBe(low);
        index.Unreadable.ShouldBe([broken]);
    }

    private sealed class SamePath : IDataPathMap
    {
        public string? ToDataPath(string layerPath) => layerPath;
    }
}
