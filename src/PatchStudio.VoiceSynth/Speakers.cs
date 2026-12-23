// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using PatchStudio.Tools;

namespace PatchStudio.VoiceSynth;

/// <summary>Several xVASynths side by side, each in a folder of its own.</summary>
/// <param name="program">xVASynth.</param>
/// <param name="folders">Their folders, held; as many as may run at once.</param>
internal sealed class Speakers(SynthProgram program, IReadOnlyList<ToolCache> folders)
{
    // one more takes as long to start as it takes to say a few lines
    private const int LinesEach = 10;

    // said in one go by one of them, so that a voice is not loaded by each
    private const int AtOnce = 20;

    /// <summary>How many of these can run beside each other here.</summary>
    /// <param name="host">What they run on.</param>
    public static int Room(IWindowsHost host) => host.OwnsPorts ? Math.Clamp(Math.Min(Environment.ProcessorCount, FreeMemory() / Memory), 1, Most) : 1;

    private const int Most = 8;

    // MB; one takes up to 1.8 GB
    private const int Memory = 2500;

    /// <summary>Says everything, giving each as it is done.</summary>
    /// <param name="speeches">What to say.</param>
    /// <param name="cancel">Stops them; what was said by then is still given.</param>
    /// <returns>Each with the file it is in, null for one nothing came of.</returns>
    /// <exception cref="ToolFailedException">One cannot be started; what was said by then was given.</exception>
    public IEnumerable<(Speech Speech, string? File)> Say(IReadOnlyCollection<Speech> speeches, CancellationToken cancel)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var waiting = new ConcurrentQueue<Speech[]>(speeches.GroupBy(s => s.Voice.Id, StringComparer.Ordinal).SelectMany(g => g.Chunk(AtOnce)));
        using var said = new BlockingCollection<(Speech, string?)>();
        var count = Math.Min(folders.Count, 1 + (speeches.Count / LinesEach));
        var threads = Math.Max(1, Environment.ProcessorCount / count);
        Task[] running = [.. folders.Take(count).Select(f => Task.Factory.StartNew(() => Say(f, threads, waiting, said, stop), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))];
        var all = Task.WhenAll(running);
        _ = all.ContinueWith(_ => said.CompleteAdding(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try
        {
            foreach (var one in said.GetConsumingEnumerable(CancellationToken.None))
            {
                yield return one;
            }
        }
        finally
        {
            stop.Cancel();
            all.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default).Wait(CancellationToken.None);
        }
        if (all.Exception?.InnerExceptions.FirstOrDefault(e => e is not OperationCanceledException) is { } failed)
        {
            throw failed as ToolFailedException ?? new ToolFailedException(failed.Message, failed);
        }
    }

    private void Say(ToolCache folder, int threads, ConcurrentQueue<Speech[]> waiting, BlockingCollection<(Speech, string?)> said, CancellationTokenSource stop)
    {
        try
        {
            folder.Host.Prepare(ProgramWindows.Undrawn, cancel: stop.Token);
            using var speaker = new Speaker(folder.Host, program, threads);
            using var stopping = stop.Token.Register(speaker.Dispose);
            var run = folder.Run("said");
            var number = 0;
            while (waiting.TryDequeue(out var speeches))
            {
                foreach (var speech in speeches)
                {
                    stop.Token.ThrowIfCancellationRequested();
                    var file = Path.Combine(run, string.Create(CultureInfo.InvariantCulture, $"{number++}.wav"));
                    var made = speaker.Say(speech, file, stop.Token);
                    // one stopped midway came to nothing for that alone
                    stop.Token.ThrowIfCancellationRequested();
                    said.Add((speech, made ? file : null));
                }
            }
        }
        catch
        {
            stop.Cancel();
            throw;
        }
    }

    // MB
    private static int FreeMemory()
    {
        const string Name = "MemAvailable:";
        return File.Exists("/proc/meminfo") && File.ReadLines("/proc/meminfo").FirstOrDefault(l => l.StartsWith(Name, StringComparison.Ordinal)) is { } line
            && int.TryParse(line[Name.Length..].Replace("kB", "", StringComparison.Ordinal), NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out var free) ? free / 1024 : 0;
    }
}
