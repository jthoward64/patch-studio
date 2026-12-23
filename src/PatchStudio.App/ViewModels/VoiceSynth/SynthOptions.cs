// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.VoiceSynth;

namespace PatchStudio.ViewModels.VoiceSynth;

/// <summary>A voice to pick.</summary>
/// <param name="Id">Its ID in xVASynth; empty for none.</param>
/// <param name="Name">What it is called.</param>
internal sealed record SynthVoiceOption(string Id, string Name)
{
    public static SynthVoiceOption Silent { get; } = new("", Strings.SynthSilent);

    public static SynthVoiceOption Of(SynthVoice voice) => new(voice.Id, voice.Name);
}

/// <summary>What to make of the lines many voice types can say.</summary>
internal sealed record SharedLinesOption(SharedLines Value, string Name)
{
    public static IReadOnlyList<SharedLinesOption> All { get; } =
        [new(SharedLines.None, Strings.SynthNotMade), new(SharedLines.TwoVoices, Strings.SynthSharedTwo), new(SharedLines.EachVoice, Strings.SynthSharedEach)];
}

/// <summary>Which of the player's lines to make.</summary>
internal sealed record PlayerLinesOption(PlayerLines Value, string Name)
{
    public static IReadOnlyList<PlayerLinesOption> All { get; } =
    [
        new(PlayerLines.None, Strings.SynthNotMade), new(PlayerLines.Female, Strings.SynthPlayerFemale), new(PlayerLines.Male, Strings.SynthPlayerMale), new(PlayerLines.Both, Strings.SynthPlayerBoth),
    ];
}
