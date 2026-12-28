# Troubleshoot Problems

When PatchStudio notices something wrong with a project, a warning appears at the bottom right of the window. Click it
to see the details.

**View > Health Checks** looks for problems in the whole modlist (see [Health Checks](../reference/health.md)).

## Repair Project Folder

If PatchStudio closes unexpectedly while it is running a tool or a Recipe, the project needs to be repaired before you
can open it again. Click **Yes** when PatchStudio asks. This deletes the unfinished files, and keeps everything you had
saved. You may need to build the layer again.

## A Record Is Missing

Check that the right record type is chosen and that no filters are left over (**Clear All** removes them). The record's
plugin also needs to be active in the modlist's load order, and its mod must not be excluded. With Vortex or **Game
data**, you may need to [deploy first](add-a-modlist.md#do-i-need-to-deploy).

## Traits Are Missing

The bottom left of the window says how many patchers failed to load. **Settings > Configure PatchStudio… > Patchers**
says why.

Some Traits are only offered when the mod they are for is installed. Turn on **Traits for mods that aren't installed**
on the same page to patch for a mod you don't have, then reopen the project; though note that some patchers rely on
loading data from the installed mod, so even this checkbox won't enable everything.

## Changes Don't Show in Game

Make sure the layer holding the change is enabled, and export again. Then check that the exported mod is enabled, that
its plugin loads after the mods it changes and that you have deployed if your manager needs it.

If you imported rule files, disable the originals or their rules apply a second time.

## Get Help

When you report a bug, attach PatchStudio's log. You can find `latest.log` in `%LOCALAPPDATA%\PatchStudio\Logs` on
Windows and `~/.local/state/PatchStudio/logs` on Linux.
