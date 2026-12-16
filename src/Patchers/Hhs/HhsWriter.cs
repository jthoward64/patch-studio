// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Hhs;

/// <summary>
/// Writes an armor's heel height as HHS writes one itself (text.cpp CreateHeightFile): a <c>.txt</c> beside each of its addons' meshes holding
/// <c>Height = </c> and the height, the first text file HHS reads.
/// </summary>
internal sealed class HhsWriter(IModlistContext modlist) : IWriter
{
    private readonly Lazy<HhsHeights> _installed = new(() => new HhsHeights(modlist));

    // the armors of the load order using each mesh, found once
    private readonly Lazy<ILookup<string, FormKey>> _users = new(() => Users(modlist));

    public WriterInfo Info { get; } = HhsFramework.Identity.Writer(Strings.WriterDescription);

    // a height HHS reads as one, on an armor with meshes no JSON entry or extra data decides first
    public bool CanExpress(Edit edit, IRecordContext target) =>
        edit.Change is SetField { Field: RecordField.HeelHeight, Value: var height } && height != 0 && double.IsFinite(height) && HhsHeight.Of((float)height) == height
        && Text(height).All(c => char.IsAsciiDigit(c) || c is '.' or '-')
        && target.RecordType == "Armor" && Meshes(target) is { Count: > 0 } meshes && HhsArmors.Addons(target, modlist).SelectMany(a => a.Meshes).All(_installed.Value.TextDecides);

    public WriteResult Write(WriteRequest request)
    {
        var heights = request.Edits.GroupBy(e => e.Target).ToDictionary(g => g.Key, g => ((SetField)g.Last().Change).Value);
        var meshes = heights.Keys.ToDictionary(a => a, a => Meshes(request.Records[a]));
        var wearing = meshes.SelectMany(m => m.Value.Select(mesh => (Mesh: mesh, Armor: m.Key))).ToLookup(m => m.Mesh, m => m.Armor, StringComparer.OrdinalIgnoreCase);
        // a mesh no armor outside the export wears, which every armor of the export wearing it gives one height
        bool Writable(string mesh) => wearing[mesh].Select(a => heights[a]).Distinct().Count() == 1 && _users.Value[mesh].All(heights.ContainsKey);
        var files = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var problems = new List<Problem>();
        foreach (var (armor, height) in heights)
        {
            var writable = meshes[armor].Where(Writable).ToList();
            if (writable.Count == 0)
            {
                problems.Add(new PatcherText(Strings.FormatWriterNoMesh(armor)));
                continue;
            }
            foreach (var mesh in writable)
            {
                files[HhsPaths.Beside(mesh)] = "Height = " + Text(height);
            }
        }
        foreach (var (path, text) in files)
        {
            request.Output.WriteText(path, text);
        }
        return new WriteResult([.. files.Keys], problems);
    }

    // as the shortest text that reads back as the same number, which HHS's pattern takes only without an exponent
    private static string Text(double height) => height.ToString("R", CultureInfo.InvariantCulture);

    private List<string> Meshes(IRecordContext armor) => [.. HhsArmors.Addons(armor, modlist).SelectMany(a => a.Meshes).Select(HhsPaths.Mesh).Distinct(StringComparer.OrdinalIgnoreCase)];

    private static ILookup<string, FormKey> Users(IModlistContext modlist)
    {
        var meshes = (modlist.FormsOf("ArmorAddon") ?? [])
            .Select(f => (Form: f, Record: modlist.Record(f, "ArmorAddon")?.Record as IArmorAddonGetter))
            .Where(a => a.Record is not null)
            .ToDictionary(a => a.Form, a => HhsArmors.Meshes(a.Record!).Select(HhsPaths.Mesh).ToList());
        return (modlist.FormsOf("Armor") ?? [])
            .Select(f => modlist.Record(f, "Armor")?.Record as IArmorGetter).OfType<IArmorGetter>()
            .SelectMany(a => a.Armatures.SelectMany(x => meshes.GetValueOrDefault(x.ArmorAddon.FormKey) ?? []).Select(m => (Mesh: m, Armor: a.FormKey)))
            .Distinct()
            .ToLookup(m => m.Mesh, m => m.Armor, StringComparer.OrdinalIgnoreCase);
    }
}
