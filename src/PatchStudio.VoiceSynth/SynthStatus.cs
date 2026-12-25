// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.VoiceSynth;

/// <summary>How the voice files in the project's mod compare to what a layer is to have made.</summary>
/// <param name="Files">How many files the layer makes with the voices installed.</param>
/// <param name="Nothing">How many of them were tried and came to nothing.</param>
/// <param name="Gone">The keys of parts built for the layer that it no longer asks for.</param>
/// <param name="Edited">The files changed by something else since they were built, which are left as they are.</param>
/// <param name="Absent">The IDs of voices the layer speaks with that are not installed, whose files stay as they are.</param>
/// <param name="Unset">The voice types of its lines that nothing was chosen for, neither a voice nor silence.</param>
public sealed record SynthStatus(int Files, int Nothing, IReadOnlyList<string> Gone, IReadOnlyList<string> Edited, IReadOnlyList<string> Absent, IReadOnlyList<string> Unset)
{
    /// <summary>What the keys of the parts built for them start with.</summary>
    internal const string Prefix = "voice:";

    // another once the same words and voice would be spoken otherwise
    private const string Method = "1";

    /// <summary>What is not made yet, or would come out otherwise now, with its recipe.</summary>
    internal IReadOnlyList<(SpokenFile File, string Recipe)> Todo { get; init; } = [];

    /// <summary>How many files are to be made.</summary>
    public int Missing => Todo.Count;

    /// <summary>Each enabled layer's, by ID; a file two of them ask for is the lower one's.</summary>
    /// <param name="open">The project.</param>
    /// <param name="installed">The voices installed.</param>
    /// <remarks>Reads files; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, SynthStatus> Of(ProjectSession open, IReadOnlyList<SynthVoice> installed)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(installed);
        List<RulesLayer> layers = [.. open.Project.Enabled(open.LayerOrder).Where(l => l.Settings is VoiceChoices)];
        if (layers.Count == 0)
        {
            return new Dictionary<string, SynthStatus>();
        }
        var modlist = ModlistVoices.Of(open.Records);
        var built = new BuiltMod(open.BuiltFolder ?? "");
        var (parts, states) = (built.Parts, built.States());
        var stamps = installed.ToDictionary(v => v.Id, v => FileStamp.Of(v.Model + ".pt"), StringComparer.Ordinal);
        var (asked, found) = (new HashSet<string>(StringComparer.OrdinalIgnoreCase), new Dictionary<string, SynthStatus>(StringComparer.Ordinal));
        foreach (var layer in layers)
        {
            var choices = (VoiceChoices)layer.Settings!;
            var plan = SynthPlan.Of(modlist, choices);
            var files = plan.Files.Where(f => asked.Add(f.Path)).ToLookup(f => stamps.ContainsKey(f.Voice));
            var pace = choices.Pace.ToString(CultureInfo.InvariantCulture);
            var status = PartsAsked<SpokenFile>.Of(
                layer.Id, Prefix, [.. files[true]], f => f.Path, f => InputFingerprints.Hash(string.Join('\n', Method, f.Voice, stamps[f.Voice], pace, f.Text)), parts, states);
            var absent = files[false].Select(f => Prefix + f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            found[layer.Id] = new(
                status.Asked, status.Nothing, [.. status.Gone.Where(g => !absent.Contains(g))], status.Edited, [.. files[false].Select(f => f.Voice).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)],
                [.. plan.Silent.Where(t => !choices.Voices.ContainsKey(t))])
            {
                Todo = status.Todo,
            };
        }
        return found;
    }
}
