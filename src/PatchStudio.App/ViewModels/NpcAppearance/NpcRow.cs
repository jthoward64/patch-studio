// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>An NPC and its faces, as the NPC list shows it.</summary>
internal sealed class NpcRow(NpcOptions npc) : ReactiveObject
{
    public NpcOptions Npc => npc;

    public string Name => npc.Name ?? npc.EditorId ?? npc.Npc.ToString();

    public string EditorId => npc.EditorId ?? "";

    /// <summary>How many faces it can take, counting those alike once and leaving out fixes to head parts or tints.</summary>
    public int Faces { get; } = npc.Options.Where(o => o.ChangesFace).Select(o => o.SameAs ?? o.Plugin).Distinct().Count();

    /// <summary>Whether a face mod gives it a face of its own, rather than only fixes.</summary>
    public bool HasFaces => Faces > 1;

    /// <summary>The face the layer chose for it; null for none.</summary>
    public NpcFaceChoice? Choice
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Chosen));
        }
    }

    /// <summary>The name of the NPC whose face it takes, when that is another's.</summary>
    public string? Donor
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Chosen));
        }
    }

    /// <summary>What face it takes.</summary>
    public string Chosen => Choice switch
    {
        { Donor: not null } choice => Formats.Format(Formats.NpcChosenFrom, Donor, choice.Plugin.FileName),
        { } choice => choice.Plugin.FileName.String,
        _ => npc.Template is not null ? Strings.NpcFollowsTemplate : Strings.NpcLoadOrder,
    };

    /// <summary>What building the layer would warn about it.</summary>
    public IReadOnlyList<string> Warnings
    {
        get;
        set
        {
            if (!value.SequenceEqual(field))
            {
                field = value;
                this.RaisePropertyChanged();
                this.RaisePropertyChanged(nameof(HasWarnings));
                this.RaisePropertyChanged(nameof(WarningText));
                this.RaisePropertyChanged(nameof(Flags));
            }
        }
    } = [];

    public bool HasWarnings => Warnings.Count > 0;

    public string WarningText => string.Join(Environment.NewLine, Warnings);

    /// <summary>Whether its winning FaceGen mesh lacks a head part its winning record gives it.</summary>
    public bool FaceGenMismatch
    {
        get;
        set
        {
            if (value != field)
            {
                field = value;
                this.RaisePropertyChanged();
                this.RaisePropertyChanged(nameof(Flags));
            }
        }
    }

    /// <summary>What it is flagged for.</summary>
    public IReadOnlyList<NpcFlag> Flags =>
    [
        .. npc.Options.Any(o => o.Disabled) ? [NpcFlag.Disabled] : Array.Empty<NpcFlag>(),
        .. npc.Options.Any(o => o.WillBeRace is not null) ? [NpcFlag.Race] : Array.Empty<NpcFlag>(),
        .. FaceGenMismatch ? [NpcFlag.FaceGen] : Array.Empty<NpcFlag>(),
        .. HasWarnings ? [NpcFlag.Warning] : Array.Empty<NpcFlag>(),
    ];
}

/// <summary>What about an NPC's faces calls for a look.</summary>
internal enum NpcFlag
{
    /// <summary>A face comes from a disabled mod.</summary>
    Disabled,

    /// <summary>A face is made for a race only its mod adds.</summary>
    Race,

    /// <summary>The FaceGen mesh the game uses lacks a head part the winning record gives.</summary>
    FaceGen,

    /// <summary>Building the layer would warn about it.</summary>
    Warning,
}
