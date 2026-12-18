// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Health;

/// <summary>What a finding's subject is as installed now, so an acknowledgement lapses once it changes.</summary>
internal static class SubjectStamps
{
    /// <returns>Empty for a plugin, file or mod not installed; null for a record or a layer, which have none.</returns>
    public static string? Of(ModlistContext modlist, Subject subject) => subject switch
    {
        PluginSubject plugin => InputFingerprints.File(modlist, plugin.Plugin.FileName.String),
        FileSubject file => InputFingerprints.File(modlist, file.Path),
        ModSubject mod => Mod(modlist, mod.Name),
        RecordSubject or LayerSubject => null,
    };

    // the version the mod manager records, else the mod's own files with their stamps
    private static string Mod(ModlistContext modlist, string name)
    {
        if (modlist.Data.Source.Mods.FirstOrDefault(l => l.Name == name) is not { } mod)
        {
            return "";
        }
        if (mod.Mod?.Version is { Length: > 0 } version)
        {
            return $"version|{version}";
        }
        IEnumerable<string> files = Directory.Exists(mod.Root)
            ? new DirectoryInfo(mod.Root).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
                .Select(f => $"{Path.GetRelativePath(mod.Root, f.FullName)}|{f.Length}|{f.LastWriteTimeUtc.Ticks}").Order(StringComparer.Ordinal)
            : [];
        return InputFingerprints.Hash(string.Join('\n', files));
    }
}
