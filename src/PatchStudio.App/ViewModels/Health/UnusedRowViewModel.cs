// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Health;

namespace PatchStudio.ViewModels.Health;

/// <summary>An acknowledgement nothing matches now, which the user can forget.</summary>
/// <param name="Acknowledgement">The acknowledgement.</param>
/// <param name="Text">What it covers.</param>
internal sealed record UnusedRowViewModel(Acknowledgement Acknowledgement, string Text);
