// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A Fallout 4 key, which always carries a name, read and renamed as any named record is.</summary>
public sealed class Fallout4KeyNameTests
{
    [Fact]
    public void AKeysNameIsReadAndAProjectRenamingItWritesTheNewNameToThePlugin()
    {
        using var tree = new TempTree();
        var goods = new Fallout4Mod(ModKey.FromFileName("Goods.esp"), Fallout4Release.Fallout4);
        var key = goods.Keys.AddNew("VaultKey");
        key.Name = "Vault Key";
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        goods.WriteToBinary(tree.Path("game/Data/Goods.esp"));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Goods.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
        var keys = session.Records.Kind("Key");

        keys.Named.ShouldBeTrue();
        session.Contexts(keys, session.Records.Catalog(keys).Records).Single().Name.ShouldBe("Vault Key");
        session.Do([new AddRule(new Edit(key.FormKey, new SetName("[Key] Vault Key")))]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        written.Keys.Single().Name!.String.ShouldBe("[Key] Vault Key");
    }
}
