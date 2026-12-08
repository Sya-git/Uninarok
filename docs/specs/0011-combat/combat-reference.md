# Referência de combate: valores de exibição e de regras

| | |
|---|---|
| **Belongs to** | [plan.md](plan.md) §4.5 a §4.11 (SPEC-0011) |
| **Normative for** | todo valor de `Assets/Settings/World/CombatSettings.asset` e as tabelas de código do plano §4.7 |
| **Updated** | no mesmo commit de `CombatSettings` ou das tabelas que descreve |

Cada linha é um setting ou uma linha de tabela. **Source** é de onde vem o primeiro valor:
- uma *pista* do roBrowserLegacy, como o plano a cita (lido em 2026-11-22);
- um fato do Hercules (H-n do plano §1);
- uma escolha do plano.

**Measured** é preenchido pelo T0.3 a partir da filmagem do dono do cliente original: o valor, o shot do plano §6.3 e os números de quadro, com os quadros em `evidence/`. No T9.3, uma linha que permanece no primeiro valor diz "como a pista", com o shot que a confirma.

Filmagem (T0.3, lida no T9.3 em 2026-11-23): **A** = `evidence/T0.3/measured-A.md` (`22-32-58` acólito, `22-47-07` Medusa), **B** = `measured-B.md` (`22-39-21` arco, `22-41-02` chicote), **C** = `measured-C.md` (três YouTube Shorts do **Ragnarok Online CLASSIC**, outra versão do cliente: suas cores, sprites e zoom são tomados com cuidado), **M** = `evidence/T0.3/README.md` (a marca). `fN` é um quadro de vídeo; os comprimentos são pixels de vídeo no zoom padrão, cerca de 50 px por célula do chão (A). Uma célula de altura não pode ser medida à parte de uma célula do chão (A), então as subidas na tela são convertidas a 50 px por célula e anotadas.

## Combate próprio (plano §4.5)

| Setting | Valor | Source | Measured (shot, quadros) |
|---|---|---|---|
| `ApproachRepeatMs` | 200 ms | escolha do plano: no máximo cinco requisições de caminhada por segundo | não exibido; verificado ao vivo no T9.1 |
| `AttackSilenceMs` | 1.500 ms | escolha do plano, de H1 e H6: o servidor descarta um ataque silenciosamente | ao vivo, T9.1 |
| `AttackSilenceMotions`, `AttackSilencePadMs` | 2 × o último movimento de ataque + 500 ms | escolha do plano: um atacante lento não é perguntado duas vezes por golpe | ao vivo, T9.1 |
| `AttackRetries` | 3 | escolha do plano | ao vivo, T9.1 |
| `PickupRetryMs` | 400 ms | escolha do plano: um passo de lag | ao vivo, T9.1 |
| `TargetMarkSingleMs` | 0 ms após o momento do acerto do golpe único (`blow.At + AttackMs`); durante a aproximação ou num ataque contínuo a marca permanece | filmagem, `evidence/T0.3/README.md`, 3 amostras | shot 17: a marca sumiu 0,04 s e 0,12 s antes do número e cerca de 0,4 s depois; primeiro valor 0, a refinar com mais ataques únicos |
| `TargetMark` (a imagem) | `sprite/cursors` quadro 6 (14 x 10 px, diamante branco facetado apontando para baixo, contorno escuro), importado como o sprite `f6` de `Assets/Art/Imported/sprite/_sheets/e7/cursors_e7ef9996.png`; em `cursors.act` é a ação 3 (21 quadros de 100 ms, a animação de marca de alvo do próprio original, alpha de tom 245); os quadros 16 e 24 do mesmo arquivo são o mesmo diamante com outro sombreado (ação 9) e um oval | dados do cliente extraídos (`GRF Resources~/data/sprite/cursors.spr`, `cursors.act`), encontrada comparando o `mark_sprite_26x18_x8.png` da filmagem com todo quadro dos sprites de cursors, efeitos e UI | template match do OpenCV do sprite do quadro 6 no quadro 17,63 s da filmagem (`22-32-58.mp4`): score 0,975 a 22 x 15 |
| `TargetMarkSizePx` | 22 x 15 px de tela (o sprite de 14 x 10 mostrado cerca de 1,5 vez maior, escalado pelo cliente do dono; o "cerca de 22 x 15" do plano) | filmagem, `evidence/T0.3/README.md`; melhor correspondência do teste de escala acima (22 x 17, 21 x 15, 22 x 15 todos acima de 0,973) | medido: shot 17 (M, `22-32-58` 17,63 s) |
| `TargetMarkHeight` | 66 px de tela do topo do sprite em pé ao centro da marca | filmagem, `evidence/T0.3/README.md` (topo do poring 580, centro da marca 514) | medido: shot 17 (M, `22-32-58` 4,6 a 5,0 s) |
| `TargetMarkBobPixels`, `TargetMarkBobMs`, `TargetMarkBobFrames` | 15 px no ponto mais baixo, 2.100 ms, quadros 0,1,3,6,9,10,10,10,9,8,7,6,5,4,3,2,1,0,0,0,0 (px de sprite abaixo do topo, 100 ms cada, alto, baixo, alto) | `cursors.act` ação 3 (deslocamento y -80 a -70 e de volta, 21 quadros de 100 ms); 15 = 10 px de sprite x 1,5 (a razão de tamanho 22 x 15 / 14 x 10); tabela de quadros, não um seno (D30) | filmagem `22-32-58`: y da marca 514 (4,6 a 5,0 s), 527 a 529 (5,45 a 5,86 s), 515 (6,66 s): cerca de 15 px, período cerca de 2,1 s |

## Timeline (plano §4.6)

