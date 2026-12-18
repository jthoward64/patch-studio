// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Synthesis;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>Finds Synthesis's settings for a modlist: those of the Synthesis its mod manager runs, else those the user picked for it.</summary>
/// <param name="Applications">The folders mod managers install programs in.</param>
/// <param name="Chosen">The settings the user picked for the modlist; null for none.</param>
/// <param name="Keep">Keeps the settings the user picks for the modlist.</param>
internal sealed record SynthesisConfigs(IReadOnlyList<string> Applications, Func<string?> Chosen, Action<string> Keep)
{
    /// <summary>Settings only a mod manager's Synthesis gives, none kept.</summary>
    public static SynthesisConfigs Installed(IReadOnlyList<string> applications) => new(applications, () => null, _ => { });

    /// <summary>Those of the Synthesis the mod manager runs; null when it runs none we can find.</summary>
    public string? Found(DataSource source) => SynthesisPipeline.Find(source.Executables, Applications);

    /// <summary>Those found, else those picked while they exist; null for neither.</summary>
    public string? For(DataSource source) => Found(source) ?? (Chosen() is { } chosen && File.Exists(chosen) ? chosen : null);
}
