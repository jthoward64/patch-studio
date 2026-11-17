// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>An icon a preview shows: a labelled frame of a SWF, as SkyUI's menus load their icons.</summary>
/// <param name="Path">Relative to the data folder, such as <c>Interface/skyui/icons_item_psychosteve.swf</c>.</param>
/// <param name="Label">The frame's label.</param>
/// <param name="Color">The RGB colour the icon is drawn in, as SkyUI sets a <c>ColorTransform</c>'s <c>rgb</c>; null to draw it as it is.</param>
public sealed record PreviewIcon(string Path, string Label, int? Color = null);
