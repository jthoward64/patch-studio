// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Archives;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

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
        Path.GetFullPath(data.LoosePath(@"MESHES\a.nif")!).ShouldBe(tree.Path("game/Data/meshes/a.nif"));
        data.LoosePath("strings/x.strings").ShouldBeNull();
        data.LoosePath("missing.nif").ShouldBeNull();
    }

    [Fact]
    public void ListsTheFilesUnderAFolderLooseAndArchivedButNotItsNamesakesOrTheArchives()
    {
        using var tree = new TempTree();
        tree.File("game/Data/SKSE/Plugins/Rules/a.ini", "");
        tree.File("game/Data/SKSE/Plugins/Rules/Deeper/b.ini", "");
        tree.File("game/Data/SKSE/Plugins/RulesOther/c.ini", "");
        tree.File("game/Data/root.ini", "");
        TestBa2.Write(tree.Path("game/Data/Test.ba2"), [("skse/plugins/rules/d.ini", "archived")]);
        tree.File("game/Fallout4_Default.ini", "[Archive]\nSResourceArchiveList=Test.ba2\n");

        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));

        data.FilesUnder(@"skse\PLUGINS\rules\").Select(p => p.ToUpperInvariant()).Order(StringComparer.Ordinal).ShouldBe(
            ["SKSE/PLUGINS/RULES/A.INI", "SKSE/PLUGINS/RULES/D.INI", "SKSE/PLUGINS/RULES/DEEPER/B.INI"]);
        data.FilesUnder("").Select(p => p.ToUpperInvariant()).ShouldContain("ROOT.INI");
        data.FilesUnder("").ShouldNotContain(p => p.EndsWith(".ba2", StringComparison.OrdinalIgnoreCase));
        data.FilesUnder("Missing").ShouldBeEmpty();
        data.FilesUnder(@"skse\PLUGINS\rules\", nested: false).Select(p => p.ToUpperInvariant()).Order(StringComparer.Ordinal).ShouldBe(
            ["SKSE/PLUGINS/RULES/A.INI", "SKSE/PLUGINS/RULES/D.INI"]);
        data.FilesUnder("", nested: false).Select(p => p.ToUpperInvariant()).ShouldBe(["ROOT.INI"]);
        var resolver = new PatchStudio.Core.Records.RecordResolver(data, PatchStudio.Core.Records.RecordKinds.For(GameRelease.Fallout4));
        var written = PatchStudio.Core.Patching.OverlaidFiles.Written(
            new PatchStudio.Core.Patching.ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword"))),
            new Dictionary<string, byte[]> { ["Mine_KID.ini"] = [], ["skse/x.ini"] = [] });
        written.FilesUnder("", nested: false).Select(p => p.ToUpperInvariant()).Order(StringComparer.Ordinal).ShouldBe(["MINE_KID.INI", "ROOT.INI"]);
    }

    private static string Read(GameData data, GameFile file)
    {
        using var reader = new StreamReader(data.OpenRead(file));
        return reader.ReadToEnd();
    }
}
