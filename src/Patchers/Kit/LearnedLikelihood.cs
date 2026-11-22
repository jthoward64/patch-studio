// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>How likely a <see cref="CoverageModel"/> rates a keyword; the recipe gives the value, as it reads no checks of its own.</summary>
public sealed record LearnedLikelihood() : CoverageMeasure("")
{
    public override IReadOnlyList<CoverageCheck> Checks => [];

    public override double? Value(CoverageReadings readings) => null;

    public override string Describe(double? value) => Strings.FormatCoverageLearned(Percent(value));
}
