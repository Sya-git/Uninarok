# Caminhos de textura e de sprite no código do rustnarok-client

Arquivo gerado (SPEC-0014 FR-12); não edite à mão. Comando: `Tools/Ragnarok/Skills/Update Rustnarok Path Inventory`.

- Origem: rustnarok-client (MIT / Apache-2.0), `src/fx`
- Commit: `5f860af3aefe967f399dd81116e9a483d99cefef`
- Caminhos: 402 (texturas: 355, sprites: 47)
- Presentes nos dados de trabalho: 341
- Padrões montados em tempo de execução: 19

## Caminhos fixos

| Caminho | Presente | Origem |
|---|---|---|
| `sprite/shadow` | sim | prims/sight.rs |
| `sprite/몬스터/ancient_tree` | sim | prims/cells.rs |
| `sprite/몬스터/breeze` | sim | prims/cells.rs |
| `sprite/몬스터/garm` | sim | prims/crowds.rs |
| `sprite/몬스터/geographer` | sim | prims/crowds.rs |
| `sprite/몬스터/ifrit` | sim | prims/cells.rs |
| `sprite/몬스터/imp` | sim | prims/cells.rs |
| `sprite/몬스터/ktullanux` | sim | prims/crowds.rs |
| `sprite/몬스터/mineral` | sim | prims/crowds.rs |
| `sprite/몬스터/miyabi_ningyo` | sim | prims/crowds.rs |
| `sprite/몬스터/skel_archer_arrow` | sim | arrows.rs |
| `sprite/몬스터/stapo` | sim | effects.rs |
| `sprite/몬스터/succubus` | sim | prims/crowds.rs |
| `sprite/몬스터/svg_spirit` | sim | world_fx/summoner.rs |
| `sprite/몬스터/violy` | sim | prims/crowds.rs |
| `sprite/몬스터/워그` | sim | prims/crowds.rs |
| `sprite/이팩트/fireball` | sim | prims/balls.rs |
| `sprite/이팩트/fvoice` | sim | prims/monk.rs |
| `sprite/이팩트/m_ef03` | sim | prims/cells.rs, world_fx/ninja.rs |
| `sprite/이팩트/m_ef05` | sim | prims/cells.rs |
| `sprite/이팩트/particle1` | sim | effects.rs, prims.rs, prims/first.rs, prims/map_looks.rs |
| `sprite/이팩트/particle2` | sim | prims/first.rs |
| `sprite/이팩트/particle3` | sim | prims/first.rs, world_fx/jobs3.rs |
| `sprite/이팩트/particle4` | sim | prims/bolts.rs |
| `sprite/이팩트/particle5` | sim | prims.rs |
| `sprite/이팩트/particle6` | sim | effects.rs |
| `sprite/이팩트/particle7` | sim | prims/first.rs |
| `sprite/이팩트/sakura01` | sim | prims/petals.rs, world_fx/ninja.rs |
| `sprite/이팩트/sight` | sim | prims/sight.rs |
| `sprite/이팩트/waterball` | sim | prims/waterball.rs |
| `sprite/이팩트/wink` | sim | prims/monk.rs |
| `sprite/이팩트/거스트` | sim | effects.rs |
| `sprite/이팩트/굴뚝연기` | sim | prims/map_looks.rs |
| `sprite/이팩트/남_로켓트펀치` | sim | prims/balls.rs |
| `sprite/이팩트/블래스트` | sim | effects.rs |
| `sprite/이팩트/성수뜨기` | sim | prims/first.rs |
| `sprite/이팩트/아쿠아플레이` | sim | effects.rs |
| `sprite/이팩트/업히벌` | sim | effects.rs |
| `sprite/이팩트/와일드스톰` | sim | effects.rs |
| `sprite/이팩트/창` | sim | prims/balls.rs |
| `sprite/이팩트/축복` | sim | effects.rs |
| `sprite/이팩트/칠리에어` | sim | effects.rs |
| `sprite/이팩트/침투경_` | sim | prims/monk.rs |
| `sprite/이팩트/커즈드소일` | sim | effects.rs |
| `sprite/이팩트/쿨러` | sim | effects.rs |
| `sprite/이팩트/페트롤로지` | sim | effects.rs |
| `sprite/이팩트/헌드레드스피어` | sim | prims/monk.rs |
| `texture/effect/1-1.tga` | sim | evils_paw.rs |
| `texture/effect/1-10.tga` | sim | evils_paw.rs |
| `texture/effect/1-2.tga` | sim | evils_paw.rs |
| `texture/effect/1-3.tga` | sim | evils_paw.rs |
| `texture/effect/1-4.tga` | sim | evils_paw.rs |
| `texture/effect/1-5.tga` | sim | evils_paw.rs |
| `texture/effect/1-6.tga` | sim | evils_paw.rs |
| `texture/effect/1-7.tga` | sim | evils_paw.rs |
| `texture/effect/1-8.tga` | sim | evils_paw.rs |
| `texture/effect/1-9.tga` | sim | evils_paw.rs |
| `texture/effect/2-1.tga` | sim | evils_paw.rs |
| `texture/effect/2-10.tga` | sim | evils_paw.rs |
| `texture/effect/2-2.tga` | sim | evils_paw.rs |
| `texture/effect/2-3.tga` | sim | evils_paw.rs |
| `texture/effect/2-4.tga` | sim | evils_paw.rs |
| `texture/effect/2-5.tga` | sim | evils_paw.rs |
| `texture/effect/2-6.tga` | sim | evils_paw.rs |
| `texture/effect/2-7.tga` | sim | evils_paw.rs |
| `texture/effect/2-8.tga` | sim | evils_paw.rs |
| `texture/effect/2-9.tga` | sim | evils_paw.rs |
| `texture/effect/270바람.tga` | sim | prims/huujin.rs, prims/soul.rs |
| `texture/effect/a01.bmp` | sim | prims/guard.rs |
| `texture/effect/aaa copy.bmp` | sim | prims/sage.rs |
| `texture/effect/ac_center2.tga` | sim | prims/blitz.rs, prims/first.rs, prims/songs.rs |
| `texture/effect/alpha_center.tga` | sim | prims/burst.rs, prims/chi.rs, prims/knight.rs, prims/sniper.rs, prims/transcend.rs |
| `texture/effect/alpha_down.tga` | sim | effects.rs, prims/burst.rs, prims/first.rs, prims/ground.rs, world_fx/heal.rs |
| `texture/effect/bbbb.bmp` | sim | prims/ground.rs |
| `texture/effect/blast_mine##clock.bmp` | sim | prims/first.rs |
| `texture/effect/blue_ivy.bmp` | sim | prims/tanji.rs |
| `texture/effect/cherry_circle.bmp` | sim | world_fx/jobs3.rs |
| `texture/effect/cir0002.bmp` | sim | prims/holes.rs |
| `texture/effect/cir0002.tga` | sim | aura.rs |
| `texture/effect/cloud1.tga` | sim | sky.rs |
| `texture/effect/cloud11.tga` | sim | magic_floor.rs, prims/ground.rs, prims/portal.rs, prims/sniper.rs, prims/transcend.rs, world_fx/ninja.rs, world_fx/star.rs |
| `texture/effect/cloud2.tga` | sim | sky.rs |
| `texture/effect/cloud4.tga` | sim | sky.rs |
| `texture/effect/coin_a.bmp` | sim | prims/shards.rs, prims/throw.rs |
| `texture/effect/cross_old.bmp` | sim | prims/knight.rs, prims/transcend.rs |
| `texture/effect/dex_agi_up.bmp` | sim | prims/first.rs |
| `texture/effect/dust01.bmp` | sim | prims/holes.rs |
| `texture/effect/dust02.bmp` | sim | prims/holes.rs |
| `texture/effect/dust03.bmp` | sim | prims/holes.rs |
| `texture/effect/dust04.bmp` | sim | prims/holes.rs |
| `texture/effect/dust05.bmp` | sim | prims/holes.rs |
| `texture/effect/dust06.bmp` | sim | prims/holes.rs |
| `texture/effect/dust07.bmp` | sim | prims/holes.rs |
| `texture/effect/dust08.bmp` | sim | prims/holes.rs |
| `texture/effect/dust09.bmp` | sim | prims/holes.rs |
| `texture/effect/e9_snow02.tga` | sim | prims/sparkle.rs |
| `texture/effect/e9_snow03.tga` | sim | prims/snow.rs, prims/sparkle.rs |
| `texture/effect/elec1.tga` | sim | prims/mechanic.rs |
| `texture/effect/emp shock.tga` | sim | aura.rs, prims/tanji.rs |
| `texture/effect/endure.tga` | sim | prims/first.rs |
| `texture/effect/explosive_1_128.bmp` | sim | prims/brawl.rs, prims/knight.rs |
| `texture/effect/fashasha.tga` | sim | prims/first.rs |
| `texture/effect/fire_ivy.bmp` | sim | prims/dancer.rs, prims/sphere.rs |
| `texture/effect/fireorb.bmp` | sim | prims/throw.rs, world_fx/ninja.rs |
| `texture/effect/fog1.tga` | sim | world_fx/ninja.rs |
| `texture/effect/foot_l2.tga` | sim | prims/kicks.rs |
| `texture/effect/foot_l_b.tga` | sim | prims/kicks.rs |
| `texture/effect/foot_r2.tga` | sim | prims/kicks.rs |
| `texture/effect/foot_r_b.tga` | sim | prims/kicks.rs |
| `texture/effect/footprint0.png` | sim | world_fx/footprints.rs |
| `texture/effect/footprint1.png` | sim | world_fx/footprints.rs |
| `texture/effect/freeze_a.bmp` | sim | effects.rs, prims/linker.rs, prims/mist.rs, prims/waves.rs |
| `texture/effect/freezing_circle.bmp` | sim | aura.rs |
| `texture/effect/freezing_stick.bmp` | sim | prims/painter.rs |
| `texture/effect/glow01.bmp` | sim | prims/map_looks.rs |
| `texture/effect/glow02.bmp` | sim | prims/map_looks.rs |
| `texture/effect/glow11.bmp` | sim | prims/map_looks.rs |
| `texture/effect/glow12b .bmp` | sim | prims/map_looks.rs |
| `texture/effect/guardk.tga` | sim | prims/guard.rs |
| `texture/effect/guardk2.tga` | sim | prims/guard.rs |
| `texture/effect/hero_001.tga` | sim | magic_floor.rs |
| `texture/effect/hero_002.tga` | sim | magic_floor.rs |
| `texture/effect/hero_003.tga` | sim | magic_floor.rs |
| `texture/effect/hero_005.tga` | sim | world_fx/chains.rs |
| `texture/effect/hero_011.tga` | sim | magic_floor.rs, world_fx/jobs3.rs |
| `texture/effect/hero_021.tga` | sim | magic_floor.rs |
| `texture/effect/hero_031.tga` | sim | magic_floor.rs |
| `texture/effect/ice.tga` | sim | prims.rs |
| `texture/effect/icearrow.tga` | sim | prims/bolts.rs |
| `texture/effect/lens1.tga` | sim | prims/brawl.rs, prims/monk.rs |
| `texture/effect/lens2.tga` | sim | prims/brawl.rs, prims/monk.rs |
| `texture/effect/lg_kings_grace.tga` | sim | prims/emblems.rs |
| `texture/effect/lightningorb.bmp` | sim | prims/throw.rs, world_fx/ninja.rs |
| `texture/effect/line3.tga` | sim | prims/brawl.rs |
| `texture/effect/line3y.tga` | sim | prims/brawl.rs |
| `texture/effect/magic_blue.tga` | sim | prims/kicks.rs |
| `texture/effect/magic_green.tga` | sim | prims/blitz.rs, prims/sage.rs |
| `texture/effect/magic_red.tga` | sim | prims/walls.rs |
| `texture/effect/makibishi.bmp` | sim | world_fx/ninja.rs |
| `texture/effect/melody_a.bmp` | sim | prims/crowds.rs, prims/guard.rs, prims/notes.rs |
| `texture/effect/melody_b.bmp` | sim | prims/guard.rs, prims/notes.rs |
| `texture/effect/mineffect/new_crossimpact/new_crossimpact_line/line_pitch.tga` | sim | prims/brawl.rs |
| `texture/effect/mineffect/new_crossimpact/new_crossimpact_line/line_red.tga` | sim | prims/brawl.rs |
| `texture/effect/mineffect/new_gateofhell/line_hell.tga` | sim | prims/brawl.rs |
| `texture/effect/mineffect/new_maelstrom/new_maelstrom/mae_flare_00.bmp` | sim | prims/holes.rs |
| `texture/effect/mineffect/new_maelstrom/new_maelstrom/mae_ring_00.tga` | sim | prims/holes.rs |
| `texture/effect/mineffect/new_maelstrom/new_maelstrom/mae_ring_01.tga` | sim | prims/holes.rs |
| `texture/effect/mineffect/new_metalicsound/new_metalicsound_icon/met_particle_1.tga` | sim | prims/notes.rs |
| `texture/effect/mineffect/new_metalicsound/new_metalicsound_icon/met_particle_2.tga` | sim | prims/notes.rs |
| `texture/effect/mineffect/new_metalicsound/new_metalicsound_icon/met_particle_3.tga` | sim | prims/notes.rs |
| `texture/effect/mineffect/new_metalicsound/new_metalicsound_line/met_damege_line_1.tga` | sim | prims/spears.rs |
| `texture/effect/mineffect/new_reverberation/melody_a.bmp` | sim | prims/crowds.rs |
| `texture/effect/mineffect/new_reverberation/rev_note_01.tga` | sim | prims/notes.rs |
| `texture/effect/mineffect/new_reverberation/rev_note_02.tga` | sim | prims/notes.rs |
| `texture/effect/new_crossimpact/new_crossimpact_line/line_pitch.tga` | sim | prims/brawl.rs |
| `texture/effect/new_crossimpact/new_crossimpact_line/line_red.tga` | sim | prims/brawl.rs |
| `texture/effect/new_gateofhell/line_hell.tga` | sim | prims/brawl.rs |
| `texture/effect/new_maelstrom/new_maelstrom/mae_flare_00.bmp` | sim | prims/holes.rs |
| `texture/effect/new_maelstrom/new_maelstrom/mae_ring_00.tga` | sim | prims/holes.rs |
| `texture/effect/new_maelstrom/new_maelstrom/mae_ring_01.tga` | sim | prims/holes.rs |
| `texture/effect/new_metalicsound/new_metalicsound_icon/met_particle_1.tga` | sim | prims/notes.rs |
| `texture/effect/new_metalicsound/new_metalicsound_icon/met_particle_2.tga` | sim | prims/notes.rs |
| `texture/effect/new_metalicsound/new_metalicsound_icon/met_particle_3.tga` | sim | prims/notes.rs |
| `texture/effect/new_metalicsound/new_metalicsound_line/met_damege_line_1.tga` | sim | prims/spears.rs |
| `texture/effect/new_reverberation/melody_a.bmp` | sim | prims/crowds.rs |
| `texture/effect/new_reverberation/rev_note_01.tga` | sim | prims/notes.rs |
| `texture/effect/new_reverberation/rev_note_02.tga` | sim | prims/notes.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_01.tga` | sim | prims/songs.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_02.tga` | sim | prims/songs.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_03.tga` | sim | prims/songs.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_04.tga` | sim | prims/songs.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_05.tga` | sim | prims/songs.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_06.tga` | sim | prims/songs.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_07.tga` | sim | prims/songs.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_08.tga` | sim | prims/songs.rs |
| `texture/effect/new_severerainstorm/new_severerainstorm_cylinder/music_09.tga` | sim | prims/songs.rs |
| `texture/effect/new_sonicwave/new_sonicwave/son_wave_00.tga` | sim | prims/waves.rs |
| `texture/effect/new_sonicwave/new_sonicwave/son_wave_01.tga` | sim | prims/waves.rs |
| `texture/effect/nipelheim/nipelheim_cast/nip_cast.tga` | sim | world_fx/area4.rs |
| `texture/effect/peong1.tga` | sim | prims/petals.rs |
| `texture/effect/peong2.tga` | sim | prims/petals.rs |
| `texture/effect/peong3.tga` | sim | prims/petals.rs |
| `texture/effect/pikapika2.bmp` | sim | aura.rs, prims/first.rs |
| `texture/effect/plazma_a.bmp` | sim | emitters.rs |
| `texture/effect/plazma_b.bmp` | sim | emitters.rs |
| `texture/effect/plazma_c.bmp` | sim | emitters.rs |
| `texture/effect/pok1.tga` | sim | effects.rs, prims/first.rs, prims/sparkle.rs, weather.rs, world_fx/heal.rs |
| `texture/effect/pok3.tga` | sim | prims/first.rs, prims/sparkle.rs, world_fx/heal.rs |
| `texture/effect/priest_spell.bmp` | sim | prims/crowds.rs |
| `texture/effect/purpleslash.tga` | sim | prims/knight.rs |
| `texture/effect/ra_unlimit.tga` | sim | world_fx/chains.rs |
| `texture/effect/ring_black.tga` | sim | prims/cells.rs, prims/walls.rs |
| `texture/effect/ring_blue.tga` | sim | aura.rs, effects.rs, prims/bolts.rs, prims/cells.rs, prims/chi.rs, prims/first.rs, prims/sage.rs, prims/soul.rs, prims/walls.rs, world_fx/heal.rs, world_fx/jobs3.rs |
| `texture/effect/ring_brown.tga` | sim | prims/cells.rs, prims/walls.rs |
| `texture/effect/ring_jadu.tga` | sim | prims/cells.rs |
| `texture/effect/ring_liner.tga` | sim | prims/burst.rs |
| `texture/effect/ring_purple.tga` | sim | prims/cells.rs, prims/walls.rs |
| `texture/effect/ring_red.tga` | sim | prims/cells.rs, prims/ground.rs, prims/portal.rs, prims/sage.rs, prims/sphere.rs, prims/vortex.rs, prims/walls.rs |
| `texture/effect/ring_white.tga` | sim | prims/cells.rs, prims/guard.rs, prims/sage.rs, prims/walls.rs, world_fx/heal.rs |
| `texture/effect/ring_yellow.tga` | sim | effects.rs, prims/bolts.rs, prims/cells.rs, prims/first.rs, prims/sight.rs |
| `texture/effect/rl_richs_coin_b/light.bmp` | sim | world_fx/jobs3.rs |
| `texture/effect/rl_richs_coin_b/rcoin1.bmp` | sim | world_fx/jobs3.rs |
| `texture/effect/rl_richs_coin_b/rcoin2.bmp` | sim | world_fx/jobs3.rs |
| `texture/effect/rl_richs_coin_b/rcoin3.bmp` | sim | world_fx/jobs3.rs |
| `texture/effect/rl_richs_coin_b/rcoin4.bmp` | sim | world_fx/jobs3.rs |
| `texture/effect/rl_richs_coin_b/rcoin5.bmp` | sim | world_fx/jobs3.rs |
| `texture/effect/shield.bmp` | sim | prims/guard.rs |
| `texture/effect/shield_boomerang.bmp` | sim | prims/boomerang.rs, prims/spray.rs |
| `texture/effect/shockwave_a.bmp` | sim | emitters.rs |
| `texture/effect/shockwave_b.bmp` | sim | emitters.rs |
| `texture/effect/shockwave_c.bmp` | sim | emitters.rs, prims/star.rs |
| `texture/effect/shockwave_d.bmp` | sim | emitters.rs |
| `texture/effect/shockwave_e.bmp` | sim | emitters.rs |
| `texture/effect/slash01.tga` | sim | prims/mechanic.rs |
| `texture/effect/slow.bmp` | sim | prims/first.rs |
| `texture/effect/smoke.tga` | sim | prims.rs |
| `texture/effect/smoke2.bmp` | sim | world_fx/summoner.rs |
| `texture/effect/soul_collect/soul_collect.bmp` | sim | world_fx/star.rs |
| `texture/effect/soul_i.tga` | sim | prims/soul.rs |
| `texture/effect/soul_k.tga` | sim | prims/soul.rs |
| `texture/effect/soul_l.tga` | sim | prims/soul.rs |
| `texture/effect/soul_n.tga` | sim | prims/soul.rs |
| `texture/effect/soul_o.tga` | sim | prims/soul.rs |
| `texture/effect/soul_s.tga` | sim | prims/soul.rs |
| `texture/effect/soul_u.tga` | sim | prims/soul.rs |
| `texture/effect/soul_unity/soul_unity.bmp` | sim | world_fx/star.rs |
| `texture/effect/spiderweb.tga` | sim | prims/dancer.rs |
| `texture/effect/squarerange.tga` | sim | world_fx/ninja.rs |
| `texture/effect/star_emperor/boom.tga` | sim | world_fx/star.rs |
| `texture/effect/star_emperor/ring_white.tga` | sim | world_fx/star.rs |
| `texture/effect/state_effect/frostbite/frostbite_screen/frostbite_screen.tga` | sim | world_fx/status4.rs |
| `texture/effect/status_effect/c_rate_up.bmp` | sim | prims/first.rs |
| `texture/effect/status_effect/p_atk_s_matk_up.bmp` | sim | prims/first.rs |
| `texture/effect/status_effect/p_atk_up.bmp` | sim | prims/first.rs |
| `texture/effect/status_effect/res_up.bmp` | sim | prims/first.rs |
| `texture/effect/status_effect/s_matk_up.bmp` | sim | prims/first.rs |
| `texture/effect/stone.bmp` | sim | prims/stone.rs |
| `texture/effect/stone_part.bmp` | sim | prims/elemental.rs |
| `texture/effect/stoneorb.bmp` | sim | prims/throw.rs, world_fx/ninja.rs |
| `texture/effect/storm2.tga` | sim | prims/brawl.rs, world_fx/star.rs |
| `texture/effect/sun_stance/lunar_stance.tga` | sim | world_fx/star.rs |
| `texture/effect/sun_stance/star_stance.tga` | sim | world_fx/star.rs |
| `texture/effect/sun_stance/sun_stance.tga` | sim | world_fx/star.rs |
| `texture/effect/super1.bmp` | sim | effects.rs |
| `texture/effect/super2.bmp` | sim | effects.rs |
| `texture/effect/super3.bmp` | sim | effects.rs |
| `texture/effect/super4.bmp` | sim | effects.rs |
| `texture/effect/super5.bmp` | sim | effects.rs |
| `texture/effect/sword.bmp` | sim | prims/guard.rs |
| `texture/effect/target3.bmp` | sim | prims/circle.rs |
| `texture/effect/the_one_fighter_rises/the_one_fighter_rises/the_ring_00.tga` | sim | prims/walls.rs |
| `texture/effect/thunder_ball_0001.bmp` | sim | prims/snow.rs |
| `texture/effect/thunder_ball_0002.bmp` | sim | prims/linker.rs, prims/snow.rs |
| `texture/effect/thunder_ball_0003.bmp` | sim | prims/linker.rs, prims/snow.rs |
| `texture/effect/thunder_ball_0004.bmp` | sim | prims/snow.rs |
| `texture/effect/thunder_ball_0005.bmp` | sim | prims/snow.rs |
| `texture/effect/thunder_ball_0006.bmp` | sim | prims/snow.rs |
| `texture/effect/thunder_ball_a.bmp` | sim | prims/balls.rs |
| `texture/effect/thunder_ball_b.bmp` | sim | prims/balls.rs |
| `texture/effect/thunder_ball_c.bmp` | sim | prims/balls.rs |
| `texture/effect/thunder_ball_d.bmp` | sim | prims/balls.rs, world_fx/star.rs |
| `texture/effect/thunder_ball_e.bmp` | sim | prims/balls.rs, world_fx/star.rs |
| `texture/effect/thunder_ball_f.bmp` | sim | prims/balls.rs, world_fx/star.rs |
| `texture/effect/thunder_center.bmp` | sim | prims/balls.rs, prims/first.rs, world_fx/ninja.rs, world_fx/star.rs |
| `texture/effect/thunder_plazma_blast_a.bmp` | sim | world_fx/star.rs |
| `texture/effect/thunder_plazma_blast_b.bmp` | sim | world_fx/star.rs |
| `texture/effect/torch_red01.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red02.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red03.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red04.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red05.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red06.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red07.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red08.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red09.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red10.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red11.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red12.bmp` | sim | prims/holes.rs |
| `texture/effect/torch_red13.bmp` | sim | prims/holes.rs |
| `texture/effect/tv-1.bmp` | sim | prims/vortex.rs |
| `texture/effect/tv-2.bmp` | sim | prims/vortex.rs |
| `texture/effect/tv-3.bmp` | sim | prims/vortex.rs |
| `texture/effect/tv-4.bmp` | sim | prims/vortex.rs |
| `texture/effect/tv-5.bmp` | sim | prims/vortex.rs |
| `texture/effect/tv-6.bmp` | sim | prims/vortex.rs |
| `texture/effect/tv-7.bmp` | sim | prims/vortex.rs |
| `texture/effect/tv-8.bmp` | sim | prims/vortex.rs |
| `texture/effect/twirl.bmp` | sim | prims/holes.rs |
| `texture/effect/w_bubble01.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble02.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble03.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble04.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble05.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble06.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble07.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble08.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble09.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble10.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble11.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble12.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble13.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble14.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble15.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble16.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble17.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble18.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble19.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble20.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble21.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble22.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble23.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble24.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble25.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble26.tga` | sim | prims/songs.rs |
| `texture/effect/w_bubble27.tga` | sim | prims/songs.rs |
| `texture/effect/waterorb.bmp` | sim | prims/throw.rs, world_fx/ninja.rs |
| `texture/effect/white01.bmp` | sim | prims/shards.rs |
| `texture/effect/white02.bmp` | sim | prims/brawl.rs, prims/sheet.rs, world_fx/star.rs |
| `texture/effect/whitelight.tga` | sim | aura.rs, prims/map_looks.rs, prims/spray.rs |
| `texture/effect/구체15.bmp` | sim | prims/holes.rs |
| `texture/effect/대폭발.tga` | sim | prims/first.rs |
| `texture/effect/마법진1-3.bmp` | sim | prims/circle.rs |
| `texture/effect/베놈_상태.bmp` | sim | prims/circle.rs |
| `texture/effect/불화살1.tga` | sim | prims/bolts.rs |
| `texture/effect/불화살2.tga` | sim | prims/bolts.rs |
| `texture/effect/불화살3.tga` | sim | prims/bolts.rs |
| `texture/effect/불화살4.tga` | sim | prims/bolts.rs |
| `texture/effect/불화살5.tga` | sim | prims/bolts.rs |
| `texture/effect/불화살6.tga` | sim | prims/bolts.rs |
| `texture/effect/빙결_상태.bmp` | sim | prims/circle.rs |
| `texture/effect/성체강복.tga` | sim | prims/guard.rs |
| `texture/effect/썬더스톰파티클.tga` | sim | prims/mechanic.rs |
| `texture/effect/얼음결정체1.tga` | sim | prims/circle.rs |
| `texture/effect/토마.bmp` | sim | prims/boomerang.rs |
| `texture/effect/폭발2.tga` | sim | prims/napalm.rs |
| `texture/effect/폭발3.tga` | sim | prims/napalm.rs |
| `texture/effect/폭발4.tga` | sim | prims/napalm.rs |
| `texture/effect/폭발5.tga` | sim | prims/napalm.rs |
| `texture/effect/폭발6.tga` | sim | prims/napalm.rs |
| `texture/effect/폭발7.tga` | sim | prims/napalm.rs |
| `texture/effect/폭발8.tga` | sim | prims/napalm.rs |
| `texture/유저인터페이스/item/mg_coldbolt.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_fireball.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_firebolt.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_firewall.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_frostdiver.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_lightningbolt.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_napalmbeat.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_safetywall.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_sight.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_soulstrike.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_srecovery.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/mg_stonecurse.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_earthspike.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_fireivy.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_firepillar.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_frostnova.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_heavendrive.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_icewall.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_jupitel.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_meteor.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_quagmire.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_sightrasher.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_stormgust.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_vermilion.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/wz_waterball.bmp` | não | prims/vortex.rs |
| `texture/유저인터페이스/item/갈색반지.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/골드룩스.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/글레이브.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/금반지.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/금방울.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/꽃반지.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/낡은펜던트.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/눈구슬반지.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/더개리슨.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/더블샷건.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/더스크.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/돌.bmp` | não | prims/throw.rs |
| `texture/유저인터페이스/item/드래곤슬레이어.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/레드슬림포션.bmp` | não | prims/ground.rs |
| `texture/유저인터페이스/item/루드라의활.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/모닝스타.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/바스타드소드.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/배틀액스.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/버서크포션.bmp` | não | prims/throw.rs |
| `texture/유저인터페이스/item/베넘나이프.bmp` | não | prims/throw.rs |
| `texture/유저인터페이스/item/블레이드휩.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/빈병.bmp` | não | prims/throw.rs |
| `texture/유저인터페이스/item/빈포션병.bmp` | não | prims/throw.rs |
| `texture/유저인터페이스/item/상자.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/수리검.bmp` | não | prims/throw.rs |
| `texture/유저인터페이스/item/수제초콜렛.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/스패너.bmp` | não | prims/sparkle.rs |
| `texture/유저인터페이스/item/아트로스의흉기.bmp` | não | prims/guard.rs |
| `texture/유저인터페이스/item/알코올.bmp` | não | prims/songs.rs |
| `texture/유저인터페이스/item/염산병.bmp` | não | prims/songs.rs, prims/throw.rs |
| `texture/유저인터페이스/item/쿠나이_독.bmp` | não | prims/throw.rs, world_fx/ninja.rs |
| `texture/유저인터페이스/item/폭탄버섯포자.bmp` | não | prims/throw.rs |
| `texture/유저인터페이스/item/풍마_열화.bmp` | não | prims/throw.rs |
| `texture/유저인터페이스/item/하얀허브.bmp` | não | prims/songs.rs |
| `texture/유저인터페이스/item/화염병.bmp` | não | prims/songs.rs, prims/throw.rs |
| `texture/유저인터페이스/item/화이트슬림포션.bmp` | não | prims/songs.rs |

