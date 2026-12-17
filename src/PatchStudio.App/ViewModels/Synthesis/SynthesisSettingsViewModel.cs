// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.Synthesis.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>A Synthesis patcher's settings as JSON, as Synthesis writes them, checked before the patcher runs on them.</summary>
/// <param name="patcher">The patcher.</param>
/// <param name="text">The settings to start from.</param>
internal sealed class SynthesisSettingsViewModel(PreparedPatcher patcher, string text) : ReactiveObject
{
    public string Title => Formats.Format(Formats.SynthesisSettingsTitle, patcher.Source.Name);

    /// <summary>Whether the patcher has settings at all.</summary>
    public bool HasSettings => patcher.Assembly.SettingsTypes.Count > 0;

    public string Text
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = text;

    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the settings read as the patcher's; says why not otherwise.</summary>
    public bool Check()
    {
        try
        {
            _ = SynthesisLayers.SettingsOf(patcher, Text);
            Error = null;
            return true;
        }
        catch (SettingsFormatException bad)
        {
            Error = Formats.Format(Formats.SynthesisSettingsBad, bad.Message);
            return false;
        }
    }
}
