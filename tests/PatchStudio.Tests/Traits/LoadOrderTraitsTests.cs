// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Windows.Input;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits.Layout;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Traits plugins give are taken off in the Editor as the project's own are.</summary>
public sealed class LoadOrderTraitsTests
{
    [Fact]
    public Task ATickedTraitOnePluginGivesAndTheProjectAppliesToAnotherRecordComesOffBoth() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        await Select(project, "Worn").ConfigureAwait(true);
        Row(project).Tip.ShouldBeNull();
        await Select(project, "Worn", "Plain").ConfigureAwait(true);
        Press(Row(project).Toggle);
        await Ui.Until(() => Row(project).IsChecked == true, "the Trait on both").ConfigureAwait(true);

        Press(Row(project).Toggle);

        await Ui.Until(() => Row(project).IsChecked == false, "the Trait off both").ConfigureAwait(true);
    });

    [Theory]
    [InlineData("snug", "Worn")]
    [InlineData("Mixed", "Worn", "Plain")]
    public Task PickingNoneTakesOffWhatThePluginGaveSoTheDropdownShowsNone(string shown, params string[] names) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        await Select(project, names).ConfigureAwait(true);
        Fit(project).Selected!.Label.ShouldBe(shown);

        Fit(project).Selected = Fit(project).Options.Single(o => o.Label == Strings.TraitsNone);

        await Ui.Until(() => project.Session!.Project.Actions(TestOrder.Plain).Count > 0 && !project.Traits!.Working, "the change made").ConfigureAwait(true);
        await Select(project, "Plain").ConfigureAwait(true);
        await Select(project, names).ConfigureAwait(true);
        Fit(project).Selected!.Label.ShouldBe(Strings.TraitsNone);
    });

    [Fact]
    public Task WhatNoKeywordGivesCannotBeTakenOffAndSaysSo() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        await Select(project, "Worn").ConfigureAwait(true);

        var linked = TraitTree.Row(project.Traits!, "linked")!;
        ((ICommand)linked.Toggle).CanExecute(null).ShouldBeFalse();
        linked.Tip.ShouldBe(Strings.TraitsLocked);
        var none = TraitTree.SelectNamed(project.Traits!, "Link")!.Dropdown.Options[0];
        (none.Label, none.IsEnabled, none.Tip).ShouldBe((Strings.TraitsNone, false, Strings.TraitsLocked));
    });

    private static ViewModels.Traits.TraitRowViewModel Row(ProjectViewModel project) => TraitTree.Row(project.Traits!, "padded")!;

    private static TraitDropdownViewModel Fit(ProjectViewModel project) => TraitTree.SelectNamed(project.Traits!, "Fit")!.Dropdown;

    private static void Press(ICommand command)
    {
        command.CanExecute(null).ShouldBeTrue();
        command.Execute(null);
    }

    private static async Task Select(ProjectViewModel project, params string[] names)
    {
        ProjectSetup.Select(project, [.. names.Select(n => project.Records!.Rows.Single(r => r.Record.EditorId == n))]);
        await Ui.Until(() => TraitTree.Row(project.Traits!, "padded") is { } row && row.State.Records.ToHashSet().SetEquals(project.Records!.SelectedRows.Select(r => r.Record.FormKey)) && !project.Traits!.Working, "the Editor to show " + string.Join(", ", names))
            .ConfigureAwait(true);
    }

    // an armor whose plugin gives it two of the patcher's keywords, and one with neither
    private static async Task<ProjectViewModel> Open(SkyrimMo2 game)
    {
        var armory = game.Mod("Armory");
        FormKey[] keywords = [armory.Keywords.AddNew("Padded").FormKey, armory.Keywords.AddNew("Snug").FormKey, armory.Keywords.AddNew("Loose").FormKey];
        armory.Armors.AddNew("Worn").Keywords = [new FormLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>(keywords[0]), new FormLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>(keywords[1])];
        armory.Armors.AddNew("Plain");
        FakeTrait Keyword(string name, int at, string? group = null) =>
            new(name, r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(keywords[at])))], exclusiveGroup: group, present: r => r.Keywords.Contains(keywords[at]));
        FakeTrait Linked(string name) => new(name, _ => [], present: _ => true);
        var patcher = new FakePatcher(
            "p", [Keyword("padded", 0), Keyword("snug", 1, "fit"), Keyword("loose", 2, "fit"), Linked("linked"), Linked("chained")],
            layout: new TraitSection(null, [new TraitCheckboxes("Extras", ["padded", "linked"]), new TraitSelect("Fit", ["snug", "loose"]), new TraitSelect("Link", ["chained"])]));
        var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        return project;
    }
}
