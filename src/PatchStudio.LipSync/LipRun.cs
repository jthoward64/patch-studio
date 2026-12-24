// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using PatchStudio.Core;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Voice;
using PatchStudio.Tools;

namespace PatchStudio.LipSync;

/// <summary>Has LipGenerator make lip data for voice files.</summary>
/// <param name="data">The modlist the files are in.</param>
/// <param name="program">LipGenerator.</param>
/// <param name="kept">The folder it runs in.</param>
internal sealed class LipRun(GameData data, LipProgram program, ToolCache kept)
{
    private const string Fuz = ".fuz";
    private const string Lip = ".lip";

    // a program Wine fails to run once mostly runs the next time
    private const int Tries = 3;

    private int _made;

    /// <param name="lines">The files, no two for the same line and voice type.</param>
    /// <param name="output">A folder laid out like the data folder, for a <c>.fuz</c> in the place of one and a <c>.lip</c> to go beside any other.</param>
    /// <param name="done">Told how many files were tried so far.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What was written for each file, its path in the output folder, null for one that got no lip data; and whether its programs ran to the end, without
    /// which nothing says it would get none.</returns>
    /// <exception cref="ToolFailedException">It cannot be started, or did not run for each file.</exception>
    public IReadOnlyList<(string? Path, bool Ran)> Make(IReadOnlyList<LipLine> lines, string output, IProgress<int>? done = null, CancellationToken cancel = default)
    {
        var host = kept.Host;
        host.Prepare(ProgramWindows.Undrawn, cancel: cancel);
        var run = kept.Run($"{_made++}");
        try
        {
            var tools = Directory.CreateDirectory(Path.Combine(run, "tools")).FullName;
            var map = Path.Combine(tools, "sounds.map");
            File.WriteAllBytes(map, SpeechSounds.Map());
            _ = Copied(program.SpeechData, tools);
            var (decoder, generator) = (Copied(program.Decoder, tools), Copied(program.Path, tools));
            var taken = lines.AsParallel().AsOrdered().WithCancellation(cancel)
                .Select((l, i) => Take(l.Gap, l.Layout, Path.Combine(run, i.ToString(CultureInfo.InvariantCulture)))).ToList();
            List<Taken> left = [.. taken.OfType<Taken>()];
            var tried = lines.Count - left.Count;
            for (var pass = 0; pass < Tries && left.Count > 0; pass++)
            {
                var runs = left.ToDictionary(l => l, l => Runs(host, l, decoder, generator, map));
                var lineOf = runs.SelectMany(r => r.Value, (r, w) => (r.Key, Run: w)).ToDictionary(r => r.Run, r => r.Key);
                var well = new ConcurrentDictionary<Taken, int>();
                var first = pass == 0;
                host.RunAll(
                    [.. left.Select((l, i) => (l, Queue: i % Environment.ProcessorCount)).GroupBy(l => l.Queue, l => l.l).Select(q => q.SelectMany(l => runs[l]).ToList())],
                    (ended, exit) =>
                    {
                        var line = lineOf[ended];
                        if (exit == 0)
                        {
                            well.AddOrUpdate(line, 1, (_, ran) => ran + 1);
                        }
                        if (first && ReferenceEquals(ended, runs[line][^1]))
                        {
                            done?.Report(Interlocked.Increment(ref tried));
                        }
                    },
                    cancel);
                cancel.ThrowIfCancellationRequested();
                left = [.. left.Where(l => well.GetValueOrDefault(l) < runs[l].Length)];
            }
            var broken = left.ToHashSet();
            return [.. taken.AsParallel().AsOrdered().Select(l => l is null ? (null, true) : broken.Contains(l) ? (null, false) : (Written(l, output), true))];
        }
        finally
        {
            StagingFolder.Remove(run);
        }
    }

    // null when the file is damaged
    private Taken? Take(LipGap gap, LipLayout layout, string folder) => Untrusted.Try(() =>
    {
        using var file = data.OpenRead(gap.File);
        using var content = new MemoryStream();
        file.CopyTo(content);
        var whole = content.ToArray();
        var audio = gap.File.Path.EndsWith(Fuz, StringComparison.OrdinalIgnoreCase) ? FuzFile.Audio(whole) : whole;
        var taken = new Taken(gap, layout, Directory.CreateDirectory(folder).FullName, VoiceAudio.Padding(audio.Span));
        File.WriteAllBytes(taken.Sound, audio.Span);
        return taken;
    });

    // LipGenerator works on a copy of the sound in the folder it runs in, always of the same name
    private static WindowsRun[] Runs(IWindowsHost host, Taken line, string decoder, string generator, string map) =>
    [
        new(decoder, line.Folder,
        [
            "-nostdin", "-y", "-loglevel", "error", "-i", host.PathOf(line.Sound), "-af", $"atrim=start_sample={line.Padding.ToString(CultureInfo.InvariantCulture)}",
            "-ar", "16000", "-ac", "1", host.PathOf(line.Decoded),
        ]),
        new(generator, line.Folder,
        [
            host.PathOf(line.Decoded), line.Gap.Text, "-OutputFileName:" + host.PathOf(line.Lip),
            .. line.Layout == LipLayout.Sounds ? ["-PhonememSourceFile:" + host.PathOf(map)] : Array.Empty<string>(),
        ]),
    ];

    // it ends as if all went well when it did not, so what it made says it
    private static string? Written(Taken line, string output) => Untrusted.Try(() =>
    {
        var lip = File.ReadAllBytes(line.Lip);
        if (line.Layout == LipLayout.Shapes)
        {
            lip = LipFile.ShapesOf(lip);
        }
        if (!LipFile.Speaks(lip))
        {
            return null;
        }
        var voice = line.Gap.File.Path;
        var path = voice.EndsWith(Fuz, StringComparison.OrdinalIgnoreCase) ? voice : Path.ChangeExtension(voice, Lip);
        var target = Path.Combine(output, path);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllBytes(target, path == voice ? FuzFile.Join(lip, File.ReadAllBytes(line.Sound)) : lip);
        return path;
    });

    private static string Copied(string file, string folder)
    {
        var copy = Path.Combine(folder, Path.GetFileName(file));
        File.Copy(file, copy);
        return copy;
    }

    /// <param name="Gap">The voice file.</param>
    /// <param name="Layout">What its lip data is to hold.</param>
    /// <param name="Folder">Its own, which its programs run in.</param>
    /// <param name="Padding">As <see cref="VoiceAudio.Padding"/> gives it.</param>
    private sealed record Taken(LipGap Gap, LipLayout Layout, string Folder, int Padding)
    {
        public string Sound => Path.Combine(Folder, "voice.sound");

        public string Decoded => Path.Combine(Folder, "voice.wav");

        public string Lip => Path.Combine(Folder, "voice.lip");
    }
}
