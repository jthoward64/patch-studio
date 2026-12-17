# Layers

The **Layers** panel holds your project's changes, grouped by the type of output, in the order the game applies them.
Where two layers change the same thing, the higher one wins. [Organize Changes in Layers](../how-to/use-layers.md)
explains how to work with them.

Installed rule files and your load order are listed around your layers. They are there to show the order, and you cannot
change them.

**Add Layer** makes a new layer and makes it active. **Run Synthesis Patcher…** builds and runs a
[Synthesis](https://github.com/Mutagen-Modding/Synthesis) patcher on your modlist, putting its changes in a plugin layer
of their own.

## Markers

| Marker | Meaning |
| --- | --- |
| **active** | your changes go into this layer |
| **Stale** | a generated layer was made from things which have since changed |
| **Unused** | some of the layer does nothing, such as changes a higher layer makes again |
| **Misread** | the framework reads the written file differently from what you asked for |

Hover over a marker for the details.

## Right-Click Menu

| Item | What it does |
| --- | --- |
| **Make Active** | sends new changes to this layer |
| **Rename…** | renames it |
| **Move Up**, **Move Down** | reorders it (Alt+Up, Alt+Down) |
| **Change Type** | changes what it is exported as |
| **Select Its Records** | selects the records it changes |
| **Show Its Edits** | lists its changes |
| **Filter to Layer Records** | shows only those records in the **Records** panel |
| **Run Again…** | redoes a generated layer |
| **Move to New Folder…** | files it in a folder |
| **Delete Layer** | removes it |
