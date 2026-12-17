// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>A setting the form cannot edit, left to the JSON.</summary>
internal sealed class SynthesisRawViewModel(string label, string? description) : SettingRowViewModel(label, description);
