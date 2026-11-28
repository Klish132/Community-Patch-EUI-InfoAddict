# Community Patch + EUI + InfoAddict

Two DLC folders for Civilization V that let the **Community Patch** (CP), **Enhanced User Interface**
(EUI) and **InfoAddict** work together, in single player and in multiplayer.

Copy `UI_bc1` and `InfoAddict` into your game's `Assets\DLC` folder, keep CP installed as a normal
mod, and the game starts with all three working. Full instructions are in
[install guide](community-patch-eui-ia/docs/install.md).

Everything this project owns lives in the `community-patch-eui-ia` folder. Everything else in the
repository is the upstream Community Patch Project fork or a read-only input for the build.

## Status

- **Works now:** single player and multiplayer, Community Patch 5.5.0 (CP v152), the EUI release
  that ships with that Vox Populi release, game version 1.0.3.279 on DirectX 11.
- **Not covered:** Vox Populi itself, Mac, Linux, the vanilla and Gods & Kings user interfaces.
- **Release contents:** data only. The release contains Lua, XML, textures and text. It contains no
  executables, batch files or PowerShell scripts.

## Why this exists

Civ V has a load order problem that makes these three pieces awkward to combine.

The game loads user interface files from an installed **DLC** first, and then lets mods in the
`MODS` folder replace them. CP ships its own copies of a dozen vanilla screens (`DiploCorner`,
`UnitPanel`, `NotificationPanel` and others), so with EUI installed as a DLC the CP mod replaces
EUI's screens with its plainer ones. The official Vox Populi instructions work around that by
deleting CP's `LUA` folder and asking players to install a compatibility mod, `(3a) VP - EUI
Compatibility Files`, so that some CP screens come back in an EUI friendly form. That works, but it
asks every player to install and enable a mod that does nothing on its own, and a player who forgets
it gets a different interface than the host.

This project folds that compatibility mod into the EUI DLC, then adds the two things the official
setup still lacks.

- **A Force Resync button that can actually be pressed.** CP 5.5 can ask the server to resync every
  client, which is the practical recovery lever when a multiplayer game drifts out of sync. The
  button that calls it lives in CP's `DiploCorner`, which EUI replaces. The merged screen carries the
  button, and the added fix refreshes it whenever the answer can change; without that, the button was
  reported to stay hidden for entire sessions.
- **InfoAddict inside the EUI.** InfoAddict adds its entry to a drop down that only EUI provides, and
  it starts its screens through a mod entry point that a DLC never runs. The merged UI starts it
  instead, so InfoAddict appears in the EUI information drop down with its own icon, without a second
  mod to enable.

The result is one DLC pair to copy and no third-party mod to remember.

## What is in the release

| Folder | What it is |
|---|---|
| `UI_bc1\` | EUI with the CP compatibility layer merged in. This is the only place CP's screens, the Force Resync button and the InfoAddict start-up live. |
| `InfoAddict\` | InfoAddict (v 22) by robk, unmodified, packaged as a user interface only DLC. |
| `INSTALL.md` | The installation steps, also in [install guide](community-patch-eui-ia/docs/install.md). |
| `CREDITS.md` | Authors, terms and the exact list of changes, also in [credits](community-patch-eui-ia/docs/credits.md). |
| `SHA256SUMS.txt` | Checksums, so players can confirm they run identical files in a multiplayer game. |

## Requirements

- **Civilization V with all expansions and DLC, Brave New World included.** The EUI DLC only defines
  Brave New World screens.
- **DirectX 11.** CP 5.5's executable hooks are proven on the DirectX 11 build only.
- **Community Patch 5.5.0 (CP v152) or the Vox Populi 5.5 release that contains it.** Other CP
  versions may work, but the merge is built and tested against 5.5.0.
- **Every multiplayer player must use the same game version and the same DLC files.** The build
  stamp described below makes that easy to confirm.

## Installation in short

1. Install Civilization V and start it once in DirectX 11.
2. Install the Community Patch, for example with the official Vox Populi installer. Do not select the
   installer's EUI option, or remove its EUI files afterwards.
3. Rename `Documents\My Games\Sid Meier's Civilization 5\MODS\(1) Community Patch\LUA` to
   `LUA.disabled`.
