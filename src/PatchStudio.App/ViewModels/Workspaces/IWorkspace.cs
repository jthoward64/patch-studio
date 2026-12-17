// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>What the main window shows while a layer of some type is active: a list, an editor for what is picked in it, and what the side
/// panels follow.</summary>
internal interface IWorkspace
{
    /// <returns>Whether it is the one for the layer; null when the project has no active layer.</returns>
    bool Takes(RulesLayer? layer);

    IWorkspaceList List { get; }

    string ListTitle { get; }

    object Editor { get; }

    string EditorTitle { get; }

    /// <summary>Whether the editor is in view; one out of view does no work.</summary>
    bool IsEditorShown { set; }

    /// <summary>What is in focus; null for nothing.</summary>
    ISubject? Focused { get; }

    /// <summary>What comes into focus from now on, and the same again whenever a change may show it otherwise.</summary>
    IObservable<ISubject> Focuses { get; }

    /// <summary>Shows the active layer as it stands, one of its own; called whenever that may have changed.</summary>
    void Follow(RulesLayer? layer);

    /// <summary>Told when another is shown instead, so what only it needs need not run.</summary>
    void Leave();

    /// <summary>Shows in its list and editor what they did, as the modlist read again has it.</summary>
    Task MoveAsync();
}

/// <summary>A workspace's list, stepped through with the keyboard and the mouse's back and forward buttons.</summary>
internal interface IWorkspaceList
{
    ReactiveCommand<Unit, int> SelectNext { get; }

    ReactiveCommand<Unit, int> SelectPrevious { get; }

    /// <summary>Flags the selected done, then selects the next; null where nothing is flagged.</summary>
    ReactiveCommand<Unit, int>? DoneAndNext { get; }

    /// <summary>Flags the selected done, then selects the previous; null where nothing is flagged.</summary>
    ReactiveCommand<Unit, int>? DoneAndPrevious { get; }
}
