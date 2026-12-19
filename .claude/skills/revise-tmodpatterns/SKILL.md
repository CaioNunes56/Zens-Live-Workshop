---
name: revise-tmodpatterns
description: Changes the tmod-patterns library with a new finding or standard (fix, extend, merge, split, promote or demote a pattern, add a new one) and then refactors every piece of code that uses the pattern so code and pattern agree again. Use when the user says a pattern is wrong / outdated / should change, reports a finding from testing or review, sets a new coding standard for a mechanism, or asks to revise / update / refactor a tmod pattern.
argument-hint: "<pattern name or scenario> <what changes and why>"
---

# Revise tmod-patterns

Request: $ARGUMENTS

The library is `.claude/skills/tmod-patterns/` (SKILL.md = rules + scenario index, `patterns/*.md` = one scenario
each, `patterns/_TEMPLATE.md`). Its rule 8: patterns follow the code, and a change to one changes the other in the same
change. This skill does both halves, in this order.

## 1. Pin down the change (before editing anything)
- Which pattern file(s)? Find them from the SKILL.md index; if none fits, this is a NEW pattern (`_TEMPLATE.md`, DRAFT,
  index row).
- What exactly changes: the rule, the code shape, a "Common mistakes" entry, the status, or the scenario's scope
  (merge / split).
- Where it came from: the user's own words, an in-game test, a review finding, tModLoader source. Write it down; it
  goes into the pattern's history line (step 2) so `explain` can tell the story later.
- If the change means a tModLoader / Terraria API you haven't seen in this repo, in a pattern, or in tModLoader's
  source / docs (`C:\Program Files (x86)\Steam\steamapps\common\tModLoader\tModLoader.xml`), mark it UNVERIFIED and
  ask the user before coding with it (CLAUDE.md rule 1).
- Restate the change in 2-4 lines and get the user's OK when it isn't already spelled out.

## 2. Edit the pattern
- Update Code / Why it works / Common mistakes so a reader who copies it gets the NEW way. Remove the old way (or
  move it under "Don't" in Common mistakes), never leave both as if both were fine.
- **Status**: only the user promotes to VERIFIED. A changed VERIFIED pattern whose new part isn't tested in-game
  becomes "VERIFIED (except <the new part>, <date>: not tested in-game yet)", the house style already used.
- Add a dated history line under "Verified on" (or a dated section, like the existing ones): `<date>: <what changed>
  (<source: the user / review of X / test of Y>)`.
- Update the SKILL.md index row (scenario text and Status) and the "Real examples in this repo" list.
- Other patterns that point to this one (grep the pattern name across `patterns/`) get their references fixed.

## 3. Find every user of the pattern
Don't rely on "Real examples" alone. Grep the code for the pattern's distinctive members (the types, base classes,
methods and call shapes its Code section shows) across `Content/`, and also `.claude/agents/*.md`, `CLAUDE.md` and
the other skills, which may restate the rule. List the hits with `file:line` and, for each, whether it already
follows the new pattern.

## 4. Refactor them
- Show the user the list and the plan when it is more than a few files or touches behaviour; small mechanical fixes
  can go straight in.
- Change one mechanism at a time, behaviour-preserving unless the finding IS a behaviour fix. The build hook compiles
  after every .cs edit: fix errors properly, never guess an API.
- **Previewer and generated code stay in sync** (CLAUDE.md): a change on one side gets its twin
  (`ExecuteBehavior` <-> `ActionStatements()` / `ToString()`, runner <-> code generator). A refactor that shouldn't
  change the export must leave it byte-identical: compare an export of a test project before and after (the
  headless approach in `patterns/timeline-bundles.md` and `automation-tracks.md`, "gencheck").
- UI changes: the room check (CLAUDE.md "Check the room for every UI change") with numbers.
- New magic numbers go to a central place.

## 5. Close the loop
- CLAUDE.md's Architecture line for the touched area, if it names what changed.
- If a review log exists (`Docs/Architecture/Review.md`), mark the finding done with the commit.
- Commit when the user wants it, one commit per pattern revision (pattern + its refactor together).

## Report
- **Pattern changed:** file, old rule -> new rule, status before -> after
- **Code changed:** files (+ what), and files checked that already complied
- **Export:** byte-identical / intentionally changed (why)
- **Unverified:** APIs or behaviour not tested in-game
- **Test in-game:** checklist for what the refactor touched
