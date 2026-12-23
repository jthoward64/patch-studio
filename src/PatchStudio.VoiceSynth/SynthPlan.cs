// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.VoiceSynth;

/// <param name="Path">The sound file's path in the data folder.</param>
/// <param name="Text">What it says.</param>
/// <param name="Voice">The ID of the voice that says it.</param>
internal sealed record SpokenFile(string Path, string Text, string Voice);

/// <summary>What a layer's choices come to on a modlist.</summary>
/// <param name="Lines">How many lines are made.</param>
/// <param name="Shared">How many of the chosen plugins' lines too many voice types can say for each to have its own, whatever is made of them.</param>
/// <param name="VoiceTypes">The voice types that speak with a voice of their own, by name.</param>
/// <param name="Silent">The voice types among them with no voice chosen.</param>
public sealed record SynthPlan(int Lines, int Shared, IReadOnlyList<VoiceTypeLines> VoiceTypes, IReadOnlyList<string> Silent)
{
    /// <summary>The sound files it makes.</summary>
    internal IReadOnlyList<SpokenFile> Files { get; init; } = [];

    /// <summary>How many sound files it makes.</summary>
    public int Count => Files.Count;

    public static SynthPlan Of(ModlistVoices modlist, VoiceChoices choices)
    {
        ArgumentNullException.ThrowIfNull(modlist);
        ArgumentNullException.ThrowIfNull(choices);
        var (files, own, shared, lines) = (new List<SpokenFile>(), new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase), 0, 0);
        foreach (var line in modlist.Lines.Where(l => choices.Plugins.Contains(l.Line.Plugin.FileName)))
        {
            var before = files.Count;
            void Say(string type, string? voice)
            {
                if (!string.IsNullOrEmpty(voice))
                {
                    files.Add(new($"Sound/Voice/{line.Line.Plugin.FileName}/{type}/{line.Line.FileName}.wav", line.Text, voice));
                }
            }
            var others = line.Line.VoiceTypes.Where(v => !modlist.IsPlayer(v)).ToList();
            var many = others.Count > choices.Many;
            shared += many ? 1 : 0;
            foreach (var type in others.Where(_ => many && choices.Shared == SharedLines.TwoVoices))
            {
                Say(type, modlist.IsFemale(type) ? choices.SharedFemale : choices.SharedMale);
            }
            foreach (var type in line.Line.VoiceTypes.Where(v => modlist.IsPlayer(v)
                ? choices.Player.HasFlag(modlist.IsFemale(v) ? PlayerLines.Female : PlayerLines.Male) : !many || choices.Shared == SharedLines.EachVoice))
            {
                own[type] = own.GetValueOrDefault(type) + 1;
                Say(type, choices.Voices.GetValueOrDefault(type));
            }
            lines += files.Count > before ? 1 : 0;
        }
        return new(
            lines, shared,
            [.. own.Select(o => new VoiceTypeLines(o.Key, o.Value, modlist.Cast.GetValueOrDefault(o.Key)?.Speakers ?? 0, modlist.IsPlayer(o.Key))).OrderBy(o => o.Name, StringComparer.OrdinalIgnoreCase)],
            [.. own.Keys.Where(t => string.IsNullOrEmpty(choices.Voices.GetValueOrDefault(t))).Order(StringComparer.OrdinalIgnoreCase)])
        {
            Files = files,
        };
    }
}
