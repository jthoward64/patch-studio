// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Voice;
using PatchStudio.LipSync;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.LipSync;

/// <summary>The Creation Kit's LipGenerator, given lines of the game's own, against the lip data the game has for them.</summary>
public sealed class RealLipGeneratorTests : IDisposable
{
    private const int Lines = 16;

    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Theory]
    [InlineData("NPCFPiper", LipLayout.Sounds)]
    [InlineData("RobotAssaultron", LipLayout.Shapes)]
    internal void ItsMouthsMoveAsTheGamesOwnDoAndForPeopleAtTheSameTime(string voice, LipLayout layout)
    {
        var program = Environment.GetEnvironmentVariable("LIP_GENERATOR");
        Assert.SkipWhen(program is null, "LIP_GENERATOR names Fallout 4's Tools/LipGen/LipGenerator/LipGenerator.exe, in a game folder with its Data.");
        var game = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(program)!, "..", "..", ".."));
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, game, _tree.File("plugins.txt", "*Fallout4.esm\n")));
        using var kept = ToolCache.Hold(_tree.Path("cache"), WindowsHosts.For).ShouldNotBeNull();
        var gaps = Said(data, voice).Take(Lines).ToList();
        gaps.Count.ShouldBe(Lines);

        var made = new LipRun(data, new LipProgram(program), kept).Make([.. gaps.Select(g => new LipLine(g, layout))], _tree.Dir("out"), cancel: TestContext.Current.CancellationToken).Select(m => m.Path).ToList();

        made.ShouldNotContain((string?)null);
        var matches = gaps.Zip(made.OfType<string>(), (g, m) => (Text: $"{g.File.Path} {g.Text}", Best: Enumerable.Range(-4, 9).Select(s => (Shift: s, Match: Match(Own(data, g), Made(m), s))).MaxBy(s => s.Match))).ToList();
        foreach (var (text, (shift, match)) in matches)
        {
            TestContext.Current.TestOutputHelper?.WriteLine($"{match:f3} at {shift}: {text}");
        }
        matches.Select(m => m.Best.Match).Order().ElementAt(Lines / 2).ShouldBeGreaterThan(0.9);
        // the game's own robots move their mouths some frames after their sound, each voice as many as it likes
        matches.Count(m => m.Best.Shift == 0 || layout == LipLayout.Shapes).ShouldBeGreaterThanOrEqualTo(Lines - 3);
    }

    // lines with files whose lip data moves the mouth, in the order the game has them
    private static IEnumerable<LipGap> Said(GameData data, string voice)
    {
        using var mod = new PluginReader(data).Open(data.LoadOrder.Active.First(p => p.ModKey.FileName == "Fallout4.esm").ModKey);
        using var speech = KnownGames.For(GameRelease.Fallout4).VoiceLines.Read([mod]);
        List<SpokenResponses> spoken = [.. speech.Responses.OrderBy(r => r.Key.ID)];
        foreach (var (plugin, line) in spoken.SelectMany(r => r.Lines, (r, l) => (r.Key.ModKey, l)).Where(l => l.l.Text.Length is > 12 and < 90))
        {
            if (data.TryGet($"{VoiceScan.Folder}/{plugin.FileName}/{voice}/{line.FileName}.fuz", out var file)
                && new LipGap(plugin, voice, file, line.Text) is var gap && Untrusted.Holds((d, g) => Own(d, g).Frames.Count > 0, data, gap))
            {
                yield return gap;
            }
        }
    }

    private static (int Start, IReadOnlyList<float[]> Frames) Own(GameData data, LipGap gap)
    {
        using var file = data.OpenRead(gap.File);
        using var content = new MemoryStream();
        file.CopyTo(content);
        return LipOf(content.ToArray());
    }

    private (int Start, IReadOnlyList<float[]> Frames) Made(string path) => LipOf(File.ReadAllBytes(_tree.Path($"out/{path}")));

    private static (int Start, IReadOnlyList<float[]> Frames) LipOf(byte[] fuz) => LipFile.Read(fuz.AsSpan(FuzFile.HeaderSize, BitConverter.ToInt32(fuz, 8)));

    /// <summary>How alike the sounds but silence are, frame by frame, from 0 for not at all to 1.</summary>
    private static double Match((int Start, IReadOnlyList<float[]> Frames) one, (int Start, IReadOnlyList<float[]> Frames) other, int shift)
    {
        double both = 0, ones = 0, others = 0;
        for (var frame = Math.Min(one.Start, other.Start + shift); frame < Math.Max(one.Start + one.Frames.Count, other.Start + shift + other.Frames.Count); frame++)
        {
            var (a, b) = (one.Frames.ElementAtOrDefault(frame - one.Start), other.Frames.ElementAtOrDefault(frame - other.Start - shift));
            for (var sound = 0; sound < one.Frames[0].Length; sound++)
            {
                if (one.Frames[0].Length != SpeechSounds.Names.Count || !SpeechSounds.IsSilence(sound))
                {
                    var (x, y) = ((double)(a?[sound] ?? 0), (double)(b?[sound] ?? 0));
                    (both, ones, others) = (both + (x * y), ones + (x * x), others + (y * y));
                }
            }
        }
        return ones * others == 0 ? 0 : both / Math.Sqrt(ones * others);
    }
}
