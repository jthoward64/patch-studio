// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class ExportRunTests
{
    [Fact]
    public void WritesSeveralPresetsIntoOneArchive()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var session = new ProjectSession(data, new Project(Guid.Empty, []), []);
        session.Do([new AddManualEdit(new SetName(cuirass.FormKey, "Plate"))]);

        var result = ExportRun.Write(session, [ExportPresets.Plugin, ExportPresets.Frameworks], tree.Path("out"), "Mine", zip: true);

        result.Files.ShouldBe(["Mine.zip"]);
        using var archive = ZipFile.OpenRead(tree.Path("out/Mine.zip"));
        archive.Entries.Select(e => e.FullName.Replace('\\', '/')).Order(StringComparer.Ordinal)
            .ShouldBe(["Frameworks, then plugin/Mine.esp", "Plugin only/Mine.esp"]);
    }
}
