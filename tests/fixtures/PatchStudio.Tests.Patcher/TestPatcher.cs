// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Tests.Patcher;

[ExcludeFromCodeCoverage]
public sealed class TestPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("test", "Test", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist) => new Session();

    private sealed class Session : IPatcherSession
    {
        public IReadOnlyList<ITrait> Traits { get; } = [new Tag()];
    }

    private sealed class Tag : ITrait
    {
        public TraitInfo Info { get; } = new("tag", "Tag");

        public bool AppliesTo(IRecordContext record) => true;

        public IEnumerable<Edit> Expand(IRecordContext record) => [new AddNameTag(record.FormKey, NameTagPosition.Suffix, "[Test]")];
    }
}
