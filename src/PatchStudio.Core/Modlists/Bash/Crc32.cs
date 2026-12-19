// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Bash;

/// <summary>CRC-32 (IEEE 802.3), as LOOT's <c>checksum</c> condition reads a file.</summary>
internal static class Crc32
{
    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(n =>
    {
        var c = (uint)n;
        for (var k = 0; k < 8; k++)
        {
            c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        }
        return c;
    })];

    public static uint Of(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var crc = uint.MaxValue;
        Span<byte> buffer = stackalloc byte[81920];
        for (int read; (read = stream.Read(buffer)) > 0;)
        {
            foreach (var b in buffer[..read])
            {
                crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
            }
        }
        return ~crc;
    }
}
