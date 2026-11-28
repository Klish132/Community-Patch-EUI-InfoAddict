# Build and maintenance notes

This page is for whoever builds or updates the releases. Players only need
[the install guide](install.md).

Everything this project owns lives in the `community-patch-eui-ia` folder: the EUI layer, the
InfoAddict package, the build tool and these notes. The repository root holds the upstream fork and
the read-only inputs the build consumes: `UI_bc1` and `(3a) VP - EUI Compatibility Files`.

All paths in the commands below are relative to the repository root. A path that names a file of
this project is written relative to the project folder, so `eui\merge.json` is
`community-patch-eui-ia\eui\merge.json` and `dist` is `community-patch-eui-ia\dist`. The build reads
the upstream folders, merges and patches them, adds this project's files and the InfoAddict package,
checks the result and writes the release archive. It never modifies `UI_bc1` or the `(3a)` folder.

## Prerequisites

- Windows. The tool loads the game's 32-bit `lua51_Win32.dll` for the syntax check, so the tool itself
  is published as a 32-bit, self-contained .NET 10 program.
- The .NET 10 SDK. `dotnet --list-sdks` must show a 10.x SDK.
- Optional but recommended: a Civilization V installation, used for the Lua syntax check. The tool
  finds it through the Steam registry and the usual paths, or takes `-GameDir`.

The first build downloads the 32-bit .NET runtime pack from NuGet and takes a couple of minutes. Later
builds take a few seconds.

## Commands

From the repository root:

```bat
community-patch-eui-ia\build.cmd                    :: build both DLC folders into community-patch-eui-ia\dist
community-patch-eui-ia\build.cmd -Zip               :: also write the release zip
community-patch-eui-ia\build.cmd -Version 0.2.0     :: set a different version (default: eui\version.txt)
community-patch-eui-ia\build.cmd -GameDir "D:\SteamLibrary\steamapps\common\Sid Meier's Civilization V"
community-patch-eui-ia\build.cmd -SkipLuaCheck      :: machines without the game
community-patch-eui-ia\build.cmd -Clean             :: start from an empty dist folder
community-patch-eui-ia\build.cmd -Capture dist      :: rewrite eui\patches from an edited dist folder
community-patch-eui-ia\build.cmd -Help              :: all options
```

`build.cmd` runs `dotnet publish` for `community-patch-eui-ia\tools\build\CpeuiBuild.csproj` and then
the produced `community-patch-eui-ia\tools\build\out\CpeuiBuild.exe`. Anything after `build.cmd` is
passed to the tool, so it can also be run from any current directory.

## Output

```
community-patch-eui-ia\dist\
  UI_bc1\                          EUI DLC: upstream EUI + merged (3a) + patches + CPEUI files
  InfoAddict\                      InfoAddict DLC: package + untouched mod folder
  SHA256SUMS.txt                   checksums of every file in both folders
  CP-EUI-InfoAddict-<version>.zip  release (only with -Zip)
```

