# Build and maintenance notes

This page is for whoever builds or updates the releases. Players only need
[the install guide](install.md).

Everything this project owns lives in the `community-patch-eui-ia` folder: the EUI layer, the
InfoAddict package, the build tool and these notes. The repository root holds the upstream fork and
the read-only inputs the build consumes: `UI_bc1`, `(3a) VP - EUI Compatibility Files` and
`(1) Community Patch`.

All paths in the commands below are relative to the repository root. A path that names a file of
this project is written relative to the project folder, so `eui\merge.json` is
`community-patch-eui-ia\eui\merge.json` and `dist` is `community-patch-eui-ia\dist`. The build reads
the upstream folders, merges and patches them, adds this project's files and the InfoAddict package,
checks the result and writes the release archive. It never modifies `UI_bc1`, the `(3a)` folder or
`(1) Community Patch`.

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
community-patch-eui-ia\build.cmd -Zip 0.2.0          :: also write CP-EUI-InfoAddict-0.2.0.zip
community-patch-eui-ia\build.cmd -GameDir "D:\SteamLibrary\steamapps\common\Sid Meier's Civilization V"
community-patch-eui-ia\build.cmd -SkipLuaCheck      :: machines without the game
community-patch-eui-ia\build.cmd -Clean             :: start from an empty dist folder
community-patch-eui-ia\build.cmd -Capture dist      :: rewrite eui\patches from an edited dist folder
community-patch-eui-ia\build.cmd -Help              :: all options
```

`build.cmd` runs `dotnet publish` for `community-patch-eui-ia\tools\build\CpeuiBuild.csproj` and then
the produced `community-patch-eui-ia\tools\build\out\CpeuiBuild.exe`. Anything after `build.cmd` is
passed to the tool, so it can also be run from any current directory.

`-Zip` requires the release version. The version becomes part of the archive name. A build without
`-Zip` has no release version.

## Output

```
community-patch-eui-ia\dist\
  UI_bc1\                          EUI DLC: untouched EUI skin, the CPEUI package and the CP-EUI mod
  InfoAddict\                      InfoAddict DLC: the package, the untouched mod and its text mod
  Text\                            CP-EUI-InfoAddict_Text.xml for Documents\My Games\Sid Meier's Civilization 5\Text
  SHA256SUMS.txt                   checksums of every file in all three folders
  CP-EUI-InfoAddict-<version>.zip  release (only with -Zip <version>)
```

The zip contains `UI_bc1\`, `InfoAddict\`, `INSTALL.md` (from `community-patch-eui-ia\docs\install.md`),
`CREDITS.md` (from `community-patch-eui-ia\docs\credits.md`) and `SHA256SUMS.txt`. A check refuses to
write the zip if it would contain a script, an executable or a DLL.

## What the build does

1. Deletes the previous `dist\UI_bc1` and `dist\InfoAddict` folders.
2. Copies `UI_bc1` from the repository into `dist\UI_bc1` (190 files). This skin stays as upstream
   shipped it.
3. Copies every file listed in `eui\merge.json` from `(3a) VP - EUI Compatibility Files` into
   `dist\UI_bc1\Mods\CP-EUI`. The Community Patch-aware screens keep the (3a) file names: the game loads mod user
   interface after DLC user interface, so they replace EUI's screens while the game runs. Every file
   under the compatibility mod's UI folders must be listed either as a copy or as a deliberate skip,
   so a new file in a future release stops the build.
4. Copies every file listed in `eui\cp-overrides.json` from `(1) Community Patch\Core Files\Overrides`
   into `dist\UI_bc1\Mods\CP-EUI`. These are the Community Patch's own versions of the user interface
   files EUI also ships: the game resolves user interface files by file name, so in the multiplayer
   modpack route EUI's copies would otherwise replace them (in single player the Community Patch is an
   activated mod and its imports already win). The build stops when the Community Patch and EUI have a
   file name in common that the table does not mention, and when a listed file no longer collides.
5. Applies the unified diffs from `eui\patches` to the upstream files named in `eui\patches.json`.
   Most of them land in `Mods\CP-EUI`; a few patch files of the EUI skin itself. There is no fuzz: if
   the surrounding lines changed, the build names the line it could not match.
6. Copies `eui\files` over the EUI skin (the project package file, the highlight styles) and
   `eui\mod` into `Mods\CP-EUI` (the fallback text).
7. Writes `Mods\CP-EUI\CPEUI.modinfo` and `Mods\InfoAddict Text\InfoAddictText.modinfo` from the files
   that actually landed in the folders, with the md5 values the game checks.
8. Copies `infoaddict\Mods` and the InfoAddict package file into `dist\InfoAddict`, plus the
   InfoAddict text files that its companion mod carries.
9. Writes `dist\Text\CP-EUI-InfoAddict_Text.xml`: one XML with the English strings from the upstream
   VPUI, EUI and Improved Top Panel text, this project's Community Patch only fallback strings and
   InfoAddict's six translated languages, merged by tag (later sources win). This file is what makes
   the interface show text: put it in `Documents\My Games\Sid Meier's Civilization 5\Text`. The
   build refuses to pass when it is missing or loses a key the screens look up.
