// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class SpriggitTests
{
    // logs its arguments; serialize copies the plugin into the folder, deserialize copies a prepared Spriggit.esp out
    private const string FakeCli = """
        #!/bin/sh
        echo "$@" >> "$(dirname "$0")/args.log"
        case "$1" in
          serialize) mkdir -p "$5" && cp "$3" "$5/plugin.esp" ;;
          deserialize) cp "$(dirname "$0")/Spriggit.esp" "$5" ;;
        esac
        """;

    [Fact]
    public void WritesThePluginThenHasSpriggitConvertItIntoAFolderNamedAfterIt()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "the fake CLI is a shell script");
        using var tree = new TempTree();
        var (master, cuirass) = Master();
        var session = Open(tree, master);
        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]);
        var cli = Cli(tree);
        var writer = new SpriggitWriter(session.Writers.OfType<EspWriter>().Single(), GameRelease.SkyrimSE, () => cli);
        var armor = session.Records.Kind("Armor");
        var records = session.Contexts(armor, session.Records.Catalog(armor).Records).ToDictionary(r => r.FormKey, r => r);

        tree.File("out/Mine.esp/records/Dropped.yaml", "");
        tree.File($"out/{ExportedMods.Marker}", "Mine.esp/records/Dropped.yaml\n");

        var result = writer.Write(new WriteRequest([.. session.Replay.Edits.Select(e => e.Edit)], records, session.Modlist, tree.Path("out"), "Mine"));

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe([Path.Combine("Mine.esp", "plugin.esp")]);
        File.Exists(tree.Path("out/Mine.esp/records/Dropped.yaml")).ShouldBeFalse();
        tree.File("theirs/Mine.esp/notes.txt", "");
        writer.Write(new WriteRequest([.. session.Replay.Edits.Select(e => e.Edit)], records, session.Modlist, tree.Path("theirs"), "Mine"))
            .Problems.ShouldBe([new NotOurs("Mine.esp")]);
        File.ReadAllText(tree.Path("bin/args.log")).ShouldEndWith("/text/Mine.esp --GameRelease SkyrimSE --PackageName Spriggit.Yaml\n");
        new SpriggitWriter(session.Writers.OfType<EspWriter>().Single(), GameRelease.SkyrimSE, () => null)
            .Write(new WriteRequest([], records, session.Modlist, tree.Path("none"), "Mine")).Problems.ShouldBe([new SpriggitMissing()]);
    }

    [Fact]
    public void WritesIntoAFolderOnAnotherFilesystemThanTheTemporaryOneAndLeavesNothingElseThere()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "the fake CLI is a shell script");
        var output = Path.Combine(AppContext.BaseDirectory, $"spriggit-{Guid.NewGuid():N}");
        try
        {
            Assert.SkipUnless(OnAnotherFilesystem(output), "the temporary folder is on the same filesystem as the tests");
            using var tree = new TempTree();
            var (master, cuirass) = Master();
            var session = Open(tree, master);
            session.Do([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]);
            var cli = Cli(tree);
            var writer = new SpriggitWriter(session.Writers.OfType<EspWriter>().Single(), GameRelease.SkyrimSE, () => cli);
            var armor = session.Records.Kind("Armor");
            var records = session.Contexts(armor, session.Records.Catalog(armor).Records).ToDictionary(r => r.FormKey, r => r);

            var result = writer.Write(new WriteRequest([.. session.Replay.Edits.Select(e => e.Edit)], records, session.Modlist, output, "Mine"));

            result.Problems.ShouldBeEmpty();
            result.Files.ShouldBe([Path.Combine("Mine.esp", "plugin.esp")]);
            Directory.EnumerateFileSystemEntries(output).Select(Path.GetFileName).ShouldBe(["Mine.esp"]);
        }
        finally
        {
            if (Directory.Exists(output))
            {
                Directory.Delete(output, recursive: true);
            }
        }
    }

    // whether a folder only reaches there from the temporary folder by copying
    private static bool OnAnotherFilesystem(string folder)
    {
        var probe = Directory.CreateTempSubdirectory("patchstudio-probe-").FullName;
        try
        {
            Directory.Move(probe, folder);
            Directory.Delete(folder);
            return false;
        }
        catch (IOException)
        {
            Directory.Delete(probe);
            return true;
        }
    }

    private static (SkyrimMod Master, Armor Cuirass) Master()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        return (master, cuirass);
    }

    private static ProjectSession Open(TempTree tree, SkyrimMod master)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), new Project(Guid.Empty, []), []);
        var armor = session.Records.Kind("Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);
        return session;
    }

    private static SpriggitCli Cli(TempTree tree)
    {
        tree.File("bin/spriggit", FakeCli);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(tree.Path("bin/spriggit"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return new SpriggitCli(tree.Path("bin/spriggit"));
    }
}
