// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;

namespace PatchStudio.Views.Controls;

/// <summary>Shows a <see cref="SearchComboBox"/> to assistive technology as a combo box: whether it is open and the text of what is picked.</summary>
internal sealed class SearchComboBoxAutomationPeer : ControlAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    private readonly SearchComboBox _owner;

    public SearchComboBoxAutomationPeer(SearchComboBox owner)
        : base(owner)
    {
        _owner = owner;
        owner.PropertyChanged += OwnerChanged;
    }

    public ExpandCollapseState ExpandCollapseState => State(_owner.IsDropDownOpen);

    public bool ShowsMenu => true;

    public bool IsReadOnly => true;

    public string? Value => _owner.SelectedText;

    public void Expand() => _owner.IsDropDownOpen = true;

    public void Collapse() => _owner.IsDropDownOpen = false;

    public void SetValue(string? value) => throw new NotSupportedException();

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    private static ExpandCollapseState State(bool open) => open ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    private void OwnerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == SearchComboBox.IsDropDownOpenProperty)
        {
            RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, State(e.GetOldValue<bool>()), State(e.GetNewValue<bool>()));
        }
        else if (e.Property == SearchComboBox.SelectedItemProperty)
        {
            RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, _owner.TextOf(e.GetOldValue<object?>()), _owner.SelectedText);
        }
    }
}