10. Checks the result: every package directory exists and has files, authored XML parses, no empty
    files, every Lua file compiles with the game's Lua 5.1, both generated modinfo files list exactly
    the files of their folders, the EUI skin differs from upstream only where a patch says it may, the
    InfoAddict folder is byte-identical to the mod download, the CP-EUI mod has no two files with the
    same name, the expected markers are present and the removed settler vision code is absent.
11. Writes `SHA256SUMS.txt` and optionally writes the zip.

## The merge model

Three tables describe the delta against upstream, and nothing else should need editing for a version
bump.

- `eui\merge.json` lists files copied unchanged from `(3a)` into `Mods\CP-EUI`, plus the files
  deliberately not copied and the reason for each. The build stops if the `(3a)` folder has a UI file
  that the table does not mention.
- `eui\cp-overrides.json` lists the Community Patch's own copies of user interface files that EUI also
  ships under the same name, copied unchanged from `(1) Community Patch\Core Files\Overrides` into
  `Mods\CP-EUI`. The build stops when the two upstreams have a UI file name in common that the table
  does not mention, or when a listed file no longer collides.
- `eui\patches.json` lists files that are patched, with the source root (`3a`, `uibc1` or `cp` for
  the Community Patch's `Core Files\Overrides` folder), the source path, the destination (a
  `Mods/CP-EUI/...` path or an EUI skin path) and the patch file. A `cp` patch runs after
  `eui\cp-overrides.json` copies the Community Patch file, so the patch is a visible diff against
  that upstream file. The diffs in `eui\patches` are ordinary unified diffs against the upstream
  file; they are committed so a reviewer can read exactly what changed.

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
   - copies edited files this project owns back into `eui\files` (EUI skin additions) or `eui\mod`
     (files of the CP-EUI mod);
   - rebuilds into a temporary folder and compares it with the captured one, so an edit that the
     project cannot store is reported instead of silently lost.
5. Review the change with `git diff community-patch-eui-ia\eui` and commit it.

`-Capture` fails when a file that the build copies from EUI, `(3a)` or the Community Patch was edited
in the captured folder: those files always come from upstream. To change one, either add an entry to
`eui\patches.json` (the diff is then generated by `-Capture`) or put a copy of the whole file in
`eui\mod`, which the build copies into the CP-EUI mod.

## Updating to a new Community Patch or EUI release

1. Update the fork to the new release tag, not the latest `master` commit. The official modpack is
   built from the release tag. A later `master` can need interface files or database tables that
   the modpack does not have. Check that `UI_bc1`, `(3a)` and `(1) Community Patch` changed as expected.
