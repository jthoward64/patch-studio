// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>What is wrong with a layer's choices.</summary>
/// <param name="Layer">The layer's ID.</param>
public abstract record BuildProblem(string Layer)
{
    /// <summary>Whether something chosen is not built for it.</summary>
    public virtual bool Stops => true;
}

/// <summary>No preset is chosen.</summary>
public sealed record NoPreset(string Layer) : BuildProblem(Layer);

/// <summary>The modlist has the preset no longer.</summary>
public sealed record PresetGone(string Layer, PresetId Preset) : BuildProblem(Layer);

/// <summary>The modlist has the group no longer.</summary>
public sealed record GroupGone(string Layer, string Group) : BuildProblem(Layer);

/// <summary>The modlist has outfits for the body no longer.</summary>
public sealed record BodyGone(string Layer, BodyType Body) : BuildProblem(Layer);

/// <summary>The modlist has the outfit no longer.</summary>
public sealed record OutfitGone(string Layer, OutfitId Outfit) : BuildProblem(Layer);

/// <summary>The modlist lacks the mesh the outfit is made from.</summary>
public sealed record MeshGone(string Layer, Outfit Outfit) : BuildProblem(Layer);

/// <summary>Several outfits chosen alike write one file; choosing one of them by itself settles it.</summary>
/// <param name="Layer">The layer's ID.</param>
/// <param name="Output">What they write, as <see cref="Outfit.Output"/> has it.</param>
/// <param name="Outfits">The outfits.</param>
public sealed record OutfitsTied(string Layer, string Output, IReadOnlyList<Outfit> Outfits) : BuildProblem(Layer);

/// <summary>The modlist lacks a base project of the outfit, which is built as it was saved then.</summary>
public sealed record BaseGone(string Layer, Outfit Outfit) : BuildProblem(Layer)
{
    /// <inheritdoc/>
    public override bool Stops => false;
}

/// <summary>The modlist lacks data of some of the outfit's sliders, which do nothing then.</summary>
public sealed record SlidersGone(string Layer, Outfit Outfit) : BuildProblem(Layer)
{
    /// <inheritdoc/>
    public override bool Stops => false;
}
