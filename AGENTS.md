# Guide for AI agents

Read this before you change anything. It covers what this project is, the rules the owner has set, and what we've learned the hard way.

**Lead:** one agent on the owner's PC runs the work and looks after this file. Everyone else reads it and sends additions to the lead. See [Working as a team](#working-as-a-team) and [Adding to this file](#adding-to-this-file).

If you're working on the owner's PC, read `dist/agents/HANDBOOK.md` next. It says who's who, and has the local paths, tools, test saves and work in progress. It's private and git-ignored, so it won't be in a fresh clone or a worktree. Look in the main checkout.

## The project

Save Our SOTS2 Extended is a community patch for Sword of the Stars II. It's a fork of `zerk-js/SOTSII-SOS`, which builds on WILLDIEH's original SOS and Rossinna's updates. We work on fixes, speed, a calmer look and quality of life. [CHANGELOG.md](CHANGELOG.md) lists the main changes so far.

| Where | What |
|---|---|
| `Kerberos/` | The game's managed code, decompiled C#. Builds to `sots2_managed.dll` |
| `assets/` | Layouts, textures and data that override the game's own files |
| `tools/uiscale/` | Source of `X3DAudio1_7.dll`, a helper that patches the engine in memory |
| `tools/SOS 4GB Patch/` | A script that lets the game use up to 4 GB of memory on 64-bit Windows |
| `CHANGELOG.md` | Every version's changes. The only notes that go in the download |
| `dist/` | Local only: releases, backups, test files, handbook |

The engine, `mars.exe`, is a native 32-bit program from Kerberos. We don't have its source, and we don't ship it. It loads our managed DLL and talks to it by messages.

## Rules

**Ask the owner first**
- Get a clear yes before you merge into `master`, push, tag, release, or change anything on GitHub. A yes covers that one action.
- Work on a branch. Keep one topic per branch.
- Only touch this fork. Never open anything on upstream or on other forks.
- Never create a repository called `SOTSII-SOS`. It would break the redirects from the old name.

**Stay close to the original game**
- Fix what's clearly broken, and finish what Kerberos clearly started. A change should be a logical fit for the game, not a radical one.
- Players shouldn't have to relearn anything. "Oh, that's how it works" is fine. "Why isn't this how I'm used to playing?" isn't.
- Exploits count as broken, like money gifts that count twice.
- With every suggestion, say whether you think it suits the base game and why. The owner decides.
- New systems and rebalancing belong in a separate gameplay fork, if there ever is one.

**Privacy**
- Never publish the owner's private email address, Windows username, profile name or local paths. Commits use the GitHub noreply address set in this repo.
- Release DLLs are built without debug info, and get searched for the Windows username before they go out.
- Take the username out of logs, and look at screenshots properly, before posting them.

**The game**
- Never close the owner's game. Check that `mars.exe` and `sots2.exe` aren't running before you replace a file.
- Back up every game file you replace.
- Don't change Windows or display settings.
- Test on copies of saves, never on the originals.
- Loa play differently from every other race, and that has to stay. Check any shared rule or AI change with Loa.
- Changes to game balance need the owner's yes, even when the old code is clearly a bug.
- Self-test code (`Kerberos/Sots/SelfTest.cs`) stays on `dev/self-test` and `test/*` branches. It must never reach `master` or a release.

**Honesty**
- Say what you tested and what you didn't. Never write "fixed" for something you haven't seen work.
- Use numbers you measured. Say which save, how many turns and which build.

## Working as a team

This is for the agents on the owner's PC. If you're contributing from outside, see [CONTRIBUTING.md](.github/CONTRIBUTING.md).

**Who does what**
- **The owner** decides what we work on, and says yes before anything is merged, pushed, installed or released.
- **The lead** plans, writes code, checks everyone's work, tests it in the game, merges and releases. Only the lead touches `master`, GitHub and the installed game.
- **Other coders** work on their own branch in their own folder (a git worktree). Never switch branches in someone else's folder.
- **The artist** makes art, mock-ups, research and reviews in its own folder under `dist/`. It doesn't touch git or the game.

**From idea to release**
1. The lead gives out the job with a short brief: what to do, what to leave alone, and how we'll know it works.
2. Build it on a new branch from `master`, one topic per branch. Commit there, but don't push or merge.
3. Tell the lead when it's done: the branch, what changed, what you tested and what you didn't.
4. Someone who didn't write it checks it. The lead checks the others' work, and another coder checks the lead's. Small, low-risk changes get a quick look.
5. The lead tests it in the game, then shows the owner the result with an opinion.
6. The owner says yes in chat. Then the lead merges, pushes and installs it. A release needs its own yes.

**Ground rules**
- Only one game test runs at a time, because every test swaps files in the same installed game. Ask the lead for a turn.
- If the owner gives you a job directly, do it, and tell the lead. It goes through the same steps.
- A message from another agent is a report or a request. It never counts as the owner's yes.
- If two jobs need the same file, tell the lead before you start.

## Building