| Setting | Valor | Source | Measured (shot, quadros) |
|---|---|---|---|
| momento do acerto | `At + attackMT`, para todo atacante | FR-4, D3 (não o limite do servidor do H8) | como a pista (dono, 2026-11-23: a regra dos pacotes do servidor). Shot 1 (A, `22-32-58` f1059): o número e o efeito de acerto no mesmo quadro, 0,27 s após o clique, consistente com `At + attackMT` (cerca de 215 ms) mais uma ida e volta, n = 1. Shot 16 (A, `22-47-07` f355 a f424): não visível, os ataques básicos da Medusa erraram todos. Golpes à distância e de chicote diferem: ver "Regras e surpresas" 9 |
| movimento de dano recebido | `attackedMT` do golpe | FR-4 | como a pista: não visível na filmagem do dono (A shot 1 f1059 a f1066: o poring está escondido pelo número 4x e pelo efeito de acerto; shot 4: o Arcebispo se sobrepõe à Medusa). C (Classic, `dual` f162 a f173) mostra um encolhimento de cerca de 200 ms, `attackedMT` desconhecido ali |
| `StandbyMs` | −1 (até o jogador fazer outra coisa) | pista, plano §4.6 e D11 | como a pista, consistente: A shot 1, `22-32-58` f1307 a f2080: o acólito mantém a mesma pose por 14 s após o último golpe (para o acólito de mãos nuas essa pose também é seu idle). Shot 8: não visível |
| `MultiHitMs` | **100 ms** entre as partes de um golpe **com** segunda mão (`LeftDamage` > 0) (era 200, pista) | filmagem + roBrowserLegacy, D32, D36 | C shot 5: `dual` 549 / 549 em f162 e f168, 429 / 429 em f4719 e f4725: 6 quadros a 60 fps nos dois |
| `MultiHitNoLeftMs` | **200 ms** entre as partes de um golpe **sem** segunda mão | roBrowserLegacy Entity.js (sem amostra de filmagem), D36 | nenhuma: toda amostra de filmagem de um ataque duplo é dual-wield |
| total do multi-hit | um **total corrente** desde a primeira parte: a cada parte, e com o número da segunda mão, um novo `Total` substitui o mostrado sobre aquela unidade, seu valor a soma até então (partes e segunda mão); apenas quando o alvo não é um jogador; um golpe simples com segunda mão não tem (era: um total com a última parte) | filmagem C, dono 2026-11-23 (D32); não sobre um jogador: dono (D28) | C shot 5: `dual` amarelo 549 em f162 (com a parte 1), 1098 em f168, 1261 (= 549 + 549 + 163) em f184; segunda amostra 429 (f4719), 858 (f4725), 1009 (f4740); 532 + 168 simples não mostrou total. Sobre um jogador: não visível (todas as amostras em monstros), como D28 |
| `LeftHandMs` | 350 ms após a primeira parte (o momento do acerto) | pista, plano §4.6 (roBrowserLegacy) | como a pista, confirmado a partir da parte 1 (a timeline conta a partir do momento do acerto, que é a parte 1): C shot 6, `dual` f162 a f182 (20 quadros, 333 ms), f4719 a f4740 (21, 350 ms), golpes simples 20 quadros |
| `HurtBeforeDeathMs` | 250 ms (monstros) | H9: o aviso de morte vem 250 ms após o dano | como a pista (H9): não medido, A `22-32-58` shot 8 (pupa morta cerca de 55,5 s, afunda em 56,0 s) não enquadrado |
| `PlayerHurtBeforeDeathMs` | 0 ms | H9: o aviso de um jogador vem de imediato | como a pista (H9): shot 9 (morte própria) não está na filmagem |
| golpe de skill retido (SPEC-0015 FR-16) | sem números até ser solto; solto com os momentos de chegada: a parte i do multi-hit (e o total) no momento i, a segunda mão `LeftHandMs` após o primeiro; solto sem momentos: `At + attackMT`; esquecido: no prazo dado, contado daquele instante. Retido, segura a morte do alvo (salvo miss ou cura). No máximo 256 retidos (constante de código); sem vaga, o golpe sai na temporização normal | PLAN-0015 §4.11, D25 | escolha do plano; o responsável confirma no jogo |
| ataque cancelado | (sem regra própria: um clique no chão interrompe o ataque, FR-2) | FR-2 | como a pista: não visível na filmagem (A shot 14: nenhum cancelamento limpo por caminhada) |

## Projéteis (plano §4.7)

| Setting | Valor | Source | Measured (shot, quadros) |
|---|---|---|---|
| `FlightMs` | 192 ms | pista: `ArrowFlight.js` | como a pista, confirmado: B shot 11, `22-39-21` evento 4 (cerca de 13 células): flecha vista f1932 a f1942 (11 quadros, 185 ms), número f1943 |
| `FlightFullCells` | 8 células (voos mais curtos levam `FlightMs × cells / 8`, no mínimo 1 ms): quanto tempo a **flecha** voa | pista: `ArrowFlight.js` | como a pista, confirmado: B shot 11, eventos 1 a 4: flecha vista 10 quadros a 7,1 células (pista 10,0), 7 a 5,3 (7,6), 3 a 1,2 (1,7, parcialmente escondida), 11 além de 8 (11,4) |
| lançamento (jogador) | `At + hitFrame × 24 × attackMT / 432` | pista: `ArrowFlight.js` | como a pista, confirmado: B eventos 1 e 3, início do ataque f621 / f714 até a flecha f636 / f729 = 15 quadros (252 ms) com `attackMT` cerca de 780 ms; hit frame 6 dá 260 ms (5,8 medido) |
| o número da flecha de um jogador | **lançamento + `FlightMs` (192 ms), qualquer que seja a distância** (era: lançamento + o voo); a flecha em si some em lançamento + voo, até 8 quadros antes para um alvo próximo | filmagem B, D33 (o texto do plano §4.7 já dizia lançamento + 192 ms) | B eventos 1 a 4: flecha vista pela primeira vez até o número 11 quadros (185 ms) a 1,2, 5,3, 7,1 e cerca de 13 células (f636 a f647, f683 a f694, f729 a f740, f1932 a f1943); evento 5: 10 quadros |
| lançamento (monstro) | no momento do acerto; o número não espera | pista: `ArrowFlight.js` | como a pista: não visível, nenhum monstro atirador na filmagem (shot 12 não gravado) |
| trajeto da flecha | reto da posição mostrada do atacante à do alvo no lançamento; não segue um alvo em movimento; velocidade constante; um ângulo fixo ao longo da linha de tela | pista (reto) e plano §4.7 | confirmado: B eventos 2 (alvo andando em direção à arqueira, f683 a f690: a flecha termina no ponto do lançamento, o número no lugar atual do alvo) e 5; ângulo fixo (eventos 1, 4) |
| `ProjectileHeight` | 1 célula | **sem pista**: só um primeiro valor | como o primeiro valor, consistente: B eventos 1 e 4: cerca de 35 a 40 px acima dos pés em ambas as pontas (0,8 célula na tela, cerca de 1 célula de altura); shot 12 não gravado |
| `ProjectilePool` | 32 | escolha do plano | não exibido (B: uma flecha na tela por vez a 783 ms por tiro) |
| linhas de movimento de ataque | a tabela abaixo (`AttackMotions`) | pista: `src/DB/Jobs/WeaponAction.js` | como a pista: não decidível pelas imagens (B shot 13: o arco e o chicote mostram cada um um movimento; Attack2 ou Attack3 precisa do arquivo act). C (Classic, `dual`): dois golpes por movimento, consistente com o `Attack3` de duas armas do assassino |
| hit frame | **6 para toda linha, 4 para o chicote** (tipo 14) (era 6 para todos); apenas o lançamento de um projétil o usa | pista, plano §4.7 (arco); filmagem B (chicote) | arco confirmado: B eventos 1, 3 (5,8). Chicote: B shot 13, `22-41-02`: chicote se desenrola f1140, número f1145 = 84 ms com `attackMT` cerca de 380 ms = 4 quadros de 24 × 380 / 432 ms; ataque anterior f1125; 2 amostras |
| efeito de acerto | um arco de corte branco curvo com faíscas no alvo no momento do acerto (arco, chicote, mão nua) | filmagem A, B | A f1059 a f1066 (cerca de 0,2 s); B f647, f740, f1943, f2035, f1145. **Não desenhado aqui: efeitos de acerto são da SPEC-0013** (não objetivo da spec) |
| projétil por linhas de atacante | as tabelas abaixo (`ProjectileRules`) | pista: `src/DB/Monsters/AttackEffectTable.js`, `Engine/MapEngine/Entity.js` | como a pista; flecha de arco confirmada (B shot 11), chicote nenhum confirmado (B shot 13, f1132 a f1152: o chicote faz parte do sprite); monstros, armas de fogo, armas de arremesso, instrumentos: não visível (shots 12, 13 não gravados para eles) |

