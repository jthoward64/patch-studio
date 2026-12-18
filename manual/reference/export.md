# Export

**File > Export…** (Ctrl+Alt+S) writes your project's files. [Export a Patch](../how-to/export-a-patch.md) goes through
the steps.

The window lists what each output type will receive, along with any changes which will be left out because the chosen
formats cannot write them.

| Option | What it does |
| --- | --- |
| **Export as** | **Folder** for loose files, or **Zip** for one archive, asking where to save it when you click **Export** |
| **Format** | **Plugin**, or **Spriggit Text** to write the plugin as text files |
| **Output folder** | where the files are written |
| **Use Mod Folder** | points the export at a mod of this name in your mod manager |
| **Name** | the name of the new mod folder |
| **Flag as light plugins** | saves a plugin slot for each plugin small enough |
| **Split into several plugins** | offered when one plugin would need more masters than the game allows |
| **Preview Output** | shows the files which would be written |

If there are more new records than one light plugin can hold, you are asked whether to **Spread across multiple light
plugins** or **Keep in one full plugin**.

The project keeps the folder and options of its last export, and the window opens with them next time. An archive's
location is asked for each time, so exporting one leaves the remembered folder as it was.

## Sharing a Project

**File > Export Project as Zip…** packs up the project itself rather than its output, so someone else can open it with
**File > Import Project From Zip…**.
