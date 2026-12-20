// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>A project's workspaces and the one shown, which the active layer decides.</summary>
internal sealed class WorkspaceSwitch : ReactiveObject
{
    private readonly IReadOnlyList<IWorkspace> _workspaces;

    /// <param name="workspaces">The workspaces, the first that takes a layer being its own; the last takes every layer.</param>
    public WorkspaceSwitch(IReadOnlyList<IWorkspace> workspaces)
    {
        _workspaces = workspaces;
        Current = For(null);
        Focuses = Observable.Switch(this.WhenAnyValue(s => s.Current)
            .Select((w, at) => at == 0 ? w.Focuses : w.Focuses.Select(f => (ISubject?)f).StartWith(w.Focused)));
    }

    /// <summary>The workspace of that type; null when the project has none.</summary>
    public T? Of<T>() where T : class, IWorkspace => _workspaces.OfType<T>().FirstOrDefault();

    public IWorkspace Current
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What the side panels show: what comes into focus in the workspace shown, and what is in focus in one as it is switched to; null for nothing.</summary>
    public IObservable<ISubject?> Focuses { get; }

    /// <summary>Whether the panel holding the editor is in view.</summary>
    public bool IsEditorShown
    {
        get;
        set => Current.IsEditorShown = field = value;
    } = true;

    /// <summary>Shows the workspace of the active layer, and in it the layer as it stands.</summary>
    public void Follow(RulesLayer? active)
    {
        var next = For(active);
        next.Follow(active);
        if (ReferenceEquals(next, Current))
        {
            return;
        }
        Current.IsEditorShown = false;
        Current.Leave();
        next.IsEditorShown = IsEditorShown;
        Current = next;
    }

    /// <summary>Shows in every workspace what it did, as the modlist read again has it.</summary>
    public async Task MoveAsync()
    {
        foreach (var workspace in _workspaces)
        {
            await workspace.MoveAsync().ConfigureAwait(true);
        }
    }

    private IWorkspace For(RulesLayer? layer) => _workspaces.First(w => w.Takes(layer));
}
