# Before 1st release

- Stricter code rules and error handling everywhere
- Remove all magic numbers into central constants
- Testing
- Comments

# Next features

- Ranged and Magic classes: they can be picked and have their own folders, but the generated weapon doesn't differ yet (damage type, ammo, mana...)
- Multi-layer sprite rendering
- Translation engine (only en-US localization exists, UI text isn't localized)

# Bugs

- Custom UI doesn't respond until the game is unfocused and refocused (happens on school computers)
- Some button hitboxes are shifted from where the button is drawn
- `WeaponState.UseSpeed` is a float written into the int `Item.useTime`: a non-whole value makes the generated item fail to compile
- Generated class names lose their inner capitals: `ToPascalCase` lowercases the rest of each word ("MyWeapon" -> `Myweapon`)
- "Block owns the motion" window uses unrounded `StartTime * 60`: an instant block at a fractional time (e.g. 0.333 s) fires on tick 19 but its `>= 19.98 && <= 19.98` window never matches, so gravity/drag still apply that tick. Since phase 1 step 7 the previewer copies this exactly (parity); fix it on both sides in the motion pipeline (phase 1 step 9)
- Multiplayer: actions run from `OnHitNPC` (owner only, e.g. Speed) don't set `Projectile.netUpdate`, so other clients only see the change at the next sync
- Delay and Repeat waits are one tick short when the timer is set before its own countdown in the same `AI()` tick (from the spawn-time flow, or by an earlier delay/repeat that fired that tick): a 30-tick Delay on Spawn fires on tick 29, a Repeat every 15 ticks on Spawn runs on 0, 14, 29, 44. From the timeline or an impact the waits are exact. Previewer and generated code agree (parity kept in step 8); fix both together with the other tick rules in the motion pipeline (phase 1 step 9), e.g. by counting down before the spawn-time flow or storing the tick to fire on
- Generated projectiles without a Transform Block get compiler warnings CS0169 (`SpriteTextures` never used) and CS0649 (`_spriteIndex` never assigned): harmless, but they show in the user's build
- Small cleanups: a doc comment in `GeneratedCodeConstants.cs` sits above the wrong constant; `ActionBlockPicker` logs every button it builds; unused usings in `WeaponCompiler.cs`; `WorkshopValues.ResetValues` is never called (so `SpeedMultiplier` starts at 0 until the motion panel writes it)

# UI / UX

- Improve sprites, UI icons and the overall look
- Drag and drop weapon sprites into the workshop, if possible

# Behavior graph

- ~~Repeater~~: done as the Repeat flow node (phase 1 step 8): put it in front of any block or chain; runs it now, then every interval, N times or until the projectile dies, without a loop in the graph
- More Branch conditions (e.g. "hit an enemy", "touching a tile", distance to owner) on top of first N times, age and speed. Since phase 1 step 8 each one is a single `BehaviorCondition` class (pattern `conditions.md`); "hit an enemy" / "touching a tile" need a new facade member first
- Conditions for other nodes ("Repeat until", "Sticky until", "Homing only within range"): give the node an `ActiveCondition` like Branch

# New action blocks

Movement
- Homing toward the nearest enemy
- Home toward the cursor
- Orbit a point or the owner
- Magnet: pull every projectile onto a target
- Gravity on/off switch at a point in the timeline (gravity is only a global slider today)

On hit / combat
- Sticky: the projectile sticks instead of dying on collision
- Apply buff or debuff (type, duration)
- Heal the owner or the target
- Knockback override
- Pull enemies in or push them away

Area and visuals
- Area: configure a sprite and an effect over an area
- Particle spawner: a single burst block; continuous = a Repeat node in front of it (phase 1 step 8)
- Screen shake within a radius of the player

Generic
- Effect: change an entity property from a list of options
- Tween: change any slider value over time (automate sliders)

# Physics and motion

- Make the physics much more intuitive
- Mirror rigid-body physics with the player's direction, so it behaves the same both ways
- Setting to enable, disable or customize collision

# Code generation

- Improve the generated code's readability and efficiency

# Timeline design

- ~~Timer-based code (as seen in game dev class)~~: covered by Delay and Repeat on the Spawn event (phase 1 step 8); say if something else was meant
- Make the block buttons also act as a filter that lifts their lanes to the top of the timeline
- Pin lanes to the top of the timeline (lanes the user edits often)

# Needs detail

- "Use UI checkbox to create new configurations in ..." (the note was cut off: what should the checkboxes configure?)



## Future plan

- The main idea is to have a full mod creator where you could theoretically be able to make anythign you need for a mod and to visualize it with accuracy with intuitive UIs and features.
We have a starter for projectiles giving them full customizability and offering the service to directly create a ready to use file in their repo. The mod will therefore have to extend in the future to essentially have the features of a working "game engine" to allow boss animation, cross mod compaitbility (for example to create a boss for a specific mod as an addon), creation of new weapons, classes, maps biomes and dungeons (using tedit or something).
The idea will also to have some sort of AI in the mod to allow users to input what they want and the AI tweaks all the settings for a given item/entity to give them an aproximation, but allow the user to use that as a starter to then tweak it further manually.

