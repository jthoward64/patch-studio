// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using System.Globalization;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Tests.Support;

/// <summary>An MO2 instance over a Fallout 4 game, with the plugin <c>Talk.esp</c> whose one record says many lines, and voice files that tell a
/// <see cref="FakeLipGenerator"/> the lip data to make.</summary>
public sealed class SpokenModlist : IDisposable
{
    /// <summary>The folder of the plugin's voice files, in the data folder.</summary>
    public const string Folder = "sound/voice/talk.esp";

    /// <summary>The number of the line that has no words.</summary>
    public const int Wordless = 40;

    private const int Wma = 0x161;
    private const int Header = 44;

    private readonly List<string> _mods = ["Talk"];

    public SpokenModlist() => Program = FakeLipGenerator.Write(Tree);

    public TempTree Tree { get; } = new();

    /// <summary>The script in the place of LipGenerator.</summary>
    public string Program { get; }

    /// <summary>Lip data moving the mouth for one sound.</summary>
    public static byte[] Lip(int sound) => LipBytes.Of(43, new Dictionary<int, float> { [sound] = 0.5f });

    /// <summary>A sound file that <see cref="Lip"/> comes of; null for one nothing comes of.</summary>
    public static byte[] Sound(int? sound)
    {
        var content = sound is { } made ? Lip(made) : [];
        var file = new byte[Header + content.Length];
        "RIFF"u8.CopyTo(file);
        "XWMAfmt "u8.CopyTo(file.AsSpan(8));
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(20), Wma);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(24), 44100);
        content.CopyTo(file.AsSpan(Header));
        return file;
    }

    /// <summary>A voice file of one of the plugin's lines, without lip data.</summary>
    /// <param name="mod">The mod it is in; null for the game's own folder.</param>
    /// <param name="voice">The voice type.</param>
    /// <param name="line">The line, from 1.</param>
    /// <param name="sound">As <see cref="Sound"/> takes it.</param>
    /// <param name="extension">Its kind.</param>
    public void Voice(string? mod, string voice, int line, int? sound, string extension)
    {
        if (mod is not null && !_mods.Contains(mod))
        {
            _mods.Add(mod);
        }
        var file = string.Create(CultureInfo.InvariantCulture, $"{Folder}/{voice}/00000900_{line}{extension}");
        _ = Tree.File($"{(mod is null ? "game/Data" : $"MO2/mods/{mod}")}/{file}", extension == ".fuz" ? Fuz([], Sound(sound)) : Sound(sound));
    }

    /// <summary>A file the game itself has for a voice type.</summary>
    /// <param name="voice">The voice type.</param>
    /// <param name="flags">What the header of its lip data says it holds; null for none.</param>
    /// <param name="line">Tells it from the voice type's others.</param>
    public void Own(string voice, int? flags, int line = 1)
    {
        byte[] lip = [];
        if (flags is { } holds)
        {
            lip = new byte[12];
            lip[0] = 1;
            BinaryPrimitives.WriteInt32LittleEndian(lip.AsSpan(8), holds);
        }
        _ = Tree.File(string.Create(CultureInfo.InvariantCulture, $"game/Data/sound/voice/fallout4.esm/{voice}/00000800_{line}.fuz"), Fuz(lip, Sound(1)));
    }

    public Modlist Write()
    {
        var ini = TestMo2.Instance(Tree, string.Concat(Enumerable.Reverse(_mods).Select(m => $"+{m}\n")), game: "Fallout 4");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(Tree.Path("game/Data/Fallout4.esm"));
        var talk = new Fallout4Mod(ModKey.FromFileName("Talk.esp"), Fallout4Release.Fallout4);
        var quest = talk.Quests.AddNew("Talk");
        var topic = new DialogTopic(talk);
        topic.Quest.SetTo(quest);
        quest.DialogTopics.Add(topic);
        var said = new DialogResponses(new FormKey(talk.ModKey, 0x900), Fallout4Release.Fallout4);
        said.Responses.AddRange(Enumerable.Range(1, Wordless).Select(n => new DialogResponse
        {
            ResponseNumber = (byte)n,
            Text = n == Wordless ? "<Alias=Player>..." : string.Create(CultureInfo.InvariantCulture, $"Line {n}<Token.Name=Weapon>"),
        }));
        topic.Responses.Add(said);
        _ = Tree.Dir("MO2/mods/Talk");
        talk.WriteToBinary(Tree.Path("MO2/mods/Talk/Talk.esp"));
        _ = Tree.File("MO2/profiles/P/plugins.txt", "*Talk.esp\n");
        return Modlist.Discovered(new Mo2Profile(ini, "P"));
    }

    public void Dispose() => Tree.Dispose();

    private static byte[] Fuz(byte[] lip, byte[] audio)
    {
        var start = new byte[12];
        "FUZE"u8.CopyTo(start);
        start[4] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(start.AsSpan(8), lip.Length);
        return [.. start, .. lip, .. audio];
    }
}
