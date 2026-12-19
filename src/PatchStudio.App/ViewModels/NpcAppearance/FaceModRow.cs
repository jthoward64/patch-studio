// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>A mod giving NPCs faces, and how the layer takes them.</summary>
/// <param name="name">The mod.</param>
/// <param name="fields">The fields a face mod can give.</param>
/// <param name="change">Changes how the mod is taken, as one undo step.</param>
internal sealed class FaceModRow(string name, IReadOnlyList<FaceField> fields, Action<string, Func<FaceModSettings, FaceModSettings>> change) : ReactiveObject
{
    private const string HeadParts = "HeadParts";

    private FaceModSettings _settings = FaceModSettings.Default;

    public string Name => name;

    /// <summary>How many NPCs it gives a face, theirs or another's the layer chose.</summary>
    public int Npcs
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What to know about how the layer takes it: its FaceGen without its head parts, and what building would warn about it.</summary>
    public IReadOnlyList<string> Warnings
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasWarnings));
        }
    } = [];

    public bool HasWarnings => Warnings.Count > 0;

    /// <summary>Whether its plugin stays a master of the output rather than being merged into it.</summary>
    public bool KeepAsMaster
    {
        get => _settings.KeepAsMaster;
        set
        {
            if (value != _settings.KeepAsMaster)
            {
                change(name, s => s with { KeepAsMaster = value });
            }
        }
    }

    /// <summary>The fields it can give, ticked when the layer takes them.</summary>
    public IReadOnlyList<FaceFieldRow> Fields { get; } = [.. fields.Select(f => new FaceFieldRow(f, taken => change(name, s => s.Taking(f.Name, f.ByDefault, taken))))];

    /// <summary>Shows how the layer takes it now, and what building would warn about it.</summary>
    public void Show(FaceModSettings settings, IReadOnlyList<string> built)
    {
        _settings = settings;
        this.RaisePropertyChanged(nameof(KeepAsMaster));
        foreach (var field in Fields)
        {
            field.Show(settings);
        }
        // a FaceGen mesh holds the head part meshes, so one without its own head parts does not match the NPC
        var headParts = Fields.FirstOrDefault(f => f.Name == HeadParts);
        Warnings = [.. headParts is { IsTaken: false } ? [Strings.NpcHeadPartsLeftOut] : Array.Empty<string>(), .. built];
    }
}

/// <summary>A field a face mod can give, ticked when the layer takes it.</summary>
/// <param name="face">The field.</param>
/// <param name="take">Takes it or not, as one undo step.</param>
internal sealed class FaceFieldRow(FaceField face, Action<bool> take) : ReactiveObject
{
    private bool _taken = face.ByDefault;

    public string Name => face.Name;

    public bool IsDefault => face.ByDefault;

    public bool IsTaken
    {
        get => _taken;
        set
        {
            if (value != _taken)
            {
                take(value);
            }
        }
    }

    public void Show(FaceModSettings settings)
    {
        _taken = settings.Takes(face.Name, face.ByDefault);
        this.RaisePropertyChanged(nameof(IsTaken));
    }
}
