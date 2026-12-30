# Tools

Use **Run Tool** in the [Layers](layers.md) panel to run a patcher, a LOD tool or another program on your modlist. Its
output is saved in a new layer. Files such as meshes are saved to a mod in your mod manager, and you need to enable that
mod to use them in game. PatchStudio asks before it creates the mod.

| Entry | Game | What it makes |
| --- | --- | --- |
| [**Synthesis Patcher…**](#synthesis-patcher) | both | the changes of a Synthesis patcher |
| [**BodySlide**](#bodyslide) | both | outfit meshes for the body preset you choose |
| [**PGPatcher…**](#pgpatcher) | Skyrim SE | meshes patched for parallax, complex material and PBR |
| [**Pandora…**](#pandora) | Skyrim SE | behavior files from the modlist's behavior patches |
| [**LipGenerator…**](#lipgenerator) | Fallout 4 | lip sync for voice files |
| [**xVASynth…**](#xvasynth) | Fallout 4 | voice files for dialogue without any |
| [**NPC Appearance…**](#npc-appearance) | both | NPC faces from the mods you choose |
| [**Merged Lists**](#merged-lists) | both | merged leveled lists, containers and NPC inventories |
| [**Restored Fields**](#restored-fields) | both | fixes for changes a later plugin undid by accident |
| [**Grass Cache…**](#grass-cache) | Skyrim SE | the grass cache for No Grass In Objects |
| [**xLODGen…**](#xlodgen) | Skyrim SE | distant terrain |
| [**DynDOLOD…**](#dyndolod) | Skyrim SE | distant objects, trees and grass |
| [**lodlite…**](#lodlite) | Skyrim SE | distant terrain, objects and trees |
| [**EasyLODF4…**](#easylodf4) | Fallout 4 | distant terrain, objects and grass |
| [**Precombines and Previs…**](#precombines-and-previs) | Fallout 4 | precombined meshes and previs for the cells you choose |
| [**Program…**](#program) | both | the output of another program, such as xEdit |

## Settings and Programs

Most tools open a settings window first. Click **Add and Build** to add the layer and build it, or **Add Only** to build
it later. To change the settings, right-click the layer.

Some tools are included with PatchStudio. For others, PatchStudio runs the program you have installed in the background:

| Tool | What PatchStudio runs |
| --- | --- |
| [Synthesis](https://github.com/Mutagen-Modding/Synthesis) | compiles each patcher and runs it itself; you do not need Synthesis installed |
| [BodySlide](https://github.com/ousnius/BodySlide-and-Outfit-Studio) | included, compiled from BodySlide's source |
| [PGPatcher](https://github.com/hakasapl/PGPatcher) | included, compiled from PGPatcher's source |
| [Pandora Behaviour Engine](https://github.com/Monitor221hz/Pandora-Behaviour-Engine-Plus) | included, compiled from Pandora's source |
| [LipGenerator](https://store.steampowered.com/app/1946160/) | your `LipGenerator.exe`, from the Creation Kit |
| [xVASynth](https://www.nexusmods.com/skyrimspecialedition/mods/44184) | the `server.exe` in your copy of xVASynth |
| [FasterNGIO](https://github.com/panthuncia/FasterNGIO) | the FasterNGIO command line program, either downloaded by PatchStudio or your own copy |
| [xLODGen](https://dyndolod.info/Help/xLODGen) | your `xLODGenx64.exe` |
| [DynDOLOD](https://dyndolod.info/) | your `TexGenx64.exe` and `DynDOLODx64.exe` |
| [EasyLODF4](https://github.com/eblettry/EasyLODF4) | included, compiled from EasyLODF4's source |
| [lodlite](https://github.com/YoucefNabil/lodlite) | included, compiled from lodlite's source; you install its SKSE plugin |
| [previsibine](https://github.com/jthoward64/previsibine-generator) | included, compiled from previsibine's source |

NPC Appearance, Merged Lists and Restored Fields are features of PatchStudio, and do not use another program.

You will not see the windows of these programs, unless you choose to configure xLODGen or DynDOLOD from the layer's
menu. Programs you add yourself with [**Program…**](#program) open normally.

If PatchStudio cannot find a program, it asks you for it. Click **Open Page** to go to its website, or **Choose…** if
you already have it. Some programs also have a **Download** button. On Linux, you need the `org.winehq.Wine` Flatpak to
run Windows programs.

## Synthesis Patcher

Runs a [Synthesis](https://github.com/Mutagen-Modding/Synthesis) patcher and saves its changes in a plugin layer (see
[Run Synthesis Patchers](../how-to/run-synthesis-patchers.md)). You need the [.NET SDK and
Git](../getting-started/install.md#optional-tools). You can choose a patcher from Synthesis's list, a git repository or
a folder.

## BodySlide

Builds outfits with BodySlide (see [Build Outfits and Patch Meshes](../how-to/build-outfits.md)).

A **Batch Layer** builds groups of outfits with the same preset. If several outfits build the same file, choose which
one to use under **Conflicts**, or click **Use Mod Order**. **Build morphs** adds the files that mods such as RaceMenu
use to change body shapes in game.

A **Custom Layer** builds individual outfits, each with its own preset, sliders and zaps. To move an outfit here from a
batch layer, right-click it and choose **Customize**.

While a BodySlide layer is active, the **Records** panel and the **Editor** show outfits instead of records.

## PGPatcher

Patches meshes to work with parallax, complex material and PBR textures (see [Patch the
Meshes](../how-to/build-outfits.md#patch-the-meshes)).

Choose the types of patch under **Patches**. You can limit which meshes are patched under **Meshes**. When several mods
have textures for the same mesh, PGPatcher uses your mod order to choose one, and you can add exceptions under **Mod
Order**.

PGPatcher only patches what has changed since its last run. To patch everything again, choose **Patch Meshes From
Scratch** in the layer's menu.

Put this layer above your BodySlide layers, or the outfits will not be patched.

## Pandora

Applies the behavior patches in your modlist. If two patches change the same thing, the one lower in the list is used.
Change the order with **Move Up**, **Move Down** and **Sort by Name**. If your modlist came with Pandora output, **Use
the Modlist's Choice** uses the same patches and order.

Disable any other Pandora output in your mod manager, because it can override the files from this layer.

## LipGenerator

Adds lip sync to voice files which do not have it, using the `LipGenerator.exe` in your Creation Kit folder. Tick the
mods you want to add it to. Tick **This project's xVASynth layers** to include voice files made with
[xVASynth](#xvasynth).

> [!TIP]
> Lip sync for `.fuz` voice files is stored in the same file as the sound, so your mod will contain a copy of the original
> sound. Check the author's permissions before you share it.

## xVASynth

Generates voice files for dialogue which does not have any (see [Voice Silent Lines](../how-to/voice-silent-lines.md)).

Choose the plugins to generate voices for under **Lines**, and the xVASynth voice to use for each voice type under
**Voices**. **Options** has settings for the player's lines, generic lines and the **Length of speech**.

Close xVASynth before you build the layer.

## NPC Appearance

Lets you choose which mod each NPC's face comes from. While the layer is active, the **Records** panel shows NPCs.
Select an NPC, pick a face and click **Choose**. Click **Use Load Order's Face** to undo your choice. To use one
mod for all of the NPCs it changes, use **Choose This Mod for Every NPC It Changes**.

The faces are copied into your project, so you do not need the original plugins. If you want to keep a mod's plugin as a
master instead, turn on **Keep as Master** for it.

To import your choices from EasyNPC or NPC Plugin Chooser 2, choose **File > Import > NPC Choices From EasyNPC or
NPC2…**.

## Merged Lists

Combines the changes when two or more plugins edit the same leveled list, container or NPC inventory, in the same way as
Wrye Bash. It has no settings.

## Restored Fields

A plugin can undo another mod's changes by accident, by setting a field such as a cell's lighting or music back to the
base game's value. This tool lists those fields. Tick the ones where you want the other mod's value back.

If a plugin has the Wrye Bash tag for a field, it is ticked for you. To change your choices later, choose **Choose
Fields…** in the layer's menu.

## Grass Cache

Generates the grass cache for No Grass In Objects without starting the game (see [Generate Grass and
LOD](../how-to/generate-lod.md)). PatchStudio can download [FasterNGIO](https://github.com/panthuncia/FasterNGIO) for
you. It reads your settings from `GrassControl.ini`. Choose **Custom** if you want to pick the worlds yourself.

You can leave an existing grass cache enabled in your mod manager. PatchStudio's files are used instead of it.

FasterNGIO cannot generate all of the grass in some worlds, such as Riften and Solitude. If you have an existing grass
cache, its files are used there. If you do not, some areas may have no grass, and PatchStudio tells you which worlds are
affected.

Put this layer below DynDOLOD if you want grass LOD.

## xLODGen

Generates terrain LOD for the worlds you choose (see [Generate Grass and LOD](../how-to/generate-lod.md)). You can set
the **Mesh Reduction** and texture sizes for each distance. For other settings, choose **Configure in xLODGen…** in the
layer's menu.

Put this layer below DynDOLOD.

## DynDOLOD

Runs TexGen and DynDOLOD for the worlds you choose (see [Generate Grass and LOD](../how-to/generate-lod.md)). Any
setting you do not change uses the value from DynDOLOD's own preset. For other settings, choose **Configure in
DynDOLOD…** in the layer's menu.

PatchStudio reuses the textures from your last TexGen run when it can. To generate them again, choose **Generate LOD
With Fresh Textures** in the layer's menu.

Disable any existing LOD output in your mod manager.

## lodlite

Generates terrain, object and tree LOD for Skyrim SE (see [Generate LOD With
lodlite](../how-to/generate-lod-with-lodlite.md)). You do not need xLODGen, TexGen or DynDOLOD, and it adds no plugins to
your load order.

The game needs lodlite's SKSE plugin to show all of this LOD. PatchStudio tells you if the plugin is missing or is a
different version from the one the LOD is made for.

**Make LOD for objects without LOD models** simplifies the full models of objects which have no LOD of their own. **Make LOD
textures from full textures** does the work of TexGen, so that distant objects match your texture mods.

**Show large references with lodlite's plugin** replaces the game's own large references, which can flicker. If you
turn it off, the game shows them as usual.

lodlite uses your graphics card to draw the trees. On Linux, the card needs a Vulkan driver.

lodlite only generates what has changed since its last run. To generate everything again, choose **Generate All LOD
Again** in the layer's menu.

Use either lodlite or xLODGen and DynDOLOD, as they replace each other's files.

## EasyLODF4

Generates terrain, object and grass LOD for Fallout 4 (see [Generate LOD for Fallout
4](../how-to/generate-fallout-4-lod.md)). You do not need the Creation Kit or xLODGen.

EasyLODF4 does not make terrain textures. Where no terrain LOD texture is installed, the terrain is left out, and
PatchStudio tells you how much of each world that affects.

**Make LOD for large objects without LOD models** simplifies the full models of large objects which have no LOD of their own.
**Quality** sets how detailed those are. Grass is drawn together with the objects, so you need **Objects** ticked for
it.

You can choose a save under **Save to follow**. The LOD then matches the quests you have finished, the objects you have
scrapped and what you built in your settlements. The layer becomes outdated when that save changes.

EasyLODF4 only generates what has changed since its last run. To generate everything again, choose **Generate All LOD
Again** in the layer's menu.

## Precombines and Previs

Generates precombined meshes and previs for Fallout 4 cells (see [Rebuild Precombines and
Previs](../how-to/rebuild-previs.md)). You need a graphics card which supports Vulkan and hardware ray tracing.

You can build the **Cells the project changes**, the **Cells the load order breaks** or **Every cell**. To change your
choice later, choose **Cells…** in the layer's menu.

Put this layer above any layers which change cells. Your project's plugin needs to load after every other plugin which
changes the cells you built.

If you rename your project or its plugin, you will need to build the layer again.

Building the layer again only generates what has changed since its last build, and continues a build you cancelled.

## Program

Runs another program, such as xEdit, on your load order and any layers below. When you close the program, the files it
saved are added to a new layer. The original files in your mods are not changed. If it saved a plugin, PatchStudio asks
whether to keep the plugin separate or add its changes to your project's plugin.

The first time you use a program, click **Add**, choose it and fill in its arguments. You can use `{data}`, `{output}`,
`{plugins}` and `{ini}` in the arguments, and PatchStudio replaces them with the paths to use. For example, the
arguments for xEdit are `-D:"{data}" -P:"{plugins}"`. If the program starts another one and then closes, tick **Wait for
Done**.

To use the program again, right-click the layer. **Run > From the Last Result** continues from the changes you already
made, and **Run > From Scratch** starts without them.

If someone else's project uses a program, PatchStudio shows you its path and arguments and asks before it runs.

> [!TIP]
> **Edit > Build All** skips these layers, so that it does not overwrite work you did in the program.
