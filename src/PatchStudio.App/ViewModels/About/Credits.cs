// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.About;

/// <summary>The third-party components the app and its patchers ship, as their packages' licences give them.</summary>
internal static class Credits
{
    /// <summary>Their licence and notice texts, which the build writes beside the app.</summary>
    public static string NoticesPath { get; } = Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.txt");

    public static IReadOnlyList<Credit> All { get; } =
    [
        new("Avalonia", "MIT",
        [
            "Avalonia", "Avalonia.Desktop", "Avalonia.FreeDesktop", "Avalonia.FreeDesktop.AtSpi", "Avalonia.HarfBuzz", "Avalonia.Native", "Avalonia.Remote.Protocol",
            "Avalonia.Skia", "Avalonia.Wayland", "Avalonia.Win32", "Avalonia.X11", "Avalonia.Controls.DataGrid", "Avalonia.AvaloniaEdit",
        ]),
        new("ANGLE", "BSD-3-Clause", ["Avalonia.Angle.Windows.Natives"]),
        new("MicroCom", "MIT", ["MicroCom.Runtime"]),
        new("NWayland", "MIT", ["NWayland"]),
        new("Tmds.DBus", "MIT", ["Tmds.DBus.Protocol"]),
        new("Semi.Avalonia", "MIT", ["Semi.Avalonia", "Semi.Avalonia.DataGrid"]),
        new("Irihi.Avalonia.Shared", "MIT", ["Irihi.Avalonia.Shared"]),
        new("Dock", "MIT",
        [
            "Dock.Avalonia", "Dock.Avalonia.Themes.Fluent", "Dock.Controls.DeferredContentControl", "Dock.Controls.ProportionalStackPanel", "Dock.Controls.Recycling",
            "Dock.Controls.Recycling.Model", "Dock.MarkupExtension", "Dock.Model", "Dock.Model.Inpc", "Dock.Settings",
        ]),
        new("ReactiveUI", "MIT",
        [
            "ReactiveUI.Avalonia.Reactive", "ReactiveUI.Binding.Avalonia.Reactive", "ReactiveUI.Binding.Reactive", "ReactiveUI.Core", "ReactiveUI.Disposables",
            "ReactiveUI.Primitives", "ReactiveUI.Primitives.Avalonia.Reactive", "ReactiveUI.Primitives.Core", "ReactiveUI.Primitives.Reactive", "ReactiveUI.Reactive",
            "ReactiveUI.SourceGenerators",
        ]),
        new("Splat", "MIT", ["Splat", "Splat.Builder", "Splat.Core", "Splat.Logging"]),
        new("Reactive Extensions", "MIT", ["System.Reactive", "System.Interactive.Async"]),
        new("DynamicData", "MIT", ["DynamicData"]),
        new("Aura3D", "MIT", ["Aura3D.Avalonia", "Aura3D.Core"]),
        new("Silk.NET", "MIT", ["Silk.NET.Core", "Silk.NET.Maths", "Silk.NET.OpenGLES"]),
        new("StbImageSharp", "Public Domain", ["StbImageSharp"]),
        new("SkiaSharp", "MIT", ["SkiaSharp", "SkiaSharp.NativeAssets.Linux", "SkiaSharp.NativeAssets.Win32", "SkiaSharp.NativeAssets.macOS"]),
        new("HarfBuzzSharp", "MIT", ["HarfBuzzSharp", "HarfBuzzSharp.NativeAssets.Linux", "HarfBuzzSharp.NativeAssets.Win32", "HarfBuzzSharp.NativeAssets.macOS"]),
        new("Svg.Skia", "MIT", ["Svg.Controls.Skia.Avalonia", "Svg.Skia", "Svg.Model", "Svg.SceneGraph", "Svg.Animation", "ShimSkiaSharp"]),
        new("Svg.Custom", "MS-PL", ["Svg.Custom"]),
        new("ExCSS", "MIT", ["ExCSS"]),
        new("UVtools.AvaloniaControls", "MIT", ["UVtools.AvaloniaControls"]),
        new("TES5EditScripts by matortheeternal (Re-Balancer, Re-Evaluator)", "LicenseRef-GPL-2.0-only-with-mator-exemption", []),
        new("CCOR SSEEdit Scripts by matortheeternal, kryptopyr and danielleonyett (Break It Down, Compatibility)", "LicenseRef-GPL-2.0-only-with-mator-exemption", []),
        new("Mutagen", "GPL-3.0-only", ["Mutagen.Bethesda.Core", "Mutagen.Bethesda.Kernel", "Mutagen.Bethesda.Skyrim", "Mutagen.Bethesda.Fallout4", "Mutagen.Bethesda.Json"]),
        new("Synthesis", "GPL-3.0-only", ["Mutagen.Bethesda.Synthesis", "Synthesis.Bethesda"]),
        new("Spriggit", "GPL-3.0-only", []),
        new("Pandora Behaviour Engine by Monitor221hz and contributors", "GPL-3.0-or-later", ["Pandora.Library"]),
        new("XML.Cake.NET by Monitor221hz", "GPL-3.0", []),
        new("HKX2 by Monitor221hz, ret2end, krenyy and Katalash, from SoulsFormats by JKAnderson", "GPL-3.0 AND MIT", []),
        new("WinFsp - Windows File System Proxy, Copyright (C) Bill Zissimopoulos", "GPL-3.0-only", ["winfsp.net"]),
        new("FastMember", "Apache-2.0", ["FastMember.Signed"]),
        new("MemoryPack", "MIT", ["MemoryPack.Core"]),
        new("Nito.HashAlgorithms", "MIT", ["Nito.HashAlgorithms.Core", "Nito.HashAlgorithms.CRC"]),
        new("NLog", "BSD-3-Clause", ["NLog"]),
        new("Newtonsoft.Json", "MIT", ["Newtonsoft.Json"]),
        new("Command Line Parser", "MIT", ["CommandLineParser"]),
        new("Mutagen.Bethesda.Serialization", "GPL-3.0-only", ["Mutagen.Bethesda.Serialization", "Mutagen.Bethesda.Serialization.Yaml"]),
        new("YamlDotNet", "MIT", ["YamlDotNet"]),
        new("Data.HashFunction", "MIT", ["System.Data.HashFunction.Core", "System.Data.HashFunction.Interfaces", "System.Data.HashFunction.xxHash"]),
        new("Loqui", "GPL-3.0", ["Loqui"]),
        new("Noggog.CSharpExt", "GPL-3.0", ["Noggog.CSharpExt", "Noggog.SourceGenerators"]),
        new("GameFinder", "GPL-3.0-only",
        [
            "GameFinder.Common", "GameFinder.RegistryUtils", "GameFinder.StoreHandlers.GOG", "GameFinder.StoreHandlers.Steam", "GameFinder.StoreHandlers.Xbox",
            "GameFinder.Wine",
        ]),
        new("NexusMods.Paths", "GPL-3.0-only", ["NexusMods.Paths"]),
        new("TransparentValueObjects", "MIT", ["TransparentValueObjects.Abstractions"]),
        new("Reloaded.Memory", "GPL-3.0 AND MIT", ["Reloaded.Memory"]),
        new("NiflySharp", "GPL-3.0", ["Nifly"]),
        new("BodySlide and Outfit Studio by Caliente and ousnius", "GPL-3.0", []),
        new("nifly by ousnius and contributors", "GPL-3.0", []),
        new("Miniball by Bernd Gärtner", "GPL-3.0-or-later", []),
        new("half by Christian Rau", "MIT", []),
        new("TinyXML-2 by Lee Thomason", "Zlib", []),
        new("Miniball", "Apache-2.0", ["miniball-devel0"]),
        new("ILGPU", "NCSA", ["ILGPU"]),
        new("BCnEncoder.NET", "MIT OR Unlicense", ["BCnEncoder.Net"]),
        new("CommunityToolkit.HighPerformance", "MIT", ["CommunityToolkit.HighPerformance"]),
        new("K4os.Compression.LZ4", "MIT", ["K4os.Compression.LZ4", "K4os.Compression.LZ4.Streams"]),
        new("K4os.Hash.xxHash", "MIT", ["K4os.Hash.xxHash"]),
        new("SharpZipLib", "MIT", ["SharpZipLib"]),
        new("OneOf", "MIT", ["OneOf"]),
        new("FluentResults", "MIT", ["FluentResults"]),
        new("StrongInject", "MIT", ["StrongInject"]),
        new("ValveKeyValue", "MIT", ["ValveKeyValue"]),
        new("ini-parser", "MIT", ["ini-parser-netstandard"]),
        new("System.IO.Abstractions", "MIT",
            ["System.IO.Abstractions", "TestableIO.System.IO.Abstractions", "TestableIO.System.IO.Abstractions.Wrappers", "Testably.Abstractions.FileSystem.Interface"]),
        new(".NET libraries", "MIT",
            ["Microsoft.Extensions.Logging", "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.DependencyModel", "Microsoft.DotNet.PlatformAbstractions", "System.IO.Hashing"]),
    ];
}
