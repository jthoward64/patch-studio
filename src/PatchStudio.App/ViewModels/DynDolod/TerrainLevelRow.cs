// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>How one level of distant terrain is made.</summary>
/// <param name="level">The level; a higher one is further away.</param>
/// <param name="value">What an option of it is set to.</param>
internal sealed class TerrainLevelRow(int level, Func<string, string> value) : ReactiveObject
{
    private const string QualityOption = "Quality";
    private const string ColorOption = "DiffuseSize";
    private const string NormalOption = "NormalSize";

    private static readonly string[] AllQualities = ["0", "1", "2", "3", "4", "5", "6", "8", "10", "15", "20", "25", "30"];
    private static readonly string[] AllSizes = ["128", "256", "512", "1024", "2048", "4096"];

    public string Name { get; } = Formats.Format(Formats.TerrainLevelName, level);

    public IReadOnlyList<string> Qualities { get; } = With(AllQualities, value(QualityOption));

    public IReadOnlyList<string> Colors { get; } = With(AllSizes, value(ColorOption));

    public IReadOnlyList<string> Normals { get; } = With(AllSizes, value(NormalOption));

    public string Quality
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = value(QualityOption);

    public string Color
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = value(ColorOption);

    public string Normal
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = value(NormalOption);

    /// <summary>What it sets, by the name xLODGen has for it.</summary>
    public IEnumerable<(string Option, string Value)> Sets =>
        [(TerrainOptions.Of(QualityOption, level), Quality), (TerrainOptions.Of(ColorOption, level), Color), (TerrainOptions.Of(NormalOption, level), Normal)];

    // one set in xLODGen itself can be another
    private static string[] With(string[] all, string value) => all.Contains(value, StringComparer.Ordinal) ? all : [value, .. all];
}
