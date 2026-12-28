// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>What a reference's base object is, as far as previs cares.</summary>
public enum PrevisBaseKind
{
    Static,
    StaticCollection,
    Furniture,
    Door,
    Other,
}
