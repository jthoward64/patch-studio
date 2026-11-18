// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Bos;

/// <summary>Writes placed references' base swaps as <c>[References]</c> lines and their position, rotation, scale and starting disabled as
/// <c>[Transforms]</c> lines keyed by the reference; lines carried as written go back under their sections.</summary>
public sealed class BosWriter : IWriter
{
    private static readonly RecordField[] Position = [RecordField.PositionX, RecordField.PositionY, RecordField.PositionZ];
    private static readonly RecordField[] Rotation = [RecordField.RotationX, RecordField.RotationY, RecordField.RotationZ];

    public WriterInfo Info { get; } = new(BosConfig.Framework, "Base Object Swapper", "A _SWAP.ini swapping placed references' bases and moving them at runtime.");

    public bool CanExpress(Edit edit, IRecordContext target) => target.RecordType is "PlacedObject" or "PlacedNpc" && edit.Change switch
    {
        SetLink { Link: RecordLink.BaseObject, Value: not null } => true,
        SetField or AddToField or MultiplyField => Field(edit.Change) is { } field && (Position.Contains(field) || Rotation.Contains(field) || field == RecordField.Scale),
        SetRecordFlag { Flag: RecordFlagKind.InitiallyDisabled } => true,
        FrameworkAction { Framework: BosConfig.Framework } => true,
        _ => false,
    };

    public WriteResult Write(WriteRequest request)
    {
        var sections = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        void Add(string section, string line)
        {
            if (!sections.TryGetValue(section, out var lines))
            {
                sections[section] = lines = [with(StringComparer.Ordinal)];
            }
            lines.Add(line);
        }
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            foreach (var action in edits.Select(e => e.Change).OfType<FrameworkAction>())
            {
                Add(action.Key, action.Value);
            }
            if (!request.Records.TryGetValue(edits.Key, out var target))
            {
                continue;
            }
            var effective = EffectiveRecord.Of(target, [.. edits.Where(e => e.Change is not FrameworkAction)]);
            var key = Reference(edits.Key);
            if (effective.Links.GetValueOrDefault(RecordLink.BaseObject) is { } swapped)
            {
                Add("References", $"{key}|{Reference(swapped)}");
            }
            if (Properties(target, effective) is { Length: > 0 } properties)
            {
                Add("Transforms", $"{key}|{properties}");
            }
        }
        var fileName = request.Name + "_SWAP.ini";
        Directory.CreateDirectory(request.OutputDirectory);
        File.WriteAllLines(
            Path.Combine(request.OutputDirectory, fileName),
            ["; Written by PatchStudio", .. sections.SelectMany(s => (IEnumerable<string>)[$"[{s.Key}]", .. s.Value])]);
        return new WriteResult([fileName], []);
    }

    // pos and rot set all three axes, so axes not changed keep the reference's own; rotation in degrees, scale in percent
    private static string Properties(IRecordContext target, EffectiveRecord effective)
    {
        double Final(RecordField field) => effective.Fields.TryGetValue(field, out var value) ? value : target.Field(field) ?? 0;
        static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        List<string> parts = [];
        if (Position.Any(effective.Fields.ContainsKey))
        {
            parts.Add($"pos({string.Join(',', Position.Select(f => Number(Final(f))))})");
        }
        if (Rotation.Any(effective.Fields.ContainsKey))
        {
            parts.Add($"rot({string.Join(',', Rotation.Select(f => Number(Final(f) * 180 / Math.PI)))})");
        }
        if (effective.Fields.TryGetValue(RecordField.Scale, out var scale))
        {
            parts.Add($"scaleA({Number(Math.Round(scale * 100))})");
        }
        if (effective.Flags.TryGetValue(RecordFlagKind.InitiallyDisabled, out var disabled))
        {
            parts.Add(disabled ? "flags(0x00000800)" : "flagsC(0x00000800)");
        }
        return string.Join(',', parts);
    }

    private static RecordField? Field(Change change) => change switch
    {
        SetField set => set.Field,
        AddToField add => add.Field,
        MultiplyField multiply => multiply.Field,
        _ => null,
    };

    // HEX~Plugin, the ID local to the plugin
    private static string Reference(FormKey form) => $"0x{form.ID:X}~{form.ModKey.FileName}";
}
