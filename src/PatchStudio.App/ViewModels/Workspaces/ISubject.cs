// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>What the side panels show, such as a record, answering for its own details, meshes and textures; each is read off the UI thread.</summary>
internal interface ISubject
{
    /// <summary>The same for every reading of the same thing; holds nothing read of the modlist.</summary>
    object Key { get; }

    /// <summary>What to call it in a sentence.</summary>
    string Name { get; }

    /// <summary>What heads a panel showing it.</summary>
    string Title { get; }

    Task<InspectedRecord> InspectAsync();

    Task<RecordPreviews> PreviewAsync();

    /// <summary>Its meshes with their shapes and textures.</summary>
    Task<IReadOnlyList<ModelInfo>> ModelsAsync();

    /// <summary>The meshes it is drawn from.</summary>
    Task<IReadOnlyList<ModelFile>> MeshesAsync();

    /// <summary>The body it is worn over.</summary>
    Task<IReadOnlyList<ModelFile>> BodyAsync();

    /// <summary>The mesh shape rays patchers cast for it on a wearer of that sex.</summary>
    Task<IReadOnlyList<RenderPart>> RaysAsync(MaleFemaleGender sex);

    /// <returns>The same thing as the modlist read again has it; null once it is gone.</returns>
    ISubject? In(ProjectSession session);
}
