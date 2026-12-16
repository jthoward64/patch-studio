// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class TypeRecordsTests
{
    [Fact]
    public void ReadersOnOtherThreadsWhileTheListingsAreForgottenEachGetAWholeListing()
    {
        List<IRecordContext> armors = [.. Enumerable.Range(0, 200).Select(i => (IRecordContext)FakeRecords.Armor($"TypesArmor{i}", $"Armor {i}"))];
        var types = new TypeRecords(_ => armors);
        var counts = new System.Collections.Concurrent.ConcurrentBag<int>();

        Parallel.For(0, 4000, i =>
        {
            if (i % 50 == 0)
            {
                types.Forget();
            }
            counts.Add(types.Of($"Type{i % 40}").Count);
        });

        counts.ShouldAllBe(c => c == armors.Count);
    }

    [Fact]
    public void AListingThatFailsOnceIsListedAgainNextTime()
    {
        var armor = FakeRecords.Armor("TypesFailing", "Failing");
        var failing = true;
        var types = new TypeRecords(_ => failing ? throw new OperationCanceledException() : [armor]);

        Should.Throw<OperationCanceledException>(() => types.Of("Armor"));
        failing = false;

        types.Of("Armor").Keys.ShouldBe([armor.FormKey]);
    }
}
