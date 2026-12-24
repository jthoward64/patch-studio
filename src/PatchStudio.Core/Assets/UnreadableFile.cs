// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Assets;

public enum FileKind
{
    Ba2,
    Swf,
    Dds,
    Nif,
    Svg,
}

public enum FileFault
{
    WrongFormat,
    NoNameTable,
    LzmaCompressed,
    TagPastEnd,
    UnterminatedString,
    EndsInsideTag,
    UnknownFillStyle,
    UnknownBitmapFormat,
    BitmapTooShort,
    DoesNotParse,
}

/// <summary>A game file that is not what its kind should be, or that PatchStudio cannot read.</summary>
/// <param name="Path">The file, when the reader knows it.</param>
/// <param name="Kind">What kind of file it should be.</param>
/// <param name="Fault">What is wrong.</param>
/// <param name="Code">For <see cref="FileFault.UnknownFillStyle"/> and <see cref="FileFault.UnknownBitmapFormat"/>, the unknown value.</param>
public sealed record UnreadableFile(string? Path, FileKind Kind, FileFault Fault, int? Code = null) : Problem;
