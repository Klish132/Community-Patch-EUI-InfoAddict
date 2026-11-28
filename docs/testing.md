# Testing

This page lists what to check before publishing a release. The build already proves that the files
are complete and that every Lua file compiles; the checks here prove that the game agrees.

Run the sessions in this order. Session A catches almost everything; session B proves that the EUI
DLC works without InfoAddict; session C proves the multiplayer recovery path.

## Before every session

1. Install the current build with [the install guide](install.md), or replace both DLC folders in
   `Assets\DLC`.
2. Delete the `cache` folder in `Documents\My Games\Sid Meier's Civilization 5`.
3. Note the build stamp from the release for comparison: `[CP-EUI] <version> | files <fingerprint> |
   built <date>`.

## Session A - single player, both DLC folders

Start Civilization V in DirectX 11, enable only `(1) Community Patch` in `MODS`, and start a new
game.

- [ ] The game reaches the main menu and starts a new game without a crash or an error dialog.
- [ ] No `Unable to load texture` alert appears.
- [ ] The green alert `[CP-EUI] <version> | files <fingerprint> | built <date>` appears at the end of
      the load screen, and the same line is in `Lua.log`.
- [ ] The EUI interface is visible: icon based top panel, EUI city banners, EUI unit panel, EUI
      minimap and diplomacy corner.
- [ ] The top panel shows the classic happiness number with a working tooltip, not a percentage.
- [ ] The EUI options screen shows readable option labels, not `TXT_KEY_EUI_...` values.
- [ ] Opening a city shows the EUI city view, and the production list works.
- [ ] The tech tree opens, and the tech popup opens when a technology is selected.
- [ ] The Worker Planner button exists and its entries show the `DC45_WorkerPlanner` icon.
- [ ] The information drop down (the scroll button under the turn counter) contains **InfoAddict**
      with its own icon, and opening it shows the historical graphs screen.
- [ ] The Force Resync button is not visible in single player.
- [ ] `Lua.log` has no `Lua Error`, no `attempt to index`, and no traceback from a file in `UI_bc1`.
- [ ] `Database.log` has no `Database Error` lines.
- [ ] Exiting to the main menu and quitting to Windows works.

## Session B - single player, EUI DLC only

Remove `Assets\DLC\InfoAddict`, delete the `cache` folder, and start another new game the same way.

- [ ] The game starts without errors, and the EUI interface is still complete.
- [ ] The information drop down has no InfoAddict entry.
- [ ] `Lua.log` contains the line `[CP-EUI] InfoAddict is not installed, so its screen stays off`,
      and no error traceback from the leader screen.

Put `Assets\DLC\InfoAddict` back afterwards.

## Session C - two players, multiplayer

Both players install the same release and delete the `cache` folder.

1. The host enables `(1) Community Patch` in `MODS` and creates a multiplayer game.
2. Both players compare the build stamp and the fingerprint in `Lua.log`; they must be identical.
3. Play until the game is clearly running, then have the host open the diplomacy corner.
4. The host presses the Force Resync button.

- [ ] The host sees the Force Resync button and the client does not.
- [ ] Pressing it produces the Community Patch DLL's chat line about the scheduled resync.
- [ ] Both clients reload and return to the same turn, and play continues.
- [ ] After the reload, both build stamps are unchanged.
- [ ] No new out of sync warning appears for several turns after the resync.
- [ ] The whole recovery, from pressing the button to both players being back in the game, finishes
      in about a minute.

## Collecting evidence

The game writes its logs to `Documents\My Games\Sid Meier's Civilization 5\Logs`. Attach `Lua.log`
and `Database.log` to any report, quote the build stamp line, and say which session failed. For a
multiplayer problem, collect the logs from both machines.

## Pass criteria

A release is ready when all three sessions pass. Session A alone is enough to reject a build: if the
interface is wrong, the files are wrong. Session B protects the case where a player does not want
InfoAddict. Session C is the reason this project exists, so do not publish a release that fails it.
