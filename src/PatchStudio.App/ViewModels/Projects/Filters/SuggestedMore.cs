// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Shows the rest of the filters suggested under a heading.</summary>
internal sealed record SuggestedMore(string Heading, string Text);
