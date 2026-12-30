// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.ViewModels.Health;

/// <summary>What of the checks and their findings is listed.</summary>
/// <param name="Search">Words that must all be in a finding's text, place, kind, check, what it is about or the details of that; none lists all.</param>
/// <param name="Layer">The layer the findings must be about, by its ID; null for any.</param>
/// <param name="Levels">The levels listed.</param>
/// <param name="SetAside">Whether the ones the user acknowledged or ignored are listed.</param>
internal sealed record HealthFilter(IReadOnlyList<string> Search, string? Layer, IReadOnlySet<HealthLevel> Levels, bool SetAside)
{
    private static readonly HealthLevel[] AllLevels = [HealthLevel.Info, HealthLevel.Warning, HealthLevel.Problem];

    /// <summary>Whether the search and layer take the finding, whatever its level.</summary>
    public bool Finds(CheckRowViewModel check, FindingRowViewModel finding) =>
        (Layer is null || finding.Finding.Subjects.Contains(new LayerSubject(Layer)))
        && Search.All(w => Has(check.Title, w) || Has(finding.Kind, w) || Has(finding.Text, w) || Has(finding.Place, w) || Has(finding.Line, w) || finding.Named.Any(n => Has(n, w)) || finding.Rows.Any(r => Has(r.Name, w) || r.Details.Any(d => Has(d.Text, w) || Has(d.Code, w))));

    /// <summary>Whether a finding the search and layer take is listed.</summary>
    public bool Lists(FindingRowViewModel finding) => Levels.Contains(finding.Finding.Level) && (SetAside || !finding.IsAcknowledged);

    /// <summary>Whether a check is listed with none of its findings.</summary>
    public bool ListsAlone(CheckRowViewModel check) =>
        Layer is null && Search.All(w => Has(check.Title, w)) && (check.HasFailed ? Levels.Contains(check.Level) : AllLevels.All(Levels.Contains));

    private static bool Has(string? text, string word) => text?.Contains(word, StringComparison.CurrentCultureIgnoreCase) == true;
}