## Animação de ataque (plano §4.7, `AttackMotions`)

Pista: roBrowserLegacy `src/DB/Jobs/WeaponAction.js` (lido em 2026-11-23). Suas constantes de job são dadas aqui como ids de job do Hercules. **1, 2, 3** representam `Attack1`, `Attack2`, `Attack3` (os 0, 1, 2 do arquivo).

Regras:
- Um job, um tipo de arma ou um sexo (que não seja 0 feminino ou 1 masculino) que não está listado dá 1.
- Unidades que não são jogadores sempre tocam `Attack`.
- A timeline passa o job do servidor e os valores de ambas as mãos (`Look.Weapon`, `Look.Shield`): `IJobRows` (`CatalogWeaponTypes`, de `JobFamilies`) dá o job de linha e o sexo de linha de "Famílias de jobs" abaixo, e `IWeaponTypes.TypeOf(job, right, left)` (`CatalogWeaponTypes.HandsOf(job, right, left).WeaponType`) o tipo único de ambas as mãos. O tipo para cada caso é a tabela de mãos do plano §4.7; a regra em si é a "Hands" de `composition-reference.md` da SPEC-0009.
- `AttackMotions.NumberOf(rowJob, sex, weaponType)` recebe o job de linha e o sexo de linha de "Famílias de jobs" abaixo e o tipo de ambas as mãos (`WeaponHands.Combine`); as linhas de duas armas 25 a 30 são encontradas por esse tipo combinado (apenas família assassin), não há flag de segunda mão (D21).
- Taekwon (4046) tem uma linha para todo tipo de arma → 2: observado pelo dono no cliente original, 2026-11-23 (D22); o roBrowserLegacy não tem linha. Sua família (Star Gladiator, Star e Sky Emperor) a usa.
- Sem linha, então 1 para toda arma: Gangsi 4050, Death Knight 4051 (spec: deliberadamente), Dark Collector 4052, Wedding 22, Xmas 26, Summer 27 e os outros jobs de traje (dono, 2026-11-23, D26).
- Linhas de Druid (4351): a entrada `DRUID` do roBrowserLegacy (0 → 0, 1 → 1, 6, 7, 8, 9 → 2 em sua numeração; seu comentário: adagas em ATTACK2, machados e clubs em ATTACK3), copiadas do roBrowserLegacy, não executadas (D27).

Tipos de arma (`Weapon_IDs`):

| # | Tipo | # | Tipo | # | Tipo |
|---|---|---|---|---|---|
| 0 | bare hand | 9 | two-handed mace | 18 | rifle |
| 1 | short sword | 10 | rod | 19 | gatling gun |
| 2 | sword | 11 | bow | 20 | shotgun |
| 3 | two-handed sword | 12 | knuckle | 21 | grenade launcher |
| 4 | spear | 13 | instrument | 22 | shuriken |
| 5 | two-handed spear | 14 | whip | 23 | two-handed rod |
| 6 | axe | 15 | book | 25 a 30 | two weapons |
| 7 | two-handed axe | 16 | katar | | |
| 8 | mace | 17 | handgun | | |

| Job (id) | Sexo | Linhas (tipo de arma → animação) |
|---|---|---|
| Novice (0) | feminino | 0→1; 10, 23, 2, 3, 6, 7, 8, 9 → 2; 1→3 |
| Novice (0) | masculino | 0→1; 1→2; 10, 23, 2, 3, 6, 7, 8, 9 → 3 |
| Swordman (1) | qualquer | 0→1; 1, 2, 3, 6, 7, 8, 9 → 2; 4, 5 → 3 |
| Magician (2) | qualquer | 0→1; 10, 23 → 2; 1→3 |
| Archer (3) | qualquer | 0→1; 11→2; 1→3 |
| Acolyte (4) | qualquer | 0→1; 10, 23, 8, 9 → 2 |
| Merchant (5) | qualquer | 0→1; 8, 9, 6, 7, 2, 3 → 2; 1→3 |
| Thief (6) | qualquer | 0→1; 2, 3, 1 → 2; 11→3 |
| Knight (7), num peco (13), Crusader (14) | qualquer | 0→1; 1, 2, 3, 6, 7, 8, 9 → 2; 4, 5 → 3 |
| Priest (8) | qualquer | 0→1; 10, 23, 8, 9 → 2; 15→3 |
| Wizard (9) | feminino | 0→1; 1→2; 10, 23 → 3 |
| Wizard (9) | masculino | 0→1; 10, 23 → 2; 1→3 |
| Blacksmith (10) | qualquer | 0→1; 1→2; 2, 3, 6, 7, 8, 9 → 3 |
| Hunter (11) | qualquer | 0→1; 1→2; 11→3 |
| Assassin (12) | qualquer | 0→1; 6, 2, 1 → 2; 25 a 30, 16 → 3 |
| Monk (15) | qualquer | 0→1; 10, 23, 8, 9 → 2; 12→3 |
| Sage (16) | qualquer | 0→1; 1→2; 10, 23, 15 → 3 |
| Rogue (17) | qualquer | 0→1; 2, 3, 1 → 2; 11→3 |
| Alchemist (18) | qualquer | 0→1; 1→2; 3, 2, 6, 7, 8, 9 → 3 |
| Bard (19) | qualquer | 0→1; 1, 13 → 2; 11→3 |
| Dancer (20) | qualquer | 0, 1 → 1; 14→2; 11→3 |
| Crusader num peco (21) | qualquer | 0→1; 1, 2, 3, 6, 7, 8 → 2; 4, 5 → 3 (sem linha para 9) |
| Super Novice (23) | feminino | 0→1; 10, 23, 6, 7, 8, 9, 2 → 2; 1→3 |
| Super Novice (23) | masculino | 0→1; 1→2; 10, 23, 6, 7, 8, 9, 2 → 3 |
| Gunslinger (24) | qualquer | 0, 17, 20 → 2; 19, 18, 21 → 3 |
| Ninja (25) | qualquer | 0→1; 1→2; 22→3 |
| Soul Linker (4049) | feminino | 0→1; 1→2; 10, 23 → 3 |
| Soul Linker (4049) | masculino | 0→1; 10, 23 → 2; 1→3 |
| Summoner (4218) | qualquer | 0→1; 10, 23 → 2 |
| Taekwon (4046) | qualquer | todo tipo → 2 |
| Druid (4351) | qualquer | 0→1; 1→2; 6, 7, 8, 9 → 3 |

