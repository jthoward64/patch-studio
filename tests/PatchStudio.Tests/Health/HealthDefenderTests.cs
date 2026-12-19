// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.Contract.Health;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.Tests.Projects;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Health;
using Shouldly;

namespace PatchStudio.Tests.Health;

/// <summary>The Health Checks panel's Microsoft Defender check, from the warning to the helper excluded and remembered.</summary>
public sealed class HealthDefenderTests
{
    [Fact]
    public Task WhileDefenderScansTheHelperItOffersToExcludeItSaysSoWhenNotAllowedAndOnceExcludedIsFineAndRemembered() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var gui = Path.Combine(TestTemp.Path("gui"), "gui.xml");
        var allowed = false;
        List<string> asked = [];
        var machine = new Machine(GuiSettings.Load(gui), () => true, helper =>
        {
            asked.Add(helper);
            return Task.FromResult(allowed);
        });
        using var project = ProjectSetup.Open(game.Write(), patchers: [BuiltPatchers.Get("health")], machine: machine);
        var health = project.Health;
        CheckRowViewModel Check() => health.Checks.Single(c => c.Name == "health:defender");
        await Ui.Until(() => health.Worst == HealthLevel.Warning, "Defender's warning", () => health.Message ?? "").ConfigureAwait(true);
        var row = Check().Findings.ShouldHaveSingleItem();
        (row.Finding.Code, row.ActionText).ShouldBe(("scans-helper", Strings.HealthActionExcludeHelper));
        row.Text.ShouldContain(ModlistFolder.Helper);

        await health.CarryOut.Execute(row).ToTask().ConfigureAwait(true);
        asked.ShouldBe([ModlistFolder.Helper]);
        project.Problems.ShouldBe([Strings.HealthHelperNotExcluded]);
        GuiSettings.Load(gui).ExcludedHelper.ShouldBeNull();
        health.Worst.ShouldBe(HealthLevel.Warning);

        allowed = true;
        await health.CarryOut.Execute(row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => health.Worst == HealthLevel.Ok, "the check fine once the helper is excluded", () => health.Message ?? "").ConfigureAwait(true);
        Check().Findings.ShouldBeEmpty();
        asked.Count.ShouldBe(2);
        GuiSettings.Load(gui).ExcludedHelper.ShouldBe(ModlistFolder.Helper);
        new Machine(GuiSettings.Load(gui), () => true, _ => Task.FromResult(false)).FolderHelperExcluded.ShouldBeTrue();
    });
}
