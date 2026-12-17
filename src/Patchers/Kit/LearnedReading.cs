// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// A model's likelihood for one keyword as mesh shape is asked for it and keeps it: by everything it depends on besides
/// the meshes, so the likelihood is kept and the cloth readings behind it are not.
/// </summary>
/// <param name="Head">The model's keyword.</param>
/// <param name="Model">Which model, by <see cref="MeshShapeModel.Id"/>.</param>
/// <param name="Wearer">The wearer's sex.</param>
/// <param name="About">What else of the record the model reads, as <see cref="MeshShapeFeatures.About"/> names it, in order.</param>
public sealed record LearnedReading(string Head, string Model, MaleFemaleGender Wearer, string About);
