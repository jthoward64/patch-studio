// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Export;

/// <param name="Files">Paths written, relative to the output folder.</param>
/// <param name="Problems">What was not written and why.</param>
public sealed record ExportResult(IReadOnlyList<string> Files, IReadOnlyList<string> Problems);

public static class Exporter
{
    /// <summary>Runs each writer in the plan; one that fails is reported and the rest still write.</summary>
    /// <param name="plan">Which writer writes which Edits.</param>
    /// <param name="records">The records the Edits target.</param>
    /// <param name="modlist">The modlist exported from.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="name">Base name for the files written.</param>
    public static ExportResult Export(
        ExportPlan plan, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, string outputDirectory, string name)
    {
        var files = new List<string>();
        var problems = plan.Unexpressed.Select(e => $"{e.Edit}: no chosen format can express this").ToList();
        foreach (var assignment in plan.Assignments)
        {
            var request = new WriteRequest([.. assignment.Edits.Select(e => e.Edit)], records, modlist, outputDirectory, name);
            if (Untrusted.Try(() => assignment.Writer.Write(request), out var error) is { } result)
            {
                files.AddRange(result.Files);
                problems.AddRange(result.Problems.Select(p => $"{assignment.Writer.Info.DisplayName}: {p}"));
            }
            else
            {
                problems.Add($"{assignment.Writer.Info.DisplayName} failed: {error?.Message}");
            }
        }
        return new ExportResult(files, problems);
    }
}
