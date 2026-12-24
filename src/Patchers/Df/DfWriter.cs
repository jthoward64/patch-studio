// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Df;

/// <summary>Writes descriptions as <c>_DESC.ini</c> lines by form, each above the priority of the line standing for its form.</summary>
internal sealed class DfWriter(IModlistContext modlist) : IWriter
{
    private readonly Lazy<DfRules> _installed = new(() => DfRules.Read(modlist));

    public WriterInfo Info { get; } = DfFramework.Identity.Writer(Strings.WriterDescription);

    // a bar or line break would end the description early, and nothing goes above the highest priority
    public bool CanExpress(Edit edit, IRecordContext target) =>
        edit.Change is SetDescription { Text: { Length: > 0 } text } && text.IndexOfAny(['|', '\n']) < 0
        && _installed.Value.Standing.GetValueOrDefault(target.FormKey) is not { Priority: int.MaxValue };

    public WriteResult Write(WriteRequest request)
    {
        var lines = request.Edits
            .GroupBy(e => e.Target)
            .Select(g => (Form: g.Key, ((SetDescription)g.Last().Change).Text))
            .OrderBy(d => FormRefs.Tilde(d.Form), StringComparer.Ordinal)
            .Select(d => _installed.Value.Standing.TryGetValue(d.Form, out var standing)
                ? $"{FormRefs.Tilde(d.Form)}|{d.Text}|{(standing.Priority + 1).ToString(CultureInfo.InvariantCulture)}"
                : $"{FormRefs.Tilde(d.Form)}|{d.Text}");
        return WrittenConfigs.WriteRoot(request, DfRules.Tag, lines);
    }
}
