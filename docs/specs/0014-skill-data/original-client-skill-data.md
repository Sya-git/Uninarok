# Client original: de onde as skills tiram motion, efeito, cursor e regras de cast

Notas de pesquisa (2026-11-24) para a SPEC-0012 (efeitos) e a SPEC-0013 (skills). Só fatos; conferidos com os dados do client em `Assets/Editor/GRF Resources~/data` e com o código-fonte do Hercules em `Hercules-2026.09/src/map`. O roBrowserLegacy (GPL v3, <https://github.com/MrAntares/roBrowserLegacy>, `src/DB/Skills/*`, `src/DB/Effects/*`, `src/Engine/MapEngine/{Entity,Skill}.js`) é um **lead apenas para fatos**: nada dele é copiado; nossas tabelas são escritas a partir destes fatos e conferidas com os dados do client. Status de cada fato: **Data** = está nos dados do client que temos; **Lead** = visto só no roBrowserLegacy; **Server** = Hercules.

## 1. O que está onde

| Pergunta | Resposta | Status |
|---|---|---|
| Qual efeito toca para uma skill, e quando | Duas camadas. (a) Skills mais novas: `luafiles514/lua files/skilleffectinfo/skilleffectinfolist.lub` (Lua 5.1 compilado, 199 strings, só cerca de 60 skills: `KO_*`, `KG_*`, `OB_*`, `ECL_*`, `RL_*`, `SU_*`, …). Campos da linha: `SKID`, `beginMotionType` (um `ACTOR_STATE` como `ST_ATTACK2`, `ST_NINJASKILL2`, `ST_NINJAREADY`), `waveFileName`, `effectNum`/`effectID` (`EFID`, no conjurador), `targetEffectNum`/`targetEffectID` (no alvo, `onTarget`), `toTargetEffectNum`/`toTargetEffectID` (voa do conjurador ao alvo), `groundEffectNum`/`groundEffectID` (numa célula), `beginEffectID` (durante o cast; `EF_BEGINSPELL2..7`, `EF_BLUECASTING`), `LaunchZC_USE_SKILL`. Funções de acesso em `skilleffectinfo_f.lub`; nomes de efeito em `effectid.lub`; motions em `actorstate.lub` (`ST_STAND, ST_MOVE, ST_ATTACK, ST_DEAD, ST_DAMAGE, ST_PICKUP, ST_SIT, ST_SKILL, ST_BEGIN_SKILL, ST_ATTACK2, ST_SLEEP, ST_ATTACKWAIT, ST_THROW, ST_AUTOCOUNTER, ST_DANCE, ST_SING, ST_READYSHOT, ST_READYJUMP, ST_LANDJUMP, ST_R_STORM…ST_R_COUNTER, ST_A_*, ST_NINJASKILL1/2, ST_NINJAREADY, ST_GUNSKILL1-3, ST_GUNREADY(2), ST_MADOSKILL(2), ST_AB_SPECIAL`). (b) Skills clássicas (Bash, Fire Bolt, Heal…): não estão em nenhum arquivo de dados; estão no executável do client. | Data |
| Do que é feito o efeito de uma skill | Um id de efeito (`EF_*`, numérico, `effectid.lub`) expande para uma ou mais partes: uma animação **STR** (`data/texture/effect/*.str`, quads texturizados com keyframes), um sprite **SPR/ACT**, um quad 3D texturizado, um cilindro, um modelo RSM, ou um procedimento codificado à mão; mais um `.wav` (`wav/effect`, 640 arquivos presentes). Na tabela do roBrowserLegacy: 1.053 partes STR, 276 3D, 149 cilindro, 145 FUNC (procedural), 70 SPR, 19 RSM, 16 2D. | Lead |
| Skill → efeito para skills clássicas | `SkillEffect.js` do roBrowserLegacy (cerca de 1.950 linhas), por skill: `effectId` (no alvo), `effectIdOnCaster`, `groundEffectId`, `hitEffectId` (cada golpe com dano), `beforeHitEffectId`, `releaseEffectId` (fim do cast, viajando até o alvo), `beginCastEffectId`, `successEffectId*`, `hideCastBar`, `hideCastAura`, `castAuraEffectId`. Ex.: Magnum Break: caster 17, golpe `[49, 17]`; Storm Gust: chão 89, golpe 51; Grand Cross: 226. | Lead |
| O "efeito de motion" próprio do conjurador | O original (kRO 2025) toca um efeito no conjurador quando chega cada pacote de dano de skill, o efeito 16 (`EF_BASH`), a menos que a skill esteja listada (12 `EF_BEGINSPELL` para a maior parte da magia; nenhum para bolts, e algumas outras), só para os tipos de dano 4, 5, 6, 8, 9, 13, 14 e não para um pacote de splash que atingiu um ator. | Lead |
| Efeitos presentes nos nossos dados | `data/texture/effect/` tem só subpastas vazias e um bmp: **nenhum STR e nenhuma textura de efeito foi extraído ainda** (BACKLOG, warp portal). `wav/effect` tem 640 wavs. `sprite/` tem os SPR de efeito que o GRF tinha na extração; `luafiles514/lua files/effecttool/*.lub` (175 arquivos, Lua compilado) são as tabelas de ferramenta de efeito para os efeitos mais novos, com script. Os STR e texturas precisam ser extraídos do GRF primeiro. | Data |

## 2. O motion próprio da skill (animação)

- **Pacote de uso com tempo de cast (`ZC_USESKILL_ACK`)**: o conjurador se vira para o alvo ou célula e, se for jogador, toca a ação `SKILL` (pose de cast) **congelada no frame 0** durante todo o tempo de cast (sem loop, sem animação); um monstro não toca nada. Uma skill pode nomear outra ação (`ActionType`; padrão `SKILL`). Barra de cast sobre a cabeça durante o tempo de cast; nome da skill gritado sobre o conjurador ("name !!", não para monstros nem skills de esconder). Aura de cast (elemento: amarelo, água, terra, fogo, vento, veneno, sagrado, trevas, fantasma, morto-vivo pela propriedade do pacote) e um lock-on no alvo ou um marcador de célula durante o tempo de cast. **Lead.**
- **Pacote de resultado de uso (`ZC_NOTIFY_SKILL`, dano; `ZC_USE_SKILL`, sem dano)**: o conjurador toca a ação da skill **uma vez** (não em loop), segura o último frame por `max(attackMT, 400)` ms, depois vai para idle (ou pronto-para-lutar). A ação vem de uma tabela por skill: padrão `SKILL`; monges `IDLE` (sem motion); dorams `ATTACK2`; skills de estilo arma (Bash, Magnum Break, Pierce, Brandish, Spear Stab, Bowling Bash, Raid, Back Stab, Holy Cross, Charge Arrow, os chutes de Taekwon, golpes de gunslinger e ninja, …) `ATTACK`; e estados especiais para as demais. Uma skill sem animação própria tem portanto **nenhum loop**: é a pose de cast segurada pelo tempo de cast, depois a ação `SKILL` uma vez, segurada por `max(attackMT, 400)`. **Lead.** Skills mais novas nomeiam seu motion em `beginMotionType` (**Data**).
- Velocidade: a ação é esticada para o `attackMT` do servidor em ações de estilo ataque; a pose `SKILL`/cast toca no tempo de frame próprio do ACT. **Lead**, a ser verificado no plano contra o ACT.
- Movimento durante skills: Body Relocation, Shadow Jump, Fallen Angel, Lope movem o conjurador rapidamente para a célula com a ação de ataque ou de skill (**Lead**); knock-back é a posição no pacote de dano.

## 3. Cursor

- `sprite/cursors.act` (**Data**): ação 0 padrão, 5 ataque, 13 não pode andar (todas usadas pelas SPEC-0010/0011). O roBrowserLegacy nomeia a ação **10 = TARGET** (hot spot 20,28; toca na metade do tempo de frame do ACT, como o cursor padrão) e outras (talk, warp, rotate, pick). O sprite de "anel" faz parte dessa ação. Skills de alvo (unidade ou chão) mudam para ele até o clique ou um cancelamento; **skills self nunca mudam o cursor**: são pedidas na hora. **Lead, número da ação a verificar no ACT.**
- O picking de célula para skills de chão desenha o cursor de célula da skill (o anel de "alvo mágico" no chão), `MagicTarget` do roBrowserLegacy. **Lead.**

## 4. Movimento e cast (regras do servidor, Hercules)

- Um jogador não anda enquanto uma skill está sendo conjurada (`ud->skilltimer`), a menos que: o jogador tenha **Free Cast** (`SA_FREECAST`, uma skill de sage) — andar então atrasa o cast ("reduzido") — ou a skill carregue `FreeCastNormal`/`FreeCastReduced` em `db/re/skill_db.conf`, ou seja `LG_EXEEDBREAK`; skills de guild ignoram Free Cast. `unit.cpp` linhas 1233-1245 (`unit_can_move`), 1879, 2040, 2397, 2561. As flags do db existem (`FreeCastNormal`, `FreeCastReduced`, `Guild`) mas nenhuma skill do `skill_db.conf` distribuído marca uma flag de free cast; `LG_EXEEDBREAK` é fixada no código (`unit.cpp` 1236, 1879, 2040, `skill.cpp` 6446, 12088). Uma skill com flag explícita de free cast pode andar mesmo sendo skill de guild; uma skill de guild sem uma nunca recebe Free Cast. **Server.** Uma carta ou item que dá free cast o faz pelo mesmo status. Monstros nunca se movem durante um cast. **Server.**
- Portanto o client não envia andar durante um cast a menos que saiba que pode; o que ele pode saber: a flag inf2 da skill e o nível de Free Cast. O servidor recusa o resto.
- Dano, um stun ou um Cast Cancel (`SA_CASTCANCEL`) interrompe um cast; o servidor então envia um cancelamento tipo `ZC_DISPEL`. Depois de um cast, valem os delays pós-cast e por skill (o client guarda `skilldelaylist.lub`: `SkillCastFixedDelay`, `SkillCastStatDelay`, `SkillGlobalPostDelay`, `SkillSinglePostDelay`, **Data**; os valores do servidor mandam).

## 5. Tempo de golpe de uma skill

Por golpe: o número de dano do alvo e hurt em `attackMT` mais `C_MULTIHIT_DELAY × i` para o golpe `i` (como na SPEC-0011); efeitos de "before hit" (bolas voando) 200 ms antes; números de cura: o valor da cura vai no campo de nível do pacote de uso sem dano, mostrado como um número verde. **Lead.**

## 5b. Verificado em 2026-12-02 (revisão da SPEC-0014)

- **Data, lista de info de skills** (`skillinfolist*.lub`): por skill `SKID`, `SkillName`, `MaxLv`, `SpAmount`, `bSeperateLv`, `AttackRange`, `NeedSkillList`, `Type`, `Quest`, `Soul`, `SkillScale`, `ApAmount`. Sem tipo de alvo, tempo de cast, elemento nem flags de esconder: esses são dados do servidor ou de lead. Os nomes por idioma estão em `skillinfolist_{enus,ptbr,eses}.lub`.
- **Data, nomes de efeito**: `effectid.lub` tem só cerca de 120 nomes `EF_*` (os efeitos mais novos mais alguns clássicos como `EF_BASH`); os ids clássicos não têm nome nos dados do client.
- **Data, lista de efeitos de skills** carrega seus próprios sons (`waveFileName`, `targetWaveFileName`) e `LaunchZC_USE_SKILL`.
- **Data, mensagens**: `msgstring_*.lub` tem só strings de UI. Os textos de recusa estão em `data/msgstringtable_ml.csv` (4386 linhas; células base64; coluna 0 a chave `MSI_*`, 1 ko, 2 en, 7 pt, 9 es, as outras vazias; a verificar no plano), ex.: `MSI_USESKILL_FAIL_SP_INSUFFICIENT` = "Not Enough SP".
- **Lead, motion do conjurador** (`SkillAction.js` do roBrowserLegacy): o padrão depende do conjurador (jogador `SKILL`, doram `ATTACK2`), não da skill; as linhas por skill usam `ATTACK`, `ATTACK1` (arremessos), `ATTACK2`, `ATTACK3`, `PICKUP` (armadilhas), `IDLE` (estilo monge, repetindo), `ACTION`, dança/tocar, e os combos de monge tocam um recorte de frames de `ATTACK` (primeiro frame, quantidade). Segura o último frame `max(attackMT, 400)` ms e não estica a ação.
- **Lead, aura de cast**: o client não dá aura de elemento aos ids de skill 5401-5507 e 6001-6006 sem uma linha de efeito de skill (`CastAuraRule.js`).

## 6. Pontos em aberto para o plano

- O conjunto de efeitos extraído precisa ser completado a partir do GRF (STR, texturas, SPR de efeito) antes de qualquer STR poder ser importado; o arquivo GRF não está no repositório.
- Se as tabelas Lead estão certas para as clássicas só pode ser conferido olhando o client original, que o dono não quer filmar; aceitar o roBrowserLegacy mais os dados do client, e registrar cada linha duvidosa como uma entrada de dados configurável.

## Efeitos do Mage sem STR (levantado em 2026-12-07, FR-10)

**Lead** (`EffectTable.js` do roBrowserLegacy, só fatos). As texturas `ring_*`, `pok3`, `lens1`, `lens2` e `magic_target` existem em `texture/effect/` nos dados do client.

| Ids | Composição no original | Como se encaixa no player atual |
|---|---|---|
| 12, 54, 55, 56, 57, 59 (auras) | 1 a 3 cilindros `ring_*`, presos ao conjurador, rotação e fade; wav `ef_beginspell` | Só dado (cilindro). O significado dos modos de animação 1 e 2 ainda precisa ser conferido |
| 0 (flash de acerto) | 4 partículas `pok3.tga`, 300 ms, fim aleatório | Só dado (quad com duplicatas) |
| 24 (Fire Ball) | 4 cópias do sprite `fireball` do conjurador ao alvo, atrasos 333/400/467/533 ms, voo de 333 ms, wav `ef_fireball` | Dado com papel `ToTarget` (o player já move). Sem cor por cópia nem rotação para o alvo (R7 da SPEC-0015); o tempo de chegada precisa ser conferido |
| 1 (EF_HIT2) | 8 flashes `lens1`/`lens2` esticados, ângulo aleatório em leque, 200 a 350 ms | Código: o quad autorado não tem largura e altura separadas |
| 26 (Cold Bolt), 31 (Fire Bolt) | Chuva de bolts, um por golpe, a cada 10 ticks a partir do 12; anel ao cair | Código (procedural; precisa da quantidade de golpes) |
| 27, 28 (Frost Diver) | Linha de espinhos do conjurador ao alvo; 8 espinhos no alvo | Código (procedural) |
| 60 (lock-on), 513 (marcador de célula) | Funções próprias, sem parâmetros na tabela | A conferir (talvez um quad no chão girando) |
| 15 (Soul Strike) | Um objeto por golpe (até 7), sprite `particle1`, em arco com leque e rastro, do conjurador ao alvo (`SoulStrikeEffect.js`/`SoulStrikeSim`; o rustnarok concorda), wav `ef_soulstrike`. Valores no PLAN-0012 §4.14 (D58); as linhas `part` do `effects.txt` são uma versão antiga | Código (procedural `arc_per_hit`), a verificar |
| 58, 454 (auras fantasma e sombra) | Não lidos | A conferir |
