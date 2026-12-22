// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.BodySlide.Helper;
using PatchStudio.Core;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.BodySlide;

/// <summary>What the user can set of an outfit.</summary>
/// <param name="Sliders">Its sliders and toggles, as it orders them.</param>
/// <param name="Zaps">Its zaps.</param>
public sealed record OutfitSliders(IReadOnlyList<Slider> Sliders, IReadOnlyList<Zap> Zaps)
{
    public static OutfitSliders None { get; } = new([], []);

    /// <summary>Reads them, with those of the projects it is linked to as BodySlide's code finds them.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="outfit">The outfit.</param>
    /// <param name="helper">As <see cref="OutfitRun"/> takes it.</param>
    /// <exception cref="ProblemException">BodySlide's code could not read them.</exception>
    public static OutfitSliders Read(GameData data, Outfit outfit, string? helper = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(outfit);
        if (outfit.LinkedProjects.Count == 0 || outfit.Mesh is null)
        {
            return Own(data, outfit);
        }
        var request = BuildRequests.Of(data, new OutfitBuild("", outfit, Preset.None, false, new Dictionary<string, bool>())) ?? throw new ProblemException($"{outfit.Id.File} is gone");
        try
        {
            using var asked = new ToolConversation(BuildRequests.Helper(helper, ["sliders"], AppContext.BaseDirectory));
            asked.Say(JsonSerializer.Serialize(BuildRequests.Of(data, "", [request]), BuildRequestJson.Default.BuildRequest));
            var reply = asked.Hear() is not { } line ? null : JsonSerializer.Deserialize(line, SlidersReplyJson.Default.SlidersReply);
            return reply is { Problem: null } ? Of(reply.Sliders) : throw new ProblemException(reply?.Problem ?? (asked.Errors is { Length: > 0 } said ? said : "BodySlide's code stopped on it"));
        }
        catch (ToolFailedException stopped)
        {
            throw new ProblemException(stopped.Message, stopped);
        }
    }

    /// <summary>Reads those of its own project alone.</summary>
    public static OutfitSliders Own(GameData data, Outfit outfit)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(outfit);
        return new(BodySlideData.SlidersOf(data, outfit.Id), outfit.Zaps);
    }

    /// <param name="name">A slider or zap.</param>
    /// <param name="now">Where a toggle is.</param>
    /// <returns>What holds it, the last toggle that is on where several would; null when nothing does.</returns>
    public HeldSlider? Held(string name, Func<Toggle, SliderValue> now)
    {
        ArgumentNullException.ThrowIfNull(now);
        HeldSlider? held = null;
        foreach (var toggle in Sliders.OfType<Toggle>())
        {
            if (toggle.Holds.TryGetValue(name, out var at) && now(toggle) is var value && (value.Small > 0 || value.Big > 0))
            {
                held = new(toggle.Name, new SliderValue(value.Small > 0 ? at : null, value.Big > 0 ? at : null).Over(held?.Value ?? default));
            }
        }
        return held;
    }

    private static OutfitSliders Of(IReadOnlyList<ToldSlider> told)
    {
        List<ToldSlider> all = [.. told.DistinctBy(s => s.Name, StringComparer.Ordinal)];
        return new(
            [.. all.Where(s => s.Kind != SliderKind.Zap).Select(s => s.Kind == SliderKind.Toggle ? new Toggle(s.Name, new(s.Small, s.Big), s.Holds) : new Slider(s.Name, new(s.Small, s.Big)))],
            [.. all.Where(s => s.Kind == SliderKind.Zap).Select(s => Zap.Of(s.Name, s.Big, s.Inverted))]);
    }
}
