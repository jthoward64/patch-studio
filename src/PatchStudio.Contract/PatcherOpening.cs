// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A patcher opened for one modlist: what it offers there, or why it offers nothing.</summary>
public sealed record PatcherOpening
{
    private PatcherOpening(IPatcherSession? session, string? reason) => (Session, Reason) = (session, reason);

    /// <summary>What the patcher offers; null when it did not open.</summary>
    public IPatcherSession? Session { get; }

    /// <summary>Why it did not open, for the user, such as another game or a framework not installed; null when it opened.</summary>
    public string? Reason { get; }

    /// <param name="session">What the patcher offers for the modlist.</param>
    public static PatcherOpening Opened(IPatcherSession session) => new(session, null);

    /// <param name="reason">Why, for the user, such as <c>Needs SkyUI</c>.</param>
    public static PatcherOpening NotOpened(string reason) => new(null, reason);
}
