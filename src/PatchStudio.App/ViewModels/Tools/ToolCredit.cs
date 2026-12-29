// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>A program whose work a layer is, as the layer's settings credit it.</summary>
/// <param name="Name">What it is called.</param>
/// <param name="Authors">Who makes it.</param>
/// <param name="Page">Where it is found.</param>
internal sealed record ToolCredit(string Name, string Authors, Uri Page)
{
    public static ToolCredit BodySlide { get; } = new("BodySlide", "Caliente, ousnius", new("https://github.com/ousnius/BodySlide-and-Outfit-Studio"));

    public static ToolCredit DynDolod { get; } = new("DynDOLOD", "sheson", new("https://dyndolod.info/"));

    public static ToolCredit EasyLodF4 { get; } = new("EasyLODF4", "eblettry", new("https://github.com/eblettry/EasyLODF4"));

    public static ToolCredit FasterNgio { get; } = new("FasterNGIO", "panthuncia", new("https://github.com/panthuncia/FasterNGIO"));

    public static ToolCredit LipGenerator { get; } = new("LipGenerator", "Bethesda Game Studios", new("https://store.steampowered.com/app/1946160/"));

    public static ToolCredit Lodlite { get; } = new("lodlite", "YoucefNabil", new("https://github.com/YoucefNabil/lodlite"));

    public static ToolCredit Pandora { get; } = new("Pandora Behaviour Engine", "Monitor221hz", new("https://github.com/Monitor221hz/Pandora-Behaviour-Engine-Plus"));

    public static ToolCredit PgPatcher { get; } = new("PGPatcher", "hakasapl", new("https://github.com/hakasapl/PGPatcher"));

    public static ToolCredit Synthesis { get; } = new("Synthesis", "Noggog", new("https://github.com/Mutagen-Modding/Synthesis"));

    public static ToolCredit XLodGen { get; } = new("xLODGen", "zilav, sheson", new("https://dyndolod.info/Help/xLODGen"));

    public static ToolCredit XVaSynth { get; } = new("xVASynth", "DanRuta", new("https://www.nexusmods.com/skyrimspecialedition/mods/44184"));

    public string Text => Resources.Formats.Format(Resources.Formats.ToolPoweredBy, Name, Authors);
}
