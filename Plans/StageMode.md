# Stage mode in the workshop arena (spike step 3c)

Sketch: [ArenaUIDesign.PNG](ArenaUIDesign.PNG) (by the user, 2026-11-08). This file is the written version, the user's
decisions, and a build order. Built so far (2026-11-11): steps 1 and 2 (tested in-game: work; the arena UI layout itself still needs a redesign, TODOS), steps 3 to 7 (tested in-game 2026-11-11: work, the user's map loads). Stage mode is fully built.

## What the sketch says

- **Stage mode** (the arena itself): the workshop UI on the left part of the screen, the real arena visible behind it
  and to its right. The sketch's "Esc to test in world" became a HUD button (decision 2, revised 2026-11-11).
- **Stage:** in stage mode the player stands locked in place on the stage, a **test dummy** on the same stage facing
  them. The camera shows the stage in the part of the screen the UI doesn't cover.
- **Player position buttons** (today's `PlayerModelPosition`: Left / Center / Right) choose where the player stands;
  the dummies take the other spots (decision 3).
- **The arena is decorated** (e.g. trees in the background), by the user, later: the world shows behind the UI.

## What changes compared to today

- In stage mode the real world *is* the previewer: the menu's `PlayerPreviewerBox` (the simulated box) has no job there
  and would be hidden in the arena. This is ARCHITECTURE_REVIEW section 6's Path B taking over the preview.
- A dummy in the world means **On hit NPC can finally be previewed** (the menu previewer has no NPCs).
- The workshop UI needs an arena layout (left part only) instead of today's full screen with the class selection
  and file explorer steps first.

## Decisions (the user, 2026-11-08)

1. **Swinging:** a toggle, default = auto-swing (like the menu previewer); off = swing only when you click.
2. **A HUD button enters and leaves; Escape only closes popups** (revised 2026-11-11, replaces "Escape = leave the
   arena"). A button always visible in the HUD: "Enter workshop" in a regular world, "Test in world" in the arena
   (what `/zlw leave` does: your regular world, with the workshop weapon). In the arena the workshop UI is always open:
   Escape closes the open popup/menu inside it (block config, sprite picker...), never the whole UI, and never leaves.
   No commands are needed to open the UI (the `/zlw` commands stay as a dev fallback until the button exists).
3. **Positions:** Left / Right = player on that side, one dummy on the other. Center = player in the middle with a dummy
   on each side (weapons that hit all around the player).
4. **The menu workshop stays exactly as it is.** If the previewer components change for the in-game version, the menu
   path must keep today's behaviour (simulated previewer box).
5. **Class selection and output folder stay** in the arena too (more than weapons later, many weapon types).
   *Note (2026-11-12):* `Plans/SelectionCards.md` replaced the class selection window with the selection cards in BOTH
   hosts (its decision 1 overrides decision 4 for this window: the menu's first step changed too); the output folder
   step is unchanged.
6. **No player actions in the arena** except the stage's own swinging: clicks and keys never attack, use items or do
   anything else (so tweaking a knob never fires the weapon), unless the manual-shooting toggle (decision 1) is on,
   which allows only swinging the workshop weapon.
7. **Our own dummy NPC**, as long as it behaves like vanilla's Target Dummy: shows damage numbers, never dies, doesn't
   move or get knocked back.

## Build order (proposal)

1. UI layout: the arena version of the workshop UI on the left part (a fraction in a constant), no background panel
   over the world.
2. Stage lock: the player stands on the stage spot and can't move, attack, use items or do anything else (decision 6;
   `ModPlayer` control hooks), camera framed on the stage beside the UI (`ModSystem.ModifyScreenPosition`).
3. HUD button: "Enter workshop" in a regular world, "Test in world" in the arena (same as `/zlw arena` / `/zlw leave`);
   in the arena Escape closes only the open popup, never the UI (decision 2).
4. Dummy NPC (damage numbers, never dies, no movement or knockback): spawned on entry; Left/Right = one opposite the
   player, Center = one on each side; the position buttons move them.
   The stage controls (the user, 2026-11-11): with the previewer box gone, the previewer's controls (swing interval,
   frame time, shooting angle, the position buttons) are a horizontal strip over the top of the uncovered part of the
   screen, with a margin (`PreviewerControlPanel(asStrip: true)`, a `Row` of groups, hosted by `WorkshopUIState`). Built
   with step 4. Later steps add their controls to that strip (step 5's swing toggle), not to the left-part windows.
5. Swinging: auto-swing on by default; the toggle switches to manual: clicking the stage (not the UI) swings the
   workshop weapon, and nothing else is allowed.

6. More space between the player and the dummies (the user, 2026-11-11): side spots 10 tiles from the stage centre
   (`ArenaLayout.StageSideOffsetTiles`), stage pad widened to match. Built, tested 2026-11-11. Replaced 2026-11-12 by
   the map's spots (step 7): `ArenaLayout.LeftSpotOffsetTiles` (-10) and `RightSpotOffsetTiles` (+28, just left of the
   picnic table), chosen by the user. Left = player left, dummy right; Right = swapped; Center = player halfway, a
   dummy on each. The camera centres the scene (player + dummies, `ArenaLayout.SceneCentreWorldX`) instead of the
   spawn, so it fits on narrow screens too. Built, tested in-game 2026-11-12 (works).
7. The user's own arena map instead of the generated one (decided 2026-11-11: load its tiles in our gen pass, the
   recommended option). Built, tested 2026-11-11 (loads): the map moved to `Content/World/WorkshopArena.wld` (shipped in the mod), its
   spawn point is the stage spot, dummies stand on the first floor under their spot (positions to be chosen by the
   user later). Step 6 (spacing) didn't go far enough; the dummy spots get redone with the map. The map must be saved
   from TEdit as Terraria 1.4.4.9 (world version 279): the current file is version 326 and is refused (client.log says
   why) until it is.

## tModLoader APIs this would rely on

All UNVERIFIED: the names `ModPlayer.SetControls`, `ModPlayer.PreUpdateMovement` and `ModSystem.ModifyScreenPosition`
are in tModLoader.dll (installed build), signatures and timing not checked. Each gets a DRAFT pattern when it is
built (`tmod-patterns`).
