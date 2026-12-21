// SPDX-FileCopyrightText: 2024-2026 wxMichael
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-2.0-or-later
// Ported from https://github.com/wxMichael/CollectiveModdingToolkit 78236f61f539fa89f25f3958675c3fdc712c7ddf: CollectiveModdingToolkit/Models/F4SEScripts.cs

namespace PatchStudio.Patchers.Health;

/// <summary>The scripts F4SE installs over the game's, each by its CRC-32 for each game version known.</summary>
internal static class ExtenderScripts
{
    private static readonly List<Version> Games = [new(1, 10, 163), new(1, 10, 984), new(1, 11, 240)];

    private static readonly Dictionary<string, uint[]> Checksums = new(StringComparer.OrdinalIgnoreCase)
    {
        ["actor.pex"] = [0xC250936E, 0xAE6222BE, 0x72388175],
        ["actorbase.pex"] = [0x0681E1F5, 0xFB9BCDAB, 0x8206385D],
        ["armor.pex"] = [0xC145D146, 0x3F9E535A, 0x06FC8AB2],
        ["armoraddon.pex"] = [0xB0D1B057, 0x4F62262C, 0x8453CB43],
        ["cell.pex"] = [0x0CB47BBE, 0x29F5583B, 0x043B5F5A],
        ["component.pex"] = [0xEE3B04A6, 0xCF50DEA9, 0x6A1A2D87],
        ["constructibleobject.pex"] = [0x9CDD93BE, 0x55489CE6, 0x3C9B9628],
        ["defaultobject.pex"] = [0x9DF10D4B, 0xD173AE18, 0xAD23389A],
        ["encounterzone.pex"] = [0x4EC6CE1F, 0xA70D8729, 0x6C1C70D5],
        ["equipslot.pex"] = [0x3ECC3CA5, 0x73A59F70, 0x33DEE9AF],
        ["f4se.pex"] = [0x6EEEE7D9, 0x13E2A430, 0xC3FC9A6E],
        ["favoritesmanager.pex"] = [0xAC1694B2, 0x4933B1C6, 0x0D6CA970],
        ["form.pex"] = [0x57919410, 0x06E8A822, 0xFF43CA3E],
        ["game.pex"] = [0x2B0602CC, 0xBCF2E430, 0x8876EE5C],
        ["headpart.pex"] = [0x8DC03678, 0xF6E4A814, 0x8F5714E9],
        ["input.pex"] = [0x92399489, 0xD5FC1734, 0xBA2FF626],
        ["instancedata.pex"] = [0x73F0FBBC, 0xC1F7FA69, 0x5AB4C774],
        ["location.pex"] = [0xD35726C4, 0xF2E89378, 0x427B459D],
        ["math.pex"] = [0x8D97F9D2, 0x35F956BD, 0x05DEB0F0],
        ["matswap.pex"] = [0x49F6C1D2, 0xCC2D9B50, 0xB6E8FA13],
        ["miscobject.pex"] = [0xA6DE1C41, 0xC4EA2902, 0xC672A908],
        ["objectmod.pex"] = [0x9161CD93, 0x97601F72, 0xD58CA42E],
        ["objectreference.pex"] = [0xAD399939, 0x64FC714E, 0x4F79982B],
        ["perk.pex"] = [0xF7D88CCC, 0xD596624D, 0x432D9EB4],
        ["scriptobject.pex"] = [0xE3AF8EC9, 0x68F24E0F, 0x41228361],
        ["ui.pex"] = [0x00286C67, 0x749CC3DA, 0xBBF99EC3],
        ["utility.pex"] = [0x5FDFAB76, 0x9B902650, 0x4FA68A14],
        ["watertype.pex"] = [0x6543E221, 0x946E310A, 0x11400876],
        ["weapon.pex"] = [0xE1E3A63C, 0xBCA3FD37, 0x996B1034],
    };

    public static IEnumerable<string> Names => Checksums.Keys;

    /// <returns>The game version a script was made for, null for one not F4SE's.</returns>
    public static Version? MadeFor(string name, uint checksum) => Array.IndexOf(Checksums[name], checksum) is >= 0 and var at ? Games[at] : null;

    /// <summary>Whether F4SE's scripts for a game version are known.</summary>
    public static bool Knows(Version game) => Games.Contains(new Version(game.Major, game.Minor, game.Build));
}
