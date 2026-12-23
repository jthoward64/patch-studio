// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.VoiceSynth;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.VoiceSynth;

/// <summary>The xVASynth voice that speaks for a voice type.</summary>
/// <param name="name">The voice type.</param>
/// <param name="options">The voices to pick from.</param>
/// <param name="suggested">The voice suggested for it; null when none fits.</param>
/// <param name="voice">The voice it starts with; null for none picked.</param>
internal sealed class SynthVoiceRow(string name, IReadOnlyList<SynthVoiceOption> options, SuggestedVoice? suggested, SynthVoiceOption? voice) : ReactiveObject
{
    public string Name => name;

    public IReadOnlyList<SynthVoiceOption> Options => options;

    /// <summary>How many of its lines are made, and how many actors have it.</summary>
    public string Detail
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>The voice picked; null for none yet.</summary>
    public SynthVoiceOption? Voice
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsStandIn));
        }
    } = voice;

    /// <summary>Whether the voice is the one suggested for want of the voice type's own.</summary>
    public bool IsStandIn => suggested is { IsOwn: false } && Voice?.Id == suggested.Voice.Id;

    public void Show(VoiceTypeLines lines) => Detail = Formats.Format(Formats.SynthVoiceLines, lines.Lines, lines.Actors);
}
