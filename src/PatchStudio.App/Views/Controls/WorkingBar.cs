// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;

namespace PatchStudio.Views.Controls;

/// <summary>A panel's or dialog's work going on: what it is, if said, over a bar that runs until it is done; shown where the caller binds it visible.</summary>
internal sealed class WorkingBar : StackPanel
{
    public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty.Register<WorkingBar, string?>(nameof(Text));

    public WorkingBar()
    {
        Spacing = 4;
        var text = new TextBlock { Opacity = 0.7, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        text.Bind(TextBlock.TextProperty, this.GetObservable(TextProperty));
        text.Bind(IsVisibleProperty, this.GetObservable(TextProperty).Select(t => t is not null));
        Children.Add(text);
        Children.Add(new ProgressBar { IsIndeterminate = true });
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
}
