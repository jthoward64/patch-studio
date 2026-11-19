// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.Traits;

/// <param name="Place">Where records are given.</param>
/// <param name="Label">What it is called.</param>
internal sealed record DistributePlaceChoice(DistributionPlace Place, string Label);
