// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Voice;
using PatchStudio.LipSync;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.LipSync;

public sealed class LipRunTests : IDisposable
{
    private const string Folder = "sound/voice/fallout4.esm/nick";
    private const int Wma = 0x161;
    private const int Pcm = 1;

    private static readonly ModKey Game = ModKey.FromFileName("Fallout4.esm");

    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void AFuzIsMadeAgainWithItsAudioAsItWasAndAnyOtherFileGetsALipBesideIt()
    {
        var (first, second) = (Lip(3), Lip(7));
        var audio = Sound(Wma, 44100, first);
        Voice("a.fuz", FuzFile.Join([], audio));
        Voice("b.xwm", Sound(Wma, 44100, second));
        Voice("c.wav", Sound(Pcm, 44100, first));

        var (made, failed) = Make(("a.fuz", "One"), ("b.xwm", "Two"), ("c.wav", "Three"));

        failed.ShouldBeEmpty();
        made.ShouldBe([$"{Folder}/a.fuz", $"{Folder}/b.lip", $"{Folder}/c.lip"]);
        Output("a.fuz").ShouldBe(FuzFile.Join(first, audio));
        Output("b.lip").ShouldBe(second);
        Output("c.lip").ShouldBe(first);
        File.ReadAllBytes(_tree.Path("seen/map")).ShouldBe(SpeechSounds.Map());
        _tree.Lines("seen/texts").Order().ShouldBe(["One", "Three", "Two"]);
    }

    [Theory]
    [InlineData(Wma, 44100, 4096)]
    [InlineData(Wma, 32000, 4096)]
    [InlineData(Wma, 22050, 2048)]
    [InlineData(Wma, 16000, 1024)]
    [InlineData(Pcm, 44100, 0)]
    public void WhatTheDecoderPutsBeforeAWmaSoundIsTakenOff(int format, int rate, int samples)
    {
        Voice("a.xwm", Sound(format, rate, Lip(3)));

        _ = Make(("a.xwm", "One"));

        _tree.Lines("seen/filters").ShouldBe([$"atrim=start_sample={samples}"]);
    }

    [Fact]
    public void ManyAtOnceEachGetTheirOwnLipData()
    {
        var files = Enumerable.Range(0, 40).Select(i => (Name: $"{i:d2}.xwm", Lip: Lip(i % 40, (i + 1) / 41f))).ToList();
        files.ForEach(f => Voice(f.Name, Sound(Wma, 44100, f.Lip)));
        var told = new Told();

        var (made, _) = Make(told, [.. files.Select(f => (f.Name, f.Name))]);

        made.Count.ShouldBe(40);
        files.ShouldAllBe(f => Output(Path.ChangeExtension(f.Name, ".lip")).SequenceEqual(f.Lip));
        told.Last.ShouldBe(40);
    }

    [Fact]
    public void AFileThatIsDamagedGivesNothingOrLeavesTheMouthStillIsToldAndNotWritten()
    {
        Voice("good.xwm", Sound(Wma, 44100, Lip(3)));
        Voice("damaged.fuz", [1, 2, 3]);
        Voice("nothing.xwm", Sound(Wma, 44100, []));
        Voice("still.xwm", Sound(Wma, 44100, LipBytes.Of(43, new Dictionary<int, float> { [40] = 1 })));
        Voice("cut.xwm", Sound(Wma, 44100, Lip(3)[..^2]));

        var (made, failed) = Make(("good.xwm", "a"), ("damaged.fuz", "b"), ("nothing.xwm", "c"), ("still.xwm", "d"), ("cut.xwm", "e"));

        made.ShouldBe([$"{Folder}/good.lip"]);
        failed.ShouldBe([$"{Folder}/damaged.fuz", $"{Folder}/nothing.xwm", $"{Folder}/still.xwm", $"{Folder}/cut.xwm"]);
        Directory.EnumerateFiles(_tree.Path("out"), "*", SearchOption.AllDirectories).Count().ShouldBe(1);
    }

