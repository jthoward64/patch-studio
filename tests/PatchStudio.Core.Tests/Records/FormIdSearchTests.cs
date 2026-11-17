// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class FormIdSearchTests
{
    private static readonly FormKey IronArmor = new(ModKey.FromFileName("Skyrim.esm"), 0x012E49);
    private static readonly FormKey Light = new(ModKey.FromFileName("Tiny.esl"), 0x000ABC);

    [Theory]
    [InlineData("00012E49")]
    [InlineData("0x00012E49")]
    [InlineData("05012E49")]
    [InlineData("012E49")]
    [InlineData("12e49")]
    [InlineData("2E4")]
    public void MatchesFullAndPartialFormIds(string search) => FormIdSearch.Matches(search, IronArmor).ShouldBeTrue();

    [Theory]
    [InlineData("00012E48")]
    [InlineData("Iron")]
    [InlineData("")]
    [InlineData("123456789")]
    public void RejectsOtherIdsAndText(string search) => FormIdSearch.Matches(search, IronArmor).ShouldBeFalse();

    [Fact]
    public void ALightPluginIdIgnoresItsSlot()
    {
        FormIdSearch.Matches("FE012ABC", Light).ShouldBeTrue();
        FormIdSearch.Matches("FE000ABC", Light).ShouldBeTrue();
        FormIdSearch.Matches("FE012ABD", Light).ShouldBeFalse();
        FormIdSearch.Matches("FE012E49", IronArmor).ShouldBeFalse();
    }
}
