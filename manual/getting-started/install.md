# Install PatchStudio

PatchStudio runs on Windows and Linux. Both downloads are on the [GitHub releases page](https://github.com/jthoward64/patch-studio/releases),
and include everything PatchStudio needs to run, so you do not need .NET installed.

## Requirements

You need Skyrim Special Edition or Fallout 4 installed. A mod manager is not required, but PatchStudio can read your
modlists directly from Mod Organizer 2, Amethyst and Vortex.

## Windows

1. Download the Windows archive from the releases page.
2. Extract it anywhere you want other than protected folders like the game folder or `Program Files`.
3. Run `PatchStudio.exe`.

## Linux

PatchStudio is provided as a Flatpak. Download the `.flatpak` file from the releases page, then install it from your
software center or with:

```sh
flatpak install --user PatchStudio.flatpak
```

The Flatpak can read your home folder and drives, including games and mod managers installed through Steam, Heroic,
Lutris and Bottles.

## Optional Tools

Because synthesis patchers are compiled when you use them, you will need the [.NET SDK](https://dotnet.microsoft.com/download)
and [Git](https://git-scm.com/) installed. On windows these can be downloaded from the respective websites. On Linux Git is
included and the SDK can be aquired from [Flathub](appstream://org.freedesktop.Sdk.Extension.dotnet11)

## Next Steps

Continue with [Make Your First Patch](first-patch.md).
