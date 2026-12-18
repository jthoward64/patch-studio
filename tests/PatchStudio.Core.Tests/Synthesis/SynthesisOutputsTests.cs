// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Synthesis;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>The plugins Synthesis wrote that a patcher's layer stands in for, found through the Synthesis the mod manager runs.</summary>
public sealed class SynthesisOutputsTests
{
    private const string Profile = $"{TestAmethyst.Skyrim}/profiles/P";
    private const string Sorcerer = "https://github.com/TwistedModding/SorcererPatcher";
    private const string Weapons = "https://github.com/minis-patchers/SynWeaponKeywords";

    [Fact]
    public void ALayerNamesEachActiveGroupPluginRunningItsPatcherWithTheGroupsOtherPatchersNoLayerRuns()
    {
        using var tree = new TempTree();
        var synthesis = Synthesis(tree);
        Pipeline(synthesis, $$"""
            {"Profiles": [
              {"ID": "other", "TargetRelease": "SkyrimSE", "Groups": [{"Name": "Not Selected", "Patchers": [{{Github(Sorcerer, "SorcererPatcher\\SorcererPatcher.csproj", "Sorcerer")}}]}]},
              {"ID": "fo4", "TargetRelease": "Fallout4", "Groups": [{"Name": "Synthesis Gameplay", "Patchers": [{{Github(Sorcerer, "SorcererPatcher\\SorcererPatcher.csproj", "Sorcerer")}}]}]},
              {"ID": "sel", "TargetRelease": "SkyrimSE", "Groups": [
                {"Name": "Synthesis Gameplay", "On": true, "Patchers": [
                  {{Github(Sorcerer, "SorcererPatcher\\SorcererPatcher.csproj", "SorcererPatcher")}},
                  {{Github(Weapons, "SynPatcher\\SynPatcher.csproj", "SynWeaponKeywords")}},
                  {{Github("https://github.com/x/Off", "Off\\Off.csproj", "Switched Off", on: false)}},
                  {"$type": "Synthesis.Bethesda.Execution.Settings.SolutionPatcherSettings, Synthesis.Bethesda.Execution", "On": true, "Nickname": "", "SolutionPath": "{{Windows(tree.Path("src/Local.sln"))}}", "ProjectSubpath": "Local\\Local.csproj"},
                  {"$type": "Synthesis.Bethesda.Execution.Settings.CliPatcherSettings, Synthesis.Bethesda.Execution", "On": true, "Nickname": "Program", "PathToExecutable": "C:\\p.exe"}]},
                {"Name": "Synthesis Character", "On": true, "Patchers": [{{Github(Sorcerer, "SorcererPatcher\\SorcererPatcher.csproj", "SorcererPatcher")}}]}]}]}
            """);
        Plugin(tree, "Synthesis Output", "Synthesis Gameplay.esp");
        Plugin(tree, "Synthesis Output", "Not Selected.esp");
        tree.File($"{Profile}/plugins.txt", "*Synthesis Gameplay.esp\n*Not Selected.esp\n");
        var sorcerer = Layer("s", SorcererRun("https://github.com/twistedmodding/SorcererPatcher.git", "SorcererPatcher/SorcererPatcher.csproj"));
        var local = Layer("l", Folder(tree.Path("src"), "Local/Local.csproj"));

        var session = Open(tree, synthesis, sorcerer, local);

        var problems = session.LayerProblems.Select(p => p.Problem).OfType<LayerSupersedes>().ToList();
        problems.Select(p => p.Layer).ShouldBe(["s", "l"], ignoreOrder: true);
        foreach (var problem in problems)
        {
            var item = problem.Items.ShouldHaveSingleItem();
            (item.Kind, item.Name, item.Reason, item.Mod).ShouldBe((SupersededKind.Plugin, "Synthesis Gameplay.esp", SupersededReason.EarlierOutput, "Synthesis Output"));
            item.Lacking.ShouldBe(["SynWeaponKeywords"]);
        }

        var all = Open(tree, synthesis, sorcerer, local, Layer("w", SorcererRun(Weapons, "SynPatcher/SynPatcher.csproj")));
        all.LayerProblems.Select(p => p.Problem).OfType<LayerSupersedes>().Count().ShouldBe(3);
        all.LayerProblems.Select(p => p.Problem).OfType<LayerSupersedes>().SelectMany(p => p.Items).ShouldAllBe(i => i.Lacking.Count == 0);
    }

