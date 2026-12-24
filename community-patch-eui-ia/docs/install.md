## What is in the release

| File/folder | What it is |
|---|---|
| `UI_bc1\` | EUI. |
| `InfoAddict\` | InfoAddict. |
| `Text\` | The text the interface needs. |
| `INSTALL.md` | This page. |
| `CREDITS.md` | Attributions and terms. |
| `SHA256SUMS.txt` | Checksums of files. |

## Part 0 - requirements

- Civilization V with all expansions and DLC, Brave New World included.
- The release archive of this project, which contains `UI_bc1\`, `InfoAddict\`, `Text\`, `INSTALL.md`, `CREDITS.md` and `SHA256SUMS.txt`.
- **Single player:** the official Vox Populi installer for release 5.5.1, or an existing Community Patch 5.5.1 installation.
- **Multiplayer:** the community "Community Patch Only" modpack of Community Patch 5.5.1, which installs the Community Patch as a DLC. See Part 1.

Paths used below:

- Game folder example: `C:\Program Files (x86)\Steam\steamapps\common\Sid Meier's Civilization V`
- User folder example: `C:\Users\<your user>\Documents\My Games\Sid Meier's Civilization 5`

## Part 1 - install the Community Patch

Single player and multiplayer install the Community Patch differently.

### Single player

Run the Vox Populi installer and choose **Community Patch only**.

Do **NOT** choose "Vox Populi (with EUI)" or "Vox Populi (no EUI)". Those options install their own `UI_bc1` and `VPUI` packages and the `(3a)` compatibility mod, which this project replaces.

### Multiplayer

The Community Patch has to be installed as a DLC: a modpack, packed by the community, that contains the Community Patch.

1. Download the **Community Patch Only** modpack for **5.5.1** from the community thread:
   [VoxPopuli Modpacks (Designed to be used primarily in multiplayer)](https://forums.civfanatics.com/threads/voxpopuli-modpacks-can-be-used-to-play-multiplayer-games-last-update-5-5.685164/).
2. Follow the thread's installation instructions

## Part 2 - stop Community Patch from replacing the EUI screens

**Single player only.** Skip this part if you installed the multiplayer modpack.

1. Open `Documents\My Games\Sid Meier's Civilization 5\MODS\(1) Community Patch`. If it doesn't exist, run Civ V, go into MODS and wait for it to finish downloading.
2. Rename the folder `LUA` to `LUA.disabled`.

## Part 3 - remove previous UI DLCs

In the **game folder**, delete or move out of `Assets\DLC`:

- `VPUI` - the Vox Populi user interface package from the official installer.
- Any previous EUI installation, including the one from the official Vox Populi installer.
- Any previous InfoAddict-as-DLC installations.

In the **user folder**:

- Remove `MODS\(3a) VP - EUI Compatibility Files` if it exists.
- Delete `Text\VPUI_tips_en_us.xml` if it exists.

## Part 4 - copy the DLC folders and the text file

1. Unpack the release archive and copy the folders `UI_bc1` and `InfoAddict` into `...\Sid Meier's Civilization V\Assets\DLC`.
3. Create the folder `Documents\My Games\Sid Meier's Civilization 5\Text` if it does not exist, and copy `Text\CP-EUI-InfoAddict_Text.xml` into it.

You should end up with `Assets\DLC\UI_bc1\` and `Assets\DLC\InfoAddict\`, each containing its `.Civ5Pkg` file, and `Documents\My Games\Sid Meier's Civilization 5\Text\CP-EUI-InfoAddict_Text.xml`.

## Part 5 - clear the game cache

Delete the folder `Documents\My Games\Sid Meier's Civilization 5\cache`. The game rebuilds it on the next start. Skipping this step is the most common reason for a black screen, a stale interface or raw `TXT_KEY_` labels. **Delete it before every multiplayer session.**

## Part 6 - start the game

1. Start Civilization V through Steam and choose **DirectX 10 & 11**.
2. **Single player:** open `MODS` and enable `(1) Community Patch (v. 152)`. Do **NOT** enable `(3a)`, Vox Populi, InfoAddict.
3. **Multiplayer:** do not open `MODS`. Choose `Multiplayer` from the main menu.
4. Start a game to check the setup: a single player game if you installed the Community Patch mod, a multiplayer game if you installed the modpack.

You should see:

- The usual EUI interface layout.
- InfoAddict button (if installed). Clicking it opens InfoAddict graphs.
- The Community Patch features, such as the Worker Planner button, which work as usual.

## Playing multiplayer

Every player must install the same Community Patch Only 5.5.1 modpack, the same release of `UI_bc1` and `InfoAddict`, and delete the `cache` folder.

## Rollback

1. Delete `Assets\DLC\UI_bc1` and `Assets\DLC\InfoAddict`.
2. **Single player:** rename `MODS\(1) Community Patch\LUA.disabled` back to `LUA`.
3. **Multiplayer:** delete the Community Patch Only modpack folder from `Assets\DLC`.
4. Delete `Documents\My Games\Sid Meier's Civilization 5\Text\CP-EUI-InfoAddict_Text.xml`.
5. Delete the `cache` folder.
