// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using PatchStudio.ViewModels.Models;

namespace PatchStudio.Views.Models;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in ProjectView.axaml")]
internal sealed partial class Mesh3DView : UserControl
{
    private readonly IMeshRenderer _renderer;
    private Mesh3DViewModel? _viewModel;

    public Mesh3DView()
    {
        InitializeComponent();
        _renderer = MeshRenderers.For(Scene);
        DataContextChanged += (_, _) => Attach(DataContext as Mesh3DViewModel);
        AttachedToVisualTree += (_, _) => Attach(DataContext as Mesh3DViewModel);
        DetachedFromVisualTree += (_, _) => Attach(null);
    }

    private void Attach(Mesh3DViewModel? viewModel)
    {
        _viewModel?.PropertyChanged -= PartsChanged;
        _viewModel = viewModel;
        _viewModel?.PropertyChanged += PartsChanged;
        _renderer.Show(_viewModel?.Parts ?? []);
    }

    private void PartsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Mesh3DViewModel.Parts))
        {
            _renderer.Show(_viewModel?.Parts ?? []);
        }
    }
}