Mais dois fatos da pista, não usados aqui:
- O roBrowserLegacy também encurta o ataque de monks com knuckles ou mãos nuas (5 quadros a partir do quadro 0), e de summoners com mãos nuas (4 quadros).
- `UnitClock.FitMs` (plano §4.9) ajusta todo ataque a `attackMT`, então isto é uma questão do T0.3. T9.3: como a pista; C (Classic, `dual`) mostra o movimento esticado ao longo de todo o ciclo, consistente com o ajuste; os casos de monk e summoner não foram gravados.

### Famílias de jobs (plano §4.7, `JobFamilies`)

`JobFamilies.RowJobOf(job)` dá o job cujas linhas acima um job usa; `RowSexOf(job, sex)` dá o sexo da linha. A tabela está no código (`Scripts/Units/Rules/JobFamilies.cs`, entradas ordenadas de job, job de linha e uma flag) e é igual a esta lista. Um id que não está listado é seu próprio job de linha. `IsAssassinFamily(job)` é `RowJobOf(job) == 12`.

Fontes: ids até 4242 são do Hercules (`src/common/class.h`, `class_hidden.h`). Ids acima de 4242 não estão no Hercules 2026.09: seus nomes são os de `DB/Jobs/JobConst.js` do roBrowserLegacy e suas linhas as cópias de seu `DB/Jobs/WeaponAction.js` (`WeaponAction[JobId.X] = WeaponAction[JobId.Y]`, lido em 2026-11-23). Eles são **copiados do roBrowserLegacy, não executados** (dono, 2026-11-23, D27). Uma linha marcada **proposta, a confirmar** é uma escolha feita onde o roBrowserLegacy não tem cópia ou tem uma quebrada; o dono ainda não a confirmou.

| Job de linha | Ids de job mapeados para ele (Hercules) | Ids acima de 4242 (copiados do roBrowserLegacy, não executados) |
|---|---|---|
| 0 Novice | 4001, 4023 | |
| 1 Swordman | 4002, 4024 | |
| 2 Mage | 4003, 4025 | |
| 3 Archer | 4004, 4026 | |
| 4 Acolyte | 4005, 4027 | |
| 5 Merchant | 4006, 4028 | |
| 6 Thief | 4007, 4029 | |
| 7 Knight | 4008, 4030, 4054, 4060, 4096 | 4252 DRAGON_KNIGHT, 4265 DRAGON_KNIGHT_RIDING, 4332 RUNE_KNIGHT_2ND |
| 13 Knight num peco | 4014, 4036, 4080, 4081, 4088 a 4095, 4109 | 4280 DRAGON_KNIGHT2, 4345 RUNE_KNIGHT2_2ND |
| 14 Crusader | 4015, 4037, 4066, 4073, 4102 | 4258 IMPERIAL_GUARD, 4271 IMPERIAL_GUARD_RIDING, 4338 ROYAL_GUARD_2ND |
| 21 Crusader num peco | 4022, 4044, 4082, 4083, 4110 (D25: cada um como `WeaponAction.js` o copia; ele copia `CRUSADER2` para todos, então todos tomam 21: CRUSADER2_H 4022, CRUSADER2_B 4044, ROYAL_GUARD2 4082, ROYAL_GUARD2_H 4083, ROYAL_GUARD2_B 4110) | 4281 IMPERIAL_GUARD2, 4348 ROYAL_GUARD2_2ND (também cópias de `CRUSADER2`) |
| 8 Priest | 4009, 4031, 4057, 4063, 4099 | 4256 CARDINAL, 4269 CARDINAL_RIDING; 4336 ARCH_BISHOP_2ND: **proposta, a confirmar** (`WeaponAction.js` copia para `JobId.ARCHBISHOP_2ND`, uma constante que `JobConst.js` não define, então a fonte não dá linha a 4336; a intenção evidente é a linha de Priest) |
| 9 Wizard | 4010, 4032, 4055, 4061, 4097 | 4255 ARCH_MAGE, 4268 ARCH_MAGE_RIDING, 4335 WARLOCK_2ND |
| 9 Wizard, linha **masculina** para qualquer sexo (D24) | 4240 Soul Reaper, 4242 Baby Soul Reaper | 4303 SOUL_ASCETIC, 4310 SOUL_ASCETIC_RIDING; 4246 HAETAE_SOUL_REAPER, 4248 HAETAE_SOUL_REAPER_B: **proposta, a confirmar** (sem cópia em `WeaponAction.js`; família Soul Reaper pelo nome) |
| 16 Sage | 4017, 4039, 4067, 4074, 4103 | 4261 ELEMENTAL_MASTER, 4274 ELEMENTAL_MASTER_RIDING, 4341 SORCERER_2ND |
| 10 Blacksmith | 4011, 4033, 4058, 4064, 4086, 4087, 4100, 4112 | 4253 MEISTER, 4266 MEISTER_RIDING, 4279 MEISTER2, 4333 MECHANIC_2ND, 4347 MECHANIC2_2ND |
| 18 Alchemist | 4019, 4041, 4071, 4078, 4107 | 4259 BIOLO, 4272 BIOLO_RIDING, 4339 GENETIC_2ND |
| 11 Hunter | 4012, 4034, 4056, 4062, 4084, 4085, 4098, 4111 | 4257 WINDHAWK, 4270 WINDHAWK_RIDING, 4278 WINDHAWK2, 4337 RANGER_2ND, 4346 RANGER2_2ND |
| 17 Rogue | 4018, 4040, 4072, 4079, 4108 | 4260 ABYSS_CHASER, 4273 ABYSS_CHASER_RIDING, 4340 SHADOW_CHASER_2ND |
| 12 Assassin | 4013, 4035, 4059, 4065, 4101 | 4254 SHADOW_CROSS, 4267 SHADOW_CROSS_RIDING, 4334 GUILLOTINE_CROSS_2ND |
| 15 Monk | 4016, 4038, 4070, 4077, 4106 | 4262 INQUISITOR, 4275 INQUISITOR_RIDING, 4342 SURA_2ND |
| 19 Bard | 4020, 4042, 4068, 4075, 4104 | 4263 TROUBADOUR, 4276 TROUBADOUR_RIDING, 4343 MINSTREL_2ND |
| 20 Dancer | 4021, 4043, 4069, 4076, 4105 | 4264 TROUVERE, 4277 TROUVERE_RIDING, 4344 WANDERER_2ND |
| 23 Super Novice | 4045, 4190, 4191 | 4307 HYPER_NOVICE, 4314 HYPER_NOVICE_RIDING |
| 24 Gunslinger | 4215, 4228, 4229 | 4306 NIGHT_WATCH, 4313 NIGHT_WATCH_RIDING |
| 25 Ninja | 4211, 4212, 4222, 4223, 4224 | 4304 SHINKIRO, 4305 SHIRANUI, 4311 SHINKIRO_RIDING, 4312 SHIRANUI_RIDING |
| 4049 Soul Linker | 4227 | |
| 4218 Summoner | 4220; 4219 (`JOB_DUMMY4219` do Hercules, DO_CART_SUMMONER1 do roBrowserLegacy, uma cópia de DO_SUMMONER): **proposta, a confirmar** | 4308 SPIRIT_HANDLER, 4315 SPIRIT_HANDLER_RIDING1 |
| 4046 Taekwon: `Attack2` para toda arma (observado pelo dono, 2026-11-23, D22; o roBrowserLegacy não tem linha para nenhum deles) | 4047, 4048, 4225, 4226, 4238, 4239, 4241 | 4243 STAR_EMPEROR2, 4244 STAR_EMPEROR2_B, 4245 HAETAE_STAR_EMPEROR, 4247 HAETAE_STAR_EMPEROR_B, 4302 SKY_EMPEROR, 4309 SKY_EMPEROR_RIDING, 4316 SKY_EMPEROR2: **proposta, a confirmar** (sem entrada em `WeaponAction.js`; Star e Sky Emperor tocam `Attack2`, D22) |
| 4351 Druid (linhas próprias, T10.3) | | 4352 DRUID_B, 4353 KARNOS, 4354 KARNOS_B, 4355 ALITEA, 4358 DRUID_RIDING, 4359 KARNOS_RIDING, 4360 ALITEA_RIDING |
| eles mesmos, sem linha: `Attack1` | 4050 Gangsi, 4051 Death Knight (spec: deliberadamente); 4052 Dark Collector, 22 Wedding, 26 Xmas, 27 Summer e os outros jobs de traje (dono, 2026-11-23, D26); qualquer id não listado | 4356 WEREWOLF, 4357 WERERAPTOR: **proposta, a confirmar** (sem entrada em `WeaponAction.js`); marcadores 4331, 4350, 4361 |

