// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A print of a set of what layers assert on records that does not depend on their order: each one's hash summed, wrapping, and how many there are.</summary>
internal readonly record struct StepsPrint(ulong High, ulong Low, int Count)
{
    public StepsPrint Plus(StepsPrint other) => new(unchecked(High + other.High), unchecked(Low + other.Low), Count + other.Count);

    public StepsPrint Minus(StepsPrint other) => new(unchecked(High - other.High), unchecked(Low - other.Low), Count - other.Count);

    /// <summary>One layer's step's print: its record and what it asserts there, the same in every session.</summary>
    public static StepsPrint Of(FormKey record, LayerOp op)
    {
        var what = op.Change is { } change
            ? ChangeXml.ToXml(change).ToString(SaveOptions.DisableFormatting)
            : $"mask:{string.Join(',', (op.Masked ?? []).Select(p => p.ToString()).Order(StringComparer.Ordinal))}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{record}\n{what}"));
        return new(BinaryPrimitives.ReadUInt64LittleEndian(hash), BinaryPrimitives.ReadUInt64LittleEndian(hash.AsSpan(8)), 1);
    }
}
