// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup;

public sealed class ModMetadataTests
{
    [Fact]
    public void UrlPrefersCustomThenNexus()
    {
        new ModMetadata("A") { CustomUrl = new Uri("https://example.org/a"), NexusId = 1 }
            .Url("skyrimspecialedition").ShouldBe(new Uri("https://example.org/a"));
        new ModMetadata("B") { NexusId = 46311 }
            .Url("skyrimspecialedition").ShouldBe(new Uri("https://www.nexusmods.com/skyrimspecialedition/mods/46311"));
        new ModMetadata("C").Url("fallout4").ShouldBeNull();
    }
}