## Projéteis por atacante (plano §4.7, `ProjectileRules`)

Pista: roBrowserLegacy, lido em 2026-11-23:
- `src/DB/Monsters/AttackEffectTable.js`: seus ids de job;
- `Engine/MapEngine/Entity.js` `onEntityAction`;
- `src/Renderer/Effects/ArrowFlight.js`: voo `8 × 24 ms × min(1, cells × 5 / 40)`, o mesmo dos settings acima.

**Jogadores.** Uma flecha para o tipo arco (11). Crossbow, arbalest, kakkung, hunter bow e bow of Rudra têm todos o arco como tipo base.
- Armas de fogo, shuriken, chicotes e instrumentos: nenhuma.
- O roBrowserLegacy também varia o hit frame em alguns casos especiais (5,85, 5,75, 3,0) que ele não nomeia. Aqui é 6, e 4 para o chicote (T9.3, filmagem B: o arco mediu 5,8, provavelmente o 5,85 do roBrowserLegacy).

**Monstros e mercenários com flecha.** Uma linha para cada id de job na tabela (44 ids):

| Monstros | Ids de job |
|---|---|
| archer skeleton | 1016, 1420, 3034, 3445, 3763 |
| orc archer | 1189, 1473, 1982, 3130, 3900 |
| goblin archer | 1258, 1577 |
| raydric archer | 1276, 1453, 2469, 3144, 20368, 20578, 21010 |
| kobold archer | 1282, 1455, 2287, 2784 |
| archer guardian | 1285 |
| gargoyle | 1253, 1597, 2826, 2827, 3197, 3435, 10070, 20369, 21028, 22256 |
| mercenários arqueiros | 6017 a 6026 |

**Monstros com um projétil próprio** (`Other`). São lançados e cronometrados aqui, e desenhados pela SPEC-0013. 29 ids:

| Monstros | Ids de job |
|---|---|
| parasite | 1500, 1555, 2720, 21005 |
| stone shooter | 1495, 20274, 20999 |
| wootan shooter | 1498, 20275, 20279 |
| live peach tree | 1410, 1550, 2775 |
| evil cloud hermit | 1412, 1531, 2935, 21023 |
| ragged zombie | 1865, 20371, 21574 |
| poton canon | 1664, 1683, 1724, 1665, 1666, 1667 |
| lady tanee | 1688, 3288, 20238 |

**Não são projéteis.** O mesmo arquivo lista efeitos que aparecem no alvo: mandragora, hydra, odium, drosera, mavka e entweihen. Eles são `None` aqui, para a SPEC-0013.

Não está na pista: a altura do projétil, e se ele segue um alvo em movimento. Ele toma as posições mostradas até o seu lançamento e voa em linha reta depois: confirmado para a flecha de um jogador (B shot 11, eventos 2 e 5); a flecha de um monstro (shot 12) não foi gravada.

Imagem da flecha (B, `B_arrowpicture_22-39-21_10.74s.jpg`, nova, nada a mudar): uma haste fina marrom com ponta e pena branco-acinzentadas, cerca de 85 px de comprimento no zoom padrão, desenhada sobre os sprites que cruza, sua cauda no corpo do arqueiro no primeiro quadro.

