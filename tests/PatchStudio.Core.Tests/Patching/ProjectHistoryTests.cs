// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ProjectHistoryTests
{
    private static readonly Project Opened = Project.New("P", null);

    [Fact]
    public void UndoAndRedoStepBetweenTheProjectsAndANewStepDropsTheRedos()
    {
        var (a, b, c) = (Opened with { Name = "a" }, Opened with { Name = "b" }, Opened with { Name = "c" });
        var history = new ProjectHistory(Opened);

        history.CanUndo.ShouldBeFalse();
        history.Do(a);
        history.Do(b);
        history.Undo();
        history.Current.ShouldBeSameAs(a);
        history.CanRedo.ShouldBeTrue();
        history.Redo();
        history.Current.ShouldBeSameAs(b);
        history.Undo();
        history.Do(c);

        history.Current.ShouldBeSameAs(c);
        history.CanRedo.ShouldBeFalse();
        history.Undo();
        history.Undo();
        history.Current.ShouldBeSameAs(Opened);
        history.CanUndo.ShouldBeFalse();
    }

    [Fact]
    public void DoingTheSameProjectAgainIsNoStepAndAMarkPutsEverythingBack()
    {
        var history = new ProjectHistory(Opened);
        history.Do(Opened);
        history.CanUndo.ShouldBeFalse();
        history.Do(Opened with { Name = "a" });
        var mark = history.Marked();

        history.Undo();
        history.Do(Opened with { Name = "b" });
        history.Restore(mark);

        history.Current.Name.ShouldBe("a");
        history.CanRedo.ShouldBeFalse();
        history.Undo();
        history.Current.ShouldBeSameAs(Opened);
    }

    [Fact]
    public void RenamingNamesEveryStepSoUndoAndRedoKeepTheName()
    {
        var history = new ProjectHistory(Opened);
        history.Do(Opened with { ActiveLayer = null });
        history.Do(Opened with { ActiveLayer = "x" });
        history.Undo();

        history.Rename("Armory");

        history.Current.Name.ShouldBe("Armory");
        history.Undo();
        (history.Current.Name, history.Current.ActiveLayer).ShouldBe(("Armory", Opened.ActiveLayer));
        history.Redo();
        history.Redo();
        (history.Current.Name, history.Current.ActiveLayer).ShouldBe(("Armory", "x"));
    }
}
