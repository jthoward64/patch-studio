// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.MeshShape;

/// <summary>The mesh shape patchers measure for a record, to see what their checks met.</summary>
public static class MeshShapeDebug
{
    /// <summary>Runs the patchers' Recipes on the record as suggestions see it, then gives every mesh shape result cast for it but <see cref="PoorFit"/>'s.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The record, read through <see cref="ProjectSession.Contexts"/>.</param>
    /// <param name="sex">Whose meshes.</param>
    public static IReadOnlyList<MeshShapeResult> Results(ProjectSession session, IRecordContext record, MaleFemaleGender sex)
    {
        if (session.Modlist.MeshShape is not SessionMeshShape meshShape)
        {
            return [];
        }
        var effective = session.Effective([record]).Single();
        var ask = RecipeAsk.Shown(session.Modlist) with { Running = true, Sex = sex };
        foreach (var recipe in session.Patchers.Recipes)
        {
            _ = Untrusted.Try(() => recipe.Recipe.Suggest(effective, ask).ToList());
        }
        return [.. meshShape.Results(record, sex).Where(r => r.Check.Origin is not SeenSkin)];
    }
}
