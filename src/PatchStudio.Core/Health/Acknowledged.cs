// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Health;

/// <summary>A project's acknowledgements, against what their subjects are now.</summary>
/// <param name="all">The acknowledgements.</param>
/// <param name="stamp">What a subject is now, as <see cref="SubjectStamps"/> gives it.</param>
public sealed class Acknowledged(IReadOnlyList<Acknowledgement> all, Func<Subject, string?> stamp)
{
    private readonly ConcurrentDictionary<Subject, string?> _stamps = new();

    /// <summary>None, as with no project open.</summary>
    public static Acknowledged None { get; } = new([], _ => null);

    /// <summary>The project's acknowledgements against the modlist as it stands.</summary>
    public static Acknowledged Of(Project project, ModlistContext modlist)
    {
        ArgumentNullException.ThrowIfNull(project);
        return new(project.Acknowledged, s => SubjectStamps.Of(modlist, s));
    }

    /// <summary>Whether any acknowledgement covers the finding of the check.</summary>
    /// <param name="check">The check's qualified name.</param>
    /// <param name="finding">The finding.</param>
    public bool Covers(string check, Finding finding) => all.Any(a => Covers(a, check, finding));

    /// <summary>The acknowledgements that cover the finding of the check: its own, its kind's and its check's.</summary>
    /// <param name="check">The check's qualified name.</param>
    /// <param name="finding">The finding.</param>
    public IReadOnlyList<Acknowledgement> Covering(string check, Finding finding) => [.. all.Where(a => Covers(a, check, finding))];

    /// <summary>An acknowledgement of this finding alone, its subjects stamped as they are now.</summary>
    /// <param name="check">The check's qualified name.</param>
    /// <param name="finding">The finding.</param>
    public FindingAcknowledged Of(string check, Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);
        return new(check, finding.Code, finding.Subjects.Distinct().ToDictionary(s => s, StampOf));
    }

    /// <summary>The acknowledgements that cover nothing: their check is gone, or has run and finds nothing they cover.</summary>
    public IReadOnlyList<Acknowledgement> Unused(HealthState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return [.. all.Where(a => state.Checks.FirstOrDefault(c => c.Check.Name == a.Check) is not { } check
            || (check.Result is not null && !check.Findings.Any(f => Covers(a, a.Check, f))))];
    }

    private bool Covers(Acknowledgement acknowledgement, string check, Finding finding) => acknowledgement.Check == check && acknowledgement switch
    {
        CheckAcknowledged => true,
        CodeAcknowledged code => code.Code == finding.Code,
        FindingAcknowledged one => one.Code == finding.Code
            && one.Stamps.Count == finding.Subjects.Distinct().Count()
            && finding.Subjects.All(s => one.Stamps.TryGetValue(s, out var was) && was == StampOf(s)),
    };

    private string? StampOf(Subject subject) => _stamps.GetOrAdd(subject, stamp);
}
