# SPEC-0017: Sound Wiring for Units and Combat

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-11-30 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0013](../0013-audio/spec.md) (sound cues, catalog from client name to cue, preload requests, play requests, always-preload set in the sound settings, per-cue dedupe and maximum copies, categories, fake centre for tests), [SPEC-0007](../0007-spr-act-pal-sprites/spec.md) (animation import and its report; ACT frame events, [act-reference.md](../0007-spr-act-pal-sprites/act-reference.md) §7), [SPEC-0008](../0008-sprite-catalog/spec.md) (catalog import; the client's weapon hit sound table, listed in [sprite-catalog.md](../0008-sprite-catalog/sprite-catalog.md) §1 as left for the audio spec), [SPEC-0009](../0009-unit-display/spec.md) (animation player, the body's clock, unit loading before display, Entity Sandbox stress mode), [SPEC-0011](../0011-combat/spec.md) (blows, hit moment, damage types, weapon type from both hands), [SPEC-0010](../0010-world-session/spec.md) (units in view, own character, map change) |
| **Extends** | SPEC-0007, SPEC-0008, SPEC-0009 and SPEC-0011 (all Implemented, left unchanged). Lifts SPEC-0009's non-goal "Sound events of animations" and SPEC-0011's non-goal "sounds" for hit sounds. |
| **Plan** | plan.md (not written) |
| **Tasks** | tasks.md (not written) |

## 1. Why

