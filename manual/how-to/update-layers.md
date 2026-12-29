# Update Outdated Layers

Layers made by [Recipes](run-recipes.md) and [tools](../reference/tools.md) do not update on their own. If you change
your modlist, or a layer below them, you may need to build them again.

## Find Outdated Layers

Layers which need to be built are marked in the **Layers** panel:

![The Layers panel with five tool layers, each marked Not built](../images/tool-layers.webp)

| Marker | Meaning |
| --- | --- |
| **Not built** | the layer has not been built yet |
| **Stale** | something this Recipe or Synthesis layer used has changed |
| **Out of date** | something this tool layer used has changed, or its files are missing |
| **Partly out of date** | only some of the outfits, voice files or lip sync need to be built again |

Hover over a marker to see what changed. Outdated layers are also listed in [Health Checks](../reference/health.md).

You may also see **File changed**, which means a file the layer built was edited or replaced by something other than
PatchStudio. You do not have to rebuild the layer if you changed the file on purpose.

## Build Everything

Choose **Edit > Build All** to build every layer which needs it. PatchStudio starts with the lowest layer and works up,
because higher layers can depend on lower ones.

You may be asked for input along the way:

- Before a Recipe or a Synthesis patcher with settings, its window opens with the settings you used last time. Click
  **Run** to continue.
- If a Recipe or Synthesis patcher gives a different result than before, PatchStudio shows how many records were added,
  removed and changed. Click **Keep** to accept the new result.

If a layer fails to build, PatchStudio stops there. Messages from the tools are shown at the end.

**Build All** skips disabled layers. It also skips layers made with your own [programs](../reference/tools.md#program),
so that it does not overwrite work you did in them. To update one of those, right-click it and use the **Run** menu.

## Build One Layer

Right-click the layer and choose **Build**, or click its marker. If a layer below it also needs to be built, PatchStudio
asks what to do. **Rebuild First** builds the lower layers too, and **Run Anyway** builds only the one you chose.

PGPatcher, DynDOLOD, EasyLODF4 and lodlite reuse some of their earlier work to save time. To build everything again, right-click
the layer and choose **Patch Meshes From Scratch**, **Generate LOD With Fresh Textures** or **Generate All LOD Again**.

## After Changing Your Modlist

1. Open your project.
2. Choose **Edit > Build All**.
3. Export the project again.
