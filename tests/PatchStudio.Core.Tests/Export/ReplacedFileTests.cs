// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Export;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class ReplacedFileTests
{
    [Fact]
    public void ACopyThatFailsPartWayLeavesTheOldFileWholeAndNoTemporaryOne()
    {
        using var tree = new TempTree();
        var target = tree.File("out/Out.esp", "the last good copy");

        using var failing = new FailingPartWay(Encoding.UTF8.GetBytes("half of the new copy"));
        Should.Throw<IOException>(() => ReplacedFile.Write(target, failing.CopyTo));

        File.ReadAllText(target).ShouldBe("the last good copy");
        Directory.GetFileSystemEntries(tree.Path("out")).Select(Path.GetFileName).ShouldBe(["Out.esp"]);
    }

    [Fact]
    public void AWholeCopyReplacesTheFileAndLeavesNoTemporaryOne()
    {
        using var tree = new TempTree();
        var target = tree.File("out/Out.esp", "old");

        using (var source = new MemoryStream(Encoding.UTF8.GetBytes("new")))
        {
            ReplacedFile.Write(target, source.CopyTo);
        }

        File.ReadAllText(target).ShouldBe("new");
        Directory.GetFileSystemEntries(tree.Path("out")).Select(Path.GetFileName).ShouldBe(["Out.esp"]);
    }

    // gives its bytes once, then fails as a full disk would
    private sealed class FailingPartWay(byte[] first) : MemoryStream(first)
    {
        private bool _given;

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            if (_given)
            {
                throw new IOException("No space left on device");
            }
            _given = true;
            return base.Read(buffer);
        }
    }
}
