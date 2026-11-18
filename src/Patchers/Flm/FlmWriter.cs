// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>Writes form list additions as <c>FormList = list|forms</c> lines.</summary>
public sealed class FlmWriter : IWriter
{
    private const int FormsPerLine = 100;

    public WriterInfo Info { get; } = new("flm", "FormList Manipulator", "A _FLM.ini adding forms to form lists at runtime.");

    public bool CanExpress(Edit edit, IRecordContext target) => edit.Change is AddToFormList && target.RecordType == "FormList";

    public WriteResult Write(WriteRequest request)
    {
        var fileName = request.Name + "_FLM.ini";
        Directory.CreateDirectory(request.OutputDirectory);
        var lines = request.Edits.Where(e => e.Change is AddToFormList)
            .GroupBy(e => e.Target)
            .OrderBy(g => FormRefs.Tilde(g.Key), StringComparer.Ordinal)
            .SelectMany(g => g.Select(e => FormRefs.Tilde(((AddToFormList)e.Change).Item)).Distinct().Order(StringComparer.Ordinal).Chunk(FormsPerLine)
                .Select(chunk => $"FormList = {FormRefs.Tilde(g.Key)}|{string.Join(", ", chunk)}"));
        File.WriteAllLines(Path.Combine(request.OutputDirectory, fileName), ["; Written by PatchStudio", .. lines]);
        return new WriteResult([fileName], []);
    }
}
