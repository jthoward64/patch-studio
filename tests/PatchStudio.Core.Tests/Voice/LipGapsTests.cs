// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Core.Voice;
using Shouldly;

namespace PatchStudio.Core.Tests.Voice;

public sealed class LipGapsTests : IDisposable
{
    private const string Folder = "Sound/Voice/Fallout4.esm";

    private static readonly ModKey Game = ModKey.FromFileName("Fallout4.esm");
    private static readonly byte[] Silent = FuzFile.Join([], "RIFF"u8);
    private static readonly byte[] Moving = FuzFile.Join([1, 2, 3], "RIFF"u8);

    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void AFileOfALineIsCountedOnlyWhenNeitherItNorOneBesideItHasLipData()
    {
        Write("Nick/00000900_1.xwm", []);
        Write("Piper/00000900_1.xwm", []);
        Write("Piper/00000900_1.lip", [1]);
        Write("Nick/00000900_2.fuz", Silent);
        Write("Piper/00000900_2.fuz", Moving);
        Write("Nick/00000900_3.wav", []);
        Write("Nick/00000900_3.fuz", Moving);
        Write("Nick/0000F00D_1.wav", []);
        Write("Nick/00000900_4.fuz", [.. "FUZE"u8]);

        Read("One", "Two", "Three", "Four").ShouldBe(["nick One", "nick Two"], StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void FilesInAnArchiveAreReadThereAndALooseOneInTheirPlaceCounts()
    {
        TestBa2.Write(Path.Combine(_tree.Dir("game/Data"), "Fallout4 - Voices.ba2"),
        [
            ($"{Folder}/Nick/00000900_1.fuz", Silent), ($"*{Folder}/Nick/00000900_2.fuz", Silent), ($"{Folder}/Nick/00000900_3.fuz", Moving),
            ($"*{Folder}/Nick/00000900_4.fuz", Moving), ($"{Folder}/Nick/00000900_5.fuz", Silent), ($"{Folder}/Nick/00000900_6.fuz", [1, 2]),
        ]);
        Write("Nick/00000900_5.fuz", Moving);

        Read("One", "Two", "Three", "Four", "Five", "Six").ShouldBe(["nick One", "nick Two"], StringComparer.OrdinalIgnoreCase);
    }

    private void Write(string path, byte[] contents) => _tree.File($"game/Data/{Folder}/{path}", contents);

    /// <summary>The voice type and text of each file without lip data, on a modlist with one record saying the lines; what Health is given has as many.</summary>
    private List<string> Read(params string[] lines)
    {
        var game = new Fallout4Mod(Game, Fallout4Release.Fallout4);
        var quest = game.Quests.AddNew("Talk");
        var topic = new DialogTopic(game);
        topic.Quest.SetTo(quest);
        quest.DialogTopics.Add(topic);
        var said = new DialogResponses(new FormKey(Game, 0x900), Fallout4Release.Fallout4);
        said.Responses.AddRange(lines.Select((text, i) => new DialogResponse { ResponseNumber = (byte)(i + 1), Text = text }));
        topic.Responses.Add(said);
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), Game.FileName));
        _tree.File("plugins.txt", "*Fallout4.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, _tree.Path("game"), _tree.Path("plugins.txt")));
        SpokenResponses spoken = new(
            said.FormKey, topic.FormKey, quest.FormKey, null, false, false, null, [], [.. lines.Select((text, i) => new SpokenLine(i + 1, $"00000900_{i + 1}", text))]);
        var gaps = LipGaps.Of(data, [spoken]);

        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var reading = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword"))).VoiceLines();
        reading.WithoutLip.ShouldBe(new Dictionary<ModKey, int> { [Game] = gaps.Count });
        return [.. gaps.Select(g => $"{g.VoiceType} {g.Text}")];
    }
}
