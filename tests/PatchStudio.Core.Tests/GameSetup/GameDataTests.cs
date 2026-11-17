// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.GameSetup;
using PatchStudio.Core.GameSetup.Archives;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup;

public sealed class GameDataTests
{
    [Fact]
    public void LooseBeatsArchivedAndBothOpen()
    {
        using var tree = new TempTree();
        tree.File("game/Data/meshes/a.nif", "loose");
        TestBa2.Write(tree.Path("game/Data/Test.ba2"), [("meshes/a.nif", "archived"), ("*strings/x.strings", "from archive")]);
        tree.File("game/Fallout4_Default.ini", "[Archive]\nSResourceArchiveList=Test.ba2\n");

        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));

        data.TryGet(@"MESHES\a.nif", out var mesh).ShouldBeTrue();
        mesh!.Source.Value.ShouldBeOfType<DataFile>();
        Read(data, mesh).ShouldBe("loose");
        data.TryGet("strings/x.strings", out var strings).ShouldBeTrue();
        strings!.Source.Value.ShouldBeOfType<ArchivedFile>();
        Read(data, strings).ShouldBe("from archive");
        data.TryGet("missing.nif", out _).ShouldBeFalse();
    }

    private static string Read(GameData data, GameFile file)
    {
        using var reader = new StreamReader(data.OpenRead(file));
        return reader.ReadToEnd();
    }
}
