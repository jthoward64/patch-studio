// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

// Needs the xdg-session-management fork of Avalonia.Wayland
// using Avalonia;
//
// namespace PatchStudio;
//
// /// <summary>The compositor session keeping the windows' size and state between launches, where the compositor offers one.</summary>
// internal static class WindowSession
// {
//     /// <summary>The main window's name in the session.</summary>
//     public const string MainWindow = "main";
//
//     private static readonly string IdPath =
//         Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatchStudio", "wayland-session");
//
//     /// <summary>Options restoring the last launch's session and keeping a newly created one for the next.</summary>
//     public static WaylandPlatformOptions WaylandOptions() => new()
//     {
//         UseSessionManagement = true,
//         SessionId = ReadId(),
//         SessionCreated = WriteId,
//     };
//
//     private static string? ReadId()
//     {
//         try
//         {
//             return File.ReadAllText(IdPath).Trim() is { Length: > 0 } id ? id : null;
//         }
//         catch (Exception e) when (e is IOException or UnauthorizedAccessException)
//         {
//             return null;
//         }
//     }
//
//     private static void WriteId(string id)
//     {
//         try
//         {
//             Directory.CreateDirectory(Path.GetDirectoryName(IdPath)!);
//             File.WriteAllText(IdPath, id);
//         }
//         catch (Exception e) when (e is IOException or UnauthorizedAccessException)
//         {
//             // without the id the next launch starts a new session
//         }
//     }
// }
