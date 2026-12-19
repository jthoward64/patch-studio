// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>A mod giving NPCs faces, and how the layer takes them.</summary>
/// <param name="name">The mod.</param>
/// <param name="npcs">How many NPCs it gives a face.</param>
/// <param name="fields">The fields a face mod can give.</param>
/// <param name="change">Changes how the mod is taken, as one undo step.</param>
internal sealed class FaceModRow(string name, int npcs, IReadOnlyList<FaceField> fields, Action<string, Func<FaceModSettings, FaceModSettings>> change) : ReactiveObject
{
    private FaceModSettings _settings = FaceModSettings.Default;

    public string Name => name;

    public int Npcs => npcs;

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

    /// <summary>Shows how the layer takes it now.</summary>
    public void Show(FaceModSettings settings)
    {
        _settings = settings;
        this.RaisePropertyChanged(nameof(KeepAsMaster));
        foreach (var field in Fields)
        {
            field.Show(settings);
        }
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
