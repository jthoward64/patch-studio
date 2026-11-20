// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class SearchComboBoxPeerTests
{
    [Fact]
    public Task ASearchComboBoxIsAComboBoxWithItsNameItsPickAndWhetherItIsOpen() => Headless.Run(() =>
    {
        string[] numbers = ["One", "Two"];
        var combo = new SearchComboBox { ItemsSource = numbers };
        AutomationProperties.SetName(combo, "Number");
        var window = new Window { Width = 300, Height = 300, Content = combo };
        window.Show();
        var peer = ControlAutomationPeer.CreatePeerForElement(combo);
        var changes = new List<(AutomationProperty Property, object? Value)>();
        peer.PropertyChanged += (_, e) => changes.Add((e.Property, e.NewValue));
        var value = peer.GetProvider<IValueProvider>().ShouldNotBeNull();
        var expand = peer.GetProvider<IExpandCollapseProvider>().ShouldNotBeNull();

        (peer.GetAutomationControlType(), peer.GetName(), value.Value, value.IsReadOnly).ShouldBe((AutomationControlType.ComboBox, "Number", null, true));
        combo.SelectedItem = "Two";
        value.Value.ShouldBe("Two");
        expand.ExpandCollapseState.ShouldBe(ExpandCollapseState.Collapsed);
        expand.Expand();
        (combo.IsDropDownOpen, expand.ExpandCollapseState).ShouldBe((true, ExpandCollapseState.Expanded));
        expand.Collapse();
        combo.IsDropDownOpen.ShouldBeFalse();
        changes.Where(c => c.Property == ValuePatternIdentifiers.ValueProperty || c.Property == ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty).ShouldBe([
            (ValuePatternIdentifiers.ValueProperty, "Two"),
            (ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, ExpandCollapseState.Expanded),
            (ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, ExpandCollapseState.Collapsed),
        ]);
        window.Close();
        return Task.CompletedTask;
    });
}
