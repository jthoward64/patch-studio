// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Tests.Logging;
using Shouldly;

namespace PatchStudio.Core.Tests.Caching;

[Collection(GlobalLog.Name)]
public sealed class CacheFileTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("patchstudio-");

    private string File(string name) => Path.Combine(_root.FullName, "nested", name);

    public void Dispose() => _root.Delete(recursive: true);

    [Fact]
    public void APayloadIsReadBackForTheHeaderItWasWrittenFor()
    {
        var path = File("a.bin");
        CacheFile.Write(path, "v1", w => w.Write("kept"));

        CacheFile.Read(path, "v1", r => r.ReadString()).ShouldBe("kept");
        CacheFile.Read(path, "v2", r => r.ReadString()).ShouldBeNull();
        CacheFile.Read(File("absent.bin"), "v1", r => r.ReadString()).ShouldBeNull();
        Directory.GetFiles(Path.GetDirectoryName(path)!).ShouldBe([path]);
    }

    [Fact]
    public void APayloadIsMappedForTheHeaderItWasWrittenForAndADamagedOneIsNot()
    {
        var path = File("a.bin");
        CacheFile.Write(path, "v1", w =>
        {
            w.Write(7L);
            w.Write(42);
        });

        using (var mapped = CacheFile.Map(path, "v1").ShouldNotBeNull())
        {
            mapped.Length.ShouldBe(12);
            mapped.View.ReadInt64(0).ShouldBe(7);
            mapped.View.ReadInt32(8).ShouldBe(42);
        }
        CacheFile.Map(path, "v2").ShouldBeNull();
        var damaged = System.IO.File.ReadAllBytes(path);
        damaged[^1] ^= 1;
        System.IO.File.WriteAllBytes(path, damaged);
        CacheFile.Map(path, "v1").ShouldBeNull();
    }

    [Fact]
    public void ATemporaryFileIsReadableWhileMappedAndGoneAfter()
    {
        var path = File("a.bin");
        CacheFile.Write(path, "v1", w => w.Write(7L));

        using (var mapped = CacheFile.Map(path, "v1", temporary: true).ShouldNotBeNull())
        {
            mapped.View.ReadInt64(0).ShouldBe(7);
        }
        System.IO.File.Exists(path).ShouldBeFalse();
    }

    [Fact]
    public void AFileWithAnyPayloadByteChangedOrCutShortIsNotRead()
    {
        var path = File("a.bin");
        CacheFile.Write(path, "v1", w => w.Write(new string('x', 100)));
        var whole = System.IO.File.ReadAllBytes(path);

        var flipped = (byte[])whole.Clone();
        flipped[^10] ^= 1;
        System.IO.File.WriteAllBytes(path, flipped);
        CacheFile.Read(path, "v1", r => r.ReadString()).ShouldBeNull();

        System.IO.File.WriteAllBytes(path, whole[..^10]);
        CacheFile.Read(path, "v1", r => r.ReadString()).ShouldBeNull();
    }

    [Fact]
    public void AFileWithItsHeaderButAPayloadLengthPastItsEndIsNotRead()
    {
        var path = File("a.bin");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var writer = new BinaryWriter(System.IO.File.Create(path)))
        {
            writer.Write("v1");
            writer.Write(new byte[32]);
            writer.Write(long.MaxValue);
            writer.Write(new byte[16]);
        }

        var (read, logged) = GlobalLog.Capture(() => CacheFile.Read(path, "v1", r => r.ReadString()));
        read.ShouldBeNull();
        logged.ShouldBeEmpty();
    }

    [Fact]
    public void AWriteThatFailsLeavesTheOldFileAndNoOther()
    {
        var path = File("a.bin");
        CacheFile.Write(path, "v1", w => w.Write("old"));

        CacheFile.Write(path, "v1", _ => throw new IOException("disk full"));
        CacheFile.Read(path, "v1", r => r.ReadString()).ShouldBe("old");

        Directory.CreateDirectory(path + ".dir");
        CacheFile.Write(path + ".dir", "v1", w => w.Write("new"));
        Directory.GetFiles(Path.GetDirectoryName(path)!).ShouldBe([path]);
    }
}
