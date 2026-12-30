// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Health;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Health;

/// <summary>A finding of a check, as listed under it.</summary>
/// <param name="Check">The check's qualified name.</param>
/// <param name="Finding">The finding.</param>
/// <param name="Key">Tells it from the check's other findings of its kind: what it is about, and which of those about the same it is.</param>
/// <param name="Mark">Whether the user set it aside, so it neither colours the button nor counts.</param>
/// <param name="Named">What it is about, each by name.</param>
/// <param name="Rows">What its details list: what it is about with what is wrong with each, or the reasons over the lines each is for.</param>
/// <param name="Kind">Its kind's name; null when it has none.</param>
/// <param name="Place">Where its rule was read, file and line; null for a rule of the project's own or none.</param>
/// <param name="Line">That line as written; null with no place.</param>
/// <param name="File">That file on disk to open; null when it is not loose.</param>
internal sealed record FindingRowViewModel(
    string Check, Finding Finding, string Key, FindingMark Mark, IReadOnlyList<string> Named, IReadOnlyList<SubjectRowViewModel> Rows, string? Kind = null, string? Place = null, string? Line = null, string? File = null)
{
    public bool IsAcknowledged => Mark != FindingMark.None;

    public bool IsIgnored => Mark == FindingMark.Ignored;

    /// <summary>What Ignore This Kind takes.</summary>
    public (string Check, string Code) Ignoring => (Check, Finding.Code);

    /// <summary>What is at fault, or the whole text when no one thing is.</summary>
    public string Label => Place ?? (HasCulprit ? Named[0] : Text);

    /// <summary>How many things it covers beside what is at fault; null for none.</summary>
    public int? Covered => HasCulprit && Named.Count > 1 ? Named.Count - 1 : null;

    /// <summary>Its rows, a name a line with its details under it, to copy; null when it has none.</summary>
    public string? SubjectList => Rows.Count == 0 ? null : string.Join('\n', Rows.Select(s => s.Listed));

    public string Glyph => HealthGlyph.Of(Finding.Level);

    public bool IsWarning => Finding.Level == HealthLevel.Warning;

    public bool IsProblem => Finding.Level == HealthLevel.Problem;

    public string Text => ProblemText.Of(Finding.Problem);

    /// <summary>The records it lists, to select together; empty when it lists none or offers to open its one.</summary>
    public IReadOnlyList<FormKey> Records => Finding.Action is OpenRecord ? [] : [.. Finding.Subjects.OfType<RecordSubject>().Select(s => s.Record).Distinct()];

    /// <summary>The fix's button; null when nothing can fix it.</summary>
    public string? ActionText => Finding.Action is { } action ? FindingActionText.Of(action) : null;

    /// <summary>The button that lists it again.</summary>
    public string RestoreText => IsIgnored ? Strings.HealthStopIgnoring : Strings.HealthUnacknowledge;

    // a plugin, mod, file or layer over the things of another type it affects, or on its own
    private bool HasCulprit => Finding.Subjects.Count > 0 && Finding.Subjects.Skip(1).All(s => s.GetType() != Finding.Subjects[0].GetType());
}