## Caminhos montados em tempo de execução

| Padrão | Origem |
|---|---|
| `W_bubble{piece:02}.tga` | aura.rs |
| `cloud{n}.tga` | sky.rs |
| `data\\sprite\\이팩트\\{name}` | effects.rs, world_fx/summoner.rs |
| `data\\sprite\\이팩트\\{name}.act` | weather.rs |
| `data\\sprite\\이팩트\\{name}.spr` | weather.rs |
| `data\\sprite\\이팩트\\{name}\\{name}` | world_fx/star.rs |
| `data\\sprite\\이팩트\\{}` | effects.rs |
| `data\\texture\\effect\\mineffect\\{}.tga` | effects.rs |
| `data\\texture\\effect\\{folder}{name}{extension}` | effects.rs |
| `data\\texture\\effect\\{name}` | aura.rs, prims/map_looks.rs, sky.rs |
| `data\\texture\\effect\\{picture}` | prims/map_looks.rs |
| `data\\texture\\effect\\{}.tga` | effects.rs |
| `data\\texture\\effect\\{}{:02}.bmp` | prims/map_looks.rs |
| `data\\texture\\{name}` | effects.rs |
| `data\\texture\\{}` | effects.rs |
| `fog{n}.tga` | sky.rs |
| `star0{n}.bmp` | sky.rs |
| `{name}{number:02}.bmp` | prims/map_looks.rs |
| `{}.act` | effects.rs |
