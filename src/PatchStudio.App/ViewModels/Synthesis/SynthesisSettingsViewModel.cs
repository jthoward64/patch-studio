// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>A Synthesis patcher's settings, as a form or as the JSON Synthesis writes, checked before the patcher runs on them.</summary>
internal sealed class SynthesisSettingsViewModel : ReactiveObject
{
    private readonly PreparedPatcher _patcher;
    private readonly SynthesisRows _rows;
    private SettingNode? _settings;
    private bool _isJson;

    /// <param name="patcher">The patcher.</param>
    /// <param name="modlist">The records and plugins its settings can name.</param>
    /// <param name="json">The settings to start from; its defaults when null.</param>
    public SynthesisSettingsViewModel(PreparedPatcher patcher, SynthesisModlist modlist, string? json)
    {
        (_patcher, Modlist, _rows) = (patcher, modlist, new SynthesisRows(modlist));
        Reset = ReactiveCommand.Create(() =>
        {
            Show(null);
            Text = SettingsTree.Write(_settings!);
        });
        if (HasSettings && !Show(json))
        {
            // saved by a version of the patcher whose settings no longer read
            (_isJson, Text) = (true, json!);
        }
    }

    public string Title => Formats.Format(Formats.SynthesisSettingsTitle, _patcher.Source.Name);

    public SynthesisModlist Modlist { get; }

    /// <summary>Whether the patcher has settings at all.</summary>
    public bool HasSettings => _patcher.Assembly.SettingsTypes.Count > 0;

    /// <summary>The form.</summary>
    public IReadOnlyList<SettingRowViewModel> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether the JSON shows in place of the form; it stays while its text does not read.</summary>
    public bool IsJson
    {
        get => _isJson;
        set
        {
            if (value == _isJson)
            {
                return;
            }
            if (value ? !Named() : !Show(Text))
            {
                return;
            }
            if (value)
            {
                Text = Json;
            }
            this.RaiseAndSetIfChanged(ref _isJson, value);
        }
    }

    /// <summary>The JSON view's text.</summary>
    public string Text
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>The settings as they stand in the view that shows.</summary>
    public string Json => _isJson || _settings is null ? Text : SettingsTree.Write(_settings);

    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Puts the patcher's own defaults back.</summary>
    public ReactiveCommand<Unit, Unit> Reset { get; }

    /// <summary>Whether the settings read as the patcher's; says why not otherwise.</summary>
    public bool Check() => Named() && Reads(() => SynthesisLayers.SettingsOf(_patcher, Json));

    // fills the form; false when the JSON does not read, leaving the form as it was
    private bool Show(string? json) => Reads(() =>
    {
        _settings = SynthesisLayers.TreeOf(_patcher, json);
        Rows = _settings switch
        {
            GroupNode group => _rows.Of(group.Members),
            { } other => [_rows.Of(other)],
            null => [],
        };
    });

    // two entries of one name would be written as one
    private bool Named()
    {
        if (_isJson || _settings?.Repeated().FirstOrDefault() is not { } repeated)
        {
            return true;
        }
        Error = Formats.Format(Formats.SynthesisSettingsRepeated, repeated);
        return false;
    }

    private bool Reads(Action read)
    {
        try
        {
            read();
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
