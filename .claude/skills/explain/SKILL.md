---
name: explain
description: Explains a part of Zen's Live Workshop's code - what it does now, how it works, and WHY it is like this - by reading the history written into CLAUDE.md, the tmod-patterns files, the agents, Plans/, ARCHITECTURE_REVIEW.md, TODOS.md, memory and git history. Use when the user asks why some code is the way it is, how a mechanism came to be, what a rule or pattern is for, whether a decision still holds, or wants a part of the code explained before reviewing or refactoring it.
argument-hint: "<class, file, mechanism, rule or pattern to explain>"
---

# Explain

Subject: $ARGUMENTS

Read-only: explaining never edits code or docs (offer the edit at the end instead).

## Where the history lives (read the ones that mention the subject)
This project writes its reasons down as dated notes. Search them for the subject's type names, file names and keywords:
- `CLAUDE.md`: the Architecture line for the area and the Rules, many tagged "(the user, <date>)" with the reason and
  sometimes a "*To revert:*" note.
- `.claude/skills/tmod-patterns/patterns/*.md`: "Status" / "Verified on" / "Earlier note" lines, dated sections
  ("(2026-11-14, ...)"), "Why it works" and "Common mistakes" (often the bug that caused the rule).
- `.claude/agents/*.md` and the other skills: rules restated with their reasons (e.g. why patterns must follow code).
- `ARCHITECTURE_REVIEW.md` (section 10 = numbered decisions, "decision 5"...), `Plans/*.md` (design notes, the user's
  decisions, "as built" notes), `TODOS.md` (bugs reported in the user's own words, "built <date>, not tested").
- Memory: `C:\Users\Caio\.claude\projects\C--Users-Caio-Documents-My-Games-Terraria-tModLoader-ModSources-ZensLiveWorkshop\memory\*.md`
  (project decisions and the user's feedback with **Why:** lines).
- Git: `git log --follow --format="%h %ad %s" --date=short -- <file>`, `git log -S "<member>" --oneline` (when a member
  appeared or vanished), `git blame -w -L <start>,<end> <file>` on the lines in question, then `git show <hash>` for the
  commits that matter. Commit messages here are descriptive ("WIP save/load step 5: ...").
- The code itself: doc comments often hold the reason ("so a full inventory ... doesn't spawn one per tick").

## Answer shape
1. **What it is** (1-3 sentences, plain words) and **where** (`file:line`).
2. **How it works now**: the flow, the rule it owns, who calls it; a small ASCII sketch if it helps. If a diagram
   exists (`Docs/Architecture/CodebaseOverview.md`), say which diagram shows it.
3. **Why it is like this: the timeline.** Dated steps, each with its source: `2026-11-11, the user: "..."` (CLAUDE.md
   rule), `2026-11-12, commit abc1234: ...`, `pattern X, Common mistakes: ...`. Show cause -> effect (a bug, a test,
   a user decision, a tModLoader limit, an arena-first choice). Quote the user's words when the reason is theirs.
4. **Still true?** Whether each reason still holds in today's code (check the code, not just the notes): e.g. a
   workaround for something since fixed, a "not tested in-game" that was later tested, a CLAUDE.md line that no
   longer matches. Flag disagreements between the notes and the code explicitly.
5. **Open threads**: TODOs, UNVERIFIED parts, known issues for it; and, if asked during a review, what a refactor
   would have to keep (the reasons that still hold) and what it is free to change.

Never invent history: if no note or commit explains a choice, say "no recorded reason" and give your best reading of
the code, labelled as such.
