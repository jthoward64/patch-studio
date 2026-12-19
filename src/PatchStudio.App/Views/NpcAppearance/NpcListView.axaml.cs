// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.ViewModels.NpcAppearance;
using PatchStudio.Views.Projects;

namespace PatchStudio.Views.NpcAppearance;

/// <summary>The modlist's NPCs, the face the active NPC Appearance layer chose for each, and what building it would warn about.</summary>
internal sealed partial class NpcListView : UserControl
{
    private readonly GridSelection<NpcRow> _selection;
    private IDisposable? _stepping;

    public NpcListView()
    {
        InitializeComponent();
        _selection = new(Npcs);
    }

    private NpcListViewModel? List => DataContext as NpcListViewModel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Follow();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _stepping?.Dispose();
        _selection.Follow(null);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow();
    }

    private void Follow()
    {
        _stepping?.Dispose();
        var list = this.IsAttachedToVisualTree() ? List : null;
        _selection.Follow(list);
        _stepping = list is null ? null : Observable.Merge(list.SelectNext, list.SelectPrevious).Subscribe(_selection.Step);
    }
}
