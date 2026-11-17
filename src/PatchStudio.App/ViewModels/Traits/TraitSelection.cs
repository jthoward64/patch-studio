// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The Traits the Traits panel shows for the selected records.</summary>
/// <param name="Traits">The Traits that apply to them.</param>
/// <param name="Layouts">How each patcher lays out its Traits.</param>
/// <param name="Records">The records, as the load order leaves them.</param>
/// <param name="Manual">What they hold in the fields the user sets by hand.</param>
internal sealed record TraitSelection(
    IReadOnlyList<TraitState> Traits,
    IReadOnlyList<(PatcherManifest Patcher, TraitNode Layout)> Layouts,
    IReadOnlyList<IRecordContext> Records,
    ManualState Manual)
{
    public static TraitSelection None { get; } = new([], [], [], ManualState.None);
}
