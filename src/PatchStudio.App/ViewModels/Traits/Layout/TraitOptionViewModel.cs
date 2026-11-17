// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Previews;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>An entry of a Trait dropdown: a Trait, none, or a value that cannot be picked, such as a mixed one.</summary>
/// <param name="key">What the entry stands for, such as a Trait's or branch's name; null for none.</param>
/// <param name="label">What it shows.</param>
/// <param name="icon">Makes its icon when first shown.</param>
/// <param name="enabled">Whether it can be picked.</param>
internal sealed class TraitOptionViewModel(string? key, string label, Func<IconViewModel?>? icon = null, bool enabled = true)
{
    private bool _made;

    public string? Key => key;

    public string Label => label;

    public bool IsEnabled => enabled;

    /// <summary>Whether another entry stands for the same thing, so this one can stay in its place.</summary>
    public bool Same(TraitOptionViewModel other) => other.Key == Key && other.Label == Label && other.IsEnabled == IsEnabled;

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
