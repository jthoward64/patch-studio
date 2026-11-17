// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patchers;
using Shouldly;

namespace PatchStudio.Patchers.Tests;

/// <summary>The built patchers, loaded as the app loads them.</summary>
internal static class Patchers
{
    private static readonly Lazy<PatcherLoadResult> Loaded = new(() => PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")));

    public static IPatcher Get(string id)
    {
        Loaded.Value.Failed.ShouldBeEmpty();
        return Loaded.Value.Loaded.Select(p => p.Patcher).Single(p => p.Manifest.Id == id);
    }

    public static IPatcherSession Open(string id, IModlistContext modlist) => Get(id).Open(modlist).ShouldNotBeNull();
}
