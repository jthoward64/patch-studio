// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ProblemsWindowTests
{
    private static readonly Rule Installed = new(new FormIs(default), [], new RuleSource("SKSE/Plugins/SkyPatcher/npc/Armory.ini", 33));

    [Fact]
    public Task ListsEachProblemWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var window = new ProblemsWindow(new FakeProblems(new ProblemRowViewModel("Armory.esp: a Trait is gone"), new ProblemRowViewModel("Recipe X is gone")));

        window.Show();
        await Ui.Until(() => Shown(window).Count == 2, "both problems listed").ConfigureAwait(true);

        Shown(window).ShouldBe(["Armory.esp: a Trait is gone", "Recipe X is gone"]);
        Buttons(window).ShouldBe([Strings.ExportClose]);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task AProblemWithARuleShowsItsLineAndTakesTheRuleBack() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var problems = new FakeProblems(
            new ProblemRowViewModel("Record gone", Installed, "SKSE/Plugins/SkyPatcher/npc/Armory.ini:33", "filterByNpcs=Skyrim.esm|0300521B", "/data/Armory.ini"));
        var window = new ProblemsWindow(problems);

        window.Show();
        await Ui.Until(() => Shown(window).Count == 3, "the problem and its line").ConfigureAwait(true);

        Shown(window).ShouldBe(["Record gone", "SKSE/Plugins/SkyPatcher/npc/Armory.ini:33", "filterByNpcs=Skyrim.esm|0300521B"]);
        Buttons(window).ShouldBe([Strings.ProblemsOpenFile, Strings.ProblemsRemoveRule, Strings.ExportClose], ignoreOrder: true);
        var remove = Pressable(window, Strings.ProblemsRemoveRule);
        remove.Command.ShouldBeSameAs(problems.Act);
        remove.Command.ShouldNotBeNull().Execute(remove.CommandParameter);
        await Ui.Until(() => problems.Steps.Count > 0, "the rule taken back").ConfigureAwait(true);
        problems.Steps.ShouldBe([[new RemoveRule(Installed)]]);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task AnArchivedRuleFileCannotBeOpened() => Headless.Run(async () =>
    {
        var window = new ProblemsWindow(new FakeProblems(new ProblemRowViewModel("Record gone", Installed, "SKSE/Plugins/SkyPatcher/npc/Armory.ini:33", "filterByNpcs=Skyrim.esm|0300521B")));

        window.Show();
        await Ui.Until(() => Shown(window).Count == 3, "the problem and its line").ConfigureAwait(true);

        Buttons(window).ShouldBe([Strings.ProblemsRemoveRule, Strings.ExportClose], ignoreOrder: true);
        window.Close();
    });

    private static List<string?> Shown(Window window) =>
        [.. window.GetVisualDescendants().OfType<SelectableTextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text)];

    private static List<object?> Buttons(Window window) => [.. window.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible).Select(b => b.Content)];

    private static Button Pressable(Window window, string content) => window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, content));
}