4. Remove old or conflicting UI packages from `Assets\DLC`: `UI_bc1`, `VPUI`, `VP_MODPACK*` and
   `InfoAddict DLC*`.
5. Copy `UI_bc1` and `InfoAddict` from the release into
   `...\Steam\steamapps\common\Sid Meier's Civilization V\Assets\DLC`.
6. Delete the `cache` folder in `Documents\My Games\Sid Meier's Civilization 5`.
7. Start the game in DirectX 11, open `MODS`, and enable only `(1) Community Patch`.

The [install guide](community-patch-eui-ia/docs/install.md) has the exact paths, the rollback steps
and a troubleshooting table.

## How it works

The pieces fit together like this.

1. **CP stays a normal mod.** Its database changes and its DLL load the way the Community Patch
   always loads. Nothing in this project changes CP files. The one edit is the rename of CP's `LUA`
   folder, which stops CP's plain screens from replacing EUI's.
2. **The EUI DLC becomes the single owner of every screen.** The build copies EUI, replaces the files
   that the compatibility mod provides, and patches five files: `DiploCorner` (Force Resync and the
   build stamp), `LeaderHeadRoot` (InfoAddict start-up), `TopPanel` (classic happiness for a CP only
   game), `OptionsMenu` (readable EUI option labels) and `LoadScreen` (a `MapModData` reset).
3. **InfoAddict is a DLC with the mod inside it.** Its folder sits under the `Mods` directory inside
   the DLC package, which is the layout the Modpack Maker uses for mods that must load without the
   `MODS` menu. Its files are untouched, so the md5 list in its modinfo still matches.
4. **The EUI drop down shows InfoAddict.** EUI already reserves an entry and an icon for InfoAddict;
   InfoAddict registers itself and asks EUI to redraw the drop down. The leader screen start-up hook
   covers the case where the DLC loader never runs the mod entry point.
5. **Multiplayer recovery works from the host.** Pressing Force Resync asks CP's DLL to schedule a
   resync at the next turn roll. Every client reloads and rejoins the same turn. CP 5.5 allows only
   the host to schedule it, so the button stays hidden on clients.

## Differences from the official Vox Populi + EUI instructions

| Official setup | This project |
|---|---|
| Copy `UI_bc1` and `VPUI` into `Assets\DLC` | Copy `UI_bc1` and `InfoAddict`; `VPUI` is not used |
| Install `(3a) VP - EUI Compatibility Files` and enable it | The compatibility files are merged into the EUI DLC; do not install or enable `(3a)` |
| Delete the `LUA` folders of CP and Vox Populi | Same for CP; Vox Populi itself is not part of this setup |
| InfoAddict is a separate mod that must be enabled | InfoAddict is a DLC folder that loads itself |

## Multiplayer notes

- Enable `(1) Community Patch` in the `MODS` menu on every machine. Multiplayer with mods is a normal
  supported mode; the host enables the mod before creating the game.
- Every player must install the same release. The `SHA256SUMS.txt` file makes that verifiable, and
  the build stamp shown below makes it visible.
- The Force Resync button is a host tool. A client that presses it receives a refusal from the DLL.
- The build stamp appears once per game as a green alert and in `Lua.log`:
  `[CP-EUI] 0.1.0 | files a6d529cf | built 2026-11-28`. The version and the file fingerprint must be
  identical on every machine. Nothing is sent in chat.

## Limitations

- **Vox Populi is not supported.** This build targets a Community Patch only game. The merged screen
  set keeps a Vox Populi branch, so a Vox Populi game does not crash, but it is untested and not
  claimed to be correct.
- **Brave New World only.** The DLC package defines the Brave New World skin. Vanilla and Gods & Kings
  games keep their stock interface.
