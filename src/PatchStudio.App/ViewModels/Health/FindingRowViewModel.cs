// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Health;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Health;

/// <summary>A finding of a check, as listed under it.</summary>
/// <param name="Check">The check's qualified name.</param>
/// <param name="Finding">The finding.</param>
/// <param name="Details">What it is about, by name; null when it names nothing.</param>
/// <param name="IsAcknowledged">Whether the user acknowledged it, so it neither colours the button nor counts.</param>
/// <param name="Named">What it is about, each by name.</param>
/// <param name="Place">Where its rule was read, file and line; null for a rule of the project's own or none.</param>
/// <param name="Line">That line as written; null with no place.</param>
/// <param name="File">That file on disk to open; null when it is not loose.</param>
internal sealed record FindingRowViewModel(
    string Check, Finding Finding, string? Details, bool IsAcknowledged, IReadOnlyList<string> Named, string? Place = null, string? Line = null, string? File = null)
{
    /// <summary>What it is about, a name a line, to copy; null when it names nothing.</summary>
    public string? SubjectList => Named.Count == 0 ? null : string.Join('\n', Named);

    public string Glyph => HealthGlyph.Of(Finding.Level);

    public bool IsWarning => Finding.Level == HealthLevel.Warning;

    public bool IsProblem => Finding.Level == HealthLevel.Problem;

    public string Text => ProblemText.Of(Finding.Problem);

    /// <summary>The records it lists, to select together; empty when it lists none or offers to open its one.</summary>
    public IReadOnlyList<FormKey> Records => Finding.Action is OpenRecord ? [] : [.. Finding.Subjects.OfType<RecordSubject>().Select(s => s.Record).Distinct()];

    /// <summary>The fix's button; null when nothing can fix it.</summary>
    public string? ActionText => Finding.Action is { } action ? FindingActionText.Of(action) : null;
}
