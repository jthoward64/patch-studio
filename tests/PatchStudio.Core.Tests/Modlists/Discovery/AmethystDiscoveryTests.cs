// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Discovery;

public sealed class AmethystDiscoveryTests
{
    [Fact]
    public void FindsProfilesInConfiguredAndDefaultStaging()
    {
        using var tree = new TempTree();
        var config = tree.Dir("config");
        var staging = tree.Path("staging/Skyrim Special Edition");
        tree.File("config/games/Skyrim Special Edition/paths.json", $$"""{"staging_path": "{{staging.Replace("\\", "\\\\", StringComparison.Ordinal)}}"}""");
        tree.File("staging/Skyrim Special Edition/profiles/Main/modlist.txt");
        tree.Dir("staging/Skyrim Special Edition/profiles/NotAProfile");
        tree.File("config/games/Fallout 4/paths.json", /*lang=json*/ """{"staging_path": ""}""");
        tree.File("config/Profiles/Fallout 4/profiles/Wasteland/modlist.txt");

        var found = AmethystDiscovery.Find([config]).ToList();

        found.ShouldAllBe(m => m.Name == null);
        found.Select(m => m.Source).ShouldBe(
        [
            new AmethystProfile(staging, "Main", config),
            new AmethystProfile(tree.Path("config/Profiles/Fallout 4"), "Wasteland", config),
        ]);
    }
}
