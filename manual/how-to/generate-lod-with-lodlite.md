# Generate LOD With lodlite

For Skyrim SE, PatchStudio can generate terrain, object and tree LOD with lodlite. lodlite does the work of xLODGen,
TexGen and DynDOLOD in one layer, and it adds no plugins to your load order. It is included, so you do not need to
install the program itself.

lodlite is still in alpha. It does not generate grass LOD, so if you want that, use DynDOLOD instead (see [Generate
Grass and LOD](generate-lod.md)).

## Before You Start

- Install lodlite's SKSE plugin in your mod manager. It is the file named `EasyLod-lodlite-SKSE` on [lodlite's releases
  page](https://github.com/YoucefNabil/lodlite/releases). PatchStudio tells you which version you need. You do not need
  the Mod Organizer 2 plugin from the same page.
- Install SKSE and Address Library for SKSE Plugins, which the plugin requires. The author of lodlite also recommends LOD
  Refresh Bug Fix.
- Disable any output from TexGen, DynDOLOD and xLODGen, and the mod DynDOLOD DLL NG.
- Leave DynDOLOD Resources SE and other mods with LOD models enabled, because lodlite uses their models and textures.
- On Windows, install WinFsp (see [Optional Tools](../getting-started/install.md#optional-tools)).

## Add the Layer

1. In the **Layers** panel, click **Run Tool** and choose **lodlite…**. If the SKSE plugin is missing or is a different
   version, a warning at the top of the window tells you which one to install.
2. Untick **Terrain** or **Trees** if you want to keep the LOD you already have for them.
3. Choose the **Tree texture size**. Higher values look better and make larger files.
4. Tick **LOD for 3D map mods** if you use a mod with a 3D world map.
5. Under **Worlds**, leave **All worlds** selected, or choose **Custom** and tick the worlds you want.
6. Click **Add and Build**.
7. If PatchStudio asks to create a mod for the files, accept.

When the build finishes, PatchStudio lists any trees lodlite could not draw and any plugins it had trouble with.

If you use Seasons of Skyrim, lodlite also generates LOD for each season. This takes longer and makes more files, and you
can turn it off with **LOD for each season**.

## Use the LOD in Game

1. Export the project to the same mod the files were saved to.
2. In your mod manager, enable the mod.

## Rebuild After a Change

Choose **Edit > Build All** to rebuild the layer after a change to your modlist (see [Update Outdated
Layers](update-layers.md)). lodlite only generates the parts of the world which changed, so this is faster than the first
time.

lodlite needs its data from the last build for this. If you turned off **Cache build data** in the project's settings, it
generates everything again each time.
