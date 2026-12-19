// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.Bash;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Bash;

public sealed class MasterlistTagsTests
{
    private static readonly ITagFacts Nothing = new NoFacts();

    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void TheBuiltTableOfThePinnedMasterlistReadsWhole(GameRelease release) =>
        Should.NotThrow(() => MasterlistTags.For(release));

    [Fact]
    public void APluginNamedOutrightGetsItsTagsWhateverTheCase()
    {
        MasterlistTags.For(GameRelease.SkyrimSE).Of("open world loot.esp", Nothing).Added.ShouldContain("Invent.Change");
        MasterlistTags.For(GameRelease.Fallout4).Of("DLCNukaWorld.esm", Nothing).Added.ShouldContain("Relev");
    }

    [Fact]
    public void ANameWrittenAsARegexMatchesEachPluginItDescribes()
    {
        var table = MasterlistTags.For(GameRelease.SkyrimSE);

        table.Of("BA_Sorting_LotD.esp", Nothing).Added.ShouldNotBeEmpty();
        table.Of("BA_Sorting.esp", Nothing).Added.ShouldNotBeEmpty();
        table.Of("BA_Sorting_Other.esp", Nothing).Added.ShouldBeEmpty();
    }

    [Fact]
    public void ARemovalCountsOnlyWhileItsConditionHolds()
    {
        var table = MasterlistTags.For(GameRelease.SkyrimSE);
        const string Plugin = "Dead Man's Dread Distribution.esp";

        table.Of(Plugin, Nothing).Removed.ShouldBeEmpty();
        table.Of(Plugin, new IniThere()).Removed.ShouldBe(["Invent.Add", "Invent.Remove", "Relev"], ignoreOrder: true);
    }

    [Fact]
    public void AGameWithoutAMasterlistHereSuggestsNothing() =>
        MasterlistTags.For(GameRelease.Oblivion).Of("Oblivion.esm", Nothing).Added.ShouldBeEmpty();

    private sealed class NoFacts : ITagFacts
    {
        public bool Exists(string path) => false;

        public bool Active(string plugin) => false;

        public uint? Checksum(string path) => null;
    }

    private sealed class IniThere : ITagFacts
    {
        public bool Exists(string path) => path == "Dead Man's Dread Distribution_DISTR.ini";

        public bool Active(string plugin) => false;

        public uint? Checksum(string path) => null;
    }
}
