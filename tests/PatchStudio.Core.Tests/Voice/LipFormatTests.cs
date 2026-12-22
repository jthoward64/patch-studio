// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using PatchStudio.Core.Voice;
using Shouldly;

namespace PatchStudio.Core.Tests.Voice;

public sealed class LipFormatTests
{
    private const int M = 24;
    private const int Silence = 40;
    private const int Blink = 43;

    private static readonly byte[] Lip = LipBytes.Of(43, new Dictionary<int, float>(), new Dictionary<int, float> { [M] = 0.5f });

    [Fact]
    public void AddingLipDataKeepsTheAudioAsItWas()
    {
        byte[] audio = [.. "RIFF"u8, 0, 0, 7, 0];
        var silent = FuzFile.Join([], audio);
        FuzFile.HasLip(silent).ShouldBeFalse();

        var spoken = FuzFile.Join(Lip, FuzFile.Audio(silent).Span);

        FuzFile.HasLip(spoken).ShouldBeTrue();
        FuzFile.Audio(spoken).ToArray().ShouldBe(audio);
        spoken.AsSpan(12, Lip.Length).ToArray().ShouldBe(Lip);
    }

    [Fact]
    public void AFileThatIsNoWholeFuzIsRefused()
    {
        var whole = FuzFile.Join(Lip, [1]);
        byte[][] damaged = [[], [.. "FUZE"u8], [.. "RIFF"u8, .. whole[4..]], whole[..^1], [.. whole[..4], 2, .. whole[5..]]];
        foreach (var file in damaged)
        {
            _ = Should.Throw<InvalidDataException>(() => FuzFile.Audio(file));
        }
    }

    [Fact]
    public void LipDataSpeaksOnlyWhenASoundOtherThanSilenceShapesTheMouth()
    {
        LipFile.Speaks(Lip).ShouldBeTrue();
        LipFile.Speaks(LipBytes.Of(43, new Dictionary<int, float>())).ShouldBeFalse();
        LipFile.Speaks(LipBytes.Of(43, new Dictionary<int, float> { [Silence] = 1, [Silence + 1] = 1, [Blink] = 1 })).ShouldBeFalse();
    }

    [Fact]
    public void LipDataLongerThanOneRunOfZerosIsReadWhole() =>
        LipFile.Speaks(LipBytes.Of(43, [.. Enumerable.Repeat(new Dictionary<int, float>(), 600), new Dictionary<int, float> { [0] = 1 }])).ShouldBeTrue();

    [Fact]
    public void LipDataOfAnotherGameOrCutShortIsRefused()
    {
        byte[][] damaged = [[], Lip[..^1], Lip[..^4], [2, .. Lip[1..]], LipBytes.Of(16, new Dictionary<int, float> { [0] = 1 })];
        foreach (var file in damaged)
        {
            _ = Should.Throw<InvalidDataException>(() => LipFile.Speaks(file));
        }
    }

    [Fact]
    public void TheMapGivesEverySoundItsOwnColumn()
    {
        var map = SpeechSounds.Map();
        BinaryPrimitives.ReadInt32LittleEndian(map).ShouldBe(43);
        var at = 4;
        for (var sound = 0; sound < 43; sound++)
        {
            var end = Array.IndexOf(map, (byte)0, at);
            System.Text.Encoding.ASCII.GetString(map, at, end - at).ShouldBe(SpeechSounds.Names[sound].ToUpperInvariant());
            at = end + 1;
            Enumerable.Range(0, 43).Select(c => BinaryPrimitives.ReadSingleLittleEndian(map.AsSpan(at + (c * 4))))
                .ShouldBe(Enumerable.Range(0, 43).Select(c => c == sound ? 1f : 0f));
            at += 43 * 4;
        }
        at.ShouldBe(map.Length);
    }
}
