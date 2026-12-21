// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.Views.Controls;

/// <summary>Credits the program a layer's settings are for, linking to its page.</summary>
internal sealed class PoweredBy : HyperlinkButton
{
    public static readonly StyledProperty<ToolCredit?> ToolProperty = AvaloniaProperty.Register<PoweredBy, ToolCredit?>(nameof(Tool));

    public PoweredBy()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        FontWeight = FontWeight.Normal;
    }

    public ToolCredit? Tool
    {
        get => GetValue(ToolProperty);
        set => SetValue(ToolProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(HyperlinkButton);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ToolProperty)
        {
            Content = Tool?.Text;
            NavigateUri = Tool?.Page;
            ToolTip.SetTip(this, Tool?.Page.AbsoluteUri);
        }
    }
}
