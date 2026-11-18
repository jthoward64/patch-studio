// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;

namespace PatchStudio.Screenshot.Tests;

/// <summary>Where screenshots go, and writing a shown window's frame there.</summary>
internal static class Shots
{
    /// <summary>The folder <c>PATCHSTUDIO_SCREENSHOTS</c> names; skips the test when it names none.</summary>
    public static string Folder()
    {
        var folder = Environment.GetEnvironmentVariable("PATCHSTUDIO_SCREENSHOTS");
        Assert.SkipWhen(string.IsNullOrEmpty(folder), "PATCHSTUDIO_SCREENSHOTS names no folder to write to");
        Directory.CreateDirectory(folder);
        return folder;
    }

    public static ThemeVariant Theme(string theme) => theme == "dark" ? ThemeVariant.Dark : ThemeVariant.Light;

    public static void Save(Window window, string name) =>
        window.CaptureRenderedFrame()!.Save(Path.Combine(Folder(), $"{name}.png"), PngBitmapEncoderOptions.Default);
}
