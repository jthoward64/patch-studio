// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Modlists.Storage;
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

        var entries = ModlistCatalog.Merge(new StoredModlists([own, renamed, gone], [other.Id], ReadOnly: false), [main, other]);

        entries.Select(e => (e.Modlist.Name, e.Discovered, e.Modlist.Starred)).ShouldBe(
            [("Own", false, false), ("Renamed", true, false), ("Gone", false, false), ("Other", true, true)]);
    }

    [Fact]
    public void StoresOnlyWhatDiscoveryCannotRecreate()
    {
        var plain = Modlist.Discovered("Plain", new AmethystProfile("/staging", "Plain"));
        var renamed = Modlist.Discovered("Renamed", new AmethystProfile("/staging", "Renamed"));
        var excluding = Modlist.Discovered("Excluding", new AmethystProfile("/staging", "Excluding"));
        var own = new Modlist(Guid.NewGuid(), "Own", new Mo2Profile("/portable/ModOrganizer.ini", "P"), []);

        var starred = Modlist.Discovered("Starred", new AmethystProfile("/staging", "Starred"));

        var stored = ModlistCatalog.Storable(
            [plain, renamed with { Name = "Mine", Starred = true }, excluding with { ExcludedMods = ["x"] }, own, starred with { Starred = true }],
            [plain, renamed, excluding, starred]);

        stored.Modlists.Select(m => (m.Name, m.Starred)).ShouldBe([("Mine", true), ("Excluding", false), ("Own", false)]);
        stored.StarredDiscovered.ShouldBe([starred.Id]);
    }

    [Fact]
    public void TheLibraryFindsStoredAndDiscoveredModlists()
    {
        var discovered = Modlist.Discovered("Found", new AmethystProfile("/staging", "Found"));
        var renamed = discovered with { Name = "Renamed" };
        var own = new Modlist(Guid.NewGuid(), "Own", new Mo2Profile("/portable/ModOrganizer.ini", "P"), []);
        var other = Modlist.Discovered("Other", new AmethystProfile("/staging", "Other"));

        var library = new ModlistLibrary(new StoredModlists([own, renamed], [], ReadOnly: false), [discovered, other]);

        library.Find(discovered.Id).ShouldBe(renamed);
        library.Find(own.Id).ShouldBe(own);
        library.Find(other.Id).ShouldBe(other);
        library.Find(Guid.NewGuid()).ShouldBeNull();
    }
}
