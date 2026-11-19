// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging.Abstractions;
using System.Runtime.Loader;
using PatchStudio.Contract;
using PatchStudio.Core.Patchers;
using Shouldly;

namespace PatchStudio.Core.Tests.Patchers;

public sealed class PatcherLoaderTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "patchers");

    [Fact]
    public void LoadsFixtureInItsOwnContext()
    {
        var result = PatcherLoader.LoadAll(Root);

        result.Failed.ShouldBeEmpty();
        var patcher = result.Loaded.ShouldHaveSingleItem().Patcher;
        patcher.Manifest.Id.ShouldBe("test");
        AssemblyLoadContext.GetLoadContext(patcher.GetType().Assembly).ShouldNotBe(AssemblyLoadContext.Default);
        patcher.Manifest.Name.ShouldBe("Test");
        patcher.Open(null!, NullLogger.Instance).Session.ShouldNotBeNull().Traits.ShouldHaveSingleItem().Info.Name.ShouldBe("tag");
    }

    [Fact]
    public void SharesContractWithHost()
    {
        var patcher = PatcherLoader.LoadAll(Root).Loaded.ShouldHaveSingleItem().Patcher;

        patcher.GetType().GetInterfaces().ShouldContain(typeof(IPatcher));
        File.Exists(Path.Combine(Root, "PatchStudio.Tests.Patcher", "PatchStudio.Contract.dll")).ShouldBeFalse();
        File.Exists(Path.Combine(Root, "PatchStudio.Tests.Patcher", "Mutagen.Bethesda.Core.dll")).ShouldBeFalse();
    }

    [Fact]
    public void MissingRootLoadsNothing()
    {
        var result = PatcherLoader.LoadAll(Path.Combine(Root, "does-not-exist"));

        result.Loaded.ShouldBeEmpty();
        result.Failed.ShouldBeEmpty();
    }

    [Fact]
    public void FolderWithoutMatchingAssemblyFails()
    {
        var root = Directory.CreateTempSubdirectory("patchstudio-");
        try
        {
            root.CreateSubdirectory("Empty");

            var failure = PatcherLoader.LoadAll(root.FullName).Failed.ShouldHaveSingleItem();
            failure.Error.ShouldBe(new PatcherAssemblyMissing(Path.Combine(root.FullName, "Empty", "Empty.dll")));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
