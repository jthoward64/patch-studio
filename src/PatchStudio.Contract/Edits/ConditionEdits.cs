// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Adds a condition after a record's others or before them.</summary>
/// <param name="Condition">The condition; its <see cref="RecordCondition.Source"/> is not read.</param>
/// <param name="First">Whether it goes before the others.</param>
public sealed record AddCondition(RecordCondition Condition, bool First = false) : Change;

/// <summary>Takes every condition like this one off a record.</summary>
/// <param name="Condition">The condition, matched on everything but its <see cref="RecordCondition.Source"/>.</param>
public sealed record RemoveCondition(RecordCondition Condition) : Change;
