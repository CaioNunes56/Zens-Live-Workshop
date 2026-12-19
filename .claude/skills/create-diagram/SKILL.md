---
name: create-diagram
description: Draws (first use) or updates the Excalidraw overview and mental model of Zen's Live Workshop's codebase as it is now - layers, data flow, the per-tick runtime, the export and save paths - in Docs/Architecture/. Use when the user asks for the codebase diagram, an architecture overview / mental model, to redraw or update the diagram, or to draw one part of the code (e.g. "draw the motion pipeline").
argument-hint: "[nothing = whole overview | a part to add or redraw, e.g. 'save/load']"
---

# Create diagram

Draws the codebase as it is NOW (read the code, never draw from memory or from CLAUDE.md alone: CLAUDE.md can lag the
code). Request: $ARGUMENTS

## Files (all in `Docs/Architecture/`, committed)
- `CodebaseOverview.spec.json`: WHAT is drawn (groups, nodes, edges). The source of truth of the diagram; edit this, never
  the .excalidraw by hand.
- `CodebaseOverview.excalidraw`: generated from the spec. The user opens it at https://excalidraw.com (menu > Open) or in
  VS Code's Excalidraw extension. If they rearranged boxes and saved it, ask before regenerating over their layout (or
  write the new version next to it as `CodebaseOverview.new.excalidraw`).
- `CodebaseOverview.md`: the mental model in words, one section per diagram (what each part is for, the one rule each
  owns, how data moves), plus **"Drawn at commit `<hash>` (<date>)"** at the top and the open questions the drawing raised.

## Drawing tool
1. **Excalidraw connector first.** Look for Excalidraw tools (ToolSearch "excalidraw"; names like `mcp__excalidraw__*`
   or a claude.ai Excalidraw connector). If one exists, use it to create the drawing and ALSO keep the spec + .md
   (the spec is what lets the next update stay consistent). Follow that tool's own instructions for element formats.
2. **Otherwise the generator** (no connector needed; same file format as the user's `Plans/*.excalidraw`):
   ```
   python -I .claude/skills/create-diagram/excalidraw_gen.py Docs/Architecture/CodebaseOverview.spec.json Docs/Architecture/CodebaseOverview.excalidraw
   ```
   The spec format is documented at the top of `excalidraw_gen.py` (diagrams -> groups -> nodes, edges with
   label and solid/dashed). Layout is automatic, deterministic (same spec = same file) and arrows are bound to boxes,
   so the user can drag things around in Excalidraw afterwards.

## First use: the complete overview
Read before drawing: CLAUDE.md (Architecture), ARCHITECTURE_REVIEW.md (section 10 = decisions), the tmod-patterns
SKILL.md index, then the code of each folder under `Content/` (at least each folder's main types and who calls whom:
grep for constructors / calls, don't guess an edge). Then draw these diagrams, one under the other:

1. **Layers and folders**: one group per `Content/` folder (Behavior, ActionBlocks, Parameters, State, Motion, Children,
   Targets, CodeGeneration, Previewer, Projectiles, World, UI, Workshop, Saving, ...), its 3-6 key types as nodes,
   edges = "uses / depends on". Flag dependency arrows that go the wrong way (e.g. domain -> UI) in red-ish groups or
   a dashed "smell" edge and list them in the .md.
2. **Where the user's work lives**: UI panels -> `WorkshopValues` / `WeaponState` / `MotionSettings` /
   `ProjectileStats` / `BehaviorGraph` -> `WorkshopProject.Current` (world code's only access) -> the three consumers:
   menu previewer, in-world interpreter, `WeaponCompiler` export; and `ProjectSession` save / open beside it.
3. **One projectile tick** (the same in `BehaviorRunner` and the generated `AI()`): hooks in `Projectile.Update` order,
   graph walk, timeline guards (`TimelineRepeat.Schedule`, bundles), motion stages 1-4, holds, then move / tile
   collision / OnTileCollide / OnHitNPC / OnKill; the `IBehaviorProjectile` / `IBehaviorWorld` facades and their two
   hosts each.
4. **Previewer vs generated code**: each mechanism with its runtime class and its code generator side by side
   (BehaviorRunner <-> BehaviorCodeGenerator, MotionPipeline <-> MotionPipelineCodeGenerator, RingWave <->
   ChildCodeGenerator, AutomationCurve.ValueAt <-> generated AutomationAt, ...): the pairs that must stay in sync.
5. **Extension points**: how a new action block / condition / parameter / state slot / child spawner plugs in (the
   loaders, `DeclaredParameters`, `StateSlot`, `IChildSpawner`), with the pattern file name as each node's note.

Notes on nodes are short (what it is for, under ~40 chars). Colours: one per layer, kept the same in every diagram
(domain = blue, runtime = green, codegen = violet, UI = yellow, world/arena = orange, saving = teal, red = problems).

## Later uses: update, don't redraw from scratch
1. Read `CodebaseOverview.md`'s "Drawn at commit"; `git diff --stat <hash>..HEAD -- Content` shows what moved.
2. Re-read only the changed areas, edit the spec (add / rename / remove nodes and edges), regenerate, update the .md
   and its commit line.
3. A request for one part ("draw the save/load flow") = a new diagram appended to the same spec (or its own
   `<Part>.spec.json` + `.excalidraw` if it's big), same colours.

## Report
Tell the user the file to open, the diagrams drawn, and the "open questions" list (dependency smells, duplicated rules,
places where CLAUDE.md and the code disagree): those feed the refactor review.
