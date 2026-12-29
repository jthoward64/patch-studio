# Rebuild Precombines and Previs

For Fallout 4, PatchStudio can generate new precombined meshes and previs for cells changed by your project or your
modlist. The files are saved to a mod, and the changes to the cells are exported in your project's plugin.

## Before You Start

- You need a graphics card which supports Vulkan and hardware ray tracing.
- Install the other programs this tool needs (see [Optional Tools](../getting-started/install.md#optional-tools)).
- Finish the other changes to your modlist first if you can. Any change to a cell you built means building it again.

## Find Broken Cells

You can skip this section if you only want to rebuild the cells your project changes.

1. Choose **View > Health Checks**.
2. Select **Precombines and Previs** and click **Run**.
3. Read the findings. Each one names a plugin, how many cells it affects and what is wrong with them.

PatchStudio can rebuild the cells whose precombines or previs a plugin breaks, including cells whose previs file is
missing or out of date. It does not rebuild cells where a plugin turns precombines or previs off, because the author may
have done so on purpose.

## Build the Cells

1. In the **Layers** panel, click **Run Tool** and choose **Precombines and Previs…**. You can also click **Add Layer**
   on a finding in **Health Checks**.
2. Choose which cells to build:
   - **Cells the project changes** builds the cells changed by the layers below this one, including cells where you only
     moved or disabled an object.
   - **Cells the load order breaks** builds the broken cells found by the health check.
   - **Every cell** builds all of the cells in your load order, which takes far longer.
3. Click **Add and Build**.
4. If PatchStudio asks to create a mod for the files, accept.

Put this layer above any layers which change cells, because it only uses the changes below it.

Outdoors, previs is shared by blocks of nine cells, so PatchStudio also rebuilds the previs of the cells in the same
block.

> [!TIP]
> PatchStudio skips a cell if it uses a record from a plugin which is not in your load order. Outdoors, this also applies
> to the cells around it. The skipped cells and the missing plugins are listed in **Health Checks**.

Cells added by a light plugin do not get precombined meshes, because the game does not find them. Indoors, they do not
get previs either. A cell marked No Previs only gets precombined meshes. The cells which are skipped or get no previs are
listed in the log while the layer is built.

## Use the Cells in Game

1. Export the project to the same mod the files were saved to.
2. In your mod manager, enable the mod and your project's plugin.
3. Move your project's plugin below every other plugin which changes the cells you built.

If another plugin which changes one of the cells loads after your project's plugin, the new precombines and previs may
not be used in that cell.

## Rebuild After a Change

Choose **Edit > Build All** to rebuild the layer after a change to your modlist (see [Update Outdated
Layers](update-layers.md)). PatchStudio keeps the meshes and previs which would come out the same and only generates the
rest.

If you cancel a build, the next one continues from the previs which was already finished. This also works for a layer's
first build.

PatchStudio needs its data from the last build for this. If you turned off **Cache build data** in the project's
settings, it generates everything each time (see [Settings](../reference/settings.md)).

The files only work with a plugin of the name they were built for. If you rename your project or its plugin, the layer is
marked as out of date, and you will need to build it again before you export.

To build different cells, right-click the layer and choose **Cells…**. Click **Save and Build** when you are done.
