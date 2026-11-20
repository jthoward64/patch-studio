// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Shouldly;

namespace PatchStudio.Core.Tests;

public sealed class PhysicalCoresTests
{
    [Fact]
    public void AreAtLeastOneAndNoMoreThanTheThreadsAndHalfThemWhereTheyArePaired()
    {
        PhysicalCores.Count.ShouldBeInRange(1, Environment.ProcessorCount);
        if (File.Exists("/sys/devices/system/cpu/smt/active") && File.ReadAllText("/sys/devices/system/cpu/smt/active").Trim() == "1")
        {
            PhysicalCores.Count.ShouldBeLessThanOrEqualTo(Environment.ProcessorCount / 2);
        }
    }
}
