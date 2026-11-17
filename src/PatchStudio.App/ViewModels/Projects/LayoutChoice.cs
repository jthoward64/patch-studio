// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>A panel layout to apply: one that ships, by its ID, or one the user saved, by its name.</summary>
internal sealed record LayoutChoice(bool Preset, string Name);
