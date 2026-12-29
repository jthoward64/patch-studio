# Testing

```sh
dotnet test                    # every test project
dotnet test -- --coverlet      # with line and branch coverage
```

Coverage comes from coverlet.MTP and is written as Cobertura, one `coverage.cobertura.*.xml` per test project, under
`TestResults/`. The patchers are covered too: `Directory.Build.targets` here points coverlet at the `patchers/` folder
each test project loads them from.

Shared test project setup (xunit.v3, Shouldly, coverlet) lives in `Directory.Build.props` here and applies to every
project whose name ends in `.Tests`.

Tests that mount a folder are skipped where nothing mounts one; `PATCHSTUDIO_MUST_MOUNT=1` makes that a failure, as in CI.
Tests that make Skyrim's LOD draw with the graphics card. `PATCHSTUDIO_NO_GRAPHICS=1` skips them, as in CI, since drawing
without one takes minutes for each.

## Projects

- `PatchStudio.Core.Tests`: Core, mostly against fake patchers. `SPRIGGIT_CLI` names an installed Spriggit command line
  tool of the release `SpriggitText.Version` gives, to compare exported Spriggit text with what it writes; it needs
  `dotnet` on the PATH and downloads its translation packages. `LAYER_FILES` names an empty folder on a drive with room for
  a layer of 18,000 files, taken through everything done to one with its memory and times reported.
  `PATCHSTUDIO_SETS_PINS` names the armor sets the offline rules found for the base games' and Creation Club's plugins
  (scratch `data/corpus/sets/export_pins.py`), which `ArmorSetsPinTests` reads from the games' own data folders and compares.
  `PATCHSTUDIO_OUTFIT_PINS` names the best outfits the offline ranking proposes from those armors
  (`export_outfit_pins.py`), which `OutfitProposalsPinTests` compares with the app's.
  `LIP_GENERATOR` names the Creation Kit's `LipGenerator.exe` in a Fallout 4 folder, to compare the lip data it makes for
  lines of the game's with the game's own; Wine's Flatpak cannot see `/tmp`, so point `TMPDIR` elsewhere.
  `XVASYNTH` names an `xVASynth.exe` with Fallout 4 voices installed, to have one of each kind say lines, `TMPDIR` likewise.
  `PATCHSTUDIO_PREVIS_MODLIST` names a Fallout 4 modlist (its name or Amethyst profile) whose cells' precombines and previs
  are scanned, with the time, memory and faults written to `previs-scan.txt` in the folder `PATCHSTUDIO_PREVIS` names.
- `PatchStudio.Patchers.Tests`: each built patcher, against in-memory plugins.
- `PatchStudio.EndToEnd.Tests`: a modlist written to disk, every built patcher, actions, export, and the exported files
  read back, through the same entry points the app uses.
- `PatchStudio.Tests`: the app's view models and views, on Avalonia's headless platform over the real `App`, driven
  as a user would against a modlist on disk. Each test body runs through `Headless.Run`, and `Ui.Until` pumps the
  dispatcher until what it waits for is on screen. One app serves the whole run, since ReactiveUI's main thread
  scheduler is static. `BindingErrors` fails a view test on any binding error Avalonia logs.
- `PatchStudio.Traits.Tests` and `PatchStudio.Tools.Tests`: the same for the Traits panel, and for the layers other tools
  make (Synthesis, PGPatcher, Pandora, BodySlide and the like). One UI thread runs one test at a time, so these are
  projects of their own to run beside `PatchStudio.Tests`. All three import `UiTests.props`, which compiles the helpers in
  `Shared/` into each.
- `PatchStudio.Screenshot.Tests`: the app's windows drawn with Skia and written as PNGs to the folder
  `PATCHSTUDIO_SCREENSHOTS` names, for looking at spacing and colour; skipped without it. It links
  the headless helpers in `Shared/`.
- `PatchStudio.Responsiveness.Tests`: a modlist found on this computer opened in the real main window on the
  headless platform and worked through as a user would, with a report of how long each step took to show its result and
  every time the UI thread stopped answering for over 50 ms; skipped unless `PATCHSTUDIO_RESPONSIVENESS_MODLIST` names
  the modlist and `PATCHSTUDIO_RESPONSIVENESS` a folder for the report. One modlist per run, since a real modlist's
  session takes gigabytes. Its test executable can run under `dotnet-trace collect` for the stacks behind the stalls.
- `PatchStudio.Tests.Support`: shared helpers and fakes; excluded from coverage, like the fixture patcher.

`assets/` holds meshes redistributed with their authors' permission for the mesh shape tests, and the font the headless
tests lay text out with, credited in `assets/CREDITS.md`.
