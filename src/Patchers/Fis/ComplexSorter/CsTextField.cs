// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An element holding a value xEdit shows as text: a string, a number or an enum's name.</summary>
/// <param name="name">Its name as xEdit gives it.</param>
/// <param name="signature">The signature a path may name it by; null for one without.</param>
/// <param name="read">The text under its container's value; null when the record lacks it.</param>
internal sealed class CsTextField(string name, string? signature, Func<object, string?> read) : CsField(name, signature, read)
{
    public override string Text(object value, CsRecord record) => (string)value;
}
