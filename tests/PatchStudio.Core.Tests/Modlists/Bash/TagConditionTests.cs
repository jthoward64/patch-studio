// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Bash;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Bash;

public sealed class TagConditionTests
{
    private const string Rnd = """active("Disease Descriptions - RND Patch.esp") and (checksum("RealisticNeedsandDiseases.esp", 04954404) or not file("Dead Man's Dread_DISTR.ini"))""";

    [Fact]
    public void CallsJoinedByNotAndOrAndBracketsReadTheModlist()
    {
        var condition = TagCondition.Parse(Rnd);

        condition.Holds(new Facts(["Disease Descriptions - RND Patch.esp"], [], new() { ["RealisticNeedsandDiseases.esp"] = 0x04954404 })).ShouldBeTrue();
        condition.Holds(new Facts(["disease descriptions - rnd patch.esp"], ["Dead Man's Dread_DISTR.ini"], [])).ShouldBeFalse();
        condition.Holds(new Facts(["Disease Descriptions - RND Patch.esp"], [], [])).ShouldBeTrue();
        condition.Holds(new Facts([], [], new() { ["RealisticNeedsandDiseases.esp"] = 0x04954404 })).ShouldBeFalse();
    }

    [Theory]
    [InlineData("""version("A.esp", >=, "2.0")""")]
    [InlineData("""file("Vokriinator( Black)?\.esp")""")]
    [InlineData("""active("A.esp") and""")]
    [InlineData("""active("A.esp") active("B.esp")""")]
    [InlineData("""checksum("A.esp", XYZ)""")]
    public void AnythingElseIsRefused(string text) => Should.Throw<FormatException>(() => TagCondition.Parse(text));

    private sealed class Facts(string[] active, string[] files, Dictionary<string, uint> checksums) : ITagFacts
    {
        public bool Exists(string path) => files.Contains(path, StringComparer.OrdinalIgnoreCase);

        public bool Active(string plugin) => active.Contains(plugin, StringComparer.OrdinalIgnoreCase);

        public uint? Checksum(string path) => checksums.TryGetValue(path, out var crc) ? crc : null;
    }
}