- **Windows only.** The build tool loads the game's 32-bit Lua library, and the tested game build is
  the Windows Steam release.
- **The game build must match.** CP 5.5's executable hooks are tested on game build 1.0.3.279. A
  Steam update can invalidate them until CP is updated.

## Credits

**Enhanced User Interface (EUI)** - by bc1. EUI is free software distributed through the
[CivFanatics download page](https://forums.civfanatics.com/resources/enhanced-user-interface.19915/)
and the Civ V Steam Workshop. This project ships EUI from the Vox Populi release and changes the
files listed in [build notes](community-patch-eui-ia/docs/build.md): the CP compatibility versions of
its screens, the merged `DiploCorner`, the CP only happiness display and readable option labels.

**Community Patch and Vox Populi** - by Gazebo and the Community Patch Project contributors. The
repository this project lives in is a fork of
[Community-Patch-DLL](https://github.com/LoneGazebo/Community-Patch-DLL), and the CP and EUI sources
that this build consumes come from that fork at release 5.5. The compatibility files in
`(3a) VP - EUI Compatibility Files` are the Community Patch Project's work. CP itself is not
modified, and this project does not redistribute it.

**InfoAddict (v 22)** - by Rob K (robk), published on the
[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=77002732) and discussed in
[this CivFanatics thread](https://forums.civfanatics.com/showthread.php?t=391069). The files are
redistributed unmodified with the author's readme. The drop down entry and the start-up hook are
this project's adaptation to EUI and to DLC loading.

**Zero-nine** - whose CP + EUI pack for 5.4.8 established the CP only happiness fix, the EUI option
label fallback and the merged screen set this project continues. The merge was re-ported to 5.5 by
this project.

**Firaxis Games and 2K** - Civilization V and its assets belong to them. This is an unofficial fan
project, not affiliated with, endorsed by or supported by Firaxis, 2K, Steam or the authors above.

## How this was made

This project was built with AI assistance, and the honest summary is this.

- AI assistants, run through DeepSeek Harness, wrote the build tool, most of this documentation, the
  merge and patch descriptions, and the first version of the compatibility patches.
- The maintainer directed the design, reviewed every change, ran every build and tested each release
  in the game before publishing it.
- AI is not listed as a co-author in the commit history, because the commits follow the maintainer's
  name and were reviewed by a person.
- Mistakes found later are the maintainer's to fix; the credit for EUI, CP and InfoAddict stays with
  their authors.

## License and terms

- This repository is a fork of the Community Patch Project repository and its code falls under the
  same GNU General Public License version 3, with the project's EULA in `License.rtf`.
- EUI and InfoAddict are included under their authors' terms. Nothing here is sold. Do not repackage
  these releases for sale, and keep the credits with them.
- If an author asks for their work to be removed from this project, it will be removed.

## Repository layout

Everything this project owns is in one folder, so the rest of the repository is recognisably the
upstream Community Patch Project fork and the read-only inputs.

```
UI_bc1/                                  upstream EUI package from Vox Populi 5.5 (read only for the build)
(3a) VP - .../                           upstream compatibility mod from the same release (read only)
community-patch-eui-ia/                  everything this project owns
  build.cmd                              build launcher
  eui/                                   this project's contribution to the EUI DLC
    merge.json                           which compatibility files replace which EUI files
    patches.json                         which upstream files are patched, and why
    patches/*.patch                      the five unified diffs, regenerated by -Capture
    files/                               files this project adds, such as the package and fallback text
  infoaddict/                            InfoAddict files, package and provenance notes
  tools/build/                           the C# build tool
  docs/                                  installation, build, testing and credits
  dist/                                  build output (not tracked by git)
```

Build it with `community-patch-eui-ia\build.cmd -Zip`. The
[build notes](community-patch-eui-ia/docs/build.md) explain the tool, the merge model, the capture
mode used to edit the patched screens, and how to move to a new Community Patch or EUI release.
