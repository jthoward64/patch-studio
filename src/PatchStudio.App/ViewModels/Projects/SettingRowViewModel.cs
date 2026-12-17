// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A setting as a row of a form.</summary>
/// <param name="label">What the user sees; empty for a row its place names.</param>
/// <param name="description">What it changes; null for none.</param>
internal abstract class SettingRowViewModel(string label, string? description) : ReactiveObject
{
    public string Label => label;

    public string? Description => description;
}
