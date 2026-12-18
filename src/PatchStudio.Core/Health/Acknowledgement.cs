// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.Core.Health;

/// <summary>Findings the user has seen and set aside, which stay listed but neither colour the health button nor notify.</summary>
/// <param name="Check">The check's qualified name.</param>
public closed record Acknowledgement(string Check);

/// <summary>Every finding of a check.</summary>
/// <param name="Check">The check's qualified name.</param>
public sealed record CheckAcknowledged(string Check) : Acknowledgement(Check);

/// <summary>Every finding of one code of a check.</summary>
/// <param name="Check">The check's qualified name.</param>
/// <param name="Code">The finding's code.</param>
public sealed record CodeAcknowledged(string Check, string Code) : Acknowledgement(Check);

/// <summary>One finding, while the plugins, mods and files it names stay as they were.</summary>
/// <param name="Check">The check's qualified name.</param>
/// <param name="Code">The finding's code.</param>
/// <param name="Stamps">Each of its subjects with its stamp when acknowledged; null for a record or a layer, which never lapse it.</param>
public sealed record FindingAcknowledged(string Check, string Code, IReadOnlyDictionary<Subject, string?> Stamps) : Acknowledgement(Check)
{
    public bool Equals(FindingAcknowledged? other) =>
        base.Equals(other) && Code == other.Code && Stamps.Count == other.Stamps.Count && Stamps.All(s => other.Stamps.TryGetValue(s.Key, out var stamp) && stamp == s.Value);

    public override int GetHashCode() => HashCode.Combine(Check, Code, Stamps.Count);
}
