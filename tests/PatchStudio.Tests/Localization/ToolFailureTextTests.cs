// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Reflection;
using PatchStudio.BodySlide;
using PatchStudio.Core;
using PatchStudio.DynDolod;
using PatchStudio.LipSync;
using PatchStudio.PgPatcher;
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
    public void EveryReasonARunForALayerFailsHasWords()
    {
        // the failures of every program the app runs, whose projects its words name
        List<Type> kinds =
        [
            .. typeof(RunFailureText).Assembly.GetReferencedAssemblies().Where(a => a.Name!.StartsWith("PatchStudio.", StringComparison.Ordinal))
                .SelectMany(a => Assembly.Load(a).GetExportedTypes()).Where(t => t.IsSubclassOf(typeof(RunFailedException))),
        ];
        kinds.Count.ShouldBe(6);

        foreach (var kind in kinds)
        {
            var reasons = kind.GetProperty("Failure")?.PropertyType.GetEnumValues().Cast<object>().Select(f => new[] { f, "" }).ToList() ?? [[""]];
            var texts = reasons.ConvertAll(r => RunFailureText.Of((RunFailedException)Activator.CreateInstance(kind, r)!));
            texts.ShouldAllBe(t => t.Length > 0 && !reasons.Any(r => t.Contains($"{r[0]}:", StringComparison.Ordinal)));
            var told = (RunFailedException)Activator.CreateInstance(kind, reasons.Count == 1 ? ["what it said"] : [Stopped(kind), "what it said"])!;
            (told.Said, RunFailureText.Of(told).EndsWith("what it said", StringComparison.Ordinal)).ShouldBe(("what it said", true), kind.Name);
        }

        static object Stopped(Type kind) => kind.GetProperty("Failure")!.PropertyType is var reasons && Enum.IsDefined(reasons, "Stopped") ? Enum.Parse(reasons, "Stopped") : Enum.Parse(reasons, "DidNotStart");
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

    [Fact]
    public void AProgramThatDoesNotStartIsNamedWhereverItIsShownRatherThanInTheSystemsWords()
    {
        var tool = new ToolFailedException(ToolFailure.DidNotStart, new Win32Exception("the system's own words"), "Helper");

        BodySlideText.Of(new BuildFailedException(BuildFailure.DidNotStart, tool)).ShouldBe("Outfits could not be built: Helper did not start");
        PgPatcherText.Of(new PatchFailedException(PatchFailure.Stopped, tool)).ShouldBe("PGPatcher stopped before it was done: Helper did not start");
        GrassText.Of(new LodFailedException(LodFailure.Stopped, tool)).ShouldBe("FasterNGIO stopped before it was done: Helper did not start");
        ProblemText.Of(tool).ShouldBe("Helper did not start");
        ProblemText.Of(new ProblemException(tool.Message, tool)).ShouldBe("Helper did not start");
    }
}
