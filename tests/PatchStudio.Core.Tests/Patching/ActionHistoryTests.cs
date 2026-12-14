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
        var history = new ActionHistory([new LayerStep("1", [a])]);

        history.Do("1", [b]);
        history.Undo();
        history.CanRedo.ShouldBeTrue();
        history.Of("1").ShouldBe([a]);
        history.Redo();
        history.Of("1").ShouldBe([a, b]);
        history.Undo();
        history.Do("1", [c]);

        history.Of("1").ShouldBe([a, c]);
        history.CanRedo.ShouldBeFalse();
        history.CanUndo.ShouldBeTrue();
    }

    [Fact]
    public void AStepUndoesAsOne()
    {
        var a = new ApplyTrait("p:a", []);
        var b = new ApplyTrait("p:b", []);
        var history = new ActionHistory([]);

        history.Do("1", [a, b]);
        history.Undo();

        history.Of("1").ShouldBeEmpty();
        history.Redo();
        history.Of("1").ShouldBe([a, b]);
    }

    [Fact]
    public void StepsGoIntoTheirLayersAndUndoTakesTheLatestWhicheverLayerItWasIn()
    {
        var a = new ApplyTrait("p:a", []);
        var b = new ApplyTrait("p:b", []);
        var c = new ApplyTrait("p:c", []);
        var history = new ActionHistory([new LayerStep("1", [a]), new LayerStep("2", [])]);

        history.Do("2", [b]);
        history.Do("1", [c]);

        history.Of("1").ShouldBe([a, c]);
        history.Of("2").ShouldBe([b]);
        history.Undo();
        history.Of("1").ShouldBe([a]);
        history.Of("2").ShouldBe([b]);
        history.Undo();
        history.Of("2").ShouldBeEmpty();
        history.ByLayer.Keys.ShouldBe(["1"]);
    }
}
