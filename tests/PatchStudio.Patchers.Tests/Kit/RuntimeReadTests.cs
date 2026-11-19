// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class RuntimeReadTests
{
    [Fact]
    public void ReadsOnceForTheRecordsAsTheyAreAndAgainWhenTheirEditsChange()
    {
        var reads = new List<long?>();
        var read = new RuntimeRead<int>(records =>
        {
            reads.Add(records?.Version);
            return reads.Count;
        });

        read.Value.ShouldBe(1);
        read.Value.ShouldBe(1);
        var records = new Records { Version = 4 };
        read.Connect(records);
        read.Value.ShouldBe(2);
        read.Value.ShouldBe(2);
        records.Version = 5;
        read.Value.ShouldBe(3);

        reads.ShouldBe([null, 4, 5]);
    }

    private sealed class Records : IRuntimeRecords
    {
        public IProgress<RuntimeWork?> Progress { get; } = new Progress<RuntimeWork?>();

        public long Version { get; set; }

        public IReadOnlyList<IRecordContext> All(string recordType) => [];
    }
}
