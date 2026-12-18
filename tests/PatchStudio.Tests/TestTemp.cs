// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

[assembly: AssemblyFixture(typeof(PatchStudio.Tests.TestTemp))]

namespace PatchStudio.Tests;

/// <summary>New folders under one root that is removed when the test run ends.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "xUnit makes it as the assembly fixture")]
internal sealed class TestTemp : IDisposable
{
    private static readonly Lazy<string> Root = new(() => Directory.CreateTempSubdirectory("patchstudio-tests-").FullName);

    /// <returns>A path for a new folder, not yet made, named after its kind.</returns>
    public static string Path(string kind) => System.IO.Path.Combine(Root.Value, kind + "-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Root.IsValueCreated)
        {
            Directory.Delete(Root.Value, recursive: true);
        }
    }
}
