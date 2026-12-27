// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Windows.Input;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

// a second gesture made before the panel shows the first acts on what the first left
public sealed class TraitsPlannedAtChangeTests
{
    [Fact]
    public Task ACheckboxClickedAgainAsItsTickIsShownTakesItOff() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Open(game).ConfigureAwait(true);
        var row = TraitTree.Row(project.Traits!, "padded")!;

        await AtRelease.Run(project, () => Press(row.Toggle), () => Press(row.Toggle)).ConfigureAwait(true);

        Applied(project).ShouldNotContain("p:padded");
    });

    [Fact]
    public Task ASelectSetToNoneAsItsPickIsShownTakesThePickOff() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Open(game).ConfigureAwait(true);
        var select = TraitTree.SelectNamed(project.Traits!, "Fit")!.Dropdown;

        await AtRelease.Run(project, () => select.Selected = select.Options.Single(o => o.Label == "snug"), () => select.Selected = select.Options.Single(o => o.Label == "None"))
            .ConfigureAwait(true);

        Applied(project).ShouldNotContain("p:snug");
    });

    [Fact]
    public Task AChoiceSetToNoneAsAPickUnderItIsShownTakesThePickOff() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Open(game).ConfigureAwait(true);
        var choice = TraitTree.Choice(project.Traits!, "Style")!.Dropdown;

        choice.Selected = choice.Options.Single(o => o.Label == "Lined");
        var lining = TraitTree.SelectNamed(project.Traits!, "Lining")!.Dropdown;

        await AtRelease.Run(project, () => lining.Selected = lining.Options.Single(o => o.Label == "lined"), () => choice.Selected = choice.Options.Single(o => o.Label == "None"))
            .ConfigureAwait(true);

        Applied(project).ShouldNotContain("p:lined");
    });

    private static void Press(ICommand command)
    {
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    // the Traits the project applies to the armor
    private static IEnumerable<string> Applied(ProjectViewModel project) =>
        project.Session!.Replay.Traits.TryGetValue(project.Records!.Rows.Single().Record.FormKey, out var traits) ? traits.Keys : [];

    private static SkyrimMo2 Game()
    {
        var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        return game;
    }

    // the armor selected, under a patcher laying out a select, checkboxes and a choice
    private static async Task<ProjectViewModel> Open(SkyrimMo2 game)
    {
        FakeTrait Tag(string name, string? group = null) => new(name, r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, $"[{name}]"))], exclusiveGroup: group);
        var patcher = new FakePatcher(
            "p",
            [Tag("snug", "fit"), Tag("loose", "fit"), Tag("padded"), Tag("lined")],
            layout: new TraitSection(null,
            [
                new TraitSelect("Fit", ["snug", "loose"]),
                new TraitCheckboxes("Extras", ["padded"]),
                new TraitChoice("Style", [new TraitBranch("Lined", new TraitSelect("Lining", ["lined"]))]),
            ]));
        var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => TraitTree.Row(project.Traits!, "padded") is not null && !project.Traits!.Working, "the patcher's Traits").ConfigureAwait(true);
        return project;
    }
}
