// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers;
using System.Globalization;
using System.Text.Json;
using PatchStudio.Tools;

namespace PatchStudio.VoiceSynth;

/// <summary>One running xVASynth, started again when it stops answering.</summary>
/// <param name="host">What it runs on, made ready.</param>
/// <param name="program">xVASynth.</param>
/// <param name="threads">How many threads it speaks with.</param>
internal sealed class Speaker(IWindowsHost host, SynthProgram program, int threads) : IDisposable
{
    /// <summary>The port it always listens on.</summary>
    public const int Port = 8008;

    // the start of a sound file, before any sound
    private const int Header = 44;

    private readonly Lock _swap = new();

    private IWindowsServer? _server;
    private SynthVoice? _loaded;
    private bool _stopped;

    /// <summary>Says something into a file.</summary>
    /// <param name="speech">What.</param>
    /// <param name="file">The file, a <c>.wav</c>.</param>
    /// <param name="cancel">Stops it from starting.</param>
    /// <returns>Whether there is any sound.</returns>
    /// <exception cref="ToolFailedException">It cannot be started.</exception>
    public bool Say(Speech speech, string file, CancellationToken cancel)
    {
        var server = Running(cancel);
        var voice = speech.Voice;
        if (_loaded != voice)
        {
            _loaded = null;
            if (!Asked(server, "/loadModel", w =>
            {
                w.WriteString("model", host.PathOf(voice.Model));
                Number(w, "model_speakers", voice.Speakers);
            }, voice))
            {
                return false;
            }
            _loaded = voice;
        }
        return Asked(server, "/synthesize", w =>
        {
            w.WriteString("sequence", speech.Text);
            w.WriteNumber("pace", speech.Pace);
            w.WriteString("outfile", host.PathOf(file));
            w.WriteString("vocoder", voice.Vocoder is { } vocoder ? host.PathOf(vocoder) : "n/a");
            Number(w, "speaker_i", voice.Speaker);
            w.WriteString("base_emb", "");
        }, voice) && IsSound(file);
    }

    public void Dispose()
    {
        lock (_swap)
        {
            _stopped = true;
            _server?.Dispose();
            _server = null;
        }
    }

    private IWindowsServer Running(CancellationToken cancel)
    {
        if (_server is { } running)
        {
            return running;
        }
        _loaded = null;
        var count = threads.ToString(CultureInfo.InvariantCulture);
        var started = host.Serve(
            new(program.Server, program.Folder, Port) { Environment = new Dictionary<string, string> { ["OMP_NUM_THREADS"] = count, ["MKL_NUM_THREADS"] = count } }, cancel);
        lock (_swap)
        {
            if (!_stopped)
            {
                return _server = started;
            }
        }
        started.Dispose();
        throw new OperationCanceledException();
    }

    private bool Asked(IWindowsServer server, string path, Action<Utf8JsonWriter> about, SynthVoice voice)
    {
        var body = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(body))
        {
            writer.WriteStartObject();
            about(writer);
            writer.WriteString("modelType", voice.Kind);
            writer.WriteString("base_lang", "en");
            writer.WriteString("pluginsContext", "{}");
            writer.WriteEndObject();
        }
        if (server.Post(path, System.Text.Encoding.UTF8.GetString(body.WrittenSpan)) is { } answer)
        {
            return !answer.StartsWith("ERR", StringComparison.Ordinal);
        }
        lock (_swap)
        {
            _server?.Dispose();
            _server = null;
        }
        return false;
    }

    private static void Number(Utf8JsonWriter writer, string name, int? value)
    {
        if (value is { } known)
        {
            writer.WriteNumber(name, known);
        }
        else
        {
            writer.WriteNull(name);
        }
    }

    private static bool IsSound(string file)
    {
        if (!File.Exists(file))
        {
            return false;
        }
        using var sound = File.OpenRead(file);
        Span<byte> start = stackalloc byte[4];
        return sound.Length > Header && sound.ReadAtLeast(start, start.Length, throwOnEndOfStream: false) == start.Length && start.SequenceEqual("RIFF"u8);
    }
}
