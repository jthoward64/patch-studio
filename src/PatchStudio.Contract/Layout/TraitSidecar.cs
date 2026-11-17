// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>A button beside a dropdown that picks its value from a record.</summary>
/// <param name="Label">The button's text.</param>
/// <param name="Description">What it does, shown as a tooltip.</param>
/// <param name="Pick">The value for a record, as the dropdown names it; null when it has none to offer.</param>
public sealed record TraitSidecar(string Label, string? Description, Func<IRecordContext, string?> Pick);
