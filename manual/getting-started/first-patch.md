# Make Your First Patch

In this tutorial you will change a few pieces of armor, export the changes as a plugin and enable it in your mod
manager. Steps are the same for either game, and it does not change any of your existing mods.

## Create a Project

1. Open PatchStudio and choose **File > New Project…**.
2. Select your modlist from the list. Use the search box if you have a lot of them.
3. Leave **Start with** set to **From scratch**, then click **Choose**.
4. Choose where to keep the project, then click **Save**. PatchStudio makes a folder there for the project, named after
   your modlist unless you type another name.

> [!TIP]
> You can star frequently used modlists in the new project menu

> [!TIP]
> If you make a `PatchStudio` folder in your Documents, the dialog in step 4 starts there.

![The New Project window, with a modlist selected and Start with set to From scratch](../images/first-patch-modlist.webp)

PatchStudio now reads your load order. This can take a while for a large modlist or on slower machines.

New projects start with a plugin layer where any changes are stored, you can see it in the **Layers** panel.

## Find Some Armor

The **Records** panel lists the records in your load order.

1. Select **Armor** as the record type.
2. Type part of a name in the search box, such as `boots`.
3. Click a record to select it. To change several at once, hold Ctrl or Shift while you click.

The panels beside the list show the selected record. The **Inspector** shows its current values and which plugin set
each one, and the **3D** panel shows its model.

![A pair of boots selected in the Records panel and shown in the 3D panel](../images/first-patch-select.webp)

## Add a Trait

The **Editor** panel shows the Traits of the selected records. Choose a Trait from its list, or tick its box, to add it.
For example, set **Armor material** to Leather on a pair of leather boots. PatchStudio works out which keywords and other
changes it needs, and the Inspector shows the result.

![The Editor panel with Armor material set to Leather](../images/first-patch-trait.webp)

Some Traits may be highlighted as suggestions. Click **Accept** to take one.

If you change your mind, press Ctrl+Z to undo.

## Save the Project

Press Ctrl+S to save your changes into the project's folder. A project is a folder full of XML files representing your
project, so you can see exactly what is being edited, or even track it in git. To move or copy a project, move or copy
its folder. You can open your project again later with **File > Open Project…** to carry on where you left off.

## Export the Patch

1. Choose **File > Export…**.
2. Enter a **Name** for your patch.
3. If your modlist comes from a mod manager, click **Use Mod Folder** to export into a new mod. Otherwise, choose an
   empty **Output folder**.
4. Click **Export**.

![The Export window, with the output folder and name filled in](../images/first-patch-export.webp)

> [!TIP]
> Some mod managers may not pick up mods added directly to their stage, sometimes you may need to export your mod to a ZIP
> the first time you install it. **Use Mod Folder** should work fine from then on

## Enable the Patch

If you exported into a mod folder, refresh your mod manager, then enable the new mod and its plugin. Otherwise, install
the files in the output folder the same way you would install any other mod.

Start the game and check your armor. When you want to make more changes, edit the project and export it again.

## Next Steps

The [How-To](../how-to/index.md) pages explain each task in more detail, including
[applying Traits](../how-to/apply-traits.md), [running Recipes](../how-to/run-recipes.md) and
[using layers](../how-to/use-layers.md).
