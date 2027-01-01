# PatchStudio

An interactive studio for hand-authoring patches to records of any type in Skyrim Special Edition and Fallout 4.
.NET 11, Avalonia 12, ReactiveUI with DynamicData (strict MVVM), Mutagen. GPL-3.0-only.

## Layout

- `src/PatchStudio.Contract`: the patcher API, the only published one (XML docs required, CS1591 on).
- `src/PatchStudio.Core`: modlists, records, projects, patching, export, mesh shape.
- `src/PatchStudio.App`: the Avalonia app.
- `src/Patchers/<Name>`: one project per patcher, built to `artifacts/patchers/<Configuration>/<Name>/` and loaded at runtime in its own
  context; the host supplies the contract, Mutagen and `Kit` (`PatchStudio.Patchers.Kit`), the library every
  patcher shares. Each patcher words its own text from its own `Strings.resx`.
- `tests/`: see `tests/README.md` for what each test project covers and the env vars that switch on the heavy ones.

## Build and test

```sh
# Often disabling node reuse helps ram use on iterative compiles
export MSBUILDDISABLENODEREUSE=1
dotnet build PatchStudio.slnx
dotnet test
```

The learned mesh shape model (`src/Patchers/Kit/Data/MeshShapeModel.bin.gz`) is in Git LFS: run `git lfs install` once in a
clone, or the build embeds a pointer and the model will not load.

BodySlide's source is a submodule, compiled with CMake and a C++ compiler, with the base library of the wxWidgets one,
into the library that builds outfits: run `git submodule update --init --recursive` once in a clone. NanoSVG's source is
one too, built the same way into the library that draws SVG icons; leave it at `7ba839c`, after the memory fixes that
Wheeler's copy lacks and before upstream reads style sheets, which Wheeler's does not. PGPatcher's source is one too,
built into `pgtools` with CMake, Ninja and vcpkg: set `VCPKG_ROOT` to a vcpkg checkout (on Windows the Visual Studio C++
build tools are found with vswhere). previsibine's source is one too, built with Cargo into the `libpvb` library that
makes precombines and previs; a rustup without a default toolchain is given stable. After bumping it, run
`build/flatpak/generate-cargo-sources.py`, which rewrites the Flatpak's crate sources and, through cargo-about, the
crates' notices in `build/notices/crates`. EasyLODF4's source is one too, built with CMake and vcpkg, and nifly from
PGPatcher's submodule, into the library that makes Fallout 4's LOD. lodlite's source is one too, built the same way into
the library that makes Skyrim's; on Linux it draws trees through DXVK, a submodule with submodules of its own, which needs
Meson, Ninja and glslang. A layer names the version of lodlite's SKSE plugin it needs from `kVersion` in
`external/lodlite/src/lod/Build.h`, so bump lodlite only to a released version. LOOT's Skyrim SE and Fallout 4
masterlists and its prelude are submodules too (`external/loot-*`), from which the build derives a table of Bash tags: it
fails on a tag or condition it cannot read, so bump them only on purpose and review what the bump brings.

Warnings are errors, with `AnalysisLevel` `latest-all` and code style enforced in the build. Fix the code rather than
suppressing; a genuinely inapplicable rule gets a narrowly scoped suppression with a reason.

`Pandora.Library` is packed into `build/flatpak/vendor`, which `nuget.config` lists as a feed, from the `patchstudio`
branch of a local Pandora Behaviour Engine checkout (`dotnet pack Pandora.Library.csproj`). Bump its package version on
every repack and in `Directory.Packages.props`; NuGet's cache keys by version, so a reused one silently keeps the old
build.

Real modlists take gigabytes per session. Run one at a time, named explicitly and capped with `DOTNET_GCHeapHardLimit`.
Mesh shape compares pin the profile with `MODLIST_FILE` / `PLUGINS_FILE`; never edit the mod manager's profile files.

Raising `Version` in `Directory.Build.props` on main is a release: once CI passes there, it tags that version and
publishes the packages, as a pre-release with an `-alpha.N` or `-beta.N` suffix. Only raise it when asked.

Known flaky: `DistributeTests`' leveled-list timeout and `CachesViewModelTests` under load; rerun before blaming a
change.

## Working

- Never launch the app. Prove behaviour with tests, strong and end to end across layers; anything only visible on
  screen goes in `docs/review-checks.md` as what to do and what to see.
- Large scratch data, probes and parallel worktrees live in a scratch directory outside the checkout. Land a worktree's
  unit by rebasing onto main, running every suite, then `git merge --ff-only` in the main checkout.
- The Nexus token comes from Amethyst's keyring, held in memory only, never printed or written; refresh it only through
  Amethyst.

## Conventions

- SPDX header on every new file:
  `// SPDX-FileCopyrightText: 2026 NAME <EMAIL>` then `// SPDX-License-Identifier: GPL-3.0-only`.
- A file ported from someone else's script instead carries a `SPDX-FileCopyrightText` line for each original author
  (the year of their source) and then ours, the source's `SPDX-License-Identifier` (`LicenseRef-...` with its text in
  `LICENSES/`, which the build adds to the shipped notices), and `// Ported from <repository> <commit>: <path>` for
  each source file. The source gets an entry in the About credits; a credit it asks for also goes in the patcher's
  description.
- File-scoped namespaces, usings outside the namespace (`.editorconfig`).
- Small single-concern files, one code path rather than parallel ones.
- Every user-visible string goes through `Strings.resx`, with a `Strings.<culture>.resx` beside it for es, fr, de, ru,
  ja, zh-Hans and zh-Hant. Rules in `docs/translation-glossary.md`.
- Comments sparse: only what a reader cannot derive from the code. No history, no rationale.
- No em-dashes anywhere: code, strings, comments, docs, commits.
- Commit messages: one subject line describing the behaviour from the user's side, no body, no trailers.
- UI follows the KDE HIG (https://develop.kde.org/hig/): Title Case for buttons, menu items,
  window titles and column headers, sentence case elsewhere; help text per its `text_and_labels.md`.

## Project rules

- Nothing persisted is real user data yet: no migrations or old-format handling.
- The contract may change freely; don't bump its version.
- Resolve bare runtime FormIDs only within the game's own masters (`FormRefs.Runtime`), never past them.
- Talk about keyword vocabularies directly; OKT code is only for OKT's own `Edits.json`.
- A record's name disagreeing with its mesh shape is a flag, not proof: check the meshes before changing a rule.
- BodySlide replacers ship sources and their built meshes sit in an output mod, so no loose NIF does not mean no mesh.

## Docs

`docs/` is local only (excluded in `.git/info/exclude`), so it is not in history and git cannot restore it.

- `work/`: work by module and unit, one file per module in `open/`, `wip/` or `done/` by its state (`work/README.md`).
  `review-checks.md`: on-screen checks waiting for the user. `TODO.md`: untriaged ideas.
- `spec.md`: what the app is and does.
- `mesh-shape/`: how armor mesh shape is measured (`design.md`), the compare tools and workflow (`tools.md`), keyword
  vocabularies (`keywords.md`), and where readings differ from curated lists (`divergences.md`).
- `patchers/`: writing a patcher (`writing.md`), scope, survey and evaluation of frameworks, Trait controls, mod managers.
- `rule-syntax/`: each framework's rule syntax; cited from code and tests, so keep the paths.
- `third-party/`: upstream mod docs (FIS, ORF, SAKR, ANDD, FallUI sorter, ECO, WOP).
- `archive/`: finished hand-offs, logs and spikes, kept as written.
