// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Shouldly;

namespace PatchStudio.Core.Tests;

public sealed class PhysicalCoresTests
{
    // twelve cores of two threads each, thread n paired with n + 12, as the kernel lists them
    private static string? Paired(int cpu) => cpu is >= 0 and < 24 ? $"{cpu % 12},{(cpu % 12) + 12}" : null;

    [Theory]
    [InlineData("0-23", 12)]
    [InlineData("0-5", 6)]
    [InlineData("0,12", 1)]
    [InlineData("0-1,12-13", 2)]
    [InlineData("3,15,4", 2)]
    public void AreTheCoresAmongTheProcessorsAllowed(string allowed, int cores) =>
        PhysicalCores.Of(PhysicalCores.List(allowed)!, Paired).ShouldBe(cores);

    [Fact]
    public void AreUnknownWhereAProcessorsSiblingsAreNot() => PhysicalCores.Of([0, 30], Paired).ShouldBeNull();

    [Theory]
    [InlineData("0-3,8,10-11", new[] { 0, 1, 2, 3, 8, 10, 11 })]
    [InlineData(" 5 ", new[] { 5 })]
    public void ReadsAKernelCpuList(string text, int[] cpus) => PhysicalCores.List(text)!.Order().ShouldBe(cpus);

    [Theory]
    [InlineData("3-1")]
    [InlineData("a")]
    [InlineData("1-2-3")]
    public void RefusesAListThatDoesNotRead(string text) => PhysicalCores.List(text).ShouldBeNull();

    [Fact]
    public void AreAtLeastOneAndNoMoreThanTheProcessorsThisProcessMayRunOn()
    {
        PhysicalCores.Count.ShouldBeInRange(1, Environment.ProcessorCount);
        if (PhysicalCores.Allowed() is { } allowed)
        {
            PhysicalCores.Count.ShouldBeLessThanOrEqualTo(allowed.Count);
        }
    }
}
