// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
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
    [Fact]
    public void AnExportAsSpriggitTextPutsEachPluginInAFolderNamedAfterItNamingThePackageThatReadsIt()
    {
        using var tree = new TempTree();
        var (master, cuirass) = Master();
        var session = Open(tree, master);
        session.Rename("Mine");
        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]);
        var exported = new OutputFiles();

        var text = session.Export(ExportFormat.Spriggit, exported);

        var output = new MemoryFiles();
        foreach (var path in exported.Paths)
        {
            using var content = exported.Open(path).Unwrap();
            using var held = new MemoryStream();
            content.CopyTo(held);
            output.Write(path, held.ToArray());
        }

        text.Problems.ShouldBeEmpty();
        text.Complete.ShouldBeTrue();
        text.Files.ShouldBe(output.Files.Keys, ignoreOrder: true);
        text.Files.ShouldAllBe(f => f.StartsWith("Mine.esp/", StringComparison.Ordinal));
        Text(output, "Mine.esp/RecordData.yaml").ShouldContain("PackageName: Spriggit.Yaml.Skyrim");
        output.Files.ShouldContain(f => f.Key.StartsWith("Mine.esp/Armors/", StringComparison.Ordinal) && Encoding.UTF8.GetString(f.Value).Contains("Plate", StringComparison.Ordinal));
        using var meta = JsonDocument.Parse(output.Read("Mine.esp/spriggit-meta.json")!);
        meta.RootElement.EnumerateObject().Select(p => (p.Name, p.Value.GetString())).ShouldBe(
            [("PackageName", "Spriggit.Yaml.Skyrim"), ("Version", SpriggitText.Version), ("Release", "SkyrimSE"), ("ModKey", "Mine.esp")]);
    }

    [Fact]
    public void ATextExportMissingAPluginThatCouldNotBeWrittenIsNotComplete()
    {
        var output = new MemoryFiles();
        output.Write("First.esp", Bytes(SkyrimSample.Mod("First.esp")));
        output.Write("Second.esp", [2]);

        var text = SpriggitText.Convert(new ExportResult(["First.esp", "Second.esp"], [], true), output, GameRelease.SkyrimSE);

        text.Files.ShouldContain("First.esp/spriggit-meta.json");
        text.Files.ShouldAllBe(f => f.StartsWith("First.esp/", StringComparison.Ordinal));
        text.Problems.ShouldHaveSingleItem().ShouldBeOfType<SpriggitFailed>().Plugin.ShouldBe("Second.esp");
        text.Complete.ShouldBeFalse();
    }

    // SPRIGGIT_CLI names an installed spriggit of the release SpriggitText.Version gives; it fetches its translation package from NuGet
    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void TheTextIsWhatSpriggitItselfWritesAndReadsBack(GameRelease release)
    {
        var cli = Environment.GetEnvironmentVariable("SPRIGGIT_CLI");
        Assert.SkipWhen(string.IsNullOrEmpty(cli), "SPRIGGIT_CLI is not set");
        using var tree = new TempTree();
        var plugin = Bytes(release == GameRelease.Fallout4 ? Fallout4Sample.Mod("Mine.esp") : SkyrimSample.Mod("Mine.esp"));
        Directory.CreateDirectory(tree.Path("in"));
        File.WriteAllBytes(tree.Path("in/Mine.esp"), plugin);
        var output = new MemoryFiles();
        output.Write("Mine.esp", plugin);

        SpriggitText.Convert(new ExportResult(["Mine.esp"], [], true), output, release).Problems.ShouldBeEmpty();
        Spriggit(cli!, "serialize", "--InputPath", tree.Path("in/Mine.esp"), "--OutputPath", tree.Path("theirs"), "--GameRelease", release.ToString(),
            "--PackageName", "Spriggit.Yaml", "--PackageVersion", SpriggitText.Version);

        var theirs = Read(tree.Path("theirs"));
        output.Files.Keys.ShouldBe(theirs.Keys.Select(f => $"Mine.esp/{f}"), ignoreOrder: true);
        foreach (var (file, content) in theirs)
        {
            Lines(output.Read($"Mine.esp/{file}")!).ShouldBe(Lines(content), file);
        }
        foreach (var (file, content) in output.Files)
        {
            tree.File($"ours/{file}", content);
        }
        Spriggit(cli!, "deserialize", "--InputPath", tree.Path("ours/Mine.esp"), "--OutputPath", tree.Path("back/Mine.esp"));
        File.Exists(tree.Path("back/Mine.esp")).ShouldBeTrue();
        var again = new MemoryFiles();
        again.Write("Mine.esp", File.ReadAllBytes(tree.Path("back/Mine.esp")));
        SpriggitText.Convert(new ExportResult(["Mine.esp"], [], true), again, release).Problems.ShouldBeEmpty();
        again.Files.Keys.ShouldBe(output.Files.Keys, ignoreOrder: true);
        foreach (var (file, content) in again.Files)
        {
            Lines(content).ShouldBe(Lines(output.Read(file)!), file);
        }
    }

    private static Dictionary<string, byte[]> Read(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(f => Path.GetRelativePath(folder, f).Replace('\\', '/'), File.ReadAllBytes, StringComparer.OrdinalIgnoreCase);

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
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.Of([]), tree.Path("project"), []);
        var armor = session.Records.Kind("Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);
        return session;
    }

    private static string Text(MemoryFiles files, string path) => Encoding.UTF8.GetString(files.Read(path)!);

    private static string Lines(byte[] content) => Encoding.UTF8.GetString(content).ReplaceLineEndings("\n");

    private static void Spriggit(string cli, params string[] arguments)
    {
        using var ran = Process.Start(new ProcessStartInfo(cli, arguments) { RedirectStandardOutput = true, RedirectStandardError = true })!;
        var error = ran.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        var said = ran.StandardOutput.ReadToEnd();
        ran.WaitForExit();
        ran.ExitCode.ShouldBe(0, said + error.Result);
    }

    private static byte[] Bytes(IModGetter mod)
    {
        using var stream = new MemoryStream();
        mod.WriteToBinary(stream);
        return stream.ToArray();
    }
}
