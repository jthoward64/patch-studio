// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class HealthPatcherTests
{
    [Fact]
    public void LoadsAsABuiltPatcherAndOpensForBothGamesWithNothingButItsChecksWhichAreOkOnAnEmptyModlistWithNoProject()
    {
        BuiltPatchers.Get("health").Manifest.Name.ShouldBe("Health Checks");

        var skyrimModlist = new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE));
        var falloutModlist = new TestModlist(GameRelease.Fallout4, new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4));
        var skyrim = (BuiltPatchers.Open("health", skyrimModlist), skyrimModlist);
        var fallout = (BuiltPatchers.Open("health", falloutModlist), falloutModlist);

        foreach (var ((session, modlist), only) in new[] { (skyrim, Array.Empty<string>()), (fallout, ["scripts", "loose", "assets", "previs"]) })
        {
            session.Traits.ShouldBeEmpty();
            session.Recipes.ShouldBeEmpty();
            session.HealthChecks.Select(c => c.Info.Name).ShouldBe(["plugins", "archives", "installed", "extender", "light", "links", "dirty", "stale", "outside", "tools", "merges", "regressions", "facegen", "bodyslide", "poorfit", "defender", "voices", .. only, "patchers", "frameworks", "output", "layers", "rules", "records"]);
            session.HealthChecks.Select(c => c.Info.Name).ShouldBeUnique();
            session.HealthChecks.Where(c => !c.Live).Select(c => c.Info.Name).ShouldBe(["light", "links", "dirty", "facegen", "poorfit", "voices", .. only.Where(n => n is "assets" or "previs")]);
            session.HealthChecks.ShouldAllBe(c => c.RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject())).Findings.Count == 0);
        }
    }

    [Fact]
    public void DefenderIsFineWhenItDoesNotScanOrLeavesTheHelperAloneAndOtherwiseOffersToExcludeTheHelperByItsPath()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE));
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "defender");
        HealthResult Run(bool scans, bool excluded) => check.RunNamed(new HealthAsk(modlist, new FakeMachine { DefenderScans = scans, FolderHelperExcluded = excluded }, new FakeProject()));

        Run(scans: false, excluded: false).Findings.ShouldBeEmpty();
        Run(scans: true, excluded: true).Findings.ShouldBeEmpty();
        var found = Run(scans: true, excluded: false).Findings.ShouldHaveSingleItem();
        (found.Level, found.Code, found.Action, found.Subjects.Count).ShouldBe((HealthLevel.Warning, "scans-helper", new ExcludeFolderHelper(), 0));
        found.Problem.ShouldBeOfType<PatcherText>().Text.ShouldContain(new FakeMachine().FolderHelper);
    }

    [Theory]
    [InlineData("PatchStudio doesn't understand", UnreadKind.Random, UnreadKind.Failing, UnreadKind.Unsupported)]
    [InlineData("framework fail", UnreadKind.Skipped, UnreadKind.Failing)]
    [InlineData("decided by chance", UnreadKind.Random, UnreadKind.Skipped)]
    public void TheInstalledRulesLineNamesTheWorstKindOfLineFound(string says, params UnreadKind[] kinds)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE));
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "frameworks");
        var project = new FakeProject
        {
            Problems = [.. kinds.Select(k => new ProjectProblem(ProblemArea.Frameworks, new Finding(HealthLevel.Info, $"FrameworkLinesUnread.{k}", new PatcherText("lines"), [])))],
        };

        var result = check.Run(new HealthAsk(modlist, new FakeMachine(), project));

        result.Findings.Count.ShouldBe(kinds.Length);
        result.Text.ShouldContain(says);
    }
}
