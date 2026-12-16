// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Tests.Logging;
using Shouldly;

namespace PatchStudio.Core.Tests.Caching;

[Collection(GlobalLog.Name)]
public sealed class RecordTypesCacheTests : IDisposable
{
    private static readonly FormKey Cuirass = FormKey.Factory("000801:Base.esm");

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("patchstudio-");

    public void Dispose() => _root.Delete(recursive: true);

    [Fact]
    public void KeepingFromManyThreadsAtOnceKeepsEveryType()
    {
        var path = Path.Combine(_root.FullName, "record-types.bin");
        var cache = new RecordTypesCache(path);

        Parallel.For(0, 64, i => cache.Keep(new Dictionary<FormKey, string> { [new FormKey(Cuirass.ModKey, (uint)(0x800 + i))] = "Armor" }));

        new RecordTypesCache(path).Read().Count.ShouldBe(64);
    }
}
