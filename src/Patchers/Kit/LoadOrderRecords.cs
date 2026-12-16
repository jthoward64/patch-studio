// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Records as the load order leaves them, for what a patcher keeps across runs while a run's modlist gives them as that run sees them.</summary>
public static class LoadOrderRecords
{
    /// <summary>The record before any Edit or runtime layer.</summary>
    public static IRecordContext Of(IRecordContext record) => record is EffectiveContext edited ? edited.Base : record;
}
