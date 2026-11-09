# Stage mode in the workshop arena (spike step 3c)

Sketch: [ArenaUIDesign.PNG](ArenaUIDesign.PNG) (by the user, 2026-11-08). This file is the written version, the open
questions, and a build order. Nothing here is built yet.

## What the sketch says

- **Stage mode** (the arena itself): the workshop UI on the left part of the screen, the real arena visible behind it
  and to its right. "Esc to test in world" leaves the arena (decision 2).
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

## Decisions (the user, 2026-11-08)

1. **Swinging:** a toggle, default = auto-swing (like the menu previewer); off = swing only when you click.
2. **Escape = leave the arena** (what `/zlw leave` does): "test in world" means your regular world, with the workshop
   weapon. The arena is only the sandbox the workshop lives in, so there is no separate free mode inside it, and
   Escape no longer just hides the UI there.
3. **Positions:** Left / Right = player on that side, one dummy on the other. Center = player in the middle with a dummy
   on each side (weapons that hit all around the player).
4. **The menu workshop stays exactly as it is.** If the previewer components change for the in-game version, the menu
   path must keep today's behaviour (simulated previewer box).
5. **Class selection and output folder stay** in the arena too (more than weapons later, many weapon types).
6. **Our own dummy NPC**, as long as it behaves like vanilla's Target Dummy: shows damage numbers, never dies, doesn't
   move or get knocked back.

## Build order (proposal)

1. UI layout: the arena version of the workshop UI on the left part (a fraction in a constant), no background panel
   over the world.
2. Stage lock: in stage mode the player stands on the stage spot, can't move or use items from the keyboard
   (`ModPlayer` control hooks), camera framed on the stage beside the UI (`ModSystem.ModifyScreenPosition`).
3. Escape leaves the arena (same as `/zlw leave`), with the "Esc to test in world" hint on screen.
4. Dummy NPC (damage numbers, never dies, no movement or knockback): spawned on entry; Left/Right = one opposite the
   player, Center = one on each side; the position buttons move them.
5. Swinging: auto-swing on by default, a toggle to swing only on click.

## tModLoader APIs this would rely on

All UNVERIFIED: the names `ModPlayer.SetControls`, `ModPlayer.PreUpdateMovement` and `ModSystem.ModifyScreenPosition`
are in tModLoader.dll (installed build), signatures and timing not checked. Each gets a DRAFT pattern when it is
built (`tmod-patterns`).
