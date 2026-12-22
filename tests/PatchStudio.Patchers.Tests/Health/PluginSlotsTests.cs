// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using Shouldly;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class PluginSlotsTests
{
    [Fact]
    public void ThePluginsPastTheLastFullAndLightSlotsAreProblemsAndAFullLoadOrderIsNot()
    {
        static ListedPlugin Plugin(string name, bool light) => new(ModKey.FromFileName(name), true, new PluginHeader([], light, 1.71f, 44), null, null);
        List<ListedPlugin> full = [.. Enumerable.Range(0, 254).Select(i => Plugin($"Full{i}.esp", false))];
        List<ListedPlugin> light = [.. Enumerable.Range(0, 4096).Select(i => Plugin($"Light{i}.esl", true))];

        Run([.. full, .. light]).Findings.ShouldBeEmpty();

        var over = Run([.. full, Plugin("Past.esp", false), .. light, Plugin("Past.esl", true), Plugin("Further.esl", true)]);
        over.Findings.Select(f => (f.Level, f.Code, f.Subjects.Count, f.Subjects[0])).ShouldBe([
            (HealthLevel.Problem, "TooManyFull", 1, new PluginSubject(ModKey.FromFileName("Past.esp"))),
            (HealthLevel.Problem, "TooManyLight", 2, new PluginSubject(ModKey.FromFileName("Past.esl")))]);
        over.Findings.Select(f => ((PatcherText)f.Problem).Text).ShouldBe([
            "255 full plugins are active, and the game loads at most 254; the ones past the last slot are listed.",
            "4098 light plugins are active, and the game loads at most 4096; the ones past the last slot are listed."]);
        over.Text.ShouldBe("Some plugins need a look. 255 of 254 full and 4098 of 4096 light plugin slots used.");
    }

    private static HealthResult Run(IReadOnlyList<ListedPlugin> plugins)
    {
        var modlist = new Listed(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE)), plugins);
        return BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "plugins").RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject()));
    }

    private sealed class Listed(IModlistContext modlist, IReadOnlyList<ListedPlugin> plugins) : ForwardedModlist(modlist)
    {
        public override IReadOnlyList<ListedPlugin> Plugins => plugins;
    }
}
