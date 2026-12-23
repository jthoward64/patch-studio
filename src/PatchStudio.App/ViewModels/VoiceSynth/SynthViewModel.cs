// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;
using PatchStudio.VoiceSynth;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.VoiceSynth;

/// <summary>Sets which silent lines an xVASynth layer makes voice files for, and with which voices.</summary>
internal sealed class SynthViewModel : ReactiveObject
{
    private readonly ModlistVoices _modlist;
    private readonly VoiceSuggestions _suggestions;
    private readonly IReadOnlyList<SynthVoiceOption> _installed;
    private readonly VoiceChoices? _before;
    private readonly IReadOnlyList<string> _others;
    private readonly Dictionary<string, SynthVoiceRow> _voices = [with(StringComparer.OrdinalIgnoreCase)];
    private bool _turning;

    /// <param name="modlist">The modlist's silent lines.</param>
    /// <param name="installed">The voices installed.</param>
    /// <param name="folder">The folder voices are installed in.</param>
    /// <param name="before">What the layer has so far; null for a new one, which starts with every plugin but the game's own.</param>
    /// <remarks>Not for the UI thread.</remarks>
    public SynthViewModel(ModlistVoices modlist, IReadOnlyList<SynthVoice> installed, string folder, VoiceChoices? before)
    {
        (_modlist, _before, _suggestions) = (modlist, before, new(modlist, installed));
        _installed = [SynthVoiceOption.Silent, .. installed.Select(SynthVoiceOption.Of)];
        NoVoices = installed.Count == 0 ? Formats.Format(Formats.SynthNoVoices, folder) : null;
        Plugins = [.. modlist.Plugins.Select(p => new SynthPluginRow(p, before?.Plugins.Contains(p.Plugin.FileName) ?? !p.IsGame))];
        // kept for when they have silent lines again
        _others = [.. before?.Plugins.Except(Plugins.Select(p => p.Name), StringComparer.OrdinalIgnoreCase) ?? []];
        var from = before ?? VoiceChoices.None;
        Shared = SharedLinesOption.All.First(o => o.Value == from.Shared);
        Player = PlayerLinesOption.All.First(o => o.Value == from.Player);
        (Many, Pace) = (from.Many, (decimal)from.Pace);
        (SharedFemale, SharedMale) = (OfShared(from.SharedFemale, female: true), OfShared(from.SharedMale, female: false));
        (FemaleOptions, MaleOptions) = (With(SharedFemale), With(SharedMale));
        Refresh();
        All = ReactiveCommand.Create(() => Turn(true));
        None = ReactiveCommand.Create(() => Turn(false));
        Observable.Merge(Plugins.Select(p => p.WhenAnyValue(r => r.IsOn).Skip(1).Select(_ => Unit.Default)))
            .Merge(this.WhenAnyValue(s => s.Shared, s => s.Player, s => s.Many, s => s.SharedFemale, s => s.SharedMale).Skip(1).Select(_ => Unit.Default))
            .Where(_ => !_turning).Subscribe(_ => Refresh());
    }

    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    public IReadOnlyList<SynthPluginRow> Plugins { get; }

    public bool IsEmpty => Plugins.Count == 0;

    /// <summary>The voice types the lines to make are said in.</summary>
    public IReadOnlyList<SynthVoiceRow> Voices
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Says that no voice is installed, and where they go; null when one is.</summary>
    public string? NoVoices { get; }

    public IReadOnlyList<SharedLinesOption> SharedOptions { get; } = SharedLinesOption.All;

