// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Serialization;

namespace PatchStudio.BodySlide.Helper;

/// <summary>What the helper tells of an outfit's sliders.</summary>
/// <param name="Problem">Why they could not be read; null when they could.</param>
/// <param name="Sliders">Those a user can set, in order.</param>
internal sealed record SlidersReply(string? Problem, IReadOnlyList<ToldSlider> Sliders);

/// <param name="Name">Its name.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Inverted">Whether it applies the other way round.</param>
/// <param name="Small">Where it is at the lowest weight, in percent.</param>
/// <param name="Big">Where it is at the highest.</param>
/// <param name="Holds">What a toggle holds while it is on, and where, in percent.</param>
internal sealed record ToldSlider(string Name, SliderKind Kind, bool Inverted, float Small, float Big, IReadOnlyDictionary<string, float> Holds);

/// <summary>As <c>BuildOutfit.h</c> numbers them.</summary>
internal enum SliderKind
{
    Slider = 0,
    Zap = 1,
    Toggle = 2,
}

[JsonSerializable(typeof(SlidersReply))]
internal sealed partial class SlidersReplyJson : JsonSerializerContext;
