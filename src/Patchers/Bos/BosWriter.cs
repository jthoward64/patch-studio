// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>Writes placed references' base swaps as <c>[References]</c> lines and their position, rotation, scale and starting disabled as
/// <c>[Transforms]</c> lines keyed by the reference; lines carried as written go back under their sections.</summary>
public sealed class BosWriter : IWriter
{
    private readonly BosVersion _version;

    internal BosWriter(BosVersion version) => _version = version;

    private const string Separators = "~";

    private static readonly RecordField[] Position = [RecordField.PositionX, RecordField.PositionY, RecordField.PositionZ];
    private static readonly RecordField[] Rotation = [RecordField.RotationX, RecordField.RotationY, RecordField.RotationZ];

    public WriterInfo Info { get; } = BosFramework.Identity.Writer(Strings.WriterDescription);

    public bool CanExpress(Edit edit, IRecordContext target) => target.RecordType is "PlacedObject" or "PlacedNpc" && FormRefs.Writable(target.FormKey, Separators) && edit.Change switch
    {
        SetLink { Link: RecordLink.BaseObject, Value: { } swapped } => FormRefs.Writable(swapped, Separators),
        SetField or AddToField or MultiplyField => Field(edit.Change) is { } field && (Position.Contains(field) || Rotation.Contains(field) || field == RecordField.Scale),
        SetRecordFlag { Flag: RecordFlagKind.InitiallyDisabled } => _version.PropertyRules.ClearFlags is not null,
        FrameworkAction { Framework: BosFramework.Id } => true,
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
        var problems = new List<Problem>();
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            foreach (var action in edits.Select(e => e.Change).OfType<FrameworkAction>())
            {
                Add(action.Key, action.Value);
            }
            if (!request.Records.TryGetValue(edits.Key, out var target))
            {
                if (edits.Any(e => e.Change is not FrameworkAction))
                {
                    problems.Add(new NotWritable(edits.Key));
                }
                continue;
            }
            var effective = EffectiveContext.Of(target, [.. edits.Where(e => e.Change is not FrameworkAction)], request.Modlist);
            var key = FormRefs.Tilde(edits.Key);
            if (effective.ChangedLinks.GetValueOrDefault(RecordLink.BaseObject) is { } swapped)
            {
                Add("References", $"{key}|{FormRefs.Tilde(swapped)}");
            }
            if (Properties(target, effective, _version.PropertyRules) is { Length: > 0 } properties)
            {
                Add("Transforms", $"{key}|{properties}");
            }
        }
        return WrittenConfigs.WriteRoot(request, BosFiles.Tag, sections.SelectMany(s => (IEnumerable<string>)[$"[{s.Key}]", .. s.Value]), problems, _version.Folder);
    }

    // pos and rot set all three axes, so axes not changed keep the reference's own; rotation in degrees, scale in percent
    private static string Properties(IRecordContext target, EffectiveContext effective, BosPropertyRules rules)
    {
        double Final(RecordField field) => effective.ChangedFields.TryGetValue(field, out var value) ? value : target.Field(field) ?? 0;
        static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        List<string> parts = [];
        if (Position.Any(effective.ChangedFields.ContainsKey))
        {
            parts.Add($"pos({string.Join(',', Position.Select(f => Number(Final(f))))})");
        }
        if (Rotation.Any(effective.ChangedFields.ContainsKey))
        {
            parts.Add($"rot({string.Join(',', Rotation.Select(f => Number(Final(f) * 180 / Math.PI)))})");
        }
        if (effective.ChangedFields.TryGetValue(RecordField.Scale, out var scale))
        {
            parts.Add(rules.Absolute ? $"scaleA({Number(Math.Round(scale * 100))})" : $"scale({Number(Factor(target.Field(RecordField.Scale) ?? 1, scale))})");
        }
        if (rules.ClearFlags is not null && effective.ChangedFlags.TryGetValue(RecordFlagKind.InitiallyDisabled, out var disabled))
        {
            parts.Add(disabled ? "flags(0x00000800)" : "flagsC(0x00000800)");
        }
        return string.Join(',', parts);
    }

    // the reference's scale is a whole percent, which the game multiplies and cuts short, so a factor that falls just under aims past the middle
    private static double Factor(double from, double to)
    {
        var (percent, wanted) = (Math.Round(from * 100), Math.Round(to * 100));
        return (int)((float)percent * (float)(wanted / percent)) == (int)wanted ? wanted / percent : (wanted + 0.5) / percent;
    }

    private static RecordField? Field(Change change) => change switch
    {
        SetField set => set.Field,
        AddToField add => add.Field,
        MultiplyField multiply => multiply.Field,
        _ => null,
    };
}