SPEC-0013 gives the client a sound import and an audio centre, but by the owner's decision (2026-11-30) it wires no feature: each consumer owns its use. Units and combat are already implemented and silent. The original client's ACT files name a sound on some frames (a novice's swing, a poring's hop, a monster's hurt and death), and its weapon hit table names the sound of a blow landing by weapon type. Without them, fights on prt_fild08 have no feedback by ear. This spec is the wiring of those implemented specs to the audio centre: names resolved to cues once at import, cues preloaded while a unit loads, played at the right frame and hit moment, with no cost per frame.

## 2. Goals

1. Every ACT frame event that names a wav kept as a sound cue in the imported animation data, and played on the unit when its animation enters that frame.
2. A unit's sounds loading while the unit loads, so they are ready when it appears.
3. A blow that lands with damage plays the attacker's weapon hit sound on the target, from an editable table.
4. No garbage and no name lookup per frame or per play; all of it testable offline with SPEC-0013's fake centre.

## 3. Non-goals

- The audio centre, cues, catalog, import of wavs, spatial rules, voices and dev tools: SPEC-0013. This spec changes none of its rules.
- Map sound emitters, ambient and building sounds (RSW sound markers): a later map spec (BACKLOG).
- Sounds of effect parts: SPEC-0014 (rows keep a cue) and SPEC-0015 (plays them).
- Music: SPEC-0016.
- The server sound packet (`@sound`): no spec yet (BACKLOG).
- UI sounds, and which window plays what.
- Moving the damage number's hit moment to the ACT `atk` event (BACKLOG): the hit moment stays SPEC-0011 FR-4's; `atk` is not a sound.
- Skill, cast and level-up sounds.

## 4. Requirements

Priority: **M** = must, **S** = should. "Unit" covers players, monsters, NPCs, homunculi and mercenaries (SPEC-0009).

| ID | Pri | Requirement | Acceptance (observable) |
|---|---|---|---|
| FR-1 | M | Frame-event cues at animation import (SPEC-0007): when an animation is imported, each frame event whose name ends in `.wav` is looked up once in SPEC-0013's catalog and the cue found is kept in the animation data for that frame. `atk` and other names that are not wavs (`a`, `atk.txt`) are not sounds: no lookup, no report line. A wav name the catalog does not have keeps no cue and is listed in the animation import report once per name per run, beside the file(s) that name it; the import still completes. Re-importing after the owner adds the wav fills the cue. Re-import stays stable (SPEC-0007 FR-9): same input and same catalog give the same data. | Importing `poring.act` keeps cues for `poring_move.wav` (walk), `poring_attack.wav` (attack), `poring_damage.wav` (hurt) and `poring_die.wav` (die), visible on those frames in the animation data; the novice body's Attack2 keeps `attack_short_sword.wav` on frame 5 of 9; an `atk` frame keeps no cue and is not reported; importing the sprites that name `spore_move.wav` (absent from the data) lists it once in the report and keeps no cue; after the owner adds that wav and re-imports, the frame holds its cue; importing twice with no change changes no file. |
| FR-2 | M | Frame sounds play (SPEC-0009 animation player): when a unit's animation enters a frame that holds a cue, that cue is requested once on the unit (the sound follows it), category units. "Enters" means: each time the animation's frame position reaches that frame, including each turn of a loop and a restart of the animation; a frame passed over within one update (short frames, an attack shortened to `attackMT`) still plays once; turning (SPEC-0009 FR-5, FR-6), a look change mid-animation (FR-9) and holding the last frame (FR-7) do not replay it. Which parts' frame cues play is OQ-1. A unit with nothing drawn plays nothing. A sound started by a unit that then vanishes ends at its last place (SPEC-0013 FR-5). | With the fake centre: a novice playing Attack2 once requests `attack_short_sword.wav` once, when frame 5 of 9 is entered, on that unit, category units; repeated swings request it once per swing; a poring walking for 3 cycles requests `poring_move.wav` 3 times; an assassin body playing every animation requests nothing; an animation whose frame is skipped by a large time step still requests its cue once; turning the camera or the unit mid-frame requests nothing more; a poring held dead requests `poring_die.wav` once. In game, a poring killed is heard dying to the end after it is removed. |
| FR-3 | M | Unit preload: while a unit's assets load before it is shown (SPEC-0009), a preload request is made (SPEC-0013 FR-4) for the cues of the animations being loaded for it (the parts per OQ-1), so they are ready when it appears. Showing the unit does not wait for its sounds: a cue not yet ready when first asked follows SPEC-0013's loading delay. The requests belong to the current map and are released on map change by SPEC-0013's rules; units sharing a look share the loaded cues (SPEC-0013 counts per cue). A look change that loads new animations requests their cues too. | With the fake centre and fake loader: loading a poring records one preload request containing its four cues before the unit is shown, and the unit is shown even while the loader still delays those cues; 50 porings load each cue once; a weapon change requests the new weapon's cues; after a map change every such request is released and the debug list of SPEC-0013 shows only the always-preload set loaded. In game, the first `poring_move.wav` of a poring that walks into view counts no dropped load (SPEC-0013 FR-4 counter). |
| FR-4 | M | Hit cue table (SPEC-0008): the catalog import reads the client's weapon hit sound table (weapon type → wav name) into an editable table asset, each row's wav name resolved once to a cue through SPEC-0013's catalog at that import; a name not found keeps no cue and is listed once in the catalog import report. The table also has one row for attackers that are not players (monsters, homunculi, mercenaries), empty by default. The owner can edit any row (change, clear or set its cue) and the change takes effect with no code change; a re-import keeps rows the owner edited. Every cue the table holds is in SPEC-0013's always-preload set, kept in step with the table (a rule of this spec), so hit sounds are resident for the session. | The table asset lists a cue per weapon type the client's table names, and the report lists any name not found; setting the cue of the dagger row to another cue makes a dagger hit play that cue, with no code change, and survives a re-import; giving the non-player row a cue makes monster hits play it; at start (before any map) every cue of the table is loaded, and after a map change they are still loaded and not loaded again. |
| FR-5 | M | Hit sounds (SPEC-0011): at a blow's hit moment, as SPEC-0011 FR-4 defines it (projectile arrival included), when the blow's damage is above zero, the hit cue of the attacker is requested on the target, category units. A player attacker's cue is the row of its weapon type, chosen from both hands as SPEC-0011 FR-15 chooses it (bare hand is its own row); the cue for multi-hit and dual-wield blows is OQ-2. A non-player attacker uses the non-player row (empty: nothing). A miss, a lucky dodge or zero damage plays nothing; an endured blow with damage plays. A weapon type with no row or an empty row plays nothing, with one info line per type per session. Blows of every unit in view are heard, not only the own character's. | With the fake centre fed from SPEC-0011's recorded fights and test blows: a novice with a dagger hitting a poring for 12 requests the dagger row's cue once, at the hit moment (`attackMT` after the blow start, ±1 frame), on the poring, category units; the same blow as a miss requests none, and a lucky dodge none; an archer's arrow requests the bow row's cue when it arrives, not at release; a poring biting the own character requests nothing with the non-player row empty, and its cue once that row is set; a bare-handed novice requests the bare-hand row's cue. |
| FR-6 | M | Cost: the wiring of FR-2, FR-3 and FR-5 allocates nothing per frame and nothing per play, and does no name lookup at run time (names are resolved only at import, FR-1 and FR-4). Its frame time is measured and reported, not a pass/fail target. | Profiler captures of SPEC-0009's Entity Sandbox stress mode (300 units animating) and of SPEC-0011's FR-12 load show 0 B GC allocation per frame from the frame-sound and hit-sound code; the time is recorded with the evidence; no catalog lookup is counted during play. |
| FR-7 | M | Offline testing: FR-1 (with a catalog given by the test), FR-2, FR-3 and FR-5 are tested with SPEC-0013's fake centre, without a server, a scene, audio hardware or a loaded clip, in the editor test runner. | The tests cover every acceptance case above that names the fake centre and pass with audio disabled and no error logged. |

## 5. Success criteria

- From Bootstrap, on a local Hercules, on prt_fild08 (owner confirms by ear; evidence is our own captures, not a comparison with the original client):
  - A walking poring is heard hopping each cycle, from its side when off-centre.
  - A novice with a dagger attacking a poring is heard swinging at frame 5 of Attack2 and hitting at the hit moment on the poring; the poring is heard hurt and, at the kill, dying.
  - A miss is silent apart from the swing.
  - A monster biting the own character is heard (its ACT attack and the hurt), with no hit sound while the non-player row is empty.
- After a warp to another map, SPEC-0013's debug list shows only the always-preload set loaded, the hit cues included.
- The animation import report (with `spore_move.wav` listed) and the catalog import report are saved with the evidence.
- FR-6: 0 B per frame under both loads, with the time recorded.
- FR-7 tests pass.

## 6. Assumptions and constraints

- SPEC-0007, SPEC-0008, SPEC-0009 and SPEC-0011 are Implemented and their spec files stay as they are; this spec adds behaviour to their importers, animation player and combat. Where it contradicts a non-goal of theirs (SPEC-0009 "Sound events of animations", SPEC-0011 "sounds"), this spec wins for the sounds it names.
- ACT event names are relative to the sound root with no sub-folder (act-reference §7: 1,849 distinct names, 1,845 present; `spore_move.wav` missing; `a` and `atk.txt` are typos). Names are resolved by SPEC-0013's catalog, which reports asked and missing names in its own report as well.
- The animation importer runs where SPEC-0013's catalog lookup works at editor import time (SPEC-0013 FR-3); animations must be re-imported once after the wavs and cues exist.
- Homunculi and mercenaries attack with no weapon look; they use the non-player row. Which unit's hurt or die sound plays is the unit's own ACT (FR-2); the hit sound is the attacker's (FR-5).
- Priority of each sound (own character raised, SPEC-0013 FR-6), same-frame dedupe and maximum copies are SPEC-0013's; two units of one look swinging in the same frame are heard as one.
- Dev tools: none are added. SPEC-0013's debug list, `/sound` and drop counters, SPEC-0009's Entity Sandbox and SPEC-0011's combat HUD are enough to check this spec. Any later dev hook would be editor and development builds only, behind `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- `PACKETVER` 20220406 (Hercules): no new packet; blows, damage types and hands come from SPEC-0011's packets.

## 7. Open questions

| # | Question | Blocks |
|---|---|---|
| OQ-1 | Which parts' frame events play and are preloaded: the body only, or every drawn part (head, weapon, shield, headgears, garment) whose ACT names a wav? Weapon ACTs can name events (BACKLOG: the assassin's 76 weapon sprites have none, others may). Suggested: every drawn part, with SPEC-0013's same-frame dedupe merging a cue named by both body and weapon. | FR-2, FR-3 |
| OQ-2 | For a multi-hit blow and a dual-wield blow (second-hand number): one hit cue per blow at the hit moment, or one per damage number as each shows? And which weapon type gives the second hand's cue (left weapon's own type, or the combined type 25 to 30, which the client's table may not list)? Suggested: one cue per number as it shows; the first hand's numbers use the right weapon's type, the second hand's number the left weapon's own type. | FR-5 |

## 8. Revisions
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
