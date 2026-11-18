// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia.Controls.Templates;
using Avalonia.Data.Converters;

namespace PatchStudio.Views.Traits;

/// <summary>The row template for a group of Traits, from whether the group is radios.</summary>
internal sealed class RowTemplates : IValueConverter
{
    public IDataTemplate? Check { get; set; }

    public IDataTemplate? Radio { get; set; }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is true ? Radio : Check;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
