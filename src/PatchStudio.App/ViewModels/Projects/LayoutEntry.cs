// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <param name="Choice">The layout.</param>
/// <param name="Name">What the user sees.</param>
/// <param name="IsDefault">A project opens with it when no layout is in use, and resetting applies it.</param>
internal sealed record LayoutEntry(LayoutChoice Choice, string Name, bool IsDefault)
{
    public override string ToString() => Name;
}
