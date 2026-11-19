// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests;

public sealed class ResultTests
{
    [Fact]
    public void HoldsAValueOrAProblemAndMapsOnlyTheValue()
    {
        Result.Ok(2).Map(n => n * 3).TryGet(out var six, out var none).ShouldBeTrue();
        (six, none).ShouldBe((6, null));

        Result<int> failed = new RecordGone(default);
        failed.Map(n => n * 3).TryGet(out _, out var problem).ShouldBeFalse();
        problem.ShouldBe(new RecordGone(default));
    }

    [Fact]
    public void UnwrapThrowsTheProblemAsAnExceptionThatGivesItBack()
    {
        Result.Ok("x").Unwrap().ShouldBe("x");
        var thrown = Should.Throw<ProblemException>(() => Result.Err<string>(new RuleWithoutTargets()).Unwrap());
        Failures.Of(thrown).ShouldBe(new RuleWithoutTargets());
    }

    [Fact]
    public void AFailureIsTheInnermostExceptionsOwnMessage() =>
        Failures.Of(new TargetInvocationException(new IOException("Access denied"))).ShouldBe(new Failed("Access denied"));

    [Fact]
    public void RunCatchesWhatThirdPartyCodeThrows()
    {
        Untrusted.Run<int>(() => throw new InvalidDataException("bad header")).Problem.ShouldBe(new Failed("bad header"));
        Untrusted.Run(() => 4).Unwrap().ShouldBe(4);
        Untrusted.Try<string>(() => throw new InvalidDataException("bad")).ShouldBeNull();
    }
}
