// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Controls;
using PatchStudio.ViewModels.Models;

namespace PatchStudio.Views.Models;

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
        _viewModel?.PropertyChanged -= Changed;
        _viewModel = viewModel;
        _viewModel?.PropertyChanged += Changed;
        _renderer.Orbit = _viewModel?.Orbit ?? new Orbit();
        _renderer.Show(_viewModel?.Parts ?? []);
    }

    private void Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Mesh3DViewModel.Parts))
        {
            _renderer.Show(_viewModel?.Parts ?? [], _viewModel?.KeepsView ?? false);
        }
        else if (e.PropertyName == nameof(Mesh3DViewModel.Orbit))
        {
            _renderer.Orbit = _viewModel!.Orbit;
        }
    }
}
