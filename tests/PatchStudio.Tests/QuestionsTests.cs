// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class QuestionsTests
{
    [Fact]
    public async Task AQuestionNoViewIsThereToAnswerIsNotAnsweredAndOneAnsweredGivesItsAnswer()
    {
        var question = new Interaction<string, bool>();

        (await question.AskAsync("save?")).ShouldBeFalse();
        using (question.RegisterHandler(context => context.SetOutput(context.Input == "save?")))
        {
            (await question.AskAsync("save?")).ShouldBeTrue();
        }
        (await question.AskAsync("save?")).ShouldBeFalse();
    }
}
