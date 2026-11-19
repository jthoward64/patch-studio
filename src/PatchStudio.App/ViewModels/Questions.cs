// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels;

internal static class Questions
{
    /// <returns>The answer; false when no view is there to answer, as when the one that would is out of a window.</returns>
    public static async Task<bool> AskAsync<TInput>(this Interaction<TInput, bool> question, TInput input)
    {
        try
        {
            return await question.Handle(input).ConfigureAwait(true);
        }
        catch (UnhandledInteractionException<TInput, bool>)
        {
            return false;
        }
    }
}
