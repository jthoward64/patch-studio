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
        var main = Modlist.Discovered(new AmethystProfile("/staging", "Main"));
        var other = Modlist.Discovered(new AmethystProfile("/staging", "Other"));
        var renamed = main with { Name = "Renamed", ExcludedMods = ["x"] };
        var own = new Modlist(Guid.NewGuid(), "Own", new Mo2Profile("/portable/ModOrganizer.ini", "P"), []);
        var gone = Modlist.Discovered(new AmethystProfile("/staging", "Gone"));

        var entries = ModlistCatalog.Merge(new StoredModlists([own, renamed, gone], [other.Id], ReadOnly: false), [main, other]);

        entries.Select(e => (e.Modlist.Id, e.Modlist.Name, e.Discovered, e.Modlist.Starred)).ShouldBe(
            [(own.Id, "Own", false, false), (main.Id, "Renamed", true, false), (gone.Id, null, false, false), (other.Id, null, true, true)]);
    }

    [Fact]
    public void StoresOnlyWhatDiscoveryCannotRecreate()
    {
        var plain = Modlist.Discovered(new AmethystProfile("/staging", "Plain"));
        var renamed = Modlist.Discovered(new AmethystProfile("/staging", "Renamed"));
        var excluding = Modlist.Discovered(new AmethystProfile("/staging", "Excluding"));
        var own = new Modlist(Guid.NewGuid(), "Own", new Mo2Profile("/portable/ModOrganizer.ini", "P"), []);

        var starred = Modlist.Discovered(new AmethystProfile("/staging", "Starred"));

        var stored = ModlistCatalog.Storable(
            [plain, renamed with { Name = "Mine", Starred = true }, excluding with { ExcludedMods = ["x"] }, own, starred with { Starred = true }],
            [plain, renamed, excluding, starred]);

        stored.Modlists.Select(m => (m.Id, m.Name, m.Starred)).ShouldBe([(renamed.Id, "Mine", true), (excluding.Id, null, false), (own.Id, "Own", false)]);
        stored.StarredDiscovered.ShouldBe([starred.Id]);
    }

    [Fact]
    public void TheLibraryFindsStoredAndDiscoveredModlists()
    {
        var discovered = Modlist.Discovered(new AmethystProfile("/staging", "Found"));
        var renamed = discovered with { Name = "Renamed" };
        var own = new Modlist(Guid.NewGuid(), "Own", new Mo2Profile("/portable/ModOrganizer.ini", "P"), []);
        var other = Modlist.Discovered(new AmethystProfile("/staging", "Other"));

        var library = new ModlistLibrary(new StoredModlists([own, renamed], [], ReadOnly: false), [discovered, other]);

        library.Find(discovered.Id).ShouldBe(renamed);
        library.Find(own.Id).ShouldBe(own);
        library.Find(other.Id).ShouldBe(other);
        library.Find(Guid.NewGuid()).ShouldBeNull();
    }
}