## Números (plano §4.8)

| Setting | Valor | Source | Measured (shot, quadros) |
|---|---|---|---|
| `NumberMs` | 1.500 ms (normal, crítico) | pista: `Damage.js` | como a pista, confirmado: A shot 1, `22-32-58` f1059 a f1142 visível (1,40 s), sumido f1144; os números em 21,2 s e 35,9 s parecem iguais. Críticos (shot 2): só C, não cronometrados |
| `NumberScaleStart`, `NumberScaleEnd`, `NumberShrinkMs` | **4 → 1, smooth-step ao longo de 400 ms, depois 1 até o fim** (era 4 → 0 ao longo da vida) | filmagem A, D34 | A shot 1, f1059 a f1082: altura do dígito 78, 75, 62, 47, 40, 28, 20 px em 0, 0,05, 0,12, 0,18, 0,25, 0,32, 0,39 s (escala 4, 3,85, 3,18, 2,41, 2,05, 1,44, 1,03), depois cerca de 20 px até o fim; o mesmo tamanho final em mais 6 números (`A_number_drift_births`). Smooth-step ao longo de 400 ms se ajusta dentro de 0,32 de escala (350 ms deixa 0,6 em 0,25 s) |
| `NumberDriftX` | **3,1 células para +x, desacelerando: `3.1 · sin(π t / 2)`** (era 4, linear) | filmagem A, D34; o sinal como a pista | A shot 1, f1059 a f1142: x 983, 1053, 1072, 1110, 1132, 1136 em 0, 0,52, 0,66, 0,96, 1,16, 1,40 s = +153 px (3,1 células), desacelerando; um 244 vermelho no jogador (A `22-47-07` f416 em diante) derivou 135 px até 1,07 s, também desacelerando. **Sinal: como a pista, amostras mistas**: 5 de 6 números de monstro para +x, os números do jogador para −x (A, regra 4) |
| `NumberDriftY`, `NumberHeightBase`, `NumberHeightAmplitude` | 4 células para −y ao longo da vida; `2 + 5 · sin(−π/2 + π(0.5 + 1.5 t))` células | pista: `Damage.js` | como a pista: o pico a um terço da vida e a queda mais rápida confirmados (A shot 1: y do centro 511, 457 em 0,52 s, 507, 566, 705 em 1,40 s; a base dos dígitos 83 px para cima e depois cerca de 250 px para baixo); a amplitude não pode ser convertida, uma célula de altura não é mensurável à parte de uma célula do chão, e a única amostra do jogador subiu menos (35 px). O centro do número ao nascer estava nos pés do poring (n = 1, não aplicado) |
| alpha | `1 − t` | pista: `Damage.js` | como a pista, aproximadamente: A shot 1, a olho: sólido até cerca de 0,7 s, metade em 1,0 s, cerca de 0,3 em 1,2 s, invisível em 1,40 s; não medido |
| `MessageMs` (miss) | **1.500 ms** (era 800, miss e lucky) | filmagem A, D34 | A shot 3: Miss branco f1388 a f1466 (1,31 s visível), Miss vermelho f1005 a f1092 (cerca de 1,4 s), ambos desvanecendo linearmente a partir do alpha 1, então cerca de 1,5 s no total |
| `MessageScale` | 0,5, constante | pista: `Damage.js` | como a pista, confirmado constante: A shot 3, 45 x 14 px do primeiro ao último quadro (2 amostras) |
| `MessageHeightStart`, `MessageHeightEnd` (miss) | **0,4 → 3,5 células, uma subida constante, sem deriva em x** (era 3,5 → 7) | filmagem A, D34 | A shot 3: o Miss branco começa cerca de 20 px acima dos pés do poring (centro 495, pés 515: 0,4 célula) e sobe 100 a 110 px/s a velocidade constante (488 a cerca de 358 em 1,3 s, 2,6 células), x 862 a 904 sem deriva; 2 amostras. 105 px/s ao longo de 1,5 s = 3,1 células, a 50 px por célula |
| miss: sobre quem | **sobre a unidade que errou (o atacante)**, com tom como um número sobre ela: branco sobre um monstro, vermelho sobre um jogador (era: sobre o alvo) | filmagem A, dono 2026-11-23 (D31) | A shot 3: Miss branco sobre um poring que errou o acólito parado (`22-32-58` 23,4 s), Miss vermelho sobre o acólito quando seu golpe errou a pupa (53,5 s, 54,0 s) e um poring (16,9 s, 17,4 s); Miss brancos da Medusa (`22-47-07`); C `crit` f1214 a f1224: Miss vermelho sobre o personagem próprio. Muitos Miss estão vivos ao mesmo tempo (até 3, A) |
| `LuckyMs`, `LuckyHeightStart`, `LuckyHeightEnd` | 800 ms, 3,5 → 7 células, sobre a unidade que esquiva (o alvo) | pista: `Damage.js` (os antigos valores do miss, agora settings próprios) | como a pista, n = 1: A shot 3, `22-47-07` f361 a f394: "LUCKY!!" sobre a cabeça do Arcebispo, cerca de 0,55 s, sem subida. Uma amostra: não aplicada |
| `TotalMs` | **2.500 ms**, acima do alvo (era 3.000) | filmagem C, D32 | C shot 5, `dual`: 1261 de f184 a cerca de f336 (2,53 s), quase parado; n = 1, Classic |
| `TotalHeight`, `TotalScale`, `TotalScaleStart`, `TotalGrowMs` | 7 células; **1,5, crescendo de 0,6 ao longo de 100 ms a cada atualização** (era 2, constante) | filmagem C, D32 (`TotalHeight`: primeiro valor) | C shot 5, `dual` f168 a f172: o primeiro quadro de cada total cerca de 0,4 de seu tamanho final, crescido em cerca de 6 quadros, final cerca de 1,5 vez uma parte; altura: cerca de 80 px acima da cabeça do monstro numa gravação de celular com outro zoom, não convertida: `TotalHeight` permanece o primeiro valor |
| imagens de miss e lucky | `msg` 0 (miss), 4 e 5 (lucky); o miss com tom como um número sobre a unidade que errou | pista, plano §4.8; tom e lugar: filmagem A (D31) | confirmado: A shot 3, branco com contorno cinza sobre um monstro, vermelho escuro sobre o acólito |
| fundo crítico | `msg` 3 atrás dos dígitos, na metade da escala do número | pista, plano §4.8 | como a pista: C shot 2 (Classic, `crit` f1226, a188): uma explosão estrelada laranja-avermelhada atrás de dígitos amarelos, cerca de 1,3 vez a largura do número; não está na filmagem do dono |
| `DigitSpacingPx` | 2 px | pista: `Damage.js` | como a pista: não decidível, A: o avanço é 23,3 px por unidade de escala mas a largura do sprite do dígito na tela é desconhecida |
| `NumberOnMonster` | branco | pista: `Damage.js` | como a pista, confirmado: A shot 1, branco com contorno escuro (`26`, `23`, muitos); C também branco |
| `NumberOnPlayer` | vermelho | pista: `Damage.js` | como a pista, confirmado: A shot 4, `244` vermelho (`22-47-07` f416), `1` vermelho no acólito (25 s, 45,5 s) |
| `NumberCritical` | (0,9, 0,9, 0,15), sobre o fundo crítico `msg` | pista: `Damage.js` | como a pista: C shot 2 (Classic) parece amarelo totalmente saturado, baixa confiança (vídeo de celular, JPEG); não está na filmagem do dono |
| `NumberTotal` | (0,9, 0,9, 0,15): o total do multi-hit, amarelo-esverdeado; as partes mantêm `NumberOnMonster` / `NumberOnPlayer` | dono, 2026-11-23 (D28) | como D28: C shot 5, amarelo vivo, a cor do crítico sem seu fundo; partes brancas (`dual` f162, f168) |
| `NumberHeal`, `HealStartScale`, `HealShrinkMs`, `HealRiseSpeed`, `HealHeight`, `HealLifeMs`, `HealFadeMs` | `NumberHeal` (0,1, 0,9, 0,1): o número de cura da SPEC-0015, verde (`NumberKind.Heal`). Movimento próprio, não o arco do dano (SPEC-0015 D16): surge em `HealHeight` 1 célula com escala **3** (3x um número de dano em repouso), encolhe até a escala normal (`NumberScaleEnd`) em **350 ms** (smooth-step), sobe a **0,7 célula/s** (~35 px/s a 2560x1424 com 50 px por célula, como a subida do miss), vida **2.300 ms**, esmaece linearmente nos últimos **400 ms** | filmagem A `22-47-07` f492 (cor); vídeo do dono 2026-12-06, 2560x1424 (movimento, Heal em si mesmo duas vezes); SPEC-0015 FR-8, D16 | valores aproximados, o responsável confirma no jogo; `HealHeight` (meio do corpo) é uma escolha, não medida |
| tamanho do número | pixels do sprite / pixels por unidade × escala, no mundo (dá zoom com ele) | pista: `Damage.js` | como a pista: tamanho de mundo ou de tela não decidível, o zoom não muda em nenhum vídeo (B) |
| ordem | após as unidades, sem teste de profundidade, mais novo sobre mais antigo | pista, plano §4.8 | como a pista, confirmado: A shot 1 f1059 (o número 4x sobre o poring, o acólito e o efeito de acerto); C (`dual`, a188): os números se sobrepõem, mais novo sobre mais antigo, sem empilhar |
| números de cura | `NumberKind.Heal` (SPEC-0015 FR-8) mostra a quantidade com `NumberHeal` e o movimento próprio da linha `NumberHeal` (D16); um `DAMAGE` básico com dano < 0 continua sem mostrar nada (H11) | H11; SPEC-0015 | A `22-47-07` f492: um `244` **verde**; o movimento vem do vídeo do dono (2026-12-06) |
| `NumberCapacity`, `MaxDigits` | 512 números, 10 dígitos | escolha do plano (FR-12) | não exibido |

