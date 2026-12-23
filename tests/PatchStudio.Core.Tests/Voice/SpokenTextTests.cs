// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Voice;
using Shouldly;

namespace PatchStudio.Core.Tests.Voice;

public sealed class SpokenTextTests
{
    [Theory]
    [InlineData("(sighs) Fine. Have it your way.", "Fine. Have it your way.")]
    [InlineData("Hello <Alias=Player>, how are you?", "Hello, how are you?")]
    [InlineData("*cough* I need [weakly] help  {Tired} now!", "I need help now!")]
    [InlineData("Two * three", "Two * three")]
    [InlineData("(laughs)", "")]
    public void OnlyTheWordsSaidAloudAreLeft(string text, string words) => SpokenText.Words(text).ShouldBe(words);
}