2. Run the build. If a patch no longer applies, the message names the file and the line where the
   context stopped matching. Open the patch and the upstream file, move the hunk to the new context,
   and run the build again. Keep the change itself the same, or rewrite the patch deliberately.
3. If the `(3a)` folder gained files, the build lists them; decide whether they belong in the CP-EUI
   mod (add them to `merge.json`), are Vox Populi only (list them as skipped with a reason), or need
   a patch (add them to `patches.json`, then `-Capture` the new file).
4. If the Community Patch and EUI gained a user interface file name in common, the build stops and
   names it; add it to `eui\cp-overrides.json`. If a listed file no longer collides, the build names
   that too; remove the entry.
5. Run `community-patch-eui-ia\build.cmd -Zip <version>` with the release version, and test with the
   checklist in [testing notes](testing.md) before publishing.

## Known gotchas

- **Line endings.** The game reads the InfoAddict modinfo md5 values and compares them with the files,
  so `community-patch-eui-ia/infoaddict/**` is marked `-text` in `.gitattributes` and those files must
  stay byte identical. The build itself normalises line endings for patching and writes the upstream
  file's line endings back.
- **Upstream stubs.** Some EUI XML files are deliberate placeholders or contain duplicate attributes
  that the game tolerates. The XML check therefore only parses files this project authors.
- **The EUI skin stays untouched.** Everything Community Patch aware lives in `Mods\CP-EUI`, and the
  build fails if a `UI_bc1` file differs from upstream without a patch entry. A file copied over the
  skin instead (for example a library or a screen) also loads in the front-end screens, where the
  game does not exist yet, and breaks them. Keep the direction: EUI skin for the normal interface,
  `Mods\CP-EUI` for the in-game overrides.
- **User interface files load by file name.** In single player the Community Patch is an activated mod,
  so its imported files win over EUI's DLC files with the same name. In the multiplayer modpack route
  the Community Patch lives in a content pack whose files lose that collision to EUI, which is why
  `eui\cp-overrides.json` copies the Community Patch's colliding files into this layer at priority
  360. For the same reason the CP-EUI mod must never contain two files with the same name.
- **Vox Populi only views.** The `(3a)` screens carry Vox Populi interface that a Community Patch
  only game must not show: happiness rows and the banner happiness icon, the city view's
  Urbanization row, the Vox Populi purchase tooltips, production-queue gold buttons and
  hide-building, the city banner bombard rows, war-weariness rows in both war tooltips, the
  espionage spy-point tooltip, the top-panel supply breakdown wording and the City-State
  first-contact greeting. The shared DLL still computes some of those numbers, and Vox Populi
  stores a gift suffix in the greeting popup that a Community Patch only game leaves empty
  (which renders a raw text key), so hiding or replacing them needs an explicit check. Every such
  screen is patched in `eui/patches`; never edit the built copy. Check this when a new `(3a)`
  release changes those files.
- **City-State gift menu.** The `(3a)` popup declares the Unit Gift, Tile Improvement and Back
  buttons twice: once in the normal gift stack and once in the CSD stack. The game binds each
  repeated control ID to the hidden CSD copy, so in a Community Patch only game the normal stack
  opens with unlabeled and dead buttons. `citystatediplopopup-csd-stack` removes the CSD stack
  and the Lua patch removes its branch and the CSD-only Deny Influence code. The normal stack is
  then the only owner of those IDs. Keep the stack removed when `(3a)` or the Community Patch
  updates those files.
- **Happiness tooltip.** The Community Patch only top-panel tooltip is the Community Patch
  breakdown. Its luxury rows show the available count, icon and name (`1 [Incense icon] Incense`)
  instead of the Community Patch per-resource happiness text, as old EUI did. The per-luxury
  counts do not change the totals or the other rows.
