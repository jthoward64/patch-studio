// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;

namespace PatchStudio.Tests.Support;

/// <summary>The records a runtime layer reads, as the load order leaves them: those given, of the type asked.</summary>
/// <param name="modlist">Makes each record's context.</param>
/// <param name="records">The records.</param>
public sealed class TestRecords(TestModlist modlist, params IMajorRecordGetter[] records) : IRuntimeRecords
{
    public IProgress<RuntimeWork?> Progress { get; } = new Progress<RuntimeWork?>();

    public long Version => 0;

    /// <summary>The Edits the records are handed with, as the project's would be.</summary>
    public IReadOnlyList<Contract.Edits.Edit> Edits { get; init; } = [];

    public IReadOnlyList<IRecordContext> All(string recordType) =>
        [.. records.Where(r => r.GetType().Name == recordType).Select(r => (IRecordContext)Contract.Edits.EffectiveContext.Of(modlist.Context(r), Edits, modlist))];
}
