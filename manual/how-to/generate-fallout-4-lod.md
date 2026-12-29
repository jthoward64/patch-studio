# Generate LOD for Fallout 4

PatchStudio can generate terrain, object and grass LOD for Fallout 4 with EasyLODF4. EasyLODF4 is included, so you do
not need to install it.

## Before You Start

- Leave mods with LOD models and textures enabled, including TexGen output. EasyLODF4 leaves out the parts of objects
  whose LOD textures are not installed.
- Leave mods with terrain LOD textures enabled. EasyLODF4 uses their textures, and does not make its own. The game has
  textures for its own worlds, but some worlds added by mods have none.
- Disable any existing object LOD output in your mod manager. If you have xLODGen output with both object LOD and
  terrain textures, leave it enabled and give the mod you export to a higher priority.
- On Windows, install WinFsp (see [Optional Tools](../getting-started/install.md#optional-tools)).

## Add the Layer

1. In the **Layers** panel, click **Run Tool** and choose **EasyLODF4…**.
2. Untick **Terrain** or **Objects** if you want to keep the LOD you already have for them.
3. Choose the **Quality** and the **Object texture size**. Higher values look better and make
   larger files.
4. Untick **Distant grass** if you do not want grass LOD, or choose how it looks.
5. Under **Worlds**, leave **All worlds** selected, or choose **Custom** and tick the worlds you want.
6. Click **Add and Build**.
7. If PatchStudio asks to create a mod for the files, accept.

When the build finishes, PatchStudio lists the worlds where some of the terrain was left out because it has no LOD
texture. If you install textures for those worlds, build the layer again.

## Match a Save

LOD normally shows the world as it is at the start of the game. If you want it to match your own game, click **Choose
Save…** and pick one of your saves. The LOD then follows your quests, the objects you scrapped and your settlements.

The layer becomes outdated when you save over the file you picked. If you do not want this, pick a save which you will
keep.

## Use the LOD in Game

1. Export the project to the same mod the files were saved to.
2. In your mod manager, enable the mod.

## Rebuild After a Change

Choose **Edit > Build All** to rebuild the layer after a change to your modlist (see [Update Outdated
Layers](update-layers.md)). EasyLODF4 only generates the parts of the world which changed, so this is faster than the
first time.

EasyLODF4 needs its data from the last build for this. If you turned off **Cache build data** in the project's settings,
it generates everything again each time.
