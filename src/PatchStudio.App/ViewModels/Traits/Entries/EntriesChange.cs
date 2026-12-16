// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>A change the user makes by hand, worked out for the selected records as runtime frameworks leave them.</summary>
/// <param name="records">The selected records, as the load order leaves them.</param>
/// <param name="hand">The project's Edits, and those of the layer a step goes into.</param>
/// <param name="baseline">What runtime frameworks do to a record.</param>
/// <param name="modlist">The modlist, for keywords.</param>
/// <param name="writers">The installed writers.</param>
internal delegate ManualEditStep EntriesChange(
    IReadOnlyList<IRecordContext> records, HandEdits hand, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline, IModlistContext modlist, IReadOnlyList<IWriter> writers);
