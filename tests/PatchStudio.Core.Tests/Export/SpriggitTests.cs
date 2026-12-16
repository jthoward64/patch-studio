// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
    public void AnExportAsSpriggitTextPutsEachPluginInAFolderNamedAfterItAndWithoutTheToolLeavesThePluginOut()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "the fake CLI is a shell script");
        using var tree = new TempTree();
        var (master, cuirass) = Master();
        var session = Open(tree, master);
        session.Rename("Mine");
        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]);
        var output = new MemoryFiles();
        var plugin = session.Export(ExportFormat.Plugin, output);
        plugin.Files.ShouldBe(["Mine.esp"]);

        var text = SpriggitText.Convert(plugin, output, GameRelease.SkyrimSE, Cli(tree));

        text.Files.ShouldBe(["Mine.esp/plugin.esp"]);
        text.Problems.ShouldBeEmpty();
        text.Complete.ShouldBeTrue();
        output.Files.Keys.ShouldBe(["Mine.esp/plugin.esp"]);
        File.ReadAllText(tree.Path("bin/args.log")).ShouldEndWith("/text/Mine.esp --GameRelease SkyrimSE --PackageName Spriggit.Yaml\n");
        var none = new MemoryFiles();
        var missing = SpriggitText.Convert(session.Export(ExportFormat.Plugin, none), none, GameRelease.SkyrimSE, null);
        missing.Files.ShouldBeEmpty();
        missing.Problems.ShouldBe([new SpriggitMissing()]);
        missing.Complete.ShouldBeFalse();
        none.Files.ShouldBeEmpty();
    }

    [Fact]
    public void ATextExportMissingAPluginTheToolFailedOnIsNotComplete()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "the fake CLI is a shell script");
        using var tree = new TempTree();
        tree.File("bin/spriggit", "#!/bin/sh\ncase \"$3\" in *Second.esp) exit 3 ;; esac\nmkdir -p \"$5\" && cp \"$3\" \"$5/plugin.esp\"\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(tree.Path("bin/spriggit"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        var output = new MemoryFiles();
        output.Write("First.esp", [1]);
        output.Write("Second.esp", [2]);

        var text = SpriggitText.Convert(new ExportResult(["First.esp", "Second.esp"], [], true), output, GameRelease.SkyrimSE, new SpriggitCli(tree.Path("bin/spriggit")));

        text.Files.ShouldBe(["First.esp/plugin.esp"]);
        text.Problems.ShouldHaveSingleItem().ShouldBeOfType<SpriggitFailed>();
        text.Complete.ShouldBeFalse();
    }

    [Fact]
    public void SpriggitIsNoTargetALayerCanHaveOnlyAFormatThePluginIsExportedIn()
    {
        using var tree = new TempTree();
        var (master, _) = Master();
        var session = Open(tree, master);

        session.Writers.Select(w => w.Info.Id).ShouldBe([EspWriter.Id]);
        session.Plan().Assignments.ShouldAllBe(a => a.Writer.Info.Id == EspWriter.Id);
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
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.Of([]), []);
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
