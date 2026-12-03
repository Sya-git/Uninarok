# Commands and dev tools

The one reference of the typed commands (`/…`, `@…`, `#…`) and of everything that exists only in the editor and in development builds: dev commands, debug keys and other dev entry points. Section 1.2 holds the **client commands of the game** (they belong in every build); everything else here is dev only. It belongs to no spec; every spec that adds a dev command or key adds its row here **in the same commit as the code** (CLAUDE.md, reference docs). A release build has none of the dev-only parts (CLAUDE.md, dev-only code; the guard is `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, or an assembly-level `defineConstraints` for `Uninarok.World.Dev`).

**Status:** `implemented` = in the code today; `planned` = in a Draft or Approved spec, not coded yet. A planned row is changed freely until its spec is implemented.

## 1. Dev command line

Press **Enter** in the game to open it (the own character's input is paused while it is open), type a line, Enter runs it, Escape closes it. The first word picks the command; the rest is its argument text. A reply (or an error such as `unknown command: x`) shows for a few seconds. Commands are registered in `DevCommandLine` (`Add`, `AddWithArguments`); a spec adds its own from its dev tools class, called from `WorldDevTools.Attach`.

### 1.1 Prefixes

| Prefix | Meaning |
|---|---|
| `/name args` | A client command: a game command (section 1.2) or a dev command (sections 1.3 to 1.6). |
| `@name args` | A Hercules server command, a game feature too; the line is sent as a chat message (SPEC-0010 FR-20). Needs a character in game. Not documented command by command yet: the server's own list applies. |
| `#name args` | Same as `@`, for the server's `#` commands. |

### 1.2 Client commands of the game (SPEC-0010; every build)

These are game commands, not dev tools. Today they are registered only in the dev command line, so they exist in editor and development builds only; making the command line and these commands available in release builds is not specified yet.

| Command | Does | Status |
|---|---|---|
| `/doridori` | Head turn: right if it is left, else left (one change per command). | implemented (dev builds only so far) |
| `/bangbang` | Body one step clockwise, head straight. | implemented (dev builds only so far) |
| `/sit` | Sits down; typed again, stands up. There is no `/stand`. | implemented (dev builds only so far) |

### 1.3 Own character, dev only (SPEC-0010)

| Command | Does | Status |
|---|---|---|
| `/drop` | Lists the dev inventory (items by id and amount). | implemented |
| `/drop <item> [amount]` | Drops that item as if dragged out of the inventory; amount defaults to 1. | implemented |

### 1.4 Combat (SPEC-0011)

| Command | Does | Status |
|---|---|---|
| `/noctrl` | Toggles "a plain click attacks without end" for the session; prints the new state. | implemented |

### 1.5 Effects (SPEC-0012)

| Command | Does | Status |
|---|---|---|
| `/effect <path> [loop]` | Plays the effect on the own character. | implemented |
| `/effect <path> <x> <y> [loop]` | Plays it on a cell. The path may contain spaces (parsed from the end) and may be quoted. | implemented |
| `/effect stop` | Stops every effect the dev tools started. A path named `stop` must be quoted. | implemented |

### 1.6 Sound (SPEC-0013 and SPEC-0016)

Names go through the sound catalog (case-insensitive, either slash, with or without `.wav`). `<category>` is `effects`, `units`, `ui` (and `music` once SPEC-0016 is implemented) or `master` where noted. Settings changes made here last for the session; the sound settings asset is never written.

| Command | Does | Status |
|---|---|---|
| `/sound <name>` | Plays that sound on the own character. Names may be quoted. Prints `playing <key> (priority n)`, or why not (unknown sound, no character). | implemented (0013) |
| `/sound <name> <x> <y>` | Plays it at a cell; refused with no map or a cell outside the map. | implemented (0013) |
| `/volume <category\|master> <0..1>` | Sets that mixer's volume. `0` is silent. Prints the new value. | implemented (0013); `music` added by 0016 |
| `/soundrange <both-ears> <full-pan> <silent>` | Sets the three spatial distances, in cells. Needs both-ears < full-pan ≤ silent, else it is refused with the reason. | implemented (0013) |
| `/soundrange reset` | Back to the settings' distances, fall-off and blend shape. | implemented (0013) |
| `/soundfalloff linear\|<x:y> <x:y> …` | Volume fall-off over distance (x, y in 0 to 1; at least two points, x increasing). Playing sounds follow at once. | implemented (0013) |
| `/soundblend linear\|<x:y> <x:y> …` | Spatial-blend shape over distance, same arguments. | implemented (0013) |
| `/soundpreload <name> …` | Asks a preload of those cues and keeps its handle (session scope). An unknown name refuses the whole line. | implemented (0013) |
| `/soundrelease` | Releases the preloads opened with `/soundpreload`. | implemented (0013) |
| `/soundload on\|off` | Synthetic load: 300 moving sources and 64 requests per frame; `off` removes it. | implemented (0013) |
| `/music <name or number>` | Plays that music track (a number is the mp3's number). | planned (0016) |
| `/music stop` | Stops the music. | planned (0016) |

## 2. Debug keys

Each toggles a text readout (and, for F9, drawing on the map). One key per tool; a spec that adds a key takes the next free one in this table.

| Key | Readout | Spec | Status |
|---|---|---|---|
| F8 | Sound: playing sounds with distance, curve values, source settings, priority; counters; preloads; loaded cues; on-demand list; mixer volumes; resident memory. | 0013 | implemented |
| F9 | World: every entity (id, kind, cell, state), server time estimate and round trip, own path and the server's cell of the own character. | 0010 | implemented |
| F10 | Combat: blows received and the combat state of the own character. | 0011 | implemented |
| F11 | Effects: active effects with place, part count and age. | 0012 | implemented |

## 3. Other dev entry points

Not on the command line or a key; listed so they are found.

| Tool | How it is used | Spec | Status |
|---|---|---|---|
| Dev auto-login | On start, logs in, picks a server and a character without a UI. Credentials come from the editor's prefs or a `dev-login.json` outside the repository, never from the repo. | 0001 FR-15 | implemented |
| Network probe | The player started with `-uninarok-probe <mode>` runs a network probe. | 0001 | implemented |
| Entity sandbox | A scene that spawns units on map cells with a panel (spawn, head and body turns, stress load). | 0009 | implemented |
| Skill data listing | Editor menu `Tools/Ragnarok/Skills/Print Skill Data Listing`: builds the skill data and prints the listing to the console; writes no asset. Editor only (absent from every build). | 0014 FR-9 | implemented |
| Skill data viewer | Editor menu `Tools/Ragnarok/Skills/Skill Data Viewer`: a read-only window with a tab per table (skills, jobs, motions, effects, skill effects, messages, constants, report), a filter (id, name, job, source) and an "only to check" toggle; a selected skill shows its jobs, motions, effect refs and the authored file and line of each value. Builds the data on open and on Refresh; writes no asset. Editor only (absent from every build). | 0014 FR-9 | implemented |

## 4. Rules for adding to this document

- Add the row in the same commit as the code; an implemented command that is missing here is a defect.
- A dev command or key is absent from release builds (CLAUDE.md); a game command (section 1.2) is not. A spec states which in its FR; this document lists what the FR produced.
- A command is the first word and its arguments: keep the name short, lower case, one command per concern; reply with one line.
- The spec's FR says what the tool is for; this document says how to type it. Where they differ, fix the one that is wrong in the same commit.
