// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Discovery;

public sealed class ModlistCatalogTests
{
    [Fact]
    public void StoredModlistsOverrideDiscoveredOnes()
    {
        var main = Modlist.Discovered("Main", new AmethystProfile("/staging", "Main"));
        var other = Modlist.Discovered("Other", new AmethystProfile("/staging", "Other"));
        var renamed = main with { Name = "Renamed", ExcludedMods = ["x"] };
        var own = new Modlist(Guid.NewGuid(), "Own", new Mo2Profile("/portable/ModOrganizer.ini", "P"), []);
        var gone = Modlist.Discovered("Gone", new AmethystProfile("/staging", "Gone"));

        var entries = ModlistCatalog.Merge([own, renamed, gone], [main, other]);

        entries.Select(e => (e.Modlist.Name, e.Discovered)).ShouldBe(
            [("Own", false), ("Renamed", true), ("Gone", false), ("Other", true)]);
    }
}
