// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;

namespace PatchStudio.Resources;

/// <summary>Words for what is wrong with a BodySlide layer.</summary>
internal static class BodySlideText
{
    public static string Of(BuildProblem problem) => problem switch
    {
        NoPreset => Strings.BodySlideNoPreset,
        PresetGone p => Formats.Format(Formats.BodySlidePresetGone, p.Preset.Name),
        GroupGone p => Formats.Format(Formats.BodySlideGroupGone, p.Group),
        OutfitGone p => Formats.Format(Formats.BodySlideOutfitGone, p.Outfit.Name),
        MeshGone p => Formats.Format(Formats.BodySlideMeshGone, p.Outfit.Id.Name),
        OutfitsTied p => Formats.Format(Formats.BodySlideTied, p.Output, p.Outfits.Count),
        BaseGone p => Formats.Format(Formats.BodySlideBaseGone, p.Outfit.Id.Name, p.Outfit.MissingBase),
        SlidersGone p => Formats.Format(Formats.BodySlideSlidersGone, p.Outfit.Id.Name, p.Outfit.Missing.Count),
        _ => throw new ArgumentException($"No words for {problem}", nameof(problem)),
    };

    public static string Of(BuildFailedException failed) =>
        failed.Failure == BuildFailure.NoRoom ? Strings.BodySlideNoRoom
        : failed.Said.Length > 0 ? Punctuation.Labeled(Strings.BodySlideDidNotStart, failed.Said) : Strings.BodySlideDidNotStart;
}
