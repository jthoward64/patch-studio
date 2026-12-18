// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Synthesis;
using PatchStudio.Synthesis.Settings;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>A patcher's assembly leaves memory once it is disposed, whatever was read from it.</summary>
public sealed class PatcherUnloadTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APatcherUnloadsOnceDisposed(bool readSettings)
    {
        using var tree = new TempTree();
        var built = PatcherBuild.Build(FixturePatchers.Folder("SynthesisFixture"), "SynthesisFixture.csproj", tree.Path("builds"), cancel: TestContext.Current.CancellationToken);

        var loaded = Loaded(built, readSettings);

        for (var i = 0; i < 20 && loaded.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        loaded.IsAlive.ShouldBeFalse();
    }

    // apart, so no local of it keeps the patcher
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Loaded(string built, bool readSettings)
    {
        using var patcher = new PreparedPatcher(new PatcherSource(null, "", "", null, ""), PatcherAssembly.Load(built), "1");
        if (readSettings)
        {
            SettingsTree.Write(SynthesisLayers.TreeOf(patcher, "{\"Factor\": 3}")!).ShouldContain("\"Factor\": 3");
        }
        return new WeakReference(patcher.Assembly.RunPatch.Module.Assembly);
    }
}
