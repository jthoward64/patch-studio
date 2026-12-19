// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>An NPC with more than one face, as the NPC list shows it.</summary>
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

    /// <summary>What face it takes.</summary>
    public string Chosen => Choice is { } choice ? choice.Plugin.FileName.String : npc.Template is not null ? Strings.NpcFollowsTemplate : Strings.NpcLoadOrder;

    /// <summary>What it is flagged for.</summary>
    public IReadOnlyList<NpcFlag> Flags { get; } =
    [
        .. npc.Options.Any(o => o.Disabled) ? [NpcFlag.Disabled] : Array.Empty<NpcFlag>(),
        .. npc.Options.Any(o => o.WillBeRace is not null) ? [NpcFlag.Race] : Array.Empty<NpcFlag>(),
        .. npc.FaceGenMismatch ? [NpcFlag.FaceGen] : Array.Empty<NpcFlag>(),
    ];
}

/// <summary>What about an NPC's faces calls for a look.</summary>
internal enum NpcFlag
{
    /// <summary>A face comes from a disabled mod.</summary>
    Disabled,

    /// <summary>A face is made for a race only its mod adds.</summary>
    Race,

    /// <summary>The FaceGen the game uses comes from another mod than the winning plugin's.</summary>
    FaceGen,
}
