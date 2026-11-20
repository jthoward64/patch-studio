// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia.Data.Converters;

namespace PatchStudio.Views;

/// <summary>Whether two bound values are the same object.</summary>
internal sealed class SameObject : IMultiValueConverter
{
    public static readonly SameObject Instance = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [var first, var second] && first is not null && ReferenceEquals(first, second);
}
