// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VoiceSynth;

/// <summary>A voice type with silent lines.</summary>
/// <param name="Name">Its editor ID.</param>
/// <param name="Lines">How many of a layer's lines it has a file made for, or would with a voice chosen.</param>
/// <param name="Actors">How many actors have it.</param>
/// <param name="IsPlayer">Whether the player speaks with it.</param>
public sealed record VoiceTypeLines(string Name, int Lines, int Actors, bool IsPlayer);