    [Fact]
    public void ALineWhoseProgramFailsIsMadeAgain()
    {
        Voice("a.xwm", Sound(Wma, 44100, Lip(3)));
        Voice("b.xwm", Sound(Wma, 44100, Lip(5)));
        _tree.File("seen/crash");

        var (made, failed) = Make(("a.xwm", "One"), ("b.xwm", "Two"));

        (made.Count, failed.Count).ShouldBe((2, 0));
        Output("a.lip").ShouldBe(Lip(3));
        Output("b.lip").ShouldBe(Lip(5));
        _tree.Lines("seen/texts").Length.ShouldBe(3);
    }

    [Fact]
    public void ARobotGetsTheShapesAloneMadeWithoutAMap()
    {
        Voice("a.xwm", Sound(Wma, 44100, LipBytes.Of(43, new Dictionary<int, float> { [4] = 0.5f, [50] = 1 }, new Dictionary<int, float> { [15] = 0.25f })));

        _ = Make(null, [("a.xwm", "One")], LipLayout.Shapes);

        var (start, frames) = LipFile.Read(Output("a.lip"));
        LipFile.LayoutOf(Output("a.lip")).ShouldBe(LipLayout.Shapes);
        start.ShouldBe(-8);
        frames.Select(f => string.Join(' ', f)).ShouldBe(["0 0 0 0 0.5 0 0 0 0 0 0 0 0 0 0 0", "0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0.25"]);
        File.Exists(_tree.Path("seen/map")).ShouldBeFalse();
    }

    private static byte[] Lip(int sound, float strength = 0.5f) => LipBytes.Of(43, new Dictionary<int, float> { [sound] = strength });

    /// <summary>A sound file with a header of 44 bytes.</summary>
    private static byte[] Sound(int format, int rate, byte[] content)
    {
        var file = new byte[44 + content.Length];
        "RIFF"u8.CopyTo(file);
        (format == Wma ? "XWMA"u8 : "WAVE"u8).CopyTo(file.AsSpan(8));
        "fmt "u8.CopyTo(file.AsSpan(12));
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(20), (ushort)format);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(22), 1);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(24), rate);
        "data"u8.CopyTo(file.AsSpan(36));
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(40), content.Length);
        content.CopyTo(file.AsSpan(44));
        return file;
    }

    private void Voice(string name, byte[] content) => _tree.File($"game/Data/{Folder}/{name}", content);

    private byte[] Output(string name) => File.ReadAllBytes(_tree.Path($"out/{Folder}/{name}"));

    private (IReadOnlyList<string> Made, IReadOnlyList<string> Failed) Make(params (string Name, string Text)[] lines) => Make(null, lines);

    private (IReadOnlyList<string> Made, IReadOnlyList<string> Failed) Make(IProgress<int>? told, (string Name, string Text)[] lines, LipLayout layout = LipLayout.Sounds)
    {
        _tree.File("plugins.txt");
        _ = _tree.Dir("seen");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, _tree.Path("game"), _tree.Path("plugins.txt")));
        using var kept = ToolCache.Hold(_tree.Path("cache"), f => new ShellHost(f)).ShouldNotBeNull();
        List<LipGap> gaps = [.. lines.Select(l => new LipGap(Game, "nick", data.TryGet($"{Folder}/{l.Name}", out var file) ? file : throw new FileNotFoundException(l.Name), l.Text))];
        var made = new LipRun(data, new LipProgram(FakeLipGenerator.Write(_tree)), kept).Make([.. gaps.Select(g => new LipLine(g, layout))], _tree.Dir("out"), told, TestContext.Current.CancellationToken);
        made.Count.ShouldBe(gaps.Count);
        return ([.. made.Select(m => m.Path).OfType<string>()], [.. gaps.Zip(made).Where(m => m.Second.Path is null).Select(m => m.First.File.Path)]);
    }

    private sealed class Told : IProgress<int>
    {
        private int _last;

        public int Last => _last;

        public void Report(int value)
        {
            int seen;
            while (value > (seen = _last) && Interlocked.CompareExchange(ref _last, value, seen) != seen)
            {
            }
        }
    }
}
