# Zen's Live Workshop

**A tModLoader mod that lets you design Terraria weapons inside the game, watch them work instantly, and export real C# mod code.**

Making a weapon for a Terraria mod normally means a slow loop: write C#, rebuild the mod, reload the game, find the
weapon, swing it, notice the projectile is too fast, and start again. Zen's Live Workshop removes that loop. You
build the projectile's behaviour from blocks in an in-game editor, see it run live while you change it, test it on a
target dummy in a private arena, and when it feels right, export it as clean, commented C# you can drop into your own
mod.

> Status: **pre-release**. The features for the first release are frozen and the project is in a polish and
> code-review phase (branch `polish/pre-release`). Some newer blocks are built but still waiting on in-game testing;
> the full list is in [TODOS.md](TODOS.md).

## Why it's useful

- **For beginners**: you can make a working, good-looking weapon without knowing tModLoader's API. The exported code
  is readable and commented in plain words, so it doubles as a way to learn how modding works.
- **For experienced modders**: faster tuning. Speeds, timings and effects are sliders and curves instead of numbers
  you rebuild the mod to change.
- **For both**: what you see is what you export. The live preview and the exported code run the same rules, tick for
  tick.

## What it can do

- **22 behaviour blocks** in six groups:
  - **Motion**: Speed, Freeze, Recall, Teleport, Gravity, Orbit, Follow cursor, Homing, Spin, Magnet
  - **Collision**: Bounce, Stick, Stick to enemy
  - **Appearance**: Transform (swap the sprite mid-flight)
  - **Audio**: Sound (your own .wav / .ogg / .mp3 files)
  - **Combat**: Debuff, Splash burst, Lifesteal, Push
  - **Effects**: Particles, Screen shake, Wave (an expanding ring that damages enemies)
- **A timeline and events**: place blocks on the projectile's lifetime ("at 0.5 s, speed up"), or on what happens to
  it (on hitting a tile, on hitting an enemy, on death). Blocks can repeat, and several can be grouped into named
  bundles that move together.
- **A node graph view** for logic the timeline can't show: delays, branches ("only the first 3 times", "if it's going
  faster than..."), repeats.
- **Automation curves**: any number setting can change over the projectile's life, like the automation lanes in a
  music app (for example, damage that grows the longer it flies).
- **A live previewer** in the main menu, and a **workshop arena**: a private test world with target dummies, where
  your character swings the weapon on its own and the camera frames the action.
- **Sprites**: pick your own image, cut sprite sheets into animation frames, set the centre of mass and the hitbox.
- **Weapon stats**: damage, crit, knockback, use time, rarity, sell price, splash area, pierce and more.
- **Projects**: every weapon is saved as a project (autosaved) and can be reopened, copied or deleted.
- **Export**: generates the item and projectile classes, plus any child projectiles, with their sprites, into a
  folder of your mod, ready to build.

## How it works

The heart of the mod is the **behaviour graph**: one data structure that says what the projectile does and when.
Everything else is a view of it or reads from it:

- The **editor** (the timeline lanes, event strips and graph view) only edits the graph.
- The **previewer** and the **in-world projectile** run it through one shared interpreter (`BehaviorRunner`), with a
  fixed per-tick motion pipeline (default forces, steering, overrides, rotation) so blocks never fight over the
  projectile's velocity.
- The **code generator** turns the same graph into C# that mirrors the interpreter, so the exported weapon behaves
  exactly like the preview.
- Every block declares its settings once as **parameters**. The settings menus, saving, automation curves and the
  generated code are all built from those declarations, so most blocks contain no UI code at all.

A short tour of the code:

| Folder | What's in it |
|---|---|
| `Content/ActionBlocks/` | The blocks: what each one does in the preview and the code it generates |
| `Content/Behavior/` | The behaviour graph, the interpreter, the motion pipeline, conditions and targets |
| `Content/CodeGeneration/` | Turns a project into C# classes and exports its sprites and sounds |
| `Content/Parameters/` | Settings as data, and automation curves |
| `Content/Previewer/` | The main-menu live preview |
| `Content/World/` | The workshop arena (a subworld), the stage camera and the target dummies |
| `Content/Saving/` | Project save and load (JSON, with versioned migrations) |
| `Content/UI/` | The workshop's whole interface, built on tModLoader's UI system |

There is a fuller architecture overview, with a diagram, in [Docs/Architecture](Docs/Architecture), and the design
decisions are in [ARCHITECTURE_REVIEW.md](ARCHITECTURE_REVIEW.md).

## Built with

- **C#** on **tModLoader** (Terraria 1.4.4)
- **SubworldLibrary** for the workshop arena
- **Newtonsoft.Json** for project files
- About 270 C# files and 36,000 lines of code

## Try it

You need Terraria with [tModLoader](https://store.steampowered.com/app/1281930/tModLoader/) and the
**SubworldLibrary** mod.

1. Clone this repository into your tModLoader `ModSources` folder
   (on Windows: `Documents/My Games/Terraria/tModLoader/ModSources/ZensLiveWorkshop`).
2. In tModLoader, open **Workshop → Develop Mods** and click **Build + Reload** next to Zen's Live Workshop.
3. From the main menu, open the workshop, pick **Weapons → Melee** and a sprite, and start building. In a world, the
   **Enter workshop** button at the bottom right takes you to the test arena.

To build from the command line: `dotnet build ZensLiveWorkshop.csproj`.

## About the project

This is a personal project by **Caio Nunes**, a Computer Science student at John Abbott College in Montréal. I
designed and built it on my own, starting from my own frustration with the rebuild-and-reload loop while modding.

I showed an early version on the Terraria modding Discord. Beginners liked it, while experienced modders said they'd
rather keep writing code, but that they would use an animation editor that also works for hand-written mods. That
feedback is why an **animation editor** is the one feature added to the first release after the feature freeze.

I work with AI coding agents (Claude) as part of my workflow. To keep their output trustworthy, the repository
includes a library of verified tModLoader code patterns (`.claude/skills/tmod-patterns`) that every change has to
follow, a strict rule that the preview and the generated code are always changed together, and an ongoing
architecture review that I run myself.
