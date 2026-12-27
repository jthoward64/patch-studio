// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.ViewModels.Previews;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>An entry of a Trait dropdown: a Trait, none, or a value that cannot be picked, such as a mixed one.</summary>
/// <param name="key">What the entry stands for, such as a Trait's or branch's name; null for none.</param>
/// <param name="label">What it shows.</param>
/// <param name="icon">Makes its icon when first shown.</param>
/// <param name="enabled">Whether it can be picked.</param>
/// <param name="usedOn">The record types the load order uses its Trait on, when that is worth showing.</param>
/// <param name="tip">What its Trait's tooltip says; null for nothing.</param>
/// <param name="section">The heading it is listed under; null for none.</param>
/// <param name="count">How many of the selected records have its Trait, when only some do; null otherwise.</param>
internal sealed class TraitOptionViewModel(string? key, string label, Func<IconViewModel?>? icon = null, bool enabled = true, IReadOnlySet<string>? usedOn = null, string? tip = null, string? section = null, string? count = null)
{
    private bool _made;

    public string? Key => key;

    /// <summary>Whether it is the entry for none, the only one with no key that can be picked.</summary>
    public bool IsNone => key is null && enabled;

    public string Label => label;

    public bool IsEnabled => enabled;

    public IReadOnlySet<string>? UsedOn => usedOn;

    public string? Tip => tip;

    public string? Section => section;

    public string? Count => count;

    public IconViewModel? Icon
    {
        get
        {
            if (!_made)
            {
                (field, _made) = (icon?.Invoke(), true);
            }
            return field;
        }
    }

    /// <param name="locked">Whether what the records have cannot be taken off, so it cannot be picked.</param>
    public static TraitOptionViewModel None(bool locked = false) => new(null, Strings.TraitsNone, enabled: !locked, tip: locked ? Strings.TraitsLocked : null);
}
