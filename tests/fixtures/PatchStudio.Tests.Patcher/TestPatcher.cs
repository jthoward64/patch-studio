// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Tests.Patcher;

public sealed class TestPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("test", new Version(1, 0), HostContract.Version);
}
