// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Text.Json;
using PatchStudio.Tools;

namespace PatchStudio.Tests.Support;

/// <summary>An xVASynth on disk, and what it runs on, whose server answers in this process. What it makes says the voice and the words after a sound file's header.</summary>
public sealed class FakeVoiceSynth
{
    /// <summary>Has the server make nothing of a line.</summary>
    public const string Mute = "mute";

    /// <summary>Has the server end instead of answering.</summary>
    public const string Crash = "crash";

    private const int Header = 44;

    private readonly TempTree _tree;

    public FakeVoiceSynth(TempTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        _tree = tree;
        Program = tree.File("apps/xVASynth/xVASynth.exe", "");
        _ = tree.File("apps/xVASynth/resources/app/cpython_cpu/server.exe", "");
    }

    /// <summary>The program.</summary>
    public string Program { get; }

    /// <summary>What was said, as the voice's file and the words, in any order.</summary>
    public ConcurrentQueue<(string Voice, string Text, double Pace)> Said { get; } = [];

    /// <summary>How many times it was started.</summary>
    public int Started { get; set; }

    /// <summary>Whether several can run at once.</summary>
    public bool Several { get; set; }

    /// <summary>Whether something else listens on its port.</summary>
    public bool PortTaken { get; set; }

    /// <summary>Done before each line is said.</summary>
    public Action? Before { get; set; }

    /// <summary>What it makes of the voice and the words.</summary>
    public Func<string, string, byte[]> Makes { get; set; } = Sound;

    /// <summary>The voice's sound for some words.</summary>
    public static byte[] Sound(string id, string text) => [.. "RIFF"u8, .. new byte[Header - 4], .. System.Text.Encoding.UTF8.GetBytes($"{id}: {text}")];

    /// <summary>Installs a voice.</summary>
    /// <param name="id">Its ID.</param>
    /// <param name="name">Its name.</param>
    /// <param name="kind">The kind of model.</param>
    public void Voice(string id, string name, string kind = "xVAPitch")
    {
        var voice = $"apps/xVASynth/resources/app/models/fallout4/{id}";
        _ = _tree.File($"{voice}.json", JsonSerializer.Serialize(new { modelType = kind, games = new[] { new { gameId = "fallout4", voiceId = id, voiceName = name } } }));
        _ = _tree.File($"{voice}.pt", "model");
        if (kind != "xVAPitch")
        {
            _ = _tree.File($"{voice}.hg.pt", "vocoder");
        }
    }

    /// <summary>What it runs on.</summary>
    /// <param name="folder">The folder that keeps between runs.</param>
    public IWindowsHost Host(string folder) => new FakeHost(this, new ShellHost(folder));

    private sealed class FakeHost(FakeVoiceSynth synth, ShellHost shell) : IWindowsHost
    {
        public bool Installed => true;

        public string LocalAppData => shell.LocalAppData;

        public string Documents => shell.Documents;

        public bool OwnsPorts => synth.Several;

        public string PathOf(string path) => "Z:" + path;

        public void Prepare(ProgramWindows windows, HiddenDisplay? display = null, CancellationToken cancel = default)
        {
        }

        public void TellGame(string game, string folder, CancellationToken cancel = default)
        {
        }

        public ToolCommand Command(string program, IReadOnlyList<string> arguments, params IReadOnlyList<string> folders) => shell.Command(program, arguments, folders);

        public bool Taken(int port) => synth.PortTaken;

        public IWindowsServer Serve(ServerProgram server, CancellationToken cancel = default)
        {
            lock (synth)
            {
                synth.Started++;
            }
            return new FakeServer(synth);
        }
    }

    private sealed class FakeServer(FakeVoiceSynth synth) : IWindowsServer
    {
        private string? _loaded;
        private bool _ended;

        public string? Post(string path, string body)
        {
            using var read = JsonDocument.Parse(body);
            var asked = read.RootElement;
            if (_ended)
            {
                return null;
            }
            if (path == "/loadModel")
            {
                var model = asked.GetProperty("model").GetString()![2..];
                _loaded = Path.GetFileName(model);
                return File.Exists(model + ".pt") ? "loaded" : "ERR: no model";
            }
            synth.Before?.Invoke();
            var text = asked.GetProperty("sequence").GetString()!;
            if (text.Contains(Crash, StringComparison.Ordinal))
            {
                _ended = true;
                return null;
            }
            synth.Said.Enqueue((_loaded!, text, asked.GetProperty("pace").GetDouble()));
            if (text.Contains(Mute, StringComparison.Ordinal))
            {
                return "ERR: nothing";
            }
            File.WriteAllBytes(asked.GetProperty("outfile").GetString()![2..], synth.Makes(_loaded!, text));
            return "";
        }

        public void Dispose() => _ended = true;
    }
}