The zip contains `UI_bc1\`, `InfoAddict\`, `INSTALL.md` (from `community-patch-eui-ia\docs\install.md`),
`CREDITS.md` (from `community-patch-eui-ia\docs\credits.md`) and `SHA256SUMS.txt`. A check refuses to
write the zip if it would contain a script, an executable or a DLL.

## What the build does

1. Deletes the previous `dist\UI_bc1` and `dist\InfoAddict` folders.
2. Copies `UI_bc1` from the repository into `dist\UI_bc1` (190 files).
3. Copies every file listed in `eui\merge.json` from `(3a) VP - EUI Compatibility Files` to its
   destination in the package. Every file under the compatibility mod's UI folders must be listed
   either as a copy or as a deliberate skip, so a new file in a future release stops the build.
4. Applies the six unified diffs from `eui\patches` to the upstream files named in
   `eui\patches.json`. There is no fuzz: if the surrounding lines changed, the build names the line
   it could not match.
5. Copies `eui\files` into the package: the project package file, the highlight styles and the
   fallback text.
6. Copies `infoaddict\Mods` and the InfoAddict package file into `dist\InfoAddict`.
7. Checks the result: every package directory exists and has files, every text file listed in a
   package exists, authored XML parses, no empty files, every Lua file compiles with the game's Lua
   5.1, the InfoAddict modinfo md5 list matches, the expected markers are present and the removed
   settler vision code is absent.
8. Writes `SHA256SUMS.txt` and optionally writes the zip.

## The merge model

Two tables describe the delta against upstream, and nothing else should need editing for a version
bump.

- `eui\merge.json` lists files copied unchanged from `(3a)` to the EUI package, plus the files
  deliberately not merged and the reason for each. The build stops if the `(3a)` folder has a UI file
  that the table does not mention.
- `eui\patches.json` lists files that are patched, with the source root (`3a` or `uibc1`), the source
  path, the destination and the patch file. The diffs in `eui\patches` are ordinary unified diffs
  against the upstream file; they are committed so a reviewer can read exactly what changed.

## Working on the layer (capture mode)

The patch files are generated output, not something to edit by hand. The normal way to change a
patched screen is:

1. `community-patch-eui-ia\build.cmd` to assemble `community-patch-eui-ia\dist`.
2. Copy `dist\UI_bc1` into the game's `Assets\DLC` (or edit the installed copy directly) and test the
   change in the game.
3. Edit the assembled Lua or XML in a text editor with syntax highlighting - `dist\UI_bc1\...` or the
   installed copy. Changes to a patched file, or to a file this project owns, are the ones that can be
   stored.
4. Run `community-patch-eui-ia\build.cmd -Capture <folder>`, where `<folder>` is `dist`, the game's
   `Assets\DLC` folder, or a single `UI_bc1` folder. The tool:
   - regenerates each patch in `eui\patches` from the upstream file and the edited file, and proves the
     generated diff applies back to the edited file before writing it;
   - copies edited files this project owns back into `eui\files`;
   - rebuilds into a temporary folder and compares it with the captured one, so an edit that the
     project cannot store is reported instead of silently lost.
5. Review the change with `git diff community-patch-eui-ia\eui` and commit it.

`-Capture` fails when a file that the build copies from EUI or `(3a)` was edited in the captured
folder: those files always come from upstream. To change one, either add an entry to
`eui\patches.json` (the diff is then generated by `-Capture`) or put a copy of the whole file in
`eui\files`, which the build copies over the package.

## Updating to a new Community Patch or EUI release

1. Update the fork to the new release and check that `UI_bc1` and `(3a)` changed as expected.
2. Run the build. If a patch no longer applies, the message names the file and the line where the
   context stopped matching. Open the patch and the upstream file, move the hunk to the new context,
   and run the build again. Keep the change itself the same, or rewrite the patch deliberately.
3. If the `(3a)` folder gained files, the build lists them; decide whether they replace an EUI file
   (add them to `merge.json`), are Vox Populi only (list them as skipped with a reason), or need a
   patch (add them to `patches.json`, then `-Capture` the new file).
4. Bump `eui\version.txt`, run `community-patch-eui-ia\build.cmd -Zip`, and test with the checklist in
   [testing notes](testing.md) before publishing.

## Known gotchas

- **Line endings.** The game reads the InfoAddict modinfo md5 values and compares them with the files,
  so `community-patch-eui-ia/infoaddict/**` is marked `-text` in `.gitattributes` and those files must
  stay byte identical. The build itself normalises line endings for patching and writes the upstream
  file's line endings back.
- **Upstream stubs.** Some EUI XML files are deliberate placeholders or contain duplicate attributes
  that the game tolerates. The XML check therefore only parses files this project authors.
- **Text loading.** This project loads its text through the DLC package's `<TextData>` entries. The
  previous pack loaded the same files through a mod's `UpdateDatabase` action. If a future game build
  ever shows raw `TXT_KEY_` values for the EUI options or for InfoAddict, move the text files into a
  small mod inside the EUI DLC and load them with `UpdateDatabase` instead.
- **Package priorities.** `EUI_2.Civ5Pkg` is patched from priority 250 to 350. The community CP
  multiplayer modpack is a DLC at priority 300 that ships its own copies of the vanilla `InGame`,
  `CityView`, `LeaderHeadRoot`, `MapGenerator` and `MiniMapPanel` screens; without the bump, the
  modpack's city view, leader screen and minimap replace EUI's in multiplayer. `CPEUI.Civ5Pkg` is at
  360 so it still loads after EUI. Keep those numbers in this order when changing packages.
- **Package identifiers.** `CPEUI.Civ5Pkg` uses a GUID unique to this project. `InfoAddict.Civ5Pkg`
  mirrors the layout of a package that was confirmed to load this mod. Do not reuse another project's
  GUID; the game treats a GUID as the identity of an installed package.
- **Game build.** CP 5.5's executable hooks are tested on game build 1.0.3.279 with DirectX 11. A
  Steam update can invalidate them until the Community Patch ships an update.
- **Cache.** After installing or replacing the DLC folders, delete the `cache` folder in the user's
  Documents folder, or the game may keep the previous interface. For multiplayer, delete it before
  each session: a cache built with different content makes clients disagree, which shows up as
  desyncs.

## Publishing a release

1. `community-patch-eui-ia\build.cmd -Zip` and confirm `BUILD PASSED` and a sane file count.
2. Run the checks in [testing notes](testing.md), at least the single player pass and one two-player
   resync.
3. Create a GitHub release named after `eui\version.txt`, attach
   `community-patch-eui-ia\dist\CP-EUI-InfoAddict-<version>.zip`, and mention the Community Patch
   version it targets.
4. Keep the previous release available so players can match versions in multiplayer.
