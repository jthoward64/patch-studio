// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging.Abstractions;
using PatchStudio.Contract;
using PatchStudio.Core.Patchers;
using Shouldly;

namespace PatchStudio.Tests.Support;

/// <summary>The built patchers, loaded as the app loads them.</summary>
public static class BuiltPatchers
{
    private static readonly Lazy<PatcherLoadResult> Loaded = new(() => PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")));

    public static IReadOnlyList<IPatcher> All
    {
        get
        {
            Loaded.Value.Failed.ShouldBeEmpty();
            return [.. Loaded.Value.Loaded.Select(p => p.Patcher)];
        }
    }

    public static IPatcher Get(string id) => All.Single(p => p.Manifest.Id == id);

    public static IPatcherSession Open(string id, IModlistContext modlist) => Get(id).Open(modlist, NullLogger.Instance).Session.ShouldNotBeNull();
}
