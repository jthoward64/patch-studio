// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class IniValuesTests
{
    [Theory]
    [InlineData("1 ; on", 1)]
    [InlineData("2x", 2)]
    [InlineData("  +7", 7)]
    [InlineData("-1", -1)]
    [InlineData("0x1F", 31)]
    [InlineData("0X1F", 0)]
    [InlineData("0b101", 5)]
    [InlineData("0o17", 15)]
    [InlineData("'3'", 3)]
    [InlineData("\"4\"", 4)]
    [InlineData("\"5", 0)]
    [InlineData("on", 0)]
    [InlineData("4294967297", 1)]
    [InlineData("000000000000000000000000000001", 0)]
    public void ReadsAnIntegerAsGetPrivateProfileIntDoes(string value, int expected) =>
        Ini($"[Patcher]\niKey={value}\n").GetInt("Patcher", "iKey", 9).ShouldBe(expected);

    [Theory]
    [InlineData("[Patcher]\niKey=\n")]
    [InlineData("[Patcher]\niKey=''\n")]
    [InlineData("[Patcher]\niOther=1\n")]
    [InlineData("[Other]\niKey=1\n")]
    public void AMissingOrEmptyValueReadsAsTheFallback(string text) => Ini(text).GetInt("Patcher", "iKey", 9).ShouldBe(9);

    private static IniValues Ini(string text)
    {
        using var reader = new StringReader(text);
        return IniValues.Read(reader);
    }
}
