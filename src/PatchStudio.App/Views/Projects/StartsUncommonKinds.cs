// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia.Data.Converters;
using PatchStudio.Core.Records;

namespace PatchStudio.Views.Projects;

/// <summary>Whether a record type, among the types a picker shows, is the first one patches seldom change after one they often do.</summary>
internal sealed class StartsUncommonKinds : IMultiValueConverter
{
    public static readonly StartsUncommonKinds Instance = new();

    // values: the type, then the types shown in order
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [RecordKind { Common: false } kind, IReadOnlyList<object> shown]
        && shown.Zip(shown.Skip(1)).Any(p => ReferenceEquals(p.Second, kind) && p.First is RecordKind { Common: true });
}
