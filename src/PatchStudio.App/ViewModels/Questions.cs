// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Logging;
using PatchStudio.Logging;

namespace PatchStudio.ViewModels;

internal static class Questions
{
    /// <returns>The answer; false when no view is there to answer, as when the one that would is out of a window.</returns>
    public static async Task<bool> AskAsync<TInput>(this Interaction<TInput, bool> question, TInput input)
    {
        try
        {
            var answer = await question.Handle(input).ConfigureAwait(true);
            var asked = ItemNames.Of(input);
            Log.For(WorkLog.Category).Asked(asked, answer);
            return answer;
        }
        catch (UnhandledInteractionException<TInput, bool>)
        {
            return false;
        }
    }
}
