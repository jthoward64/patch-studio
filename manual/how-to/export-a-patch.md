# Export a Patch

Saving a project does not change your game. To use your changes in game, export the project as a mod.

1. Choose **File > Export…**.
2. Give the patch a **Name** and choose an **Output folder**. With Mod Organizer 2 or Amethyst, **Use Mod Folder**
   points it at a new mod in your mod manager.
3. Click **Export**.
4. Enable the new mod in your mod manager, move its plugin to the end of the load order and deploy if your manager needs
   it.

> [!TIP]
> Some mod managers may not pick up mods added directly to their stage, sometimes you may need to export your mod to a ZIP
> the first time you install it. **Use Mod Folder** should work fine from then on

> [!TIP]
> Read any warnings at the bottom of the window after exporting. A change which could not be written is listed there.

You get a plugin, the rule files of any framework layers, or both, depending on the layers in your project. Turn on
**Preview Output** to read the files before you write them.

![The Export window with the output preview open, showing the line written to a KID file](../images/export-preview.webp)

The plugin and rule files are named after your project, which you can rename under **Settings > Configure PatchStudio… >
Project**. The **Name** in this window is used for the new mod when you click **Use Mod Folder**.

PatchStudio will only write to an empty folder or one holding an earlier export, so it never overwrites anyone else's
files. Exporting again replaces what it wrote before. The project remembers the folder and options you last exported
with (once you save it), so the next export starts from the same place.

## Options

Setting **Export as** to **Zip** writes a single file to install or share. The folder and name are hidden while it is
chosen, and clicking **Export** asks where to save the archive instead. **Flag as light plugins** saves a plugin slot.
Setting **Format** to **Spriggit Text** writes the plugin as text, which is handy if you keep your patch in git.
