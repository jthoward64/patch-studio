// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Editing;

public sealed class ManualEditViewModelTests
{
    [Fact]
    public Task EditingTheSelectionAddsManualEditsToEachAndClearTakesThemBack() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        var rows = project.Records!.Rows.ToArray();
        ProjectSetup.Select(project, rows);
        var editor = project.Editor!;

        editor.Prefix = "[X]";
        editor.Weight = "12";
        await editor.Apply.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => rows.All(r => r.Changes is not null), "both rows to show their changes").ConfigureAwait(true);

        project.Project.Actions.Cast<AddManualEdit>().Select(a => a.Edit).ShouldBe(
        [
            .. rows.Select(r => (Edit)new AddNameTag(r.Record.FormKey, NameTagPosition.Prefix, "[X]")),
            .. rows.Select(r => (Edit)new SetField(r.Record.FormKey, RecordField.Weight, 12)),
        ], ignoreOrder: true);
        (editor.Prefix, editor.Weight, editor.Message).ShouldBe(("", "", null));
        await editor.Clear.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count == 0, "the manual edits to be taken back").ConfigureAwait(true);
        rows.ShouldAllBe(r => r.Changes == null);
    });

    [Fact]
    public Task AWeightThatIsNotANumberIsRefusedAndNothingIsApplied() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var editor = project.Editor!;

        editor.Weight = "heavy";
        await editor.Apply.Execute().ToTask().ConfigureAwait(true);

        editor.Message.ShouldNotBeNull().ShouldContain(Resources.Strings.EditWeight);
        editor.Weight.ShouldBe("heavy");
        project.Project.Actions.ShouldBeEmpty();
    });

    private static SkyrimMo2 Armory()
    {
        var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("PlateCuirass").Name = "Plate Cuirass";
        armory.Armors.AddNew("IronHelmet").Name = "Iron Helmet";
        return game;
    }

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game)
    {
        var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        return project;
    }
}
