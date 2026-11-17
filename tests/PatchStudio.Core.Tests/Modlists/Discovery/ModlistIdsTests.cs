// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Discovery;

public sealed class ModlistIdsTests
{
    [Fact]
    public void IdsAreStableNameBasedUuids()
    {
        var id = ModlistIds.For(new Mo2Profile("/mo2/ModOrganizer.ini", "P"));

        ModlistIds.For(new Mo2Profile("/mo2/ModOrganizer.ini", "P")).ShouldBe(id);
        ModlistIds.For(new Mo2Profile("/mo2/ModOrganizer.ini", "Q")).ShouldNotBe(id);
        ModlistIds.For(new AmethystProfile("/mo2/ModOrganizer.ini", "P")).ShouldNotBe(id);
        id.Version.ShouldBe(8);
        id.Variant.ShouldBe(0b1000);
    }
}
