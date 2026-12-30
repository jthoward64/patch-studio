// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using PatchStudio.Core.Projects;
using PatchStudio.Tests;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Health;
using PatchStudio.Views.Health;

namespace PatchStudio.Screenshot.Tests;

/// <summary>The Health Checks window, written as PNGs for looking at spacing and colour.</summary>
/// <remarks>Runs when <c>PATCHSTUDIO_SCREENSHOTS</c> names a folder to write them to.</remarks>
public sealed class HealthScreenshots
{
    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public Task FindingsByKindWithOneSelectedAndACheckRunning(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        using var gate = new SemaphoreSlim(0);
        static Finding Plugin(HealthLevel level, string code, string text, string plugin, int files = 0) =>
            new(level, code, new PatcherText(text), [new PluginSubject(ModKey.FromFileName(plugin)), .. Enumerable.Range(0, files).Select(i => new FileSubject($"meshes/armor/iron/f/cuirass_{i}.nif"))]);
        var plugins = new FakeCheck("Plugins", true, _ => new("Some plugins do not load. 212 of 254 full and 1804 of 4096 light plugin slots used.", [
            Plugin(HealthLevel.Problem, "later", "Patch.esp needs Armory.esp, which loads after it. Move Armory.esp above Patch.esp.", "Patch.esp"),
            .. Enumerable.Range(1, 5).Select(i => Plugin(HealthLevel.Warning, "old", "An older form version.", $"An Older Armor Mod With a Long Name Volume {i}.esp"))]),
            new Dictionary<string, string> { ["later"] = "Loaded before Their Masters", ["old"] = "Old Form Version" });
        var meshes = new FakeCheck("Poor Fit", true, _ => new("Some meshes fit poorly.", [
            Plugin(HealthLevel.Warning, "women", "Meshes this plugin's armor uses cut into the body they are worn over. Building them with BodySlide against your body fixes most of them.", "Armory.esp", 14)]));
        var slow = new FakeCheck("Textures", false, _ =>
        {
            gate.Wait(TestContext.Current.CancellationToken);
            return HealthResult.Ok("Fine");
        });
        var next = new FakeCheck("Voice Lines", false, _ => HealthResult.Ok("Fine"));
        var fine = new FakeCheck("Archives", true, _ => HealthResult.Ok("12 archives load."));
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: [plugins, meshes, slow, next, fine])]);
        var health = project.Health;
        await Ui.Until(() => health.Checks.Count == 5, "the checks").ConfigureAwait(true);
        await project.Act.Execute([new AcknowledgeFindings([new CheckAcknowledged("p:Gone")])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => health.Unused.Count == 1, "the unused one").ConfigureAwait(true);
        await health.Open.Execute(null).ToTask().ConfigureAwait(true);
        var window = new HealthWindow(health) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        health.List.Toggles[^1].IsOn = true;
        await health.Acknowledge.Execute(health.Checks.Single(c => c.Title == "Plugins").Findings[^1]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => health.List.Toggles[^1].Count == 2, "one acknowledged").ConfigureAwait(true);
        CheckRowViewModel Check(string title) => health.Checks.Single(c => c.Title == title);
        await health.Run.Execute(Check("Textures")).ToTask().ConfigureAwait(true);
        await health.Run.Execute(Check("Voice Lines")).ToTask().ConfigureAwait(true);
        health.List.Selected = health.List.Items.OfType<FindingItem>().Single(f => f.Check == "p:Poor Fit");
        await Ui.Until(() => window.IsVisible, "the window").ConfigureAwait(true);
        Shots.Save(window, $"health-finding-{theme}");
        health.List.Selected = health.List.Items.OfType<CheckItem>().Single(c => c.IsRunning);
        await Task.Delay(300, TestContext.Current.CancellationToken).ConfigureAwait(true);
        Shots.Save(window, $"health-running-{theme}");
        health.List.Selected = health.List.Items.OfType<KindItem>().Last();
        await Ui.Until(() => window.IsVisible, "the kind").ConfigureAwait(true);
        Shots.Save(window, $"health-kind-{theme}");
        gate.Release();
        window.Close();
    });

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public Task AFindingWithDetailsUnderItsRecords(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        static FormKey Form(uint id) => new(ModKey.FromFileName("Loot.esp"), id);
        static ModKey Plugin(string name) => ModKey.FromFileName(name);
        FileSubject bandit = new("LootBanditWeapon15"), chest = new("TreasBanditChest"), boss = new("LItemBanditBossSword"), hall = new("WhiterunDragonsreach");
        var lost = new Finding(HealthLevel.Warning, "lost", new PatcherText("Loot.esp overrides records and drops other plugins' changes (4)."), [new PluginSubject(Plugin("Loot.esp")), bandit, chest, boss, hall])
        {
            Details =
            [
                new EntryDropped(bandit, Form(0x801), Plugin("Immersive Weapons.esp")), new EntryDropped(bandit, Form(0x802), Plugin("Heavy Armory.esp")),
                new EntryKept(bandit, Form(0x803), Plugin("Unleveled Loot.esp")), new EntriesDiffer(chest),
                new FieldReverted(hall, new("Music", "Music", Plugin("Lighting Overhaul.esp"), Restored: Form(0x804))),
                new FieldReverted(hall, new("Regions", "Regions", Plugin("A Weather Mod With a Long Name.esp"), Restored: new List<object?> { Form(0x805), Form(0x806), Form(0x807) })),
            ],
        };
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: [new FakeCheck("Conflicts", true, _ => new("Some changes are lost.", [lost]))])]);
        var health = project.Health;
        await Ui.Until(() => health.Checks.Count == 1, "the check").ConfigureAwait(true);
        await health.Open.Execute(null).ToTask().ConfigureAwait(true);
        var window = new HealthWindow(health) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        health.List.Selected = health.List.Items.OfType<FindingItem>().Single();
        health.Checks[0].Findings[0].Subjects[2].IsExpanded = false;
        await Ui.Until(() => window.IsVisible, "the window").ConfigureAwait(true);
        Shots.Save(window, $"health-details-{theme}");
        window.Close();
    });
}
