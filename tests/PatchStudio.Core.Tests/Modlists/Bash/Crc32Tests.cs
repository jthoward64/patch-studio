// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Modlists.Bash;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Bash;

public sealed class Crc32Tests
{
    [Theory]
    [InlineData("", 0x00000000u)]
    [InlineData("123456789", 0xCBF43926u)]
    [InlineData("The quick brown fox jumps over the lazy dog", 0x414FA339u)]
    public void ReadsTheStandardCheckValues(string text, uint crc)
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(text));
        Crc32.Of(stream).ShouldBe(crc);
    }
}
