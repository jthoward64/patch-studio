// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.BodySlide.Helper;
using PatchStudio.Tools;

namespace PatchStudio.BodySlide;

/// <summary>Whether the helper that builds outfits starts, with BodySlide's code in it.</summary>
public static class OutfitCheck
{
    /// <exception cref="ToolFailedException">It does not.</exception>
    public static void Run()
    {
        using var asked = new ToolConversation(BuildRequests.Helper(null, ["sliders"], AppContext.BaseDirectory));
        // BodySlide's code is loaded once it is asked for an outfit, and says itself that there is none
        asked.Say(JsonSerializer.Serialize(
            new BuildRequest(false, "BodySlide", "", [new("none.osp", "none", "none", new Dictionary<string, string>(), new Dictionary<string, RequestedSlider>(), new Dictionary<string, bool>(), false)]),
            BuildRequestJson.Default.BuildRequest));
        if (asked.Hear() is not { } line || JsonSerializer.Deserialize(line, SlidersReplyJson.Default.SlidersReply)?.Problem is null)
        {
            throw new ToolFailedException(asked.Errors, asked.Errors);
        }
    }
}
