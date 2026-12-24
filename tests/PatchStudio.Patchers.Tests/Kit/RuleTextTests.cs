// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using Mutagen.Bethesda;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class RuleTextTests
{
    [Fact]
    public void AFileIsReadAsUtf8() => Read(Encoding.UTF8.GetBytes("fullName=~Épée Меч~")).ShouldBe("fullName=~Épée Меч~");

    [Fact]
    public void AFileThatIsNotUtf8IsReadByteByByte() => Read(Encoding.Latin1.GetBytes("fullName=~Épée~")).ShouldBe("fullName=~Épée~");

    [Fact]
    public void AByteOrderMarkIsLeftForTheFrameworkEitherWay()
    {
        Read([0xEF, 0xBB, 0xBF, (byte)'a']).ShouldBe($"{RuleText.Bom}a");
        Read([0xEF, 0xBB, 0xBF, 0xC9]).ShouldBe($"{RuleText.Bom}É");
    }

    private static string Read(byte[] bytes)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE);
        modlist.Binary["A.ini"] = bytes;
        return RuleText.Read(modlist, "A.ini");
    }
}