- **Improvement tooltips.** The `(3a)` compatibility library is a trimmed copy of EUI's tooltip
  library and does not define EUI's improvement tooltip, and the Community Patch's
  `GetHelpTextForImprovement` only prints the improvement's pre-written `Help` text, which the base
  game and the Community Patch leave empty for all but a few improvements. The
  `tooltip-frontend-guard` patch restores EUI's tooltip implementation. The
  `techtree-improvement-tooltip` patch makes the tech tree buttons use it, and the
  `techbutton-improvement-tooltip` patch makes the Community Patch's shared `TechButtonInclude`
  prefer EUI's tooltip too. The tech tree and the top-left research panel both build their
  improvement buttons through that include, so an improvement icon in either place shows
  resources, valid terrain, required technology and technology, policy and belief yield changes.
  A tooltip that is again only a name and dashes means one of those patches is gone.
- **Text loading.** This game build does not load text from a hand-made DLC package: `<TextData>` entries, a `<Gameplay><GameData>` file and an `Override` folder are ignored, and a mod that lives inside a DLC does not run its database actions either. Probed on build 1.0.3.279 and confirmed by the working reference installer `Alpakinator/civ5vp-installer`. The one text channel the game reads in single player and multiplayer is `Documents\My Games\Sid Meier's Civilization 5\Text\`, so every string this project adds is merged into `Text\CP-EUI-InfoAddict_Text.xml` instead. If a screen shows a raw `TXT_KEY_` name, that file is missing or the game cache was not cleared after it changed.
- **Empty text rows abort the file.** The game's text loader stops the whole file at a row whose `<Text>` is empty (`Language_en_US.Text may not be NULL`), silently dropping every later string. `TextStep` therefore skips strings that are empty after trimming and de-duplicates tags case-insensitively. The build's check that every key a screen looks up is present catches the class, but when adding a text source, verify no empty values sneak in.
- **Package priorities.** `EUI_2.Civ5Pkg` is patched from priority 250 to 350. The community
  Community Patch multiplayer modpack is a DLC at priority 300 that ships its own copies of the
  vanilla `InGame`, `CityView`, `LeaderHeadRoot`, `MapGenerator` and `MiniMapPanel` screens; without
  the bump, the modpack's city view, leader screen and minimap replace EUI's in multiplayer.
  `CPEUI.Civ5Pkg` keeps priority 360 so its package still loads after EUI. Keep those numbers in
  this order when changing packages.
- **Package identifiers.** `CPEUI.Civ5Pkg` uses a GUID unique to this project. `InfoAddict.Civ5Pkg`
  mirrors the layout of a package that was confirmed to load this mod. Do not reuse another project's
  GUID; the game treats a GUID as the identity of an installed package.
- **Mod identifiers.** The CP-EUI mod and the InfoAddict text mod keep their IDs between releases, the
  same way the packages do. `CP-EUI.modinfo` also declares a dependency on `(1) Community Patch`, so
  the layer stays off when the Community Patch is not installed.
- **Game build.** Community Patch 5.5.1's executable hooks are tested on game build 1.0.3.279 with
  DirectX 11. A Steam update can invalidate them until the Community Patch ships an update.
- **Cache.** After installing or replacing the DLC folders, delete the `cache` folder in the user's
  Documents folder, or the game may keep the previous interface. For multiplayer, delete it before
  each session: a cache built with different content makes clients disagree, which shows up as
  desyncs.

## Publishing a release

1. `community-patch-eui-ia\build.cmd -Zip <version>` and confirm `BUILD PASSED` and a sane file count.
2. Run the checks in [testing notes](testing.md), at least the single player pass and one two-player
   resync.
3. Create a GitHub release named after the version you passed to `-Zip`, attach
   `community-patch-eui-ia\dist\CP-EUI-InfoAddict-<version>.zip`, and mention the Community Patch
   version it targets.
4. Keep the previous release available so players can match versions in multiplayer.