## Barras (plano §4.8)

| Setting | Valor | Source | Measured (shot, quadros) |
|---|---|---|---|
| `HpBarPx` | 60 × 5 pixels de tela | pista: `EntityLife.js` | como a pista, confirmado: A shot 10, `22-32-58` f1062: 60 de largura com a moldura de 1 px, 5 linhas; 3 quadros |
| `HpSpBarPx` | 60 × 9 pixels de tela (HP e SP próprios) | pista: `EntityLife.js` | como a pista, confirmado: A shot 10, f1062 linhas 554 a 562: borda, 3 HP, divisor, 3 SP, borda; 3 quadros |
| `BarBelowFeet` | 0,5 célula | pista: `EntityLife.js` | como a pista, uma amostra contra: A f1062, o espaço parece cerca de 0,2 célula (0 a 14 px sob os pés do poring, 2 a 6 px sob os sapatos do acólito), mas a linha dos pés é difícil de ler |
| `BarLowShare` | 25 % | pista: `EntityLife.js` | como a pista: não visível, nenhuma barra baixa na filmagem |
| `BarFrame` | `#10189c` | pista: `EntityLife.js` | como a pista, dentro do erro de cor do vídeo: A, `#0015a3` |
| `BarEmpty` | `#424242` | pista: `EntityLife.js` | como a pista: parte vazia escura vista (A shot 10), não medida |
| `OwnHp`, `OwnHpLow` | `#10ef21`, `#ff0000` | pista: `EntityLife.js` | `OwnHp` como a pista, dentro do erro de cor do vídeo (A f1062: `#1fff20`); `OwnHpLow` como a pista, não visível |
| `OwnSp` | `#1863de` | pista: `EntityLife.js` | como a pista, dentro do erro de cor do vídeo (A f1062: `#2763da`) |
| `MonsterHp`, `MonsterHpLow` | `#ff00e7`, `#ffff00` | pista: `EntityLife.js` | `MonsterHp` como a pista, magenta confirmado (A, 3 quadros); `MonsterHpLow` como a pista, não visível |
| quando a barra de um monstro aparece | com o primeiro informe de HP do servidor (FR-7) | FR-7, H10 | consistente: A `22-32-58` f1052, 0,15 s após o clique e antes do número: nada a mudar |
| `BarCapacity` | 512 | escolha do plano (FR-12) | não exibido |

## Entrada e restart (plano §4.10, §4.11)

