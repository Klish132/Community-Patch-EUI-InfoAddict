# Testing

What to check before publishing a release. The build already proves that the files are complete and that every Lua file compiles; the checks here prove that the game agrees.

Run the sessions in this order. Session A catches almost everything; session B proves that the EUI DLC works without InfoAddict; session C proves the multiplayer recovery path.

## Before every session

1. Install the current build with [the install guide](install.md), or replace both DLC folders in `Assets\DLC` and copy `Text\CP-EUI-InfoAddict_Text.xml` into `Documents\My Games\Sid Meier's Civilization 5\Text`.
2. Delete the `cache` folder in `Documents\My Games\Sid Meier's Civilization 5`.

## Session A - single player, both DLC folders

Start Civilization V in DirectX 11, enable only `(1) Community Patch` in `MODS`, and start a new
game.

- [ ] The game reaches the main menu and starts a new game without a crash or an error dialog.
- [ ] The simplified single player game setup screen shows its option labels and icons. Empty rows or missing icons mean the CP-EUI mod loaded too early or a front-end screen failed.
- [ ] No `Unable to load texture` alert appears.
- [ ] The EUI interface is visible.
- [ ] No screen shows a raw `TXT_KEY_` name. In particular: the top panel gold label, the EUI options check boxes and every InfoAddict window.
- [ ] Opening a city shows the EUI city view, and the production list works.
- [ ] The city view shows no Happiness or Unhappiness rows, and no city banner has a happiness icon (both belong to Vox Populi).
- [ ] The city view has no Urbanization row, no production-queue gold buttons and no Unhide buildings button; H does not hide buildings.
- [ ] Purchase tooltips do not mention investing gold in a building or gold-bought units starting with half the experience.
- [ ] Specialist tooltips show the city's modified specialist yields.
- [ ] War tooltips show no War Weariness row.
- [ ] Unit supply tooltips use the Community Patch text, not the Vox Populi "Military Supply" breakdown.
- [ ] Hovering the top-panel happiness number shows one line per contributing luxury with its available count, icon and name, in the form `1 [Incense icon] Incense`. The totals and the other rows are unchanged, and the count is green when positive, warning red when negative, and plain `0` when zero.
- [ ] A city banner's strength tooltip has no Range or Indirect Fire rows.
- [ ] Meeting a new City-State shows a readable Gold/Faith gift sentence, not a raw TXT_KEY_ name.
- [ ] In a City-State's Give submenu, the Unit Gift row shows its label, the Tile Improvement button shows its label and works when the game allows it, Back returns to the main menu, and the three gold gifts still work.
- [ ] Once the player has a spy, the espionage button appears in the diplomacy corner.
- [ ] The tech tree opens, and each technology shows the icons of the units, buildings and effects it unlocks.
- [ ] Hovering an improvement icon in the tech tree (Camp under Trapping, Plantation under Calendar) shows its resources, valid terrain, required technology and any technology or policy yield changes, not only the name and a separator.
- [ ] Hovering an improvement icon in the top-left research progress panel (Camp under Trapping, Plantation under Calendar) shows the same full EUI tooltip, not only the name and a separator.
- [ ] Opening the trade screen with another leader works: no error dialog about map trading, and no World Map entry in the trade list.
- [ ] The Worker Planner button exists and its entries show the `DC45_WorkerPlanner` icon.
- [ ] The **InfoAddict** button exists with its own icon, and opening it shows the historical graphs screen with readable text.
- [ ] The Force Resync button is not visible in single player.
- [ ] `Lua.log` has no `Lua Error`, no `attempt to index`, and no traceback from a file in `UI_bc1`.
- [ ] `Database.log` has no `Database Error` lines.
- [ ] Exiting to the main menu and quitting to Windows works.

## Session B - single player, EUI DLC only

Remove `Assets\DLC\InfoAddict`, delete the `cache` folder, and start another new game the same way.

- [ ] The game starts without errors, and the EUI interface is still complete.
- [ ] The InfoAddict button does not exist.
- [ ] `Lua.log` contains the line `[CP-EUI] InfoAddict is not installed, so its screen stays off`, and no error traceback from the leader screen.

Put `Assets\DLC\InfoAddict` back afterwards.

## Session C - two players, multiplayer

Multiplayer runs the Community Patch from the community "Community Patch Only" modpack DLC, not from the `MODS` menu.

On both machines:

1. Install the Community Patch Only 5.5.1 modpack, `UI_bc1` and `InfoAddict` as [the install guide](install.md) says, and delete the `cache` folder.
2. Start the game and choose `Multiplayer` from the main menu. Do not open `MODS`.

Then:

3. One player hosts, the other joins.
4. Play until the game is clearly running, then have the host open the diplomacy corner.
5. The host presses the Force Resync button.

- [ ] The host sees the Force Resync button and the client does not.
- [ ] Pressing it produces the Community Patch DLL's chat line about the scheduled resync.
- [ ] Both clients reload and return to the same turn, and play continues.
- [ ] After the reload, both players are back in the game.
- [ ] No new out of sync warning appears for several turns after the resync.
- [ ] The EUI interface is visible.
- [ ] The **InfoAddict** button exists with its own icon, and opening it shows the historical graphs screen with readable text.
- [ ] The trade screen opens with no error dialog about map trading and no World Map trading entry.

## Collecting evidence

The game writes its logs to `Documents\My Games\Sid Meier's Civilization 5\Logs`. Attach `Lua.log` and `Database.log` to any report, and say which session failed. For a multiplayer problem, collect the logs from both machines.

## Pass criteria

A release is ready when all three sessions pass. Session A alone is enough to reject a build: if the interface is wrong, the files are wrong. Session B protects the case where a player does not want InfoAddict. Session C is the reason this project exists, so do not publish a release that fails it.