    [Fact]
    public void SynthesisIsTheRegisteredOneWithSettingsElseOneInTheProgramFoldersAndItsGroupsAreReadAgainOnceChanged()
    {
        using var tree = new TempTree();
        tree.File("registered/Synthesis.exe", "");
        tree.File("apps/Synthesis/Synthesis.exe", "");
        tree.File("apps/Synthesis/PipelineSettings.json", """{"Profiles": []}""");
        tree.File("apps/Other/Other.exe", "");
        SynthesisPipeline.Find([tree.Path("registered/Synthesis.exe")], [tree.Path("apps")]).ShouldBe(tree.Path("apps/Synthesis/PipelineSettings.json"));
        SynthesisPipeline.Find([], [tree.Path("missing")]).ShouldBeNull();

        var folder = tree.Path("apps/Synthesis");
        var settings = Path.Combine(folder, "PipelineSettings.json");
        Pipeline(folder, $$"""
            {"Profiles": [{"ID": "a", "TargetRelease": "SkyrimSE", "ExportAsMasterFiles": true, "Groups": [
              {"Name": "Masters", "Patchers": [{"$type": "x", "On": true, "RemoteRepoPath": "https://github.com/x/y", "SelectedProjectSubpath": "Y\\Unnamed.csproj"}]}]}]}
            """);
        File.SetLastWriteTimeUtc(Path.Combine(folder, "PipelineSettings.json"), DateTime.UtcNow.AddMinutes(-5));
        var group = SynthesisPipeline.Groups(settings, GameRelease.SkyrimSE).ShouldHaveSingleItem();
        group.Plugin.ShouldBe(ModKey.FromFileName("Masters.esm"));
        group.Patchers.ShouldHaveSingleItem().ShouldBe(new PipelinePatcher(SynthesisPatcherKey.OfRepository("https://github.com/X/y.git/", "Y/Unnamed.csproj"), "Unnamed", true));
        SynthesisPipeline.Groups(settings, GameRelease.Fallout4).ShouldBeEmpty();

        Pipeline(folder, """{"Profiles": [{"ID": "a", "TargetRelease": "SkyrimSE", "Groups": [{"Name": "Renamed", "Patchers": []}]}]}""");
        SynthesisPipeline.Groups(settings, GameRelease.SkyrimSE).ShouldHaveSingleItem().Plugin.ShouldBe(ModKey.FromFileName("Renamed.esp"));

        File.WriteAllText(Path.Combine(folder, "PipelineSettings.json"), "not json");
        SynthesisPipeline.Groups(settings, GameRelease.SkyrimSE).ShouldBeEmpty();
    }

    private static ProjectSession Open(TempTree tree, string synthesis, params RulesLayer[] layers)
    {
        var project = new Project("P", null, layers, [.. layers.Select(l => new LayerItem(l.Id))]);
        var state = $$$"""{"profile_settings": {"game_path": "{{{Json(tree.Path("game"))}}}", "profile_specific_mods": true}, "custom_exes": ["{{{Json(Path.Combine(tree.Path("elsewhere"), "SkyrimSE.exe"))}}}", "{{{Json(Path.Combine(synthesis, "Synthesis.exe"))}}}"]}""";
        TestAmethyst.Staging(tree, TestAmethyst.Skyrim, state, "+Synthesis Output\n");
        var options = SessionOptions.Default with
        {
            Tools = _ => new LayerTool(
                _ => null,
                (r, data, runs) => SynthesisPipeline.Find(data.Source.Executables, []) is { } found ? SynthesisOutputs.Earlier(r, data, runs, SynthesisPipeline.Groups(found, data.Source.Release)) : []),
        };
        return ProjectSession.Open(TestAmethyst.Load(tree), project, tree.Path("project"), [], options: options);
    }

    private static string Synthesis(TempTree tree)
    {
        tree.File("tools/Synthesis/Synthesis.exe", "");
        tree.File("tools/Synthesis/GuiSettings.json", """{"SelectedProfile": "sel"}""");
        return tree.Path("tools/Synthesis");
    }

    private static void Pipeline(string folder, string json) => File.WriteAllText(Path.Combine(folder, "PipelineSettings.json"), json);

    private static string Github(string repository, string project, string nickname, bool on = true) =>
        $$"""{"$type": "Synthesis.Bethesda.Execution.Settings.GithubPatcherSettings, Synthesis.Bethesda.Execution", "On": {{(on ? "true" : "false")}}, "Nickname": "{{nickname}}", "RemoteRepoPath": "{{repository}}", "SelectedProjectSubpath": "{{project.Replace("\\", "\\\\", StringComparison.Ordinal)}}"}""";

    // as Synthesis writes a path under Wine, escaped for JSON
    private static string Windows(string path) => Json(OperatingSystem.IsWindows() ? path : "Z:" + path.Replace('/', '\\'));

    private static string Json(string text) => text.Replace("\\", "\\\\", StringComparison.Ordinal);

    private static LayerRun SorcererRun(string repository, string project) =>
        new(SynthesisGenerator.Of(repository, project), "1", new Dictionary<string, object> { ["repository"] = repository, ["project"] = project }, DateTimeOffset.UnixEpoch);

    private static LayerRun Folder(string folder, string project) =>
        new(SynthesisGenerator.Of(folder, project), "1", new Dictionary<string, object> { ["folder"] = folder, ["project"] = project }, DateTimeOffset.UnixEpoch);

    private static RulesLayer Layer(string id, LayerRun run) => new(id, id, EspWriter.Id) { Run = run };

    private static void Plugin(TempTree tree, string mod, string name)
    {
        tree.Dir($"{Profile}/mods/{mod}");
        new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE).WriteToBinary(tree.Path($"{Profile}/mods/{mod}/{name}"));
    }
}
