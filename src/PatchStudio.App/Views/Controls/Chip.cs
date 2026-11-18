// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace PatchStudio.Views.Controls;

/// <summary>Something the selected records have, as a chip: × takes it off them all, or + gives it to the rest when only some have it.</summary>
internal sealed class Chip : ContentControl
{
    public static readonly StyledProperty<bool> IsPartialProperty = AvaloniaProperty.Register<Chip, bool>(nameof(IsPartial));

    public static readonly StyledProperty<ICommand?> RemoveCommandProperty = AvaloniaProperty.Register<Chip, ICommand?>(nameof(RemoveCommand));

    public static readonly StyledProperty<object?> RemoveParameterProperty = AvaloniaProperty.Register<Chip, object?>(nameof(RemoveParameter));

    public static readonly StyledProperty<string?> RemoveNameProperty = AvaloniaProperty.Register<Chip, string?>(nameof(RemoveName));

    public static readonly StyledProperty<ICommand?> GiveCommandProperty = AvaloniaProperty.Register<Chip, ICommand?>(nameof(GiveCommand));

    public static readonly StyledProperty<object?> GiveParameterProperty = AvaloniaProperty.Register<Chip, object?>(nameof(GiveParameter));

    public static readonly StyledProperty<string?> GiveNameProperty = AvaloniaProperty.Register<Chip, string?>(nameof(GiveName));

    /// <summary>Whether only some of the records have it, so it offers + rather than ×.</summary>
    public bool IsPartial
    {
        get => GetValue(IsPartialProperty);
        set => SetValue(IsPartialProperty, value);
    }

    public ICommand? RemoveCommand
    {
        get => GetValue(RemoveCommandProperty);
        set => SetValue(RemoveCommandProperty, value);
    }

    public object? RemoveParameter
    {
        get => GetValue(RemoveParameterProperty);
        set => SetValue(RemoveParameterProperty, value);
    }

    /// <summary>What × does, for its tooltip and screen readers.</summary>
    public string? RemoveName
    {
        get => GetValue(RemoveNameProperty);
        set => SetValue(RemoveNameProperty, value);
    }

    public ICommand? GiveCommand
    {
        get => GetValue(GiveCommandProperty);
        set => SetValue(GiveCommandProperty, value);
    }

    public object? GiveParameter
    {
        get => GetValue(GiveParameterProperty);
        set => SetValue(GiveParameterProperty, value);
    }

    /// <summary>What + does, for its tooltip and screen readers.</summary>
    public string? GiveName
    {
        get => GetValue(GiveNameProperty);
        set => SetValue(GiveNameProperty, value);
    }
}
