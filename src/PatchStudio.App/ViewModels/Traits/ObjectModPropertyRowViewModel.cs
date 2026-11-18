// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.ViewModels.Traits;

/// <summary>An object mod property some of the selected mods carry.</summary>
/// <param name="Property">The property.</param>
/// <param name="Function">What it does, for display.</param>
/// <param name="Value">Its value or form, for display.</param>
/// <param name="IsPartial">Whether only some of the mods carry it.</param>
internal sealed record ObjectModPropertyRowViewModel(ObjectModProperty Property, string Function, string Value, bool IsPartial)
{
    public string Name => Property.Name;

    /// <summary>Takes the property off every selected mod.</summary>
    public ObjectModPropertyChange Remove => new(Property, null);

    /// <summary>Gives the property to the selected mods that lack it.</summary>
    public ObjectModPropertyChange Fill => new(null, Property);
}
