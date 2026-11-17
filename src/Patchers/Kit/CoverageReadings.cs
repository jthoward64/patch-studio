// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>What measures read for one armor on a wearer of one sex.</summary>
/// <param name="Result">Each check's result.</param>
/// <param name="HeelHeight">How far a heels framework raises the wearer; null when none does or it is not known.</param>
public sealed record CoverageReadings(Func<CoverageCheck, CoverageResult> Result, Func<float?>? HeelHeight = null);
