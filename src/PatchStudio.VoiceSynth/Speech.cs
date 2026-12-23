// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VoiceSynth;

/// <summary>Something to say once, for every file that is to say it.</summary>
/// <param name="Text">The words.</param>
/// <param name="Voice">The voice.</param>
/// <param name="Pace">How long it takes, 1 for as xVASynth has it.</param>
/// <param name="Recipe">Tells it from anything else said.</param>
/// <param name="Files">The files, by path in the data folder.</param>
internal sealed record Speech(string Text, SynthVoice Voice, double Pace, string Recipe, IReadOnlyList<string> Files);
