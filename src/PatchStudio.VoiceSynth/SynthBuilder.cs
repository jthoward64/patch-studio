// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.VoiceSynth;

/// <summary>Makes the voice files a project's layers ask for into the project's mod.</summary>
/// <param name="session">The project.</param>
/// <param name="program">xVASynth.</param>
/// <param name="cache">The folder it keeps what it runs with in.</param>
/// <param name="host">What it runs on, given a folder for what that keeps.</param>
public sealed class SynthBuilder(ProjectSession session, SynthProgram program, string cache, Func<string, IWindowsHost> host)
{
    // moved into the mod together
    private const int AtOnce = 50;

    // that nothing came of any of so many is not the lines' doing
    private const int Many = 10;

    // less left on the drive, and the last files may not be whole
    private const long Room = 64L << 20;

    // what is done waits no longer than this to be moved into the mod
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The project's mod.</param>
    /// <param name="progress">Told how many lines were said, of how many.</param>
    /// <param name="log">Given each line as it is said, or nothing comes of it; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>; what was said by then is in the mod.</param>
    /// <exception cref="SynthFailedException">It cannot run, or it gives nothing.</exception>
    public SynthOutcome Build(string layer, string mod, IProgress<(int Done, int Total)>? progress = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        var built = session.BuildInto(mod);
        var installed = program.Voices(session.Records.Data.Source.Release).ToDictionary(v => v.Id, StringComparer.Ordinal);
        var status = SynthStatus.Of(session, [.. installed.Values]).GetValueOrDefault(layer) ?? throw new ArgumentException($"No enabled layer {layer} makes voice files", nameof(layer));
        var pace = ((VoiceChoices)session.Project.Layers.First(l => l.Id == layer).Settings!).Pace;
        var speeches = status.Todo.GroupBy(t => t.Recipe, StringComparer.Ordinal)
            .Select(g => new Speech(g.First().File.Text, installed[g.First().File.Voice], pace, g.Key, [.. g.Select(t => t.File.Path)])).ToList();
        var result = new Placed(session, built, layer);
        // the same words by the same voice can be there already for another voice type
        var states = built.States();
        var there = built.Parts.Where(p => p.Key.StartsWith(SynthStatus.Prefix, StringComparison.OrdinalIgnoreCase) && p.Value.Files.Count > 0 && states[p.Key] == BuiltState.Whole)
            .DistinctBy(p => p.Value.Recipe, StringComparer.Ordinal).ToDictionary(p => p.Value.Recipe, p => Path.Combine(mod, p.Value.Files.Keys.First()), StringComparer.Ordinal);
        List<Speech> left = [];
        foreach (var speech in speeches)
        {
            if (there.TryGetValue(speech.Recipe, out var file))
            {
                result.Add(speech, file);
            }
            else
            {
                left.Add(speech);
            }
        }
        result.Place();
        if (left.Count > 0)
        {
            Say(left, result, progress, log, cancel);
        }
        result.Kept.AddRange(built.Place(session.Project.Id, mod, status.Gone.ToDictionary(g => g, _ => (BuiltPart?)null)));
        return new(result.Made, result.Nothing, result.Kept);
    }

    private void Say(List<Speech> speeches, Placed result, IProgress<(int Done, int Total)>? progress, ToolLog? log, CancellationToken cancel)
    {
        var folders = Hold(speeches.Count);
        try
        {
            var (done, any, since) = (0, false, Stopwatch.StartNew());
            try
            {
                foreach (var (speech, file) in new Speakers(program, folders).Say(speeches, cancel))
                {
                    result.Add(speech, file);
                    log?.Add($"{(file is null ? "Failed" : "Said")} {speech.Voice.Name}: {speech.Text.ReplaceLineEndings(" ")}");
                    any |= file is not null;
                    done++;
                    progress?.Report((done, speeches.Count));
                    if (!any && done >= Many)
                    {
                        result.Forget();
                        throw new SynthFailedException(SynthFailure.NothingMade);
                    }
                    if (any && (result.Waiting >= AtOnce || since.Elapsed > Wait))
                    {
                        result.Place();
                        since.Restart();
                    }
                }
            }
            catch (ToolFailedException stopped)
            {
                throw new SynthFailedException(SynthFailure.DidNotStart, stopped);
            }
            finally
            {
                result.Place();
            }
            cancel.ThrowIfCancellationRequested();
        }
        finally
        {
            foreach (var folder in folders)
            {
                folder.Dispose();
            }
        }
    }

    // the first says whether any can run, and how many
    private List<ToolCache> Hold(int lines)
    {
        List<ToolCache> held = [];
        try
        {
            held.Add(ToolCache.Hold(Path.Combine(cache, "0"), host) ?? throw new SynthFailedException(SynthFailure.Running));
            var first = held[0].Host;
            if (!first.Installed)
            {
                throw new SynthFailedException(SynthFailure.NoWine);
            }
            if (first.Taken(Speaker.Port))
            {
                throw new SynthFailedException(SynthFailure.PortTaken);
            }
            for (var i = 1; i < Math.Min(Speakers.Room(first), lines); i++)
            {
                if (ToolCache.Hold(Path.Combine(cache, i.ToString(CultureInfo.InvariantCulture)), host) is { } another)
                {
                    held.Add(another);
                }
            }
            return held;
        }
        catch
        {
            held.ForEach(h => h.Dispose());
            throw;
        }
    }

    // what was said, gathered and moved into the mod
    private sealed class Placed(ProjectSession session, BuiltMod built, string layer)
    {
        private readonly List<(Speech Speech, string? File)> _waiting = [];

        public int Made { get; private set; }

        public List<string> Nothing { get; } = [];

        public List<Problem> Kept { get; } = [];

        public int Waiting => _waiting.Count;

        public void Add(Speech speech, string? file) => _waiting.Add((speech, file));

        public void Forget() => _waiting.Clear();

        public void Place()
        {
            if (_waiting.Count == 0)
            {
                return;
            }
            var output = LayerFolder.In(session.LayerRoot);
            try
            {
                var parts = new Dictionary<string, BuiltPart?>(StringComparer.OrdinalIgnoreCase);
                foreach (var (speech, file) in _waiting)
                {
                    foreach (var path in speech.Files)
                    {
                        if (file is not null)
                        {
                            var target = Path.Combine(output.Location, path);
                            _ = Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                            // takes no room on a drive that can share it
                            File.Copy(file, target);
                        }
                        parts[SynthStatus.Prefix + path] = BuiltPart.Of(speech.Recipe, output.Location, file is null ? [] : [path]) with { Layer = layer };
                    }
                }
                if (new DriveInfo(output.Location).AvailableFreeSpace < Room)
                {
                    throw new SynthFailedException(SynthFailure.NoRoom);
                }
                var problems = built.Place(session.Project.Id, output.Location, parts);
                Kept.AddRange(problems);
                Nothing.AddRange(_waiting.Where(w => w.File is null).SelectMany(w => w.Speech.Files));
                Made += parts.Values.Count(p => p!.Files.Count > 0) - problems.Count;
            }
            finally
            {
                output.Discard();
                _waiting.Clear();
            }
        }
    }
}
