// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.RestoredFields;

/// <summary>A winning plugin or a record, ticked when all of its fields are.</summary>
internal sealed class GroupPickNode : PickNode
{
    /// <param name="label">What it is.</param>
    /// <param name="detail">How many fields it holds, and the like.</param>
    /// <param name="children">Its records or fields.</param>
    public GroupPickNode(string label, string detail, IReadOnlyList<PickNode> children)
    {
        (Label, Detail, Children) = (label, detail, children);
        foreach (var child in children)
        {
            child.Parent = this;
        }
    }

    public override string Label { get; }

    public string Detail { get; }

    public IReadOnlyList<PickNode> Children { get; }

    public override bool? IsOn
    {
        get => Children.All(c => c.IsOn is true) ? true : Children.All(c => c.IsOn is false) ? false : null;
        set
        {
            if (value is not { } on)
            {
                return;
            }
            foreach (var child in Children)
            {
                child.IsOn = on;
            }
        }
    }

    /// <summary>Tells the view a field under it changed.</summary>
    public void FieldChanged()
    {
        this.RaisePropertyChanged(nameof(IsOn));
        Parent?.FieldChanged();
    }
}
