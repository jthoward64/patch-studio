// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;

namespace PatchStudio.Resources;

/// <summary>Words for what is wrong with a BodySlide layer.</summary>
internal static class BodySlideText
{
    public static string Of(BuildProblem problem) => problem switch
    {
        NoPreset => Strings.BodySlideNoPreset,
        PresetGone p => Formats.Format(Formats.BodySlidePresetGone, p.Preset.Name),
        GroupGone p => Formats.Format(Formats.BodySlideGroupGone, p.Group),
        BodyGone p => Formats.Format(Formats.BodySlideBodyGone, Of(p.Body)),
        OutfitGone p => Formats.Format(Formats.BodySlideOutfitGone, p.Outfit.Name),
        MeshGone p => Formats.Format(Formats.BodySlideMeshGone, p.Outfit.Id.Name),
        OutfitsTied p => Formats.Format(Formats.BodySlideTied, p.Output, p.Outfits.Count),
        BaseGone p => Formats.Format(Formats.BodySlideBaseGone, p.Outfit.Id.Name, p.Outfit.MissingBase),
        SlidersGone p => Formats.Format(Formats.BodySlideSlidersGone, p.Outfit.Id.Name, p.Outfit.Missing.Count),
        _ => throw new ArgumentException($"No words for {problem}", nameof(problem)),
    };

    public static string Of(BodyType body) => body switch
    {
        BodyType.ThreeBA => "3BA",
        BodyType.Cbbe => "CBBE",
        BodyType.Bhunp => "BHUNP",
        BodyType.Unp => "UNP",
        BodyType.Himbo => "HIMBO",
        BodyType.FusionGirl => "Fusion Girl",
        BodyType.Twb => "TWB",
        BodyType.BodyTalk => "BodyTalk",
        _ => throw new ArgumentOutOfRangeException(nameof(body), body, null),
    };

    public static string Of(BuildFailedException failed) =>
        failed.Failure == BuildFailure.NoRoom ? Strings.BodySlideNoRoom : ToolFailureText.Behind(Strings.BodySlideDidNotStart, failed);
}
