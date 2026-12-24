# Organize Changes in Layers

The changes in a project are kept in layers, much as in an image editor. Each layer can be disabled, reordered or
deleted on its own.

## Layer Types

Every layer has a type, which decides what it is exported as: a plugin, or the files of a framework such as KID or
SkyPatcher. The **Layers** panel groups layers by type, in the order the game applies them, and where two layers change
the same thing the higher one wins. Your load order and any installed rule files are listed there too, though you cannot
change them.

![The Layers panel with a KID layer, which is active, above a plugin layer and the load order](../images/layers.webp)

Not every type can store every change (a KID layer can add keywords, but cannot change an item's weight). When the
active layer cannot store what you are doing, PatchStudio asks which layer to put it in.

## Add a Layer

1. In the **Layers** panel, click **Add Layer**.
2. Choose a type.

The new layer becomes the active one, and your changes are added to it. To switch to a different layer, double-click it,
or right-click it and choose **Make Active**.

**Run Tool**, beside **Add Layer**, makes layers with [tools](../reference/tools.md) such as BodySlide, Pandora or
DynDOLOD.

## Arrange Layers

Drag a layer by its handle to move it, or press Alt+Up or Alt+Down. Layers stay within their type's group.
Right-click a layer to **Rename…** it, to **Move to New Folder…** or to **Change Type**.

Untick a layer to disable it. A disabled layer is ignored everywhere, including in the export. **Delete Layer** removes
it, and like other changes this can be undone with Ctrl+Z.

When you disable a layer a tool built files for, the next export or build moves the files to a `.patchstudio-disabled`
folder inside the exported mod. Enable the layer again and they return, with no need to rebuild. To free the space,
right-click the layer and choose **Clear Built Files**. Deleting the layer deletes its files at the next export.

## See What a Layer Changes

Right-click a layer and choose **Show Its Edits** to list its changes, **Select Its Records** to select them, or
**Filter to Layer Records** to show only those in the **Records** panel.
