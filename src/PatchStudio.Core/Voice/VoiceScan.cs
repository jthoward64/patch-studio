// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Voice;

/// <summary>The spoken lines of the load order that lack a sound file.</summary>
internal static class VoiceScan
{
    /// <summary>The folder every voice file is under.</summary>
    public const string Folder = "sound/voice";

    // the game plays any of them
    public static readonly string[] Extensions = [".fuz", ".xwm", ".wav"];

    /// <param name="data">The modlist.</param>
    /// <param name="references">The load order's placed references, for the actors quests name by reference.</param>
    /// <param name="cancel">Stops the scan.</param>
    public static VoiceReading Of(GameData data, Func<ReferenceIndex> references, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(references);
        var reader = new PluginReader(data);
        var unreadable = new HashSet<ModKey>();
        var opened = new List<IModDisposeGetter>();
        try
        {
            foreach (var plugin in data.LoadOrder.Active)
            {
                if (Untrusted.Run(() => reader.Open(plugin.ModKey)).TryGet(out var mod, out _))
                {
                    opened.Add(mod);
                }
                else
                {
                    unreadable.Add(plugin.ModKey);
                }
            }
            var given = new VoiceFiles(data.FilesUnder(Folder).Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)));
            var game = KnownGames.For(data.Source.Release).VoiceLines;
            using var speech = game.Read(opened);
            List<SpokenResponses> spoken = [.. speech.Responses];
            var placed = references();
            var solver = new VoiceSolver(
                speech, opened.ToDictionary(m => m.ModKey, m => (IReadOnlyList<ModKey>)[.. m.MasterReferences.Select(r => r.Master)]), r => placed.Find(r)?.Base);
            var (unvoiced, partly, unsolved, lines) = (new List<UnvoicedLine>(), new Dictionary<ModKey, int>(), new List<FormKey>(), 0);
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
                    lines++;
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
                        unvoiced.Add(new(responses.Key, line.Number, plugin, line.FileName, speaking, given.OtherName(responses.Key, line.Number)));
                    }
                }
            }
            return new(
                [.. unvoiced.OrderBy(l => l.Plugin.FileName.String, StringComparer.OrdinalIgnoreCase).ThenBy(l => l.Response.ID).ThenBy(l => l.Number)],
                partly,
                game.HasLipFormat ? LipGaps.Of(data, spoken, cancel).CountBy(g => g.Plugin).ToDictionary() : [],
                lines, unsolved, [.. data.LoadOrder.Active.Select(p => p.ModKey).Where(unreadable.Contains)], speech.Looping);
        }
        finally
        {
            foreach (var mod in opened)
            {
                mod.Dispose();
            }
        }
    }
}
