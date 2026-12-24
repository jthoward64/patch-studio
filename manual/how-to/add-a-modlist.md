# Add a Modlist

A modlist is the set of mods and plugins a project patches. PatchStudio finds your game installs, Mod Organizer 2
instances, Amethyst profiles and Vortex deployments by itself, so you may find yours is already listed when you make a
new project. If it is not, you can add it.

1. Choose **Settings > Configure PatchStudio…** and open **Modlists**. When a new project finds no modlist at all,
   **Add Modlist…** opens the same page.
2. Click **New** and choose **Mod Organizer 2**, **Amethyst**, **Vortex** or **Game data**.
3. Fill in the fields:
   - **Mod Organizer 2**: the instance's `ModOrganizer.ini` and a profile.
   - **Amethyst**: the staging folder and a profile.
   - **Vortex** or **Game data**: the game, its folder and your `plugins.txt`.
4. Give it a name and click **OK**.

> [!TIP]
> Vortex records Windows paths, so on Linux you may need to set **Wine prefix** to the prefix Vortex runs in.

## Do I Need to Deploy?

With Mod Organizer 2 or Amethyst there is no need, as PatchStudio reads the mods of the profile you picked straight from
where the manager keeps them.

With Vortex you do, since PatchStudio reads what Vortex last deployed. If you have changed your mods since then, deploy
again first. The same goes for **Game data**, which only sees what is in the game's data folder.

## Exclude a Mod

The list of mods under a modlist has an **Exclude** column. Tick a mod to have PatchStudio read the modlist without it,
for example to leave out an old copy of your own patch.

![A list of mods with the Exclude box of one of them ticked](../images/modlist-settings.webp)

## Use a Project With Another Modlist

A project is not tied to where your mods are stored. To move it to another modlist, such as a new profile, choose
**File > Rebind to Modlist…**. PatchStudio then tells you how many of the project's records are missing from it.
