# Install PatchStudio

PatchStudio runs on Windows and Linux. Both downloads are on the [GitHub releases page](https://github.com/jthoward64/patch-studio/releases),
and include everything PatchStudio needs to run, so you do not need .NET installed.

## Requirements

You need Skyrim Special Edition or Fallout 4 installed. A mod manager is not required, but PatchStudio can read your
modlists directly from Mod Organizer 2, Amethyst and Vortex.

## Windows

1. Download `PatchStudio-windows-x64.7z` from the releases page.
2. Extract it with Windows 11's Explorer or [7-Zip](https://www.7-zip.org/), anywhere you want other than protected
   folders like the game folder or `Program Files`.
3. Run `PatchStudio.exe`.

## Linux

PatchStudio is provided as a Flatpak. Download the `.flatpak` file from the releases page, then install it from your
software center or with:

```sh
flatpak install --user PatchStudio.flatpak
```

You only need to do this once. After that, new versions arrive with the rest of your Flatpak updates.

The Flatpak can read your home folder and drives, including games and mod managers installed through Steam, Heroic,
Lutris and Bottles.

## Optional Tools

Some parts of PatchStudio need programs which are not included. You can install them later, when you need them.

| For | Windows | Linux |
| --- | --- | --- |
| Synthesis patchers, PGPatcher, Pandora, the grass cache, xLODGen, DynDOLOD, EasyLODF4, lodlite, precombines and previs, and your own programs | [WinFsp](https://winfsp.dev/rel/) | the `fuse3` package of your distribution, often installed already |
| Synthesis patchers | [.NET SDK](https://dotnet.microsoft.com/download) 10 or later, and [Git](https://git-scm.com/downloads) | the .NET SDK extension below; Git is included |

On Linux, install the .NET SDK [from your software center](appstream:org.freedesktop.Sdk.Extension.dotnet11) or with:

```sh
flatpak install flathub org.freedesktop.Sdk.Extension.dotnet11//26.08
```

Start PatchStudio again afterwards, so that it finds the SDK.

## Next Steps

Continue with [Make Your First Patch](first-patch.md).
