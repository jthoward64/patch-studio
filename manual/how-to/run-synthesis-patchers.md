# Run Synthesis Patchers

PatchStudio can run [Synthesis](https://github.com/Mutagen-Modding/Synthesis) patchers and add their changes to your
project as layers. You do not need to install Synthesis. Because patchers are compiled when you use them, you will need
the .NET SDK and Git, plus WinFsp on Windows (see [Optional Tools](../getting-started/install.md#optional-tools)).

## Add a Patcher

1. In the **Layers** panel, click **Run Tool** and choose **Synthesis Patcher…**. If something is not installed,
   PatchStudio tells you what is missing and where to get it.
2. Choose where to get the patcher:
   - **From Synthesis's list** shows the same patchers you can add in Synthesis.
   - **From a git repository** uses the address of a repository, such as one on GitHub.
   - **From a folder** uses a patcher's source code on your computer.
3. If the repository or folder has more than one patcher, enter the **Project file** of the one you want.
4. Click **Build**.
5. If the patcher has settings, change them and click **Run**.

![The Run a Synthesis Patcher window](../images/synthesis-picker.webp)

The patcher runs on your load order and any layers below its own. Its changes are exported with the rest of your
project, so you will not have a separate `Synthesis.esp`.

> [!TIP]
> Patchers are programs and can do anything you can do on your computer, so only run ones you trust. PatchStudio asks you
> before it runs a patcher that can write to your disk. It also asks before it builds a patcher that came with someone
> else's project.

## If You Already Use Synthesis

Add a layer for each of your Synthesis patchers, then disable the plugin Synthesis made in your mod manager. If you
forget to disable it, [Health Checks](../reference/health.md) will warn you. The warning also lists any patchers in the
plugin which you have not added to your project yet.

PatchStudio reads your Synthesis settings to do this. If it cannot find them, a **Synthesis config** field appears in
the window where you pick a patcher. Choose the `PipelineSettings.json` file from your copy of Synthesis.

## Run a Patcher Again

1. Right-click the layer and choose **Build**.
2. Change the settings if you want to, then click **Run**. **Form** shows the settings as fields and **JSON** shows them
   as text. A few settings can only be changed under **JSON**.
3. If the result is different, PatchStudio shows how many records were added, removed and changed. Click **Keep** to
   accept the new result, or cancel to go back to the old one.

PatchStudio marks the layer when it needs to be run again (see [Update Outdated Layers](update-layers.md)).
