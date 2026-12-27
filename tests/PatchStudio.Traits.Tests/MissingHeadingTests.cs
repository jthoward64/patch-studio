// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Contract.Layout;
using PatchStudio.Resources;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

/// <summary>A heading whose Traits all need mods that are not installed says so once, and the Traits under it do not repeat it.</summary>
public sealed class MissingHeadingTests
{
    [Fact]
    public Task AHeadingOverOnlyMissingTraitsWarnsOnceAndARowAmongInstalledOnesWarnsItself() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var patcher = new FakePatcher(
            "Outfits",
            [
                Missing("SlaA", "SLA.esm"), Missing("SlaB", "SLA.esm"), Missing("SlaHeel", "SLA.esm", "shoes"), Missing("SlaBoot", "SLA.esm", "shoes"),
                Missing("SlaKiller", "SLA.esm"), Missing("GoneA", "Gone.esp"), Missing("GoneB", "Gone.esp"), Missing("GoneC", "Gone.esp"), new FakeTrait("HereA", _ => []),
            ],
            layout: new TraitSection(null,
            [
                new TraitSection("SLA", [new TraitCheckboxes(null, ["SlaA", "SlaB"]), new TraitSelect("Shoes", ["SlaHeel", "SlaBoot"], Toggles: ["SlaKiller"])]),
                new TraitSection("Mixed", [new TraitCheckboxes("Gone", ["GoneA", "GoneB"]), new TraitCheckboxes(null, ["HereA", "GoneC"])]),
            ]));
        using var panel = await TraitsWindow.Show(patcher).ConfigureAwait(true);
        var traits = panel.Traits;
        await Ui.Until(() => TraitTree.Row(traits, "GoneC") is not null, "the layout").ConfigureAwait(true);

        traits.Layouts.Single().Missing.ShouldBeNull();
        TraitTree.Named(traits, "SLA").Single().Missing.ShouldBe(Formats.Format(Formats.TraitsMissing, "SLA.esm"));
        TraitTree.Named(traits, "Mixed").Single().Missing.ShouldBeNull();
        TraitTree.Named(traits, "Gone").Single().Missing.ShouldBe(Formats.Format(Formats.TraitsMissing, "Gone.esp"));
        string[] quiet = ["SlaA", "SlaB", "SlaKiller", "GoneA", "GoneB", "HereA"];
        quiet.Select(r => TraitTree.Row(traits, r)!.ShowsMissing).ShouldAllBe(s => !s);
        TraitTree.Row(traits, "GoneC")!.ShowsMissing.ShouldBeTrue();
        TraitTree.Row(traits, "SlaA")!.Tip.ShouldBe(Formats.Format(Formats.TraitsMissing, "SLA.esm"));

        await Ui.Until(() => Cautions(panel.Window).Count == 3, "a caution on each of the two headings and the one row").ConfigureAwait(true);
        Cautions(panel.Window).Select(c => ToolTip.GetTip(c)).ShouldBe(
            [Formats.Format(Formats.TraitsMissing, "SLA.esm"), Formats.Format(Formats.TraitsMissing, "Gone.esp"), null], ignoreOrder: true);
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task APatcherWhoseTraitsAllNeedMissingModsWarnsOnceByItsTitleNamingEach() => Headless.Run(async () =>
    {
        var patcher = new FakePatcher(
            "Outfits",
            [Missing("SlaA", "SLA.esm"), Missing("GoneA", "Gone.esp")],
            layout: new TraitSection(null, [new TraitSection("SLA", [new TraitCheckboxes(null, ["SlaA"])]), new TraitCheckboxes("Gone", ["GoneA"])]));
        using var panel = await TraitsWindow.Show(patcher).ConfigureAwait(true);
        var traits = panel.Traits;
        await Ui.Until(() => TraitTree.Row(traits, "GoneA") is not null, "the layout").ConfigureAwait(true);

        traits.Layouts.Single().Missing.ShouldBe($"{Formats.Format(Formats.TraitsMissing, "SLA.esm")}\n{Formats.Format(Formats.TraitsMissing, "Gone.esp")}");
        TraitTree.Named(traits, "SLA").Single().Missing.ShouldBeNull();
        TraitTree.Named(traits, "Gone").Single().Missing.ShouldBeNull();
        await Ui.Until(() => Cautions(panel.Window).Count == 1, "the title's caution alone").ConfigureAwait(true);
    });

    private static FakeTrait Missing(string name, string mod, string? group = null) => new(name, _ => [], group, missing: mod);

    private static List<TextBlock> Cautions(Window window) =>
        [.. window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Classes.Contains("caution") && t.IsEffectivelyVisible)];
}
