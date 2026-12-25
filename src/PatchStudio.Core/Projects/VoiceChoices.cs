// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>Which silent lines an xVASynth layer makes voice files for, and with which voices.</summary>
public sealed record VoiceChoices : ILayerSettings
{
    /// <summary>The slowest and fastest <see cref="Pace"/>.</summary>
    public const double Slowest = 0.5;

    /// <inheritdoc cref="Slowest"/>
    public const double Fastest = 2;

    /// <summary>No plugin's.</summary>
    public static VoiceChoices None { get; } = new();

    /// <summary>The file names of the plugins whose lines are made, in any case.</summary>
    public IReadOnlySet<string> Plugins
    {
        get;
        init => field = value.ToHashSet(StringComparer.OrdinalIgnoreCase);
    } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>The ID of the xVASynth voice that speaks for each voice type, by its editor ID in any case; empty for one that is to stay silent.</summary>
    public IReadOnlyDictionary<string, string> Voices
    {
        get;
        init => field = value.ToDictionary(v => v.Key, v => v.Value, StringComparer.OrdinalIgnoreCase);
    } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>What is made of lines that more than <see cref="Many"/> voice types can say.</summary>
    public SharedLines Shared { get; init; } = SharedLines.TwoVoices;

    /// <summary>The most voice types a line can have and still be said in each one's own voice.</summary>
    public int Many { get; init; } = 2;

    /// <summary>The ID of the xVASynth voice of shared lines for women; null for none chosen.</summary>
    public string? SharedFemale { get; init; }

    /// <summary>The ID of the xVASynth voice of shared lines for men; null for none chosen.</summary>
    public string? SharedMale { get; init; }

    /// <summary>Which of the player's lines are made.</summary>
    public PlayerLines Player { get; init; }

    /// <summary>How long a line takes to say, 1 for as xVASynth has it.</summary>
    public double Pace { get; init; } = 1;

    ToolKind? ILayerSettings.Tool => ToolKind.XVaSynth;

    FileBuild ILayerSettings.Built => FileBuild.Apart;

    /// <inheritdoc/>
    public bool Equals(VoiceChoices? other) =>
        other is not null && Plugins.SetEquals(other.Plugins) && Voices.Count == other.Voices.Count && Voices.All(v => other.Voices.TryGetValue(v.Key, out var voice) && voice == v.Value)
        && Shared == other.Shared && Many == other.Many && SharedFemale == other.SharedFemale && SharedMale == other.SharedMale && Player == other.Player && Pace.Equals(other.Pace);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Plugins.Count, Voices.Count, Shared, Many, Player, Pace);
}
