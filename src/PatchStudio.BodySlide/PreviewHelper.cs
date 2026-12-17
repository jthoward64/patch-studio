// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.BodySlide.Helper;
using PatchStudio.Tools;

namespace PatchStudio.BodySlide;

/// <summary>PatchStudio's helper, running and asked for one outfit at a time; it ends by itself when PatchStudio does.</summary>
/// <param name="command">How it is started; a <see cref="ToolFailedException"/> when it does not start.</param>
internal sealed class PreviewHelper(ToolCommand command) : IDisposable
{
    private readonly ToolConversation _helper = new(command);

    /// <param name="request">One outfit.</param>
    /// <param name="reason">Why it was not built: null when it was, empty when the helper ended on it, what it printed when that was before it began.</param>
    /// <returns>Whether the helper still runs.</returns>
    public bool Ask(BuildRequest request, out string? reason)
    {
        _helper.Say(JsonSerializer.Serialize(request, BuildRequestJson.Default.BuildRequest));
        var begun = false;
        while (_helper.Hear() is { } line)
        {
            var told = line.Split(' ', 3);
            if (told[0] is "built" or "failed")
            {
                reason = told[0] == "built" ? null : told.ElementAtOrDefault(2) ?? "";
                return true;
            }
            begun = true;
        }
        reason = begun ? "" : _helper.Errors;
        return false;
    }

    public void Dispose() => _helper.Dispose();
}
