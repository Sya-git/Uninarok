# SPEC-0016: Music

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-11-30 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0002](../0002-ro-import-foundation/spec.md) (importer family and its menus, working game data, name decoding), [SPEC-0010](../0010-world-session/spec.md) (map enter FR-1 with the map's name, map change FR-15, disconnect, dev command line), [SPEC-0013](../0013-audio/spec.md) (only the master volume and the volume categories of its sound settings, FR-5 and FR-12, which the "music" category joins; nothing else: no sound cue, catalog, preload, voice or spatial rule) |
| **Plan** | plan.md (not written) |
| **Tasks** | tasks.md (not written) |

## 1. Why

The client has no background music. Each map of the original client has a background track, chosen by the client's map→music table. SPEC-0006 decided (D12) not to read that table because no music was available. The owner has now placed the 196 background tracks in the project by hand, so they can be heard. Music is long and stereo, plays one track at a time and crosses map changes, so it needs its own import rules and its own channel instead of the short, mono, pooled sounds of SPEC-0013.

## 2. Goals

1. The background tracks the owner placed imported with rules for music, each held as a track reference loaded on demand, and the client's map→music table read from the working data into a table that resolves names to those references.
2. One music channel: the map's track plays on map enter, loops, crossfades on change, and survives a map change when the track is the same; a track no longer playing is unloaded.
3. Music heard at master × music volume, sharing SPEC-0013's master volume, and playable on the server's request.
4. Everything testable offline, with no audio hardware, and no garbage per frame.

## 3. Non-goals

- A sound options window, saving volumes between sessions, playlists, shuffle or random tracks.
- Which track the title or login screens play: no such screen spec exists; this spec gives the request to play a track with no map.
- Extracting music from a GRF: nothing is extracted; the tracks are the owner's files.
- Sound effects, sound cues, their catalog, preload, voices and spatial rules: SPEC-0013. This spec uses none of them and changes none; it only adds the "music" category beside SPEC-0013's. Music is not a sound cue.
- Map sound emitters (the map file's sound markers with their loops, intervals and ranges), ambient sounds and building sounds: they are not music and are out of scope. They belong to SPEC-0006's expansion with portals and map effects (BACKLOG).
- Map conversion: SPEC-0006 (its music wording is a follow-up there, §6).
- Map effects, water, weather, portals: not here.

## 4. Requirements

Priority: **M** = must, **S** = should. Durations and distances are defaults kept as data, changed without code.

| ID | Pri | Requirement | Acceptance (observable) |
|---|---|---|---|
| FR-1 | M | Music import: every track the owner placed in the project's background music folder (numeric names such as `01.mp3`, `100.mp3`, `997.mp3`; 196 today) is imported by music rules kept as data in one place: compressed, streamed while it plays (not loaded whole into memory), not preloaded, stereo kept, sample rate never raised, seamless loop. Each track is a data asset holding a lazy Addressables reference to its clip, in a music group of its own: nothing loads at startup, a track loads only when it is asked to play (FR-4) and is unloaded when it stops (FR-4, FR-5). Nothing plays a track by file name; names exist only at the borders (FR-3). A report gives the count, the total size and the list of tracks the map→music table (FR-2) names but the folder lacks, once each; an unreadable file is reported and the rest completes. | The report lists 196 tracks with their size and the missing names; a sample track's imported settings match the rules; changing a rule in the data and re-importing changes the settings of every track; a corrupted file is listed once; at startup, before any track is asked for, the memory profiler shows no music clip loaded. |
| FR-2 | M | Map→music table: the client's `mp3nametable.txt` (data root of the working data) is read offline into a table asset the client ships with; it maps a map name (`prt_fild08.rsw`) to the track asset of FR-1 named by the line (`bgm\\12.mp3`), the client's names kept beside the reference for reports and lookup. A line whose track is absent from the folder keeps its name, has no reference, and is in FR-1's missing list. Lines starting with `//` are comments; the Korean comments are decoded as SPEC-0002 decodes names; a malformed line is reported, not fatal; a map listed twice keeps the last line and is reported. This reverses SPEC-0006 D12 (music table not read). | The report gives the number of maps read (the file has 1,246 lines naming a track today, commented ones included); `prt_fild08` gives `12.mp3`, `prontera` gives `210.mp3`, `izlude` gives `26.mp3`; commented lines (`//prontera.rsw#bgm\\215.mp3#`) are ignored; editing the table and re-reading changes the result with no code change. |
| FR-3 | M | Track lookup, the only border where names exist: a map name, the table's name (`bgm\\12.mp3`), a file name (`12.mp3`), a number (`12`) or the server packet's name (FR-8) resolves through the table asset to a track reference, case-insensitive, either slash; everything after the lookup (play, crossfade, same-track check) works on the reference. A lookup allocates nothing. An unknown map or a missing track gives silence and one warning per name per session. | `bgm\\12.mp3`, `BGM/12.MP3`, `12.mp3` and `12` resolve to the same track; a map absent from the table, asked 50 times, gives one warning and silence; a track named by the table but absent from the folder gives one warning and silence. |
| FR-4 | M | Music channel: one logical music channel, separate from SPEC-0013's sound voices (music never takes or loses a voice to a sound effect, and sound effects never to music; music is not a SPEC-0013 sound cue). On map enter (SPEC-0010 FR-1 and FR-15) the map's track is requested during map loading, then plays and loops. When the track changes, the old one fades out while the new one fades in (crossfade, default 1.5 s); the old track is unloaded once its fade ends, so at most two tracks are loaded, and only during a crossfade. If the next map has the same track, it continues without restart and is not reloaded (option, default on; off restarts it). Starting a track, including its load, never stalls the frame. | Offline, with a simulated clock: entering prt_fild08 starts `12.mp3` looped; a change to a map with another track gives both tracks for 1.5 s, the old falling to 0 and the new rising to full, and after the fade only the new track is loaded; prontera to a map with `210.mp3` too keeps the track position and loads nothing; with the option off the track restarts; the first play of a track shows no main-thread stall over 1 ms in the profiler. |
| FR-5 | M | Leaving: on disconnect or a return to the start screen the music fades out (default 1 s), stops and its track is unloaded; a map with no track (FR-3) fades the current one out and unloads it. Music can also be asked for by name or number with no map (for the start screens); that request uses the same crossfade. | Offline: disconnect fades to silence in 1 s and leaves no music voice and no track loaded; a request for `01` with no map loaded plays it looped; entering a map then crossfades to the map's track. |
| FR-6 | M | Volume: music is heard at master × music, with the master volume shared with SPEC-0013 and "music" a volume category added to SPEC-0013's sound settings (FR-12) beside effects, units and UI, its default volume kept there as data; changing either value changes the playing track at once, and 0 silences it while it keeps its position. | Offline: master 0.5 × music 0.5 gives 0.25; music 0 silences music only; effects 0 leaves music at full. |
| FR-7 | S | Focus loss: an option (default off) pauses the music while the client window is not focused and resumes it at the same point on return. | With the option on, losing focus pauses and refocusing resumes at the same position (±0.1 s); with it off, music plays on. |
| FR-8 | S | Server music packet: the server's request to play a background track (`ZC_PLAY_NPC_BGM`, `0x07FE` at `PACKETVER` 20220406: a track name only) has its name resolved by FR-3 to a track reference and plays that track through FR-4's crossfade, looped, in place of the map's track until the next map change. An unknown name follows FR-3. | The `playbgm` script command on the local Hercules with `12` plays `12.mp3` with a crossfade; after a warp the new map's track plays; an unknown name gives one warning and the current track continues. |
| FR-9 | S | Dev tools, compiled only in editor and development builds and absent from release builds: `/music <name or number>` resolves the name by FR-3 and plays the track (FR-4 crossfade), `/music stop` fades it out, `/volume music <0..1>` sets the music volume (beside SPEC-0013's `/volume`), in the dev command line (SPEC-0010), listed in the shared `docs/devtools-commands.md` (section 1.5), which this spec's code keeps up to date; a debug line shows the current track, the incoming one during a crossfade with its progress, its position, the music volume and the number of tracks loaded. | `/music 26` crossfades to `26.mp3` and the debug line shows both tracks during the fade; `/music stop` leaves silence; `/volume music 0` silences music only; a release build has no such command, line or code. |
| FR-10 | M | Cost: with a crossfade in progress, music allocates nothing per frame; its frame time is measured and reported (guide 0.1 ms on the owner's PC), not a pass/fail target. | A profiler capture during a crossfade shows 0 B GC allocation per frame from music; the time is recorded with the evidence. |
| FR-11 | M | Offline testing: table reading, track lookup from each name form to a reference, the crossfade and same-track rules with track load and unload, leaving, the volume product and the packet handling are tested with no server, no scene and no audio hardware; music runs with no audio device and logs no error. | The tests run in the editor test runner and cover FR-2 to FR-6 and FR-8; a run with audio disabled passes with no error logged. |

## 5. Success criteria

- From Bootstrap, on a local Hercules: entering prontera plays its track; walking into the south warp crossfades to `12.mp3` on prt_fild08; returning to prontera crossfades back. The owner confirms by ear; no comparison with the original client.
- The music import report and the table report (missing tracks, malformed lines, duplicates) are saved with the evidence.
- FR-10: 0 B per frame under its load.
- The FR-11 tests pass with audio disabled.

## 6. Assumptions and constraints

- The tracks are the owner's files in the project, not working data from a GRF; FR-1 imports what is there. The table file is in the working data today (`data/mp3nametable.txt`, 1,246 lines naming a track counting commented ones, its header comment writes `mp3NameTable.txt`); it is shipped as an imported table because the working data is not part of a build.
- Music rules differ from SPEC-0013's on purpose (stereo, streamed); SPEC-0013's rules stay as they are for sound effects. Music is not a sound cue: it has no cue settings, no per-cue cap, no place in SPEC-0013's preload set and no SPEC-0013 voice. It shares with SPEC-0013 only the rule that names live at the data borders and playing works on asset references, and the master × category volume.
- Music tracks are loaded lazily through Addressables, in their own group, and unloaded on map change once the crossfade ends; the plan decides the group layout and how a track asset relates to the imported clip.
- SPEC-0013 is a dependency only for the volume: the master volume must be one value for sound effects and music, and SPEC-0013's sound settings already hold the master volume and the categories as data that other specs may extend (its FR-5, FR-12). The "music" category is new and owned by this spec; it joins the master × category product without changing the other categories. Music uses no other part of SPEC-0013, and SPEC-0013 already excludes the background music folder from its import (its FR-1).
- The map's name and the map-enter, map-change and disconnect events come from SPEC-0010; music needs nothing from the map scene itself.
- `PACKETVER` 20220406 (Hercules): `ZC_PLAY_NPC_BGM` is `0x07FE`, 26 bytes, a 24-byte name and no play type (the type of loop, once or stop comes only with `0x0B8C` from 20220504); the plan checks it against `packets_struct.h`, `clif.cpp` and a capture, with its packet doc in the same change, and finds which name form the server sends (`12` or a file name).
- Follow-up, not done here: SPEC-0006's §6 line on background music and its plan's D12 say the table is not read; the owner revises their wording when this spec is approved.
- Dev-only code is stripped from release builds (project rule).

## 7. Open questions

None open.

## 8. Revisions
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
