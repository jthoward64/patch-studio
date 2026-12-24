# Tools

**Run Tool** in the [Layers](layers.md) panel runs a patcher, a LOD tool or a program of your own on your modlist, and
puts what it makes in a new layer. Tools which make files, such as meshes, put them in a mod for your project;
PatchStudio asks before it creates one. Enable that mod in your mod manager to use the files in game.

| Entry | Game | What it makes |
| --- | --- | --- |
| [**Synthesis Patcher…**](#synthesis-patcher) | both | the changes of a Synthesis patcher |
| [**BodySlide**](#bodyslide) | both | outfit meshes in the body shape you choose |
| [**PGPatcher…**](#pgpatcher) | Skyrim SE | meshes patched for parallax, complex material and PBR |
| [**Pandora…**](#pandora) | Skyrim SE | behavior files from the modlist's behavior patches |
| [**LipGenerator…**](#lipgenerator) | Fallout 4 | lip data for voice files that have none |
| [**xVASynth…**](#xvasynth) | Fallout 4 | voice files for silent lines |
| [**NPC Appearance…**](#npc-appearance) | both | NPC faces from the mods you choose |
| [**Merged Lists**](#merged-lists) | both | merged leveled lists, containers and NPC inventories |
| [**Restored Fields**](#restored-fields) | both | fields a winning plugin put back |
| [**Grass Cache…**](#grass-cache) | Skyrim SE | the grass cache for No Grass In Objects |
| [**xLODGen…**](#xlodgen) | Skyrim SE | distant terrain |
| [**DynDOLOD…**](#dyndolod) | Skyrim SE | distant objects, trees and grass |
| [**Program…**](#program) | both | whatever your program writes |

## Settings and Programs

Most tools first open a window with their settings. **Add and Build** adds the layer and builds it straight away, and
**Add Only** leaves building it for later. You can open the settings again from the layer's right-click menu.

BodySlide, PGPatcher and Pandora come with PatchStudio. LipGenerator, xVASynth, FasterNGIO, xLODGen and DynDOLOD are
programs of their own. When PatchStudio cannot find one, it asks for it: **Open Page** opens the page to get it from,
**Choose…** picks the one you have, and where PatchStudio may download it for you there is a **Download** button. On
Linux, Windows programs run through Wine, which needs the `org.winehq.Wine` Flatpak.

## Synthesis Patcher

Builds and runs a [Synthesis](https://github.com/Mutagen-Modding/Synthesis) patcher on your modlist, from Synthesis's
list, a git repository or a folder. Its changes go in a plugin layer of their own. This needs the
[.NET SDK and Git](../getting-started/install.md#optional-tools).

## BodySlide

A **Batch Layer** builds whole groups of outfits in one preset. Choose the **Preset** and tick the **Groups** you want.
Where several outfits build the same file, **Conflicts** asks which to use, and **Use Mod Order** decides by your mod
order instead. **Build morphs** also makes the files that let body shape change in game.

A **Custom Layer** holds single outfits, each with its own preset, sliders and zaps. To move an outfit there from a
batch layer, right-click it and choose **Customize**.

While a BodySlide layer is active, the outfits take the place of the records in the list and the editor.

## PGPatcher

Patches meshes for parallax, complex material and PBR textures. **Patches** chooses the kinds of patch, **Meshes**
limits which meshes are patched, and **Mod Order** has exceptions to which mod's textures win. **Patch Meshes From
Scratch** in the layer's menu starts over instead of updating the last run.

Keep this layer above your BodySlide layers so that it also patches the outfits they build.

## Pandora

Applies the behavior patches of your modlist. Patches are applied from top to bottom, and where two change the same
thing the lower one wins. **Move Up**, **Move Down** and **Sort by Name** change the order, and **Use the Modlist's
Choice** takes the patches and order the modlist's author used.

Turn off any other Pandora output in your mod manager. A run reads it, and it can override this layer's files.

## LipGenerator

Makes lip data for voice files that have none, in the mods you choose, so that the speakers' mouths move. Tick **This
project's xVASynth layers** to include voice files made by [xVASynth](#xvasynth). It uses the `LipGenerator.exe` in the
Creation Kit's own folder.

> [!TIP]
> A `.fuz` file holds sound and lip data together, so your project's mod gets a copy of the sound too. Share such files
> only if their author allows it.

## xVASynth

Makes voice files for lines which have none.

- **Lines** chooses the plugins to voice.
- **Voices** chooses the xVASynth voice which speaks for each voice type.
- **Options** has what to do with the player's lines and lines many voice types can say, and the **Length of speech**.

Close xVASynth itself before you build the layer, as both use the same port.

## NPC Appearance

Chooses each NPC's face from the mods that change it. While the layer is active, the NPCs take the place of the records
in the list. Select one, pick a face and click **Choose**, or use **Leave as Load Order Has It** to take your choice
back. **Choose This Mod for Every NPC It Changes** does a whole mod at once.

The chosen faces are merged into the layer. Turn on **Keep as Master** for a mod whose plugin should stay a master
instead.

**File > Import > NPC Choices From EasyNPC or NPC2…** reads the choices you made in either of those.

## Merged Lists

Merges every leveled list, container and NPC inventory which two or more plugins change, as Wrye Bash does. It has no
settings.

## Restored Fields

Sometimes a plugin puts back a value which a lower plugin changed on purpose, such as a cell's lighting or music. Each
of these fields is listed, and a ticked one gets the lower plugin's value back. Fields whose plugin carries Wrye Bash's
tag for them start ticked. **Choose Fields…** in the layer's menu opens the list again.

## Grass Cache

Makes the grass cache that No Grass In Objects uses, without starting the game. It uses
[FasterNGIO](https://github.com/panthuncia/FasterNGIO), which PatchStudio can download for you. Your `GrassControl.ini`
is followed, including the worlds it lists or skips, unless you choose **Custom** and pick the worlds yourself.

You can leave an older grass cache enabled in your mod manager. The new files are used in place of the old ones, and
where grass no longer grows, the layer hides what the old cache still had. FasterNGIO cannot yet make all the grass of
worlds that share the land of another, such as Riften and Solitude, so there the old files stay in use. Without an older
cache those places may have no grass, and PatchStudio lists the worlds it concerns when it is done.

Keep this layer below a DynDOLOD layer, which reads the cache for distant grass.

## xLODGen

Makes distant terrain for the worlds you choose. For each distance you can set the **Mesh Reduction** and the size of
the textures. **Configure in xLODGen…** in the layer's menu opens xLODGen itself for more detailed settings.

Keep this layer below a DynDOLOD layer, which reads the terrain.

## DynDOLOD

Runs TexGen and then DynDOLOD for the worlds you choose. Anything you leave alone follows DynDOLOD's own preset, and
**Configure in DynDOLOD…** in the layer's menu opens the programs themselves for more detailed settings. PatchStudio may
use the textures of an earlier TexGen run; **Generate LOD With Fresh Textures** makes them again.

Turn off earlier LOD output in your mod manager.

## Program

Opens a program you already use, such as xEdit, on your modlist together with the layers below. You work in it as usual,
and once you close it, whatever it wrote in the data folder becomes a new layer. The files of your mods are left as they
are. If the program wrote a plugin, PatchStudio asks whether to keep it as a plugin of its own or to put its changes
into the project's plugin, and remembers your answer for the next run.

The first time, choose **Add**, pick the program and fill in its arguments if it needs any. `{data}`, `{output}`,
`{plugins}` and `{ini}` stand for folders and files of the run, so for xEdit you would write
`-D:"{data}" -P:"{plugins}"`. Tick **Wait for Done** for a program which ends at once and hands its work to another.

To open the program again, right-click the layer and choose **Run > From Scratch**, where it sees only the layers below,
or **Run > From the Last Result** to go on with what the layer holds.

When someone else's project uses a program you have not added yourself, PatchStudio shows its path and arguments and asks
before running it. Your answer is remembered on this computer until either changes.

> [!TIP]
> **Edit > Build All** leaves these layers alone, because there may be work in them you did by hand.
