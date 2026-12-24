// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using PatchStudio.LipSync;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.VoiceSynth;
using Shouldly;

namespace PatchStudio.Tests.Localization;

/// <summary>What the user reads when a tool did not run.</summary>
public sealed class ToolFailureTextTests
{
    private static readonly string[] Named = ["first", "second"];

    [Fact]
    public void EachFailureHasItsOwnWordsWithWhatItNamesAndOnlyTheToolsOwnAreShownAsTheyAre()
    {
        var failures = Enum.GetValues<ToolFailure>().Except([ToolFailure.Told]).Select(f => new ToolFailedException(f, "", Named)).ToList();
        var texts = failures.ConvertAll(ToolFailureText.Of);

        texts.Distinct().Count().ShouldBe(failures.Count);
        texts.ShouldAllBe(t => !failures.Any(f => t == f.Message));
        ToolFailureText.Of(new ToolFailedException(ToolFailure.Gone, "", Named)).ShouldContain("first");
        ToolFailureText.Of(new ToolFailedException(ToolFailure.FolderMoved, "", Named)).ShouldContain("second");
        ToolFailureText.Of(new ToolFailedException("inner")).ShouldBe("inner");
    }

    [Fact]
    public void ABuildStoppedByAToolSaysWhyInTheUsersWords()
    {
        var tool = new ToolFailedException(ToolFailure.WineEnded, "");

        LipText.Of(new LipFailedException(LipFailure.DidNotStart, tool)).ShouldBe(Punctuation.Labeled(Strings.LipsDidNotStart, Strings.ToolWineEnded));
        SynthText.Of(new SynthFailedException(SynthFailure.DidNotStart, tool)).ShouldBe(Punctuation.Labeled(Strings.SynthDidNotStart, Strings.ToolWineEnded));
        LodText.Of(new LodFailedException(LodFailure.Stopped, tool)).ShouldBe(Punctuation.Labeled(Strings.LodStopped, Strings.ToolWineEnded));
        LodText.Of(new LodFailedException(LodFailure.Stopped, "said")).ShouldBe(Punctuation.Labeled(Strings.LodStopped, "said"));
        LodText.Of(new LodFailedException(LodFailure.Stopped)).ShouldBe(Strings.LodStopped);
        LodText.Of(new LodFailedException(LodFailure.Crashed)).ShouldBe(Strings.TerrainCrashed);
    }
}
