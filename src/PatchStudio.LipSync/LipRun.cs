// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core;
using PatchStudio.Core.Modlists;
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

    /// <param name="gaps">The files, no two for the same line and voice type.</param>
    /// <param name="output">A folder laid out like the data folder, for a <c>.fuz</c> in the place of one and a <c>.lip</c> to go beside any other.</param>
    /// <param name="done">Told how many files were tried so far.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>The paths written in the output folder, and those of the voice files that got no lip data.</returns>
    /// <exception cref="ToolFailedException">It cannot be started.</exception>
    public (IReadOnlyList<string> Made, IReadOnlyList<string> Failed) Make(IReadOnlyList<LipGap> gaps, string output, IProgress<int>? done = null, CancellationToken cancel = default)
    {
        var host = kept.Host;
        host.Prepare(ProgramWindows.Undrawn, cancel: cancel);
        var folder = kept.Run("lines");
        var map = Path.Combine(folder, "sounds.map");
        File.WriteAllBytes(map, SpeechSounds.Map());
        var decoder = Copied(program.Decoder, kept.Run("decoder"));
        var lines = gaps.AsParallel().AsOrdered().WithCancellation(cancel).Select((g, i) => Line(g, Path.Combine(folder, i.ToString(CultureInfo.InvariantCulture)))).ToList();
        var ready = lines.OfType<Taken>().ToList();
        List<IReadOnlyList<WindowsRun>> queues = [];
        foreach (var queue in ready.Select((l, i) => (Line: l, Queue: i % Environment.ProcessorCount)).GroupBy(l => l.Queue, l => l.Line))
        {
            // it writes the sound it works on into its own folder, where two at once would take each other's
            var own = kept.Run($"program-{queue.Key}");
            _ = Copied(program.SpeechData, own);
            var generator = Copied(program.Path, own);
            queues.Add([.. queue.SelectMany(l => Runs(host, l, decoder, generator, map))]);
        }
        var ended = 0;
        host.RunAll(queues, () => done?.Report(gaps.Count - ready.Count + (Interlocked.Increment(ref ended) / 2)), cancel);
        cancel.ThrowIfCancellationRequested();
        var written = lines.AsParallel().AsOrdered().Select(l => l is null ? null : Written(l, output)).ToList();
        return ([.. written.OfType<string>()], [.. gaps.Zip(written).Where(g => g.Second is null).Select(g => g.First.File.Path)]);
    }

    // null when the file is damaged
    private Taken? Line(LipGap gap, string name) => Untrusted.Try(() =>
    {
        using var file = data.OpenRead(gap.File);
        using var content = new MemoryStream();
        file.CopyTo(content);
        var whole = content.ToArray();
        var audio = gap.File.Path.EndsWith(Fuz, StringComparison.OrdinalIgnoreCase) ? FuzFile.Audio(whole) : whole;
        var padding = VoiceAudio.Padding(audio.Span);
        File.WriteAllBytes(name + ".sound", audio.Span);
        return new Taken(gap, name, padding);
    });

    private static WindowsRun[] Runs(IWindowsHost host, Taken line, string decoder, string generator, string map) =>
    [
        new(decoder,
        [
            "-nostdin", "-y", "-loglevel", "error", "-i", host.PathOf(line.Name + ".sound"), "-af", $"atrim=start_sample={line.Padding.ToString(CultureInfo.InvariantCulture)}",
            "-ar", "16000", "-ac", "1", host.PathOf(line.Name + ".wav"),
        ]),
        new(generator, [host.PathOf(line.Name + ".wav"), line.Gap.Text, "-OutputFileName:" + host.PathOf(line.Name + Lip), "-PhonememSourceFile:" + host.PathOf(map)]),
    ];

    // it ends as if all went well when it did not, so what it made says it
    private static string? Written(Taken line, string output) => Untrusted.Try(() =>
    {
        var lip = File.ReadAllBytes(line.Name + Lip);
        if (!LipFile.Speaks(lip))
        {
            return null;
        }
        var voice = line.Gap.File.Path;
        var path = voice.EndsWith(Fuz, StringComparison.OrdinalIgnoreCase) ? voice : Path.ChangeExtension(voice, Lip);
        var target = Path.Combine(output, path);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllBytes(target, path == voice ? FuzFile.Join(lip, File.ReadAllBytes(line.Name + ".sound")) : lip);
        return path;
    });

    private static string Copied(string file, string folder)
    {
        var copy = Path.Combine(folder, Path.GetFileName(file));
        File.Copy(file, copy, overwrite: true);
        return copy;
    }

    /// <param name="Gap">The voice file.</param>
    /// <param name="Name">Its working files' path, but for the extension.</param>
    /// <param name="Padding">As <see cref="VoiceAudio.Padding"/> gives it.</param>
    private sealed record Taken(LipGap Gap, string Name, int Padding);
}
