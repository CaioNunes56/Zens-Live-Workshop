# Stage mode in the workshop arena (spike step 3c)

Sketch: [ArenaUIDesign.PNG](ArenaUIDesign.PNG) (by the user, 2026-11-08). This file is the written version, the open
questions, and a build order. Nothing here is built yet.

## What the sketch says

- **Two modes in the arena.** *Stage mode* (on entry): the workshop UI on the left part of the screen, the real
  arena visible behind it and to its right. *Free mode*: "Esc to test in world": the UI hides and the player moves and
  plays normally.
- **Stage:** in stage mode the player stands locked in place on the stage, a **test dummy** on the same stage facing
  them. The camera shows the stage in the part of the screen the UI doesn't cover.
- **Player position buttons** (today's `PlayerModelPosition`: Left / Center / Right) choose which side the player
  stands on; the dummy takes the other side (they swap).
- **The arena is decorated** (e.g. trees in the background), by the user, later: the world shows behind the UI.

## What changes compared to today

- In stage mode the real world *is* the previewer: the menu's `PlayerPreviewerBox` (the simulated box) has no job there
  and would be hidden in the arena. This is ARCHITECTURE_REVIEW section 6's Path B taking over the preview.
- A dummy in the world means **On hit NPC can finally be previewed** (the menu previewer has no NPCs).
- The workshop UI needs an arena layout (left part only) instead of today's full screen with the class selection
  and file explorer steps first.

## Open questions (the user decides)

1. **Who swings in stage mode?** The player auto-swings like the menu previewer (every `SwingInterval`), or only when
   you click the stage, or both (an auto-swing toggle)?
2. **Back from free mode:** Escape again returns to stage mode (player snaps back to the stage)? Escape also toggles the
   inventory in a world.
3. **Center position:** with a dummy, does Center still make sense (player in the middle, dummy where?), or only
   Left / Right?
4. **The menu workshop:** does it stay as it is (simulated previewer) for people outside a world, or does the arena
   become the only workshop later?
5. **Class selection and output folder** in the arena: skip them (use the last choice / a default), or keep the steps?
6. **Dummy:** vanilla's Target Dummy (a tile entity, needs tile-entity updates the arena turns off, see TODOS) or our
   own dummy NPC (simple, never dies, shows damage numbers)? Own NPC is the simpler spike.

## Build order (proposal)

1. UI layout: the arena version of the workshop UI on the left part (a fraction in a constant), no background panel
   over the world.
2. Stage lock: in stage mode the player stands on the stage spot, can't move or use items from the keyboard
   (`ModPlayer` control hooks), camera framed on the stage beside the UI (`ModSystem.ModifyScreenPosition`).
3. Free mode: Escape switches modes (UI hidden, controls and camera normal).
4. Dummy: spawned on the stage on entry, opposite the player; the position buttons swap them.
5. Swinging in stage mode (question 1).

## tModLoader APIs this would rely on

All UNVERIFIED: the names `ModPlayer.SetControls`, `ModPlayer.PreUpdateMovement` and `ModSystem.ModifyScreenPosition`
are in tModLoader.dll (installed build), signatures and timing not checked. Each gets a DRAFT pattern when it is
built (`tmod-patterns`).
