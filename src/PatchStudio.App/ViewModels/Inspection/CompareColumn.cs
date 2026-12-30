// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Inspection;

/// <param name="Name">The plugin or layer, or the layer offered.</param>
/// <param name="Offered">The project does not have the layer.</param>
internal sealed record CompareColumn(string Name, bool Offered);
