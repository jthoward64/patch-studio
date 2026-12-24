# Layers

The **Layers** panel holds your project's changes, grouped by the type of output, in the order the game applies them.
Where two layers change the same thing, the higher one wins. [Organize Changes in Layers](../how-to/use-layers.md)
explains how to work with them.

Installed rule files and your load order are listed around your layers. They are there to show the order, and you cannot
change them.

**Add Layer** makes a new layer of the type you choose and makes it active. **Run Tool** runs a patcher, a LOD tool or a
program of your own into a new layer. [Tools](tools.md) describes each of them.

## Build Layers

A layer made by a tool or by Recipes is built from your modlist and the layers below it. When those or its settings
change, it needs building again. Right-click it and choose **Build**, or choose **Edit > Build All** to build every
enabled layer that needs it, from the lowest up. The layers of your own programs are left for you to run.

If layers below the one you build are not built or are out of date, PatchStudio asks whether to **Rebuild First** or
**Run Anyway**.

## Markers

| Marker | Meaning |
| --- | --- |
| **active** | your changes go into this layer |
| **Not built** | a tool has not made this layer's files yet |
| **Stale** | the layer was made from things which have since changed; click it to build the layer again |
| **Unused** | some of the layer does nothing, such as changes a higher layer makes again |
| **Misread** | the framework reads the written file differently from what you asked for |

A tool's layer can show other markers when its files are incomplete or out of date. Hover over a marker for the details,
and click a Health Checks mark to see the [findings](health.md) about the layer.

## Right-Click Menu

| Item | What it does |
| --- | --- |
| **Build** | builds the layer, or runs what made it again |
| **Make Active** | sends new changes to this layer, as does double-clicking it |
| **Rename…** | renames it |
| **Move Up**, **Move Down** | reorders it (Alt+Up, Alt+Down) |
| **Change Type** | changes what it is exported as |
| **Select Its Records** | selects the records it changes |
| **Show Its Edits** | lists its changes |
| **Filter to Layer Records** | shows only those records in the **Records** panel |
| **Run** | opens the layer's [program](tools.md#program) again, **From Scratch** or **From the Last Result** |
| **Move to New Folder…** | files it in a folder |
| **Delete Layer** | removes it |

Layers made by a tool also have their settings in this menu, such as **DynDOLOD Settings…**.
