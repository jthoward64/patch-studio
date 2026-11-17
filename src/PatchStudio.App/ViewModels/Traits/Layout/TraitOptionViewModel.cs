// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Previews;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>An entry of a Trait dropdown: a Trait, none, or a value that cannot be picked, such as a mixed one.</summary>
/// <param name="key">What the entry stands for, such as a Trait's or branch's name; null for none.</param>
/// <param name="label">What it shows.</param>
/// <param name="icon">Makes its icon when first shown.</param>
/// <param name="enabled">Whether it can be picked.</param>
/// <param name="usedOn">The record types the load order uses its Trait on, when that is worth showing.</param>
internal sealed class TraitOptionViewModel(string? key, string label, Func<IconViewModel?>? icon = null, bool enabled = true, IReadOnlySet<string>? usedOn = null)
{
    private bool _made;

    public string? Key => key;

    public string Label => label;

    public bool IsEnabled => enabled;

    public IReadOnlySet<string>? UsedOn => usedOn;

    /// <summary>Whether another entry stands for the same thing, so this one can stay in its place.</summary>
    public bool Same(TraitOptionViewModel other) => other.Key == Key && other.Label == Label && other.IsEnabled == IsEnabled && ReferenceEquals(other.UsedOn, UsedOn);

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
}
