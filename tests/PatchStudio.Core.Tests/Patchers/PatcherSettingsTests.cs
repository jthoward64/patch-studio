// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patchers;
using Shouldly;

namespace PatchStudio.Core.Tests.Patchers;

public sealed class PatcherSettingsTests
{
    [Fact]
    public void KeepsDisabledPatchersAndDefaultsToAllOn()
    {
        using var tree = new TempTree();
        var path = tree.Path("patchers.xml");

        PatcherSettings.Load(path).Disabled.ShouldBeEmpty();
        var settings = PatcherSettings.Load(path);
        settings.Disabled.Add("okt");
        settings.Save(path);
        PatcherSettings.Load(path).Disabled.ShouldBe(["okt"]);
        PatcherSettings.Load(tree.File("bad.xml", "<not xml")).Disabled.ShouldBeEmpty();
    }
}
