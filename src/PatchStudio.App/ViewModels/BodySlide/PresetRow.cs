// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.BodySlide;

/// <param name="Id">The preset.</param>
/// <param name="Label">Its name, with its file when another has the same.</param>
internal sealed record PresetRow(PresetId Id, string Label);