    public SharedLinesOption Shared
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasTwoVoices));
        }
    }

    /// <summary>Whether shared lines are said by one woman's and one man's voice.</summary>
    public bool HasTwoVoices => Shared.Value == SharedLines.TwoVoices;

    /// <summary>The most voice types a line can have and not be shared; cleared, it keeps the last.</summary>
    public decimal? Many
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? field);
    }

    public IReadOnlyList<SynthVoiceOption> FemaleOptions { get; }

    public IReadOnlyList<SynthVoiceOption> MaleOptions { get; }

    /// <summary>The voice of shared lines for women; null for none picked.</summary>
    public SynthVoiceOption? SharedFemale
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The voice of shared lines for men; null for none picked.</summary>
    public SynthVoiceOption? SharedMale
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<PlayerLinesOption> PlayerOptions { get; } = PlayerLinesOption.All;

    public PlayerLinesOption Player
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How long a line takes to say; cleared, it keeps the last.</summary>
    public decimal? Pace
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? field);
    }

    /// <summary>How many files it comes to, and what stays silent for want of a voice.</summary>
    public string Total
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>How many of the lines are shared.</summary>
    public string SharedCount
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public bool HasAny
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> All { get; }

    public ReactiveCommand<Unit, Unit> None { get; }

    /// <summary>What it comes to.</summary>
    public VoiceChoices Choices
    {
        get
        {
            // a voice type no line needs now keeps what was saved for it
            var voices = new Dictionary<string, string>(_before?.Voices ?? VoiceChoices.None.Voices, StringComparer.OrdinalIgnoreCase);
            foreach (var row in Voices)
            {
                if (row.Voice is { } voice)
                {
                    voices[row.Name] = voice.Id;
                }
            }
            return new()
            {
                Plugins = Plugins.Where(p => p.IsOn).Select(p => p.Name).Concat(_others).ToHashSet(),
                Voices = voices,
                Shared = Shared.Value,
                Many = (int)Many!,
                SharedFemale = SharedFemale?.Id,
                SharedMale = SharedMale?.Id,
                Player = Player.Value,
                Pace = (double)Pace!,
            };
        }
    }

    private void Refresh()
    {
        var types = SynthPlan.Of(_modlist, Choices).VoiceTypes;
        foreach (var type in types)
        {
            if (!_voices.TryGetValue(type.Name, out var row))
            {
                _voices[type.Name] = row = Row(type.Name);
                row.WhenAnyValue(r => r.Voice).Skip(1).Subscribe(_ => Count());
            }
            row.Show(type);
        }
        List<SynthVoiceRow> shown = [.. types.Select(t => _voices[t.Name])];
        if (!shown.SequenceEqual(Voices))
        {
            Voices = shown;
        }
        Count();
    }

    private void Count()
    {
        var plan = SynthPlan.Of(_modlist, Choices);
        HasAny = plan.Count > 0;
        Total = plan.Silent.Count == 0 ? Formats.Format(Formats.SynthTotal, plan.Count) : Formats.Format(Formats.SynthTotalSilent, plan.Count, plan.Silent.Count);
        SharedCount = Formats.Format(Formats.SynthSharedCount, plan.Shared);
    }

    private SynthVoiceRow Row(string type)
    {
        var suggested = _suggestions.For(type);
        var voice = _before?.Voices.TryGetValue(type, out var saved) == true ? Of(saved) : suggested is null ? null : SynthVoiceOption.Of(suggested.Voice);
        return new(type, With(voice), suggested, voice);
    }

    private SynthVoiceOption? OfShared(string? saved, bool female) =>
        saved is not null ? Of(saved) : _suggestions.Shared(female) is { } voice ? SynthVoiceOption.Of(voice) : null;

    private SynthVoiceOption Of(string id) => _installed.FirstOrDefault(v => v.Id == id) ?? new(id, Formats.Format(Formats.SynthVoiceGone, id));

    private IReadOnlyList<SynthVoiceOption> With(SynthVoiceOption? voice) => voice is null || _installed.Contains(voice) ? _installed : [voice, .. _installed];

    private void Turn(bool on)
    {
        _turning = true;
        foreach (var row in Plugins)
        {
            row.IsOn = on;
        }
        _turning = false;
        Refresh();
    }
}
