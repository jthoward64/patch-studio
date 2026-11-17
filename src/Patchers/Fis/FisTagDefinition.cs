// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <summary>A tag as FallUI's tag configuration files leave it.</summary>
/// <param name="Keyword">The tag's name, written <c>[Keyword]</c> before an item's name.</param>
/// <param name="IconClass">The icon's class in its SWF, without the leading <c>m_</c>.</param>
/// <param name="SubIcon">The class of an icon drawn small at its bottom right.</param>
/// <param name="ColorNames">Colour names for the icon's layers in order; the second also colours the sub-icon.</param>
/// <param name="HideTag">Whether the tag is left out of the shown name, which also lets a second tag follow it.</param>
internal sealed record FisTagDefinition(string Keyword, string IconClass, string? SubIcon, IReadOnlyList<string> ColorNames, bool HideTag)
{
    public string Text => $"[{Keyword}]";
}
