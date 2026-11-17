// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ActionHistoryTests
{
    [Fact]
    public void UndoAndRedoMoveActionsAndANewActionDropsTheRedos()
    {
        var a = new ApplyTrait("p:a", []);
        var b = new ApplyTrait("p:b", []);
        var c = new ApplyTrait("p:c", []);
        var history = new ActionHistory([a]);

        history.Do([b]);
        history.Undo();
        history.CanRedo.ShouldBeTrue();
        history.Actions.ShouldBe([a]);
        history.Redo();
        history.Actions.ShouldBe([a, b]);
        history.Undo();
        history.Do([c]);

        history.Actions.ShouldBe([a, c]);
        history.CanRedo.ShouldBeFalse();
        history.CanUndo.ShouldBeTrue();
    }

    [Fact]
    public void AStepUndoesAsOne()
    {
        var a = new ApplyTrait("p:a", []);
        var b = new ApplyTrait("p:b", []);
        var history = new ActionHistory([]);

        history.Do([a, b]);
        history.Undo();

        history.Actions.ShouldBeEmpty();
        history.Redo();
        history.Actions.ShouldBe([a, b]);
    }
}
