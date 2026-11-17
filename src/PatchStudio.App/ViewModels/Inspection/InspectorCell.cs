// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Inspection;

/// <param name="Text">The value as one plugin has it, or why it could not be read.</param>
/// <param name="Changed">This plugin's value differs from the previous plugin's.</param>
internal sealed record InspectorCell(string Text, bool Changed);