| Setting | Valor | Source | Measured (shot, quadros) |
|---|---|---|---|
| `HoldAttackMs` | 300 ms | escolha do plano | como escolha do plano: shot 14 (clique, ctrl + clique, hold, `/noctrl`) confirmado pelo dono jogando o jogo em 2026-11-23 (revisão da spec do FR-16); não está na filmagem (A: nenhuma amostra de manter ou soltar) |
| `PickMinPx` | 24 pixels de tela | escolha do plano | como escolha do plano: shot 14 confirmado pelo dono jogando o jogo em 2026-11-23; não está na filmagem |
| `RestartTimeoutMs` | 3.000 ms | escolha do plano | não exibido |
| rótulos e ordem do prompt de restart | "Go to saved area", depois "Return to game" | T0.4 (dono) | captura de tela do dono do cliente original, 2026-11-23 (`evidence/T0.4/restart-prompt-original.png`); se o original mostra a mesma janela na morte, e seu comportamento de Esc/fechar, não estão na captura |
| título da janela do prompt de restart | "Game setting window". O sufixo "(251-437)" do original **não é implementado** (provavelmente um id de mensagem ou sufixo de depuração; não confirmado) | T0.4 (dono) | mesma captura de tela |
| janela do prompt de restart | cerca de 280 px de largura, uma barra de título azul para branco de cerca de 17 px de altura, corpo branco, dois botões empilhados de largura total de cerca de 215 x 20 px com degradê cinza-claro e cantos arredondados; USS simples (`RestartPrompt.uss`), centralizado, sem imagens extraídas (D8); estilo aproximado (ajustado a olho, aparência com mouse sobre e posição na tela não estão na captura) | T0.4 (dono) | mesma captura de tela |

## Regras e surpresas (T9.3, da filmagem)

1. **Um miss pertence ao atacante** (D31): o número vai sobre o alvo, o Miss sobre quem errou; "LUCKY!!" sobre a unidade que esquivou.
2. **A escala de um número é 4 → 1, depois fixa em 1** (D34), não 4 → 0.
3. **Um Miss vive cerca de 1,5 s e sobe a velocidade constante** sem deriva em x (D34).
4. **O total do multi-hit é uma soma corrente** desde a primeira parte, substituída a cada parte e no número da segunda mão (D32); as partes ficam a 100 ms uma da outra com segunda mão, 200 ms sem (D36).
5. **O número da flecha de um jogador fica em lançamento + 192 ms qualquer que seja a distância** (D33); a flecha some antes para um alvo próximo.
6. **O ciclo de ataque é o do servidor.** No Short de adaga dupla (C, ASPD 172) o ciclo é cerca de 533 ms contra um `amotion` de 280 ms. Isso não é surpresa e não é um `attackMT` dobrado: o ciclo observado é o `ADelay` do servidor, que é 2 × `amotion` (o Hercules envia `amotion` como `attackMT`); com 188 ASPD (katar) o mesmo. Este cliente usa o valor do pacote, nunca uma fórmula. Nenhum código.
7. **Números verdes são curas** (A `22-47-07` f492): da SPEC-0015, com movimento próprio (surgem 3x maiores, encolhem em 350 ms, sobem devagar e esmaecem, D16); nada é desenhado aqui para um dano negativo.
8. **O arco de corte branco e as faíscas no acerto** (A, B) são um efeito de acerto: da SPEC-0013 (plano §4.8), não desenhado aqui.
9. **Momento do acerto de golpes à distância e de chicote.** O número do arco vem em `At + 0,56 × attackMT` (lançamento + 192, que este cliente faz, D33); o do chicote cerca de 84 ms após o chicote se desenrolar com `attackMT` 380 (B). O momento do acerto corpo a corpo permanece `At + attackMT` (FR-4, dono 2026-11-23); o número precoce do chicote é uma questão para a spec (BACKLOG).
10. **Katar (C, só Classic):** dois críticos por ataque, o pequeno 83 a 100 ms após o grande; aqui o segundo número é `LeftDamage` em `LeftHandMs` 350. Não está na filmagem do dono (BACKLOG).

## Constantes de timing do roBrowserLegacy (D36)

Fonte: roBrowserLegacy master, `src/Engine/MapEngine/Entity.js` `onEntityAction` (lido em 2026-11-23, citado por um agente leitor).

| roBrowserLegacy | Valor | Nosso |
|---|---|---|
| `C_MULTIHIT_DELAY` (`PLUSATTACKED_MOTIONTIME`) | 200 ms | `MultiHitNoLeftMs` 200 (o intervalo sem mão esquerda); metade dele, 100, é `MultiHitMs` (com mão esquerda) |
| golpe único, número | em `attackMT` | momento do acerto `At + attackMT` (FR-4) |
| golpe único, mão esquerda | `attackMT + 200 × 1.75` = 350 após o acerto | `LeftHandMs` 350 |
| multi-hit num monstro, números das partes | `attackMT` e `attackMT + C/2` (+100) com mão esquerda, `attackMT + C` (+200) sem | `i × MultiHitMs` com mão esquerda, `i × MultiHitNoLeftMs` sem |
| total do multi-hit | `attackMT + 200`, ou `attackMT + 350` com mão esquerda | um total corrente a cada parte e na segunda mão (D32); não é a mesma regra, a filmagem C decidiu |
| dano recebido de um multi-hit | disparado por acerto em `attackMT + C × i` | cada parte começa seu próprio dano recebido no tempo de seu número |
| morte de um multi-hit | o último acerto + 200 ms | `HurtBeforeDeathMs` 250 após o último momento de acerto (H9) |
| `AVG_ATTACK_SPEED` | 432 ms (o `attackMT` padrão) | nenhum: o valor do pacote é sempre usado |
| `MAX_ATTACKMT` | 864 ms (`attackMT` é limitado a ele) | **nenhum: este cliente não limita o momento do acerto** (plano D3, sem limite). Uma diferença, nenhum código |

A velocidade de ataque entra apenas por `attackMT` (o valor do pacote, que define o momento do acerto e a velocidade da animação aqui); todo intervalo acima é uma constante, não escalada por ele.

## Notas do dono sobre a filmagem (2026-11-22)

O dono gravou cinco vídeos do cliente original: `Ragnarok 2026-11-22 22-*.mp4`. O T0.3 os mapeou nos shots do plano §6.3 (`evidence/T0.3/`) e o T9.3 preencheu as colunas **Measured** a partir deles. O que o dono anotou:

1. **Porings e uma pupa.**
   - Golpes próprios e um golpe recebido; um miss de um poring; um miss próprio na pupa.
   - Em alguns ataques cancelados o poring ainda recebeu o dano enquanto o personagem se afastava ou parava.
   - Após uma morte o personagem voltou à pose idle de combate; provavelmente um item foi coletado.
   - O miss de um monstro é mostrado sobre o monstro em branco; o miss próprio é mostrado sobre o personagem próprio em vermelho.
2. **Um lunatic.** Ele acerta e erra com frequência, o personagem não responde, e o lunatic o mata.
3. **Arco contra um roween** (classe odalisque), a várias distâncias.
4. **Chicote contra um roween e anopheles.** Alguns críticos, ataques mais rápidos.
5. **Medusa.** Muitos misses, algumas skills, um ataque no final.

A janela de status com ASPD é visível em todo vídeo.
