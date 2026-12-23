// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Voice;

/// <param name="Line">Where it is and who can say it.</param>
/// <param name="Text">Its words, as its record has them.</param>
internal sealed record SilentLine(UnvoicedLine Line, string Text);

/// <summary>The spoken lines no voice type has a sound file for.</summary>
/// <param name="Lines">The lines, by plugin, record, then number.</param>
/// <param name="Partly">How many lines of each plugin have a file for some voice types and none for others that can say them.</param>
/// <param name="Total">How many lines with words the game looks for a file of.</param>
/// <param name="Unsolved">The records whose speakers could not be worked out.</param>
internal sealed record SilentLines(IReadOnlyList<SilentLine> Lines, IReadOnlyDictionary<ModKey, int> Partly, int Total, IReadOnlyList<FormKey> Unsolved)
{
    /// <param name="data">The modlist.</param>
    /// <param name="read">What its plugins have to say.</param>
    /// <param name="spoken">Their dialog responses.</param>
    /// <param name="placed">Its placed references, for the actors quests name by reference.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    public static SilentLines Of(GameData data, LoadOrderSpeech read, IEnumerable<SpokenResponses> spoken, ReferenceIndex placed, CancellationToken cancel = default)
    {
        var given = new VoiceFiles(data.FilesUnder(VoiceScan.Folder).Where(f => VoiceScan.Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)));
        var solver = new VoiceSolver(
            read.Speech, read.Plugins.ToDictionary(m => m.ModKey, m => (IReadOnlyList<ModKey>)[.. m.MasterReferences.Select(r => r.Master)]), r => placed.Find(r)?.Base);
        var (silent, partly, unsolved, total) = (new List<SilentLine>(), new Dictionary<ModKey, int>(), new List<FormKey>(), 0);
        foreach (var responses in spoken)
        {
            cancel.ThrowIfCancellationRequested();
            if (responses.Lines.Count == 0)
            {
                continue;
            }
            if (!Untrusted.Run(() => solver.Voices(responses)).TryGet(out var speaking, out _))
            {
                unsolved.Add(responses.Key);
                continue;
            }
            if (speaking.Count == 0)
            {
                continue;
            }
            var plugin = responses.Key.ModKey;
            foreach (var line in responses.Lines)
            {
                total++;
                if (speaking.All(v => given.Has(plugin, v, line.FileName)))
                {
                    continue;
                }
                if (given.Named(plugin, line.FileName))
                {
                    partly[plugin] = partly.GetValueOrDefault(plugin) + 1;
                }
                else
                {
                    silent.Add(new(new(responses.Key, line.Number, plugin, line.FileName, speaking, given.OtherName(responses.Key, line.Number)), line.Text));
                }
            }
        }
        return new(
            [.. silent.OrderBy(l => l.Line.Plugin.FileName.String, StringComparer.OrdinalIgnoreCase).ThenBy(l => l.Line.Response.ID).ThenBy(l => l.Line.Number)],
            partly, total, unsolved);
    }
}
