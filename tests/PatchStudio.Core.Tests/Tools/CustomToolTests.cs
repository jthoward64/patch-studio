// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Settings;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>A program the user added, here a shell script, run on a project.</summary>
public sealed class CustomToolTests : IDisposable
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
    private static readonly FormKey Boots = new(ModKey.FromFileName("Base.esm"), 0x800);

    private readonly TempTree _tree = new();
    private readonly List<string> _asked = [];

    // the settings of a first run, as if a run before had them
    private Dictionary<string, object>? _before;

    public void Dispose() => _tree.Dispose();

    [Theory]
    [InlineData("", new string[0])]
    [InlineData("  -a  -b ", new[] { "-a", "-b" })]
    [InlineData("""-D:"{data}" "two words" "" {OUTPUT}/x""", new[] { "-D:/some data", "two words", "", "/out/x" })]
    public void ArgumentsAreTakenApartOutsideQuotesBeforePlacesAreFilledIn(string arguments, string[] expected) =>
        new CustomProgram("A", "/a", arguments).Split(new Dictionary<string, string> { ["{data}"] = "/some data", ["{output}"] = "/out" }).ShouldBe(expected);

    [Fact]
    public void AProgramIsHandedTheModlistAndWhatItWritesIsTheLayersAndItIsStaleOnceAFileItReadChanges()
    {
        var session = Open();
        Edited(session, "Low Boots");

        var made = Run(session, """
            cat textures/a.dds > textures/made.dds; echo out > "$2/out.txt"; cat "$3" > "$2/plugins.txt"; ls "$4" > "$2/ini.txt"; cat textures/late.dds 2> /dev/null; pwd > "$2/where.txt"
            """);

        var texts = made.Files.Texts();
        texts.Keys.ShouldBe(["textures/made.dds", "out.txt", "plugins.txt", "ini.txt", "where.txt"], ignoreOrder: true);
        texts["textures/made.dds"].ShouldBe("a");
        texts["plugins.txt"].ShouldStartWith("*Base.esm\r\n*");
        texts["ini.txt"].ShouldContain("Skyrim.ini");
        Keep(session, made);
        CustomTool.Of(Layer(session).Run).ShouldBe(Program(""));
        Stale(session).ShouldBeFalse();
        _tree.File($"{Mods}/Base/textures/b.dds", "not read");
        Stale(Reopened(session)).ShouldBeFalse();
        _tree.File($"{Mods}/Base/textures/late.dds", "looked for");
        Stale(Reopened(session)).ShouldBeTrue();
    }

    [Fact]
    public void APluginBecomesEditsOrStaysAFileAsAnsweredAndTheAnswerHoldsForTheNextRun()
    {
        var session = Open();
        Plugin("Edits.esp", "Program Boots", created: true);
        Plugin("Own.esp", "Other Boots", created: false);
        var copy = $"cp '{_tree.Path("Edits.esp")}' '{_tree.Path("Own.esp")}' .";

        var made = Run(session, copy, plugin => plugin == "Own.esp" ? PluginUse.File : PluginUse.Records);

        _asked.ShouldBe(["Edits.esp", "Own.esp"]);
        made.Files.List.Keys.ShouldBe(["Own.esp"]);
        Keep(session, made);
        Name(session).ShouldBe("Program Boots");
        var created = Layer(session).Created.Single();
        created.EditorId.ShouldBe("New");

        _asked.Clear();
        var again = Run(session, copy, again: true);

        _asked.ShouldBeEmpty();
        again.Files.List.Keys.ShouldBe(["Own.esp"]);
        Keep(session, again, rerun: true);
        Layer(session).Created.Single().ShouldBe(created);
    }

    [Fact]
    public void FromTheLastResultItFindsItsFilesAndEditsAndFromScratchNeither()
    {
        var session = Open();
        Plugin("Edits.esp", "Program Boots", created: true);
        Keep(session, Run(session, $"cp '{_tree.Path("Edits.esp")}' .; echo mine > mine.txt", _ => PluginUse.Records));
        var created = Layer(session).Created.Single();

        var on = Run(session, "echo more > more.txt", again: true, last: true);

        on.Files.List.Keys.ShouldBe(["mine.txt", "more.txt"], ignoreOrder: true);
        Keep(session, on, rerun: true);
        Name(session).ShouldBe("Program Boots");
        Layer(session).Created.Single().ShouldBe(created);

        var fresh = Run(session, "ls > all.txt", again: true);

        fresh.Files.List.Keys.ShouldBe(["all.txt"]);
        fresh.Files.Texts()["all.txt"].ShouldNotContain("mine.txt");
        fresh.Records.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void APluginThatNeedsTheLayersBelowIsTakenAsEditsAndAChangedPluginOfTheModlistStaysAFile()
    {
        var session = Open();
        session.Do([new AddRule(new Edit(Boots, new SetName("Low Boots")))]);
        var below = session.PluginBelow().Plugin.ModKey;
        Plugin("Bound.esp", "Bound Boots", created: false, below);

        var made = Run(session, $"cp '{_tree.Path("Bound.esp")}' .; cat Base.esm > '{_tree.Path("copy")}'; cp '{_tree.Path("copy")}' Base.esm");

        _asked.ShouldBeEmpty();
        made.Files.List.Keys.ShouldBe(["Base.esm"]);
        Keep(session, made);
        session.PluginBelow("p", own: true).Plugin.EnumerateMajorRecords().OfType<IArmorGetter>().Single(a => a.FormKey == Boots).Name?.String.ShouldBe("Bound Boots");
    }

    [Fact]
    public void WritingNothingOrStoppingAtTheQuestionLeavesNoLayerAndAnErrorCodeKeepsWhatWasWritten()
    {
        var session = Open();
        Plugin("Edits.esp", "Program Boots", created: false);

        Should.Throw<NothingMadeException>(() => Run(session, "mkdir 'SSEEdit Backups'; echo old > 'SSEEdit Backups/Base.esm.bak'"));
        Should.Throw<ToolFailedException>(() => Run(session, "echo why; exit 3")).Output.ShouldBe("why");
        Should.Throw<OperationCanceledException>(() => Run(session, $"cp '{_tree.Path("Edits.esp")}' .", _ => null));
        Directory.EnumerateFileSystemEntries(_tree.Path("cache/runs")).ShouldBeEmpty();
        Directory.EnumerateFileSystemEntries(session.LayerRoot).ShouldBeEmpty();

        Run(session, "echo made > made.txt; exit 3").Files.List.Keys.ShouldBe(["made.txt"]);
        _error.ShouldBe(3);
    }

    [Fact]
    public void AWindowsProgramFindsTheGameWhereItsSetupSaysAndItsPluginsAmongTheUsersFiles()
    {
        var session = Open();
        var program = new CustomProgram("W", Script("W.exe", """cd "$1"; cp "$2"/game.txt "$2/Skyrim Special Edition/plugins.txt" .; ls "$3/My Games/Skyrim Special Edition" > ini.txt"""),
            $$"""{data} "{{_tree.Path("cache/local")}}" "{{_tree.Path("cache/documents")}}" """);

        var texts = Run(session, program, false, false, null).Files.Texts();

        texts["game.txt"].ShouldStartWith("Skyrim Special Edition=");
        texts["plugins.txt"].ShouldBe("*Base.esm\r\n");
        texts["ini.txt"].ShouldContain("Skyrim.ini");
    }

    // the tests that set it are skipped on Windows
    private static void Mode(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    [Fact]
    public void ARunFolderThatCannotBeRemovedKeepsWhatWasMadeAndGoesWithALaterRun()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Skip("It takes a folder its owner cannot empty.");
        }
        var session = Open();

        Run(session, """echo made > made.txt; mkdir "$4/held"; echo x > "$4/held/a"; chmod 500 "$4/held" """).Files.List.Keys.ShouldBe(["made.txt"]);

        var left = Directory.EnumerateDirectories(_tree.Path("cache/runs")).ShouldHaveSingleItem();
        Mode(Path.Combine(left, "ini", "held"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Run(session, "echo again > again.txt").Files.List.Keys.ShouldBe(["again.txt"]);
        Directory.EnumerateFileSystemEntries(_tree.Path("cache/runs")).ShouldBeEmpty();
    }

    [Fact]
    public void AReadOnlySettingsFileOfTheGameIsHandedOverAsOneThatCanBeWrittenEveryTime()
    {
        new FileInfo(_tree.File("game/Skyrim_Default.ini", "[General]")).IsReadOnly = true;
        var session = Open();
        var program = new CustomProgram("W", Script("W.exe", """echo "[Mine]" >> "$2/Skyrim.ini" && cp "$3/My Games/Skyrim Special Edition/Skyrim.ini" "$1/told.ini" && cp "$2/Skyrim.ini" "$1/own.ini" """),
            $$"""{data} {ini} "{{_tree.Path("cache/documents")}}" """);

        for (var run = 0; run < 2; run++)
        {
            var texts = Run(session, program, false, false, null).Files.Texts();

            texts["told.ini"].ShouldBe("[General]");
            texts["own.ini"].ShouldBe("[General][Mine]\n");
        }
    }

    [Theory]
    [InlineData("Sometimes")]
    [InlineData("7")]
    public void AnAnswerKeptInTheProjectThatDoesNotReadIsAskedForAgain(string kept)
    {
        var session = Open();
        Plugin("Own.esp", "Other Boots", created: false);
        _before = new Dictionary<string, object> { ["plugin:Own.esp"] = kept };

        Run(session, $"cp '{_tree.Path("Own.esp")}' .", _ => PluginUse.File).Files.List.Keys.ShouldBe(["Own.esp"]);

        _asked.ShouldBe(["Own.esp"]);
    }

    private int? _error;

    private CustomProgram Program(string script)
    {
        if (script.Length > 0)
        {
            Script("program", "cd \"$1\"\n" + script);
        }
        return new("Mine", Sh.Start(_tree.Path("program/program")), "{data} {output} {plugins} {ini}");
    }

    private string Script(string name, string script)
    {
        _tree.File($"program/{name}", "#!/bin/sh\n" + script + "\n");
        var path = _tree.Path($"program/{name}");
        // one for Windows is started by the host
        return Path.GetExtension(name) == ".exe" ? path : Sh.Runnable(path);
    }

    private ToolOutput Run(ProjectSession session, string script, Func<string, PluginUse?>? answer = null, bool again = false, bool last = false) =>
        Run(session, Program(script), again, last, answer);

    private ToolOutput Run(ProjectSession session, CustomProgram program, bool again, bool last, Func<string, PluginUse?>? answer)
    {
        using var tool = new CustomTool(program, ToolCache.Hold(_tree.Path("cache"), f => new ShellHost(f)).ShouldNotBeNull(), again ? Layer(session).Run!.Settings : _before, last, asked =>
        {
            _asked.AddRange(asked.Keys);
            var answers = asked.Keys.ToDictionary(k => k, k => answer!(k));
            return answers.ContainsValue(null) ? null : answers.ToDictionary(a => a.Key, a => a.Value!.Value);
        }, () => { });
        var output = new ToolRunner(session, _tree.Path("cache")).Run(tool, again ? "p" : null, cancel: TestContext.Current.CancellationToken);
        _error = tool.Error;
        return output;
    }

    private static void Keep(ProjectSession session, ToolOutput output, bool rerun = false)
    {
        using var held = output.Step().Hold();
        if (rerun)
        {
            session.Rerun("p", output.Step());
        }
        else
        {
            session.Generate("p", output.Step());
        }
    }

    private static RulesLayer Layer(ProjectSession session) => session.Project.Layers.Single(l => l.Id == "p");

    private static bool Stale(ProjectSession session) => session.StalenessOf("p").Reasons.Contains(StaleReason.Files);

    private string? Name(ProjectSession session)
    {
        session.ExportAs(ExportFormat.Plugin, _tree.Path("out"), "Out").Problems.ShouldBeEmpty();
        using var written = SkyrimMod.CreateFromBinaryOverlay(_tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        return written.Armors.Single(a => a.FormKey == Boots).Name?.String;
    }

    private static void Edited(ProjectSession session, string name) => session.Do([new AddRule(new Edit(Boots, new SetName(name)))]);

    private void Plugin(string name, string boots, bool created, ModKey? master = null)
    {
        var plugin = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        plugin.Armors.Add(new Armor(Boots, SkyrimRelease.SkyrimSE) { EditorID = "Boots", Name = boots });
        if (created)
        {
            plugin.Armors.AddNew("New").Name = "New";
        }
        if (master is { } needed)
        {
            // a link is what makes it a master
            plugin.Armors.Single().TemplateArmor.SetTo(new FormKey(needed, 0x900));
        }
        plugin.WriteToBinary(_tree.Path(name), new BinaryWriteParameters { MastersListOrdering = new MastersListOrderingByLoadOrder(master is { } last ? [Boots.ModKey, last] : [Boots.ModKey]) });
    }

    private ProjectSession Reopened(ProjectSession session) => new(GameData.Load(TestAmethyst.Profile(_tree, "+Base\n")), session.Project, _tree.Path("project"), []);

    private ProjectSession Open()
    {
        var master = new SkyrimMod(Boots.ModKey, SkyrimRelease.SkyrimSE);
        master.Armors.Add(new Armor(Boots, SkyrimRelease.SkyrimSE) { EditorID = "Boots", Name = "Boots" });
        _tree.Dir($"{Mods}/Base");
        master.WriteToBinary(_tree.Path($"{Mods}/Base/Base.esm"));
        _tree.File($"{Mods}/Base/textures/a.dds", "a");
        _tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return new(GameData.Load(TestAmethyst.Profile(_tree, "+Base\n")), Project.Of([]), _tree.Path("project"), []);
    }
}
