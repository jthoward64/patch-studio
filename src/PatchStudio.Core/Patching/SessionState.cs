// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>What a session's readers read without waiting on a change, published whole so they never pair parts of two changes.</summary>
/// <param name="Replay">The project's Edits as the actions produce them.</param>
/// <param name="EditsOn">The Edits of <paramref name="Replay"/> by record.</param>
/// <param name="EditVersion">Counts each change to <paramref name="Replay"/>.</param>
/// <param name="Frameworks">The patchers and runtime frameworks.</param>
internal sealed record SessionState(ReplayResult Replay, ILookup<FormKey, Edit> EditsOn, long EditVersion, SessionFrameworks Frameworks);
