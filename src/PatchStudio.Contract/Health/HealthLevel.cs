// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Health;

/// <summary>How a health check or one of its findings stands, from best to worst.</summary>
public enum HealthLevel
{
    /// <summary>Nothing to look at.</summary>
    Ok,

    /// <summary>Worth knowing: listed with its check, raising no alert.</summary>
    Info,

    /// <summary>Advice, or something that may be intended: worth a look, not wrong.</summary>
    Warning,

    /// <summary>Wrong in game.</summary>
    Problem,
}
