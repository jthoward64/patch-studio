// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>A shared read serves every ask about one scope and stops once a later scope is read.</summary>
public sealed class SharedReadTests
{
    [Fact]
    public void ReadingALaterScopeStopsTheReadOfTheOneBefore()
    {
        List<CancellationToken> told = [];
        var read = new SharedRead<int>(
            (_, stop) =>
            {
                told.Add(stop);
                return new TaskCompletionSource<int>().Task;
            },
            s => s.Changes);

        var first = read.Read(Scope(1));
        read.Read(Scope(1)).ShouldBeSameAs(first);
        told.Count.ShouldBe(1);

        read.Read(Scope(2));

        told.Count.ShouldBe(2);
        told[0].IsCancellationRequested.ShouldBeTrue();
        told[1].IsCancellationRequested.ShouldBeFalse();
    }

    private static FilterScope Scope(long changes) => new(null!, changes, 0, false, []);
}
