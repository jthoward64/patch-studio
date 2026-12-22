// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Serialization;

namespace PatchStudio.BodySlide.Helper;

/// <summary>What the helper is asked to build.</summary>
/// <param name="Fallout">Whether it is for Fallout 4, else for Skyrim Special Edition.</param>
/// <param name="Folder">BodySlide's folder, relative to the data folder.</param>
/// <param name="Output">The folder to write into, as if it were the data folder.</param>
/// <param name="Outfits">The outfits.</param>
internal sealed record BuildRequest(bool Fallout, string Folder, string Output, IReadOnlyList<RequestedOutfit> Outfits);

/// <param name="Project">The path of its slider set file under <c>SliderSets</c>.</param>
/// <param name="Name">Its name there.</param>
/// <param name="Path">What it writes, relative to the data folder, without weight or extension.</param>
/// <param name="Files">The files it is made from, slider set files too, by path relative to the data folder, and where they are.</param>
/// <param name="Sliders">The preset, in percent; null for an end it does not set.</param>
/// <param name="Zaps">The zaps the user set.</param>
/// <param name="Morphs">Whether its morph file is built too.</param>
internal sealed record RequestedOutfit(
    string Project, string Name, string Path, IReadOnlyDictionary<string, string> Files, IReadOnlyDictionary<string, RequestedSlider> Sliders, IReadOnlyDictionary<string, bool> Zaps,
    bool Morphs);

internal sealed record RequestedSlider(float? Small, float? Big);

[JsonSerializable(typeof(BuildRequest))]
internal sealed partial class BuildRequestJson : JsonSerializerContext;
