// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <param name="Label">Which model, such as "Female, Armor addon IronCuirassAA".</param>
/// <param name="Path">Relative to the data folder, such as <c>Meshes/armor/iron/cuirass_1.nif</c>.</param>
public sealed record ModelFile(string Label, string Path);
