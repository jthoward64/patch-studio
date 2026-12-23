// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.Core;

namespace PatchStudio.VoiceSynth;

/// <summary>A voice installed in xVASynth.</summary>
/// <param name="Id">Its ID, as a layer's choices have it.</param>
/// <param name="Name">Its name, as xVASynth shows it.</param>
/// <param name="Kind">The kind of model it is, by which xVASynth loads it.</param>
/// <param name="Model">The model's path without <c>.pt</c>, beside which xVASynth looks for whatever else it needs.</param>
public sealed record SynthVoice(string Id, string Name, string Kind, string Model)
{
    /// <summary>The kind that needs nothing to turn what it makes into sound.</summary>
    private const string Whole = "xVAPitch";

    /// <summary>How many voices the model holds; null when it does not say.</summary>
    internal int? Speakers { get; init; }

    /// <summary>Which of the model's voices it is; null when it does not say.</summary>
    internal int? Speaker { get; init; }

    /// <summary>What turns what the model makes into sound, for a model that does not itself.</summary>
    internal string? Vocoder => Kind == Whole ? null : Model + ".hg.pt";

    /// <summary>The voices in a folder, by name; one that does not read, or whose model is not there, is left out.</summary>
    internal static IReadOnlyList<SynthVoice> In(string folder) => !Directory.Exists(folder) ? [] :
    [
        .. Directory.EnumerateFiles(folder, "*.json").Select(f => Untrusted.Try(() => Of(f))).OfType<SynthVoice>()
            .Where(v => File.Exists(v.Model + ".pt") && (v.Vocoder is null || File.Exists(v.Vocoder)))
            .OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ThenBy(v => v.Id, StringComparer.Ordinal).DistinctBy(v => v.Id, StringComparer.Ordinal),
    ];

    private static SynthVoice? Of(string file)
    {
        using var content = File.OpenRead(file);
        using var read = JsonDocument.Parse(content);
        var about = read.RootElement;
        var voice = about.GetProperty("games")[0];
        return about.GetProperty("modelType").GetString() is { } kind && voice.GetProperty("voiceId").GetString() is { Length: > 0 } id
            ? new(id, voice.TryGetProperty("voiceName", out var name) ? name.GetString() ?? id : id, kind, Path.ChangeExtension(file, null))
            {
                Speakers = Number(about, "emb_size"),
                Speaker = Number(voice, "emb_i"),
            }
            : null;
    }

    private static int? Number(JsonElement of, string name) => of.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : null;
}
