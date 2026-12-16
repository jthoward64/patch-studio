// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A condition on a record, such as a recipe's.</summary>
/// <param name="Function">The condition function as the game names it, such as <c>GetGlobalValue</c>.</param>
/// <param name="Parameter">The form its first parameter names; null for none.</param>
/// <param name="Operator">The comparison, such as <c>EqualTo</c>.</param>
/// <param name="Value">The number compared with; null where it compares with a global.</param>
/// <param name="Global">The global compared with; null where it compares with a number.</param>
/// <param name="Or">Whether it is ORed with the condition after it rather than ANDed.</param>
/// <param name="Source">Which of the record's own conditions it is, by position, what this view leaves out kept; null for one a change added.</param>
/// <param name="RunOn">What it is run on as the game names it, such as <c>Reference</c>; null for the subject.</param>
/// <param name="Reference">The placed reference it is run on, where <paramref name="RunOn"/> is <c>Reference</c>; null otherwise.</param>
public sealed record RecordCondition(
    string Function, FormKey? Parameter, string Operator, double? Value, FormKey? Global = null, bool Or = false, int? Source = null, string? RunOn = null,
    FormKey? Reference = null)
{
    /// <summary>The condition as a change names it, without the place it has on a record.</summary>
    public RecordCondition Unplaced() => Source is null ? this : this with { Source = null };
}
