// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>Work that holds up the record list and most else.</summary>
/// <param name="Text">What is being done.</param>
/// <param name="Done">How much is done, from 0 to 1; null when that is not known.</param>
internal sealed record BusyWork(string Text, double? Done);