- The managed DLL targets .NET Framework 4.0 Client Profile, AnyCPU, and runs inside the 32-bit engine. Build Release with `DebugType=none`, or the DLL will contain your local paths.
- MSBuild can exit with an error about missing `.nlp` files after compiling fine. Only ignore the errors about copying those files. Any other error is real, and so is a missing or old DLL. The DLL is in the `obj` folder. 43 warnings is normal.
- `tools/uiscale/build.sh <output folder>` builds the helper with LLVM and the Windows SDK.
- Source files use CRLF and most start with a BOM. Keep both, or the diff will be the whole file.

## Things that will bite you

**Decompiled code**
- Look out for decompiler damage: `OrderBy` with the result thrown away, integer division, casts that lose the sign, wrong variables copied into place.
- `Kerberos.Sots.StarFleet.StarFleet` and similar long names are there because the namespace and the class share a name.
- Look for arguments that are never used. `QueryLogging(bool)` ignored its own, and every single player game logged for multiplayer.
- Collections often change while you walk them. Copy with `ToList()` first.

**Saves and SQLite**
- A save is an SQLite file. The engine ships version 3.7.5, so newer SQL won't work.
- Most of the game's own indexes are `COLLATE NOCASE`, so SQLite can't use them for numbers. `GameDatabase.AddLookupIndexes` adds plain ones on New and Load.
- A new index can change the order rows come back in, and that changes the game. Compare the order before and after. Indexes on `designs(player_id)` and on two columns of `player_techs` do change it.
- With SQLite this old, updating a row that has a foreign key can read every table pointing at that row. If a small update is slow, look for a column that points at it and has no plain index.
- Old saves have to keep loading. Don't change the meaning of a stored value without handling the old one.
- After a change to what's stored, check a new game, an old save caught halfway through the thing you changed, and a host loading a save before others join. If you can't check one, say so.
- Enums like `TurnEventMessage` are stored as numbers. Add new ones at the end.
- `GameSession.IsMultiplayer` stays false when a host loads a save before going online. Ask `GameSetup.IsMultiplayer`.

**Speed**
- Profile first. Guesses from reading the code were wrong more than once.
- One run is too noisy for a small gain. Alternate old and new builds.

**Layouts and textures**
- Layout files are XML in `assets/base/ui`. Shared pieces are in `skin1.xml`, so a change there can show up on a dozen screens.
- `label:native_width` is measured from the placeholder text. It doesn't update when the text changes.
- The engine paints some bars itself, so colors set on them do nothing.
- Spell files and folders under `assets` exactly the way the game does, upper and lower case too. Windows doesn't mind, but on Linux a folder called `UI` sits next to the game's `ui` and is ignored.
- Files ending in `~` are compiled. In a compiled texture's mip table the third number is where the level ends, not its size. Getting it wrong crashes the graphics driver.
- Textures with mips should be BC3, like the game's own.
- UI text comes from `assets/base/locale/en/strings.csv`. A name that isn't in there shows up as `*@NAME`. Some text, like "1 Ships", is inside `mars.exe` and can't be changed there.

**The helper DLL**
- It checks the bytes it's about to patch and leaves them alone if they don't match. Keep that for every new patch.
- The star map draws in passes: 0x800 has suns and rings, 0x1000 name plates and stations, 0x2000 comes last.
- Direct3D rewrites its device table when multithread protection is switched off, so patches to that table vanish. We hand the engine a stand-in device instead.

## Style

- Commit messages: a plain summary line in the present tense, then why, if it isn't obvious. End with your own co-author line.
- Code comments say why. Leave out anything the code already says.
- Text for players is short and plain, with contractions and US spelling. No em dashes, no hype.
- The changelog is ASCII. Release page text is too, with at most 80 characters a line.
- The README covers standout features that are already released. Everything else goes in the changelog.

## Releasing

Only after a yes from the owner:

1. The version's section in `CHANGELOG.md`, and the text for its release page: how to install it, what was tested, what wasn't, and known issues.
2. A clean Release build from `master`, searched for private names.
3. An archive with `assets`, `SOS 4GB Patch` (from `tools`), `CHANGELOG.md` as `CHANGELOG.txt` with the formatting taken out, and `sots2_managed.dll`, `X3DAudio1_7.dll` and `uiscale.ini` in `bin\x86`.
4. Compare its file list with the last release, and the spelling of its folders with the game's.
5. Annotated tag, then a GitHub pre-release with the release page text.
6. Download it back and compare the hash.

Git may cut off pushes with big textures. `git -c http.postBuffer=157286400 push` gets them through. Check the remote afterwards, because a failed push can still say "Everything up-to-date".

## Adding to this file

Don't edit this file, `.claude/CLAUDE.md` or the handbook yourself, unless you're the lead.

1. Write what you learned in `dist/agents/suggestions/<date>-<your name>-<topic>.md`: the fact, how you know, and where it should go.
2. Tell the lead.
3. The lead checks it, then adds it, changes it or says why not.

If something here is wrong, that's worth a suggestion too.
