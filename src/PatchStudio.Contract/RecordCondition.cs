// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A condition on a record, such as a recipe's.</summary>
/// <param name="Function">The condition function as the game names it, such as <c>GetGlobalValue</c>.</param>
/// <param name="Parameter">The form its first parameter names; null for none.</param>
/// <param name="Operator">The comparison, such as <c>EqualTo</c>.</param>
/// <param name="Value">The number compared with; null where it compares with a global.</param>
public sealed record RecordCondition(string Function, FormKey? Parameter, string Operator, double? Value);
