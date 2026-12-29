# Generate Grass and LOD

For Skyrim SE, PatchStudio can generate a grass cache with FasterNGIO, terrain LOD with xLODGen, and object, tree and
grass LOD with DynDOLOD. Each tool gets its own layer. You can skip the grass cache or the terrain if you do not want
them.

lodlite is another way to generate terrain, object and tree LOD, without xLODGen or DynDOLOD (see [Generate LOD With
lodlite](generate-lod-with-lodlite.md)).

## Before You Start

- Install [xLODGen](https://dyndolod.info/Help/xLODGen) and [DynDOLOD](https://dyndolod.info/), and the mods DynDOLOD
  requires. PatchStudio can download FasterNGIO for you.
- Install the other programs these tools need (see [Optional Tools](../getting-started/install.md#optional-tools)).
- Disable any existing LOD output in your mod manager. You can leave an existing grass cache enabled.

## Add the Grass Cache

1. In the **Layers** panel, click **Run Tool** and choose **Grass Cache…**.
2. If PatchStudio cannot find FasterNGIO, click **Download**. If you already have it, click **Choose…** instead.
3. Under **Worlds**, leave **From GrassControl.ini** selected, or choose **Custom** and tick the worlds you want.
4. Click **Add Only**.

The other settings are read from the `GrassControl.ini` in your modlist.

## Add the Terrain

1. In the **Layers** panel, click **Run Tool** and choose **xLODGen…**. If PatchStudio cannot find it, choose your
   `xLODGenx64.exe`.
2. Set the **Mesh Reduction** and texture sizes for each distance. Lower mesh reduction gives more detailed terrain.
3. If you use another mod for terrain LOD textures, untick **Textures**.
4. Under **Worlds**, leave **All worlds** selected, or choose **Custom** and tick the worlds you want.
5. Click **Add Only**.

## Add DynDOLOD

1. In the **Layers** panel, click **Run Tool** and choose **DynDOLOD…**. If PatchStudio cannot find it, choose your
   `DynDOLODx64.exe`. `TexGenx64.exe` needs to be in the same folder.
2. Choose the **Quality**. **As in the preset** uses the settings you last saved in DynDOLOD.
3. Tick **Grass** if you want grass LOD. You need a grass cache for this, and PatchStudio tells you if it found one.
4. Tick **3D trees** and any other options you want.
5. Click **Add Only**.

![The DynDOLOD Settings window](../images/dyndolod-settings.webp)

## Build the Layers

1. In the **Layers** panel, make sure **DynDOLOD** is above **xLODGen** and FasterNGIO. If you have [BodySlide or
   PGPatcher layers](build-outfits.md), put them below all three.
2. Choose **Edit > Build All**.
3. If PatchStudio asks to create a mod for the files, accept.
4. When the build finishes, read the messages from TexGen and DynDOLOD. PatchStudio explains what each one means.

You do not need to run TexGen yourself. PatchStudio runs it before DynDOLOD.

## Use the LOD in Game

1. Export the project to the same mod the files were saved to.
2. In your mod manager, enable the mod and its plugins, including the ones DynDOLOD made.

## Change the Settings

Right-click a layer and choose its settings, such as **DynDOLOD Settings…**. If a setting you want is not there, choose
**Configure in DynDOLOD…** or **Configure in xLODGen…** instead. The program opens, and the settings you choose in it
are saved in the layer.

## Rebuild After a Change

Choose **Edit > Build All** to rebuild the layers affected by a change to your modlist (see [Update Outdated
Layers](update-layers.md)).

PatchStudio reuses the textures from your last TexGen run when it can. To generate them again, right-click the DynDOLOD
layer and choose **Generate LOD With Fresh Textures**.
