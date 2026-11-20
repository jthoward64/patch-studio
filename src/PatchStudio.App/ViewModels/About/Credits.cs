// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.About;

/// <summary>The third-party components the app ships, as their packages' licences give them.</summary>
internal static class Credits
{
    public static IReadOnlyList<Credit> All { get; } =
    [
        new("Avalonia", "MIT", ["Avalonia", "Avalonia.Desktop", "Avalonia.Themes.Fluent", "Avalonia.Wayland", "Avalonia.Controls.DataGrid", "Avalonia.AvaloniaEdit"]),
        new("Semi.Avalonia", "MIT", ["Semi.Avalonia", "Semi.Avalonia.DataGrid"]),
        new("Semi.Avalonia.Dock", "IRIHI Free SDK EULA", ["Semi.Avalonia.Dock"]),
        new("Semi.Avalonia.AvaloniaEdit", "IRIHI Free SDK EULA", ["Semi.Avalonia.AvaloniaEdit"]),
        new("Dock", "MIT", ["Dock.Avalonia", "Dock.Model.Inpc"]),
        new("ReactiveUI", "MIT", ["ReactiveUI.Avalonia.Reactive"]),
        new("DynamicData", "MIT", ["DynamicData"]),
        new("Aura3D", "MIT", ["Aura3D.Avalonia"]),
        new("Svg.Skia", "MIT", ["Svg.Controls.Skia.Avalonia"]),
        new("UVtools.AvaloniaControls", "MIT", ["UVtools.AvaloniaControls"]),
        new("Mutagen", "GPL-3.0-only", ["Mutagen.Bethesda.Core", "Mutagen.Bethesda.Skyrim", "Mutagen.Bethesda.Fallout4"]),
        new("NiflySharp", "GPL-3.0", ["Nifly"]),
        new("ILGPU", "NCSA", ["ILGPU"]),
        new("BCnEncoder.NET", "MIT OR Unlicense", ["BCnEncoder.Net"]),
        new("Microsoft.Extensions.Logging", "MIT", ["Microsoft.Extensions.Logging"]),
    ];
}
