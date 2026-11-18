// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A change the user makes by hand, worked out for the selected records.</summary>
/// <param name="records">The selected records, as the load order leaves them.</param>
/// <param name="replay">The project's Edits.</param>
/// <param name="modlist">The modlist, for keywords.</param>
/// <param name="writers">The installed writers.</param>
internal delegate ManualEditStep ManualChange(IReadOnlyList<IRecordContext> records, ReplayResult replay, IModlistContext modlist, IReadOnlyList<IWriter> writers);
