// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>What produced an Edit.</summary>
public closed record EditOrigin
{
    /// <summary>The project's rule that makes the Edit, whether a plugin or a framework applies it; null for a framework's own rule.</summary>
    public ProjectOrigin? Own() => this switch
    {
        ProjectOrigin project => project,
        LayerOrigin layer => layer.Project,
        _ => null,
    };
}

/// <summary>A rule of the project's own made the Edit, by hand or through a Trait it applies.</summary>
/// <param name="Rule">The rule; for a Trait, the one that last applied it.</param>
/// <param name="Trait">The Trait's qualified name; null for an Edit the rule makes itself, such as one the user made directly on a record.</param>
/// <param name="Recipe">The Recipe that applied the Trait, if one did.</param>
/// <param name="Layer">The ID of the layer holding the rule; null for a rule replayed outside any layer.</param>
public sealed record ProjectOrigin(Contract.Rules.Rule Rule, string? Trait = null, string? Recipe = null, string? Layer = null) : EditOrigin
{
    /// <summary>Whether the rule makes the Edit itself rather than through a Trait.</summary>
    public bool ByHand => Trait is null;
}

/// <summary>A runtime framework makes the Edit in game.</summary>
/// <param name="Framework">The framework's name.</param>
/// <param name="Rule">The installed rule that decides it.</param>
/// <param name="Mod">The mod that installs the rule's file; null when no mod does, such as a file in the game folder.</param>
public sealed record RuntimeOrigin(string Framework, Contract.RuleSource Rule, string? Mod) : EditOrigin;

/// <summary>An Edit a framework applies in game from a layer of the project's it reads as written.</summary>
/// <param name="Project">The rule of the layer's that makes it.</param>
/// <param name="Runtime">The line of the written layer the framework applies it from.</param>
public sealed record LayerOrigin(ProjectOrigin Project, RuntimeOrigin Runtime) : EditOrigin
{
    /// <summary>The layer's ID.</summary>
    public string? Layer => Project.Layer;
}

/// <param name="Edit">The Edit.</param>
/// <param name="Origin">What produced it.</param>
public sealed record AppliedEdit(Contract.Edits.Edit Edit, EditOrigin Origin)
{
    /// <summary>An Edit made directly on its record: a rule of the project's own filtered to that record.</summary>
    public static AppliedEdit Manual(Contract.Edits.Edit edit) => new(edit, new ProjectOrigin(Contract.Rules.Rule.For(edit)));
}
