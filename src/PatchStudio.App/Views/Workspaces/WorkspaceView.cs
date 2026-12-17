// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using PatchStudio.ViewModels.Workspaces;

namespace PatchStudio.Views.Workspaces;

/// <summary>Shows the workspace's part a panel holds, following the workspace shown; each workspace keeps its view while another is shown.</summary>
/// <param name="workspaces">The project's workspaces; null when it has none.</param>
/// <param name="make">Makes a workspace's view; given null when the project has none.</param>
internal sealed class WorkspaceView(WorkspaceSwitch? workspaces, Func<IWorkspace?, Control?> make) : Decorator
{
    private readonly Dictionary<IWorkspace, Control?> _views = [];
    private IDisposable? _following;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (workspaces is null)
        {
            Child ??= make(null);
            return;
        }
        _following = workspaces.WhenAnyValue(w => w.Current).Subscribe(Show);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _following?.Dispose();
        base.OnDetachedFromVisualTree(e);
    }

    private void Show(IWorkspace workspace)
    {
        if (!_views.TryGetValue(workspace, out var view))
        {
            _views[workspace] = view = make(workspace);
        }
        Child = view;
    }
}
