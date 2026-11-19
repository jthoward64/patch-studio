// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>What a session's readers read without waiting on a change, published whole so they never pair parts of two changes.</summary>
/// <param name="Replay">The project's Edits as the actions produce them.</param>
/// <param name="EditVersion">Counts each change to <paramref name="Replay"/>.</param>
/// <param name="Frameworks">The patchers and runtime frameworks.</param>
internal sealed record SessionState(ReplayResult Replay, long EditVersion, SessionFrameworks Frameworks);
