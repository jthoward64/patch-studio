// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Patchers.Kid;

internal enum KidKeyKind
{
    /// <summary>The record is the form, carries it as a keyword, or its effect does.</summary>
    Form,

    /// <summary>The record's lowercase editor ID or name is the text.</summary>
    Text,

    /// <summary>The record is defined in the plugin, its file name lowercase.</summary>
    Plugin,

    /// <summary>The record carries a keyword KID creates, its editor ID lowercase.</summary>
    Runtime,
}

/// <summary>What a record must have for a line to be worth trying on it.</summary>
internal readonly record struct KidKey(KidKeyKind Kind, FormKey Form, string? Text)
{
    public static KidKey Of(FormKey form) => new(KidKeyKind.Form, form, null);

    public static KidKey Of(KidKeyKind kind, string lowered) => new(kind, FormKey.Null, lowered);
}
