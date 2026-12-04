# TASKS-0011: Combat

| | |
|---|---|
| **Implements** | [plan.md](plan.md) (rev. 2026-11-23) → [spec.md](spec.md) (rev. 2026-11-23) |
| **Status** | Implemented (2026-11-23, T9.6; aprovado pelo dono; dono, 2026-11-23: revisão com a fase 10 para o FR-15 e a revisão do plano; tasks marcadas inalteradas; versão anterior aprovada pelo dono em 2026-11-22) |

**Como usar este arquivo**
- Trabalhe no branch `feature/0011-combat`. Faça as tasks **em ordem**, exceto T0.3 e T0.4: elas esperam pelo dono e não bloqueiam as fases 1 a 8; a fase 9 não fecha sem elas.
- Uma task = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0011): T3.3 approach the target` (CLAUDE.md §1.4).
- Cada task lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e relatar a evidência (comando + resultado).
- Os testes vêm antes da implementação. Uma task de "testes" é commitada com seus testes marcados `[Ignore("pending Tn")]`; a task de implementação remove o atributo e os testes devem passar. "Testes, depois implementação" numa task significa um commit contendo ambos.
- Pelo Unity MCP, rode os testes em grupos (BACKLOG: uma execução completa excede o timeout da ferramenta). Testes marcados `NeedsData` são ignorados com uma mensagem quando seus dados estão ausentes.
- "Sem novos warnings" é verificado em `Logs/Editor.log` após um refresh, não no console.
- Os caminhos são relativos a `Uninarok-client/Assets/` salvo quando escritos por inteiro. Nomes de classes e contratos estão em `plan.md` §4; não os redesenhe aqui. Se uma verificação mostrar que uma regra do plano está errada, pare e atualize `plan.md` primeiro com uma nota em Decisions.
- Valores marcados *(pista)* no plano são implementados como settings ou linhas de tabela com esse valor e corrigidos no T9.3.
- Os documentos de referência são atualizados no mesmo commit do código que descrevem: docs de pacotes e `INDEX.md`, `combat-reference.md`, o `README.md` das fixtures.
- A evidência vai para `docs/specs/0011-combat/evidence/` e é linkada do relatório da task. O código descartável é apagado quando sua task termina.
- As importações não commitadas de int_land e iz_int na árvore de trabalho ficam fora de todo commit (plano §7).
- Problemas não relacionados vão para `docs/specs/BACKLOG.md` como uma linha cada.

---

## Fase 0: Preparar

- [x] **T0.1** Verificar todo pacote do plano §4.1 contra o Hercules para o PACKETVER 20220406. (FR-1, FR-2, FR-3, FR-5, FR-8, FR-9, FR-10, FR-11)
  ID, tamanho e layout em `packets_struct.h`/`clif.cpp`; as amostras nas capturas da SPEC-0010; os códigos de resultado de `ITEM_PICKUP_ACK`; que `0x00B1` não é enviado.
  *Done when:* uma tabela de resultados está no plano §4.1 (uma nota em Decisions para qualquer diferença).

- [x] **T0.2** Estender o plugin `uninarok_pathdump`. (FR-1, FR-3, FR-13)
  HP e HP máximo por monstro nas linhas de visão, uma linha `S` por segundo com HP, SP, níveis e EXP do jogador; uma flag de linha de visão (`path->search_long`, `CELL_CHKWALL`) por par nas fixtures de caminho, que são refeitas com as mesmas sementes.
  *Done when:* o plugin compila e carrega; os três arquivos de caminho diferem dos commitados apenas na nova flag e os testes do pathfinder da SPEC-0010 ainda passam neles; uma amostra das novas linhas está no relatório; `docs/specs/0010-world-session/fixtures/README.md` descreve ambos os formatos.

- [x] **T0.3** Dono: gravar a filmagem de referência; depois medi-la. (FR-2, FR-4 a FR-7, FR-9, FR-10, FR-14)
  Os 17 shots do plano §6.3. A filmagem do dono de 2026-11-22 (`C:\Users\catdo\Videos\Captures`, quatro arquivos, listados no plano §6.3) cobre os shots 1, 3, 4, 11, 13, 14, 16 e 17 em parte; o dual wield (shots 5, 6) vem de três YouTube Shorts que o dono nomeou, como arquivos que o dono fornece. A marca do FR-16 (shot 17) também é medida aqui.
  *Done when:* toda linha de `combat-reference.md` (T4.1) tem um valor medido ou "como a pista", com os números de shot e quadro, e os quadros usados estão em `evidence/`.

- [x] **T0.4** Dono: o prompt de restart do cliente original. (FR-8)
  Os rótulos, sua ordem, uma captura de tela, Esc e fechar; as imagens `esc_*.bmp` se puderem ser extraídas.
  *Done when:* rótulos, ordem e layout estão em `combat-reference.md`, e se as imagens existem (D8).

## Fase 1: Pacotes

- [x] **T1.1** Escrever os novos docs de pacotes e atualizar os existentes. (FR-1, FR-2, FR-3, FR-5, FR-8, FR-10, FR-11)
  Novos: `ATTACK_TOO_FAR`, `ATTACK_RANGE`, `ACTION_FAILURE`, `LONG_PARAMETER_CHANGE`, `EXP_GAIN`, `RESURRECTION`, `STOP_ATTACK`. Existentes: `DAMAGE` (tipos, tempos), `UNIT_ACT` (ação 1), `PARAMETER_CHANGE` (vars), `ITEM_PICKUP_ACK` (resultados), `UNIT_HP` (nunca enviado), `UNIT_MOVE_ENTRY` (HP reenviado, não no máximo), `REQUEST_ACT`, `PICKUP_ITEM`, `RESTART`.
  *Done when:* todo doc segue Packet-Implementation.md com o layout do T0.1; `INDEX.md` e `CATALOG.md` os listam.

- [x] **T1.2** Testes, depois structs: `DAMAGE`, `LONG_PARAMETER_CHANGE`, `EXP_GAIN`. (FR-1, FR-5, FR-11, FR-12)
  *Done when:* os testes de tamanho e decodificação passam (amostras reais das capturas), cada um não deixa nenhum byte sem ler, e 1.000 decodificações de `DAMAGE`, `PARAMETER_CHANGE` e `LONG_PARAMETER_CHANGE` alocam 0 B.

- [x] **T1.3** Testes, depois structs: `ATTACK_TOO_FAR`, `ATTACK_RANGE`, `ACTION_FAILURE`, `RESURRECTION`; `UNIT_ACT.TargetId`. (FR-2, FR-3, FR-8, FR-9, FR-10)
  *Done when:* os testes de tamanho e decodificação passam, os testes de sentar e levantar de `UNIT_ACT` também.

- [x] **T1.4** Testes, depois structs: `STOP_ATTACK`, `PICKUP_ITEM`, `RESTART`, as constantes de `REQUEST_ACT`. (FR-2, FR-3, FR-8, FR-10)
  *Done when:* os testes de golden-byte e tamanho passam.

- [x] **T1.5** Gravar as lutas do plano §6.2. (FR-1, FR-13)
  No servidor local com o capture tee e o plugin do T0.2; um script descartável envia as requisições. O segundo cliente de (d) foi movido para T1.6 (2026-11-23: precisa do segundo jogador de Multiplayer Play Mode do dono).
  *Done when:* as capturas (a) a (d) e suas linhas do servidor estão em `fixtures/` com um `README.md`, e nenhuma contém o nome da conta nem a senha (pesquisado).

- [x] **T1.6** ~~Gravar (e), o segundo cliente.~~ **Removida pelo dono, 2026-11-23**: o dono roda ambos os clientes e compara à mão.

## Fase 2: Estado de combate

- [x] **T2.1** Testes para `Blow`, o estado de combate do modelo e `OwnStatus` (plano §4.2). (FR-1, FR-5, FR-9)
  *Done when:* os testes `Blow_*`, `WorldModel_*` e `OwnStatus_*` do plano §6.1 existem, compilam e estão ignorados como pendentes.

- [x] **T2.2** `Blow`, os campos de `Entity`, `SetHp`, `Strike`, `ClearTargets`, `Feigning`, `RESURRECTION` no modelo. (FR-1, FR-4, FR-9)
  *Done when:* os testes `Blow_*` e `WorldModel_*` do T2.1 passam, os testes do modelo da SPEC-0010 também.

- [x] **T2.3** `OwnStatus` e os handlers de status, HP, dano e ressurreição da sessão (plano §4.2, §4.3). (FR-1, FR-5, FR-7, FR-9, FR-11)
  *Done when:* os testes `OwnStatus_*` passam; tratar 1.000 pacotes de dano e status após o aquecimento aloca 0 B.

- [x] **T2.4** `WorldSession_CombatReplay_*` nas capturas do T1.5. (FR-1, FR-13)
  *Done when:* HP, SP, níveis e EXP próprios e o HP de todo monstro danificado são iguais às linhas do servidor ao fim de cada captura.

## Fase 3: Combate próprio

- [x] **T3.1** Testes, depois implementação: `IWalkGrid.BlocksSight`, `HerculesPathfinder.LineOfSight`, `AttackRange` (plano §4.4). (FR-3, FR-10, FR-13)
  *Done when:* os testes `AttackRange_*` e `LineOfSight_MatchesServer_<map>` passam (30.000 pares), os testes do pathfinder da SPEC-0010 também.

- [x] **T3.2** Testes para `OwnCombat` (plano §4.5). (FR-2, FR-3, FR-10)
  *Done when:* todo teste `OwnCombat_*` do plano §6.1 existe, compila e está ignorado como pendente.

- [x] **T3.3** `OwnCombat`: atacar e aproximar. (FR-2, FR-3)
  *Done when:* os testes de clique, aproximação, alvo se move e alvo morre passam.

- [x] **T3.4** `OwnCombat`: longe demais, silêncio, sem munição, clique no chão, cancelar. (FR-2, FR-3, FR-8)
  *Done when:* os testes de ataque restantes passam, os testes `OwnCharacter_*` da SPEC-0010 também.

- [x] **T3.5** `OwnCombat`: pickup. (FR-10)
  *Done when:* os testes `OwnCombat_PickUp_*` passam.

## Fase 4: Timeline

- [x] **T4.1** `CombatSettings` com os primeiros valores, e `combat-reference.md`. (FR-4, FR-6, FR-7, FR-14)
  *Done when:* `Settings/World/CombatSettings.asset` existe; todo valor do plano §4.5 a §4.9 é um campo dele ou uma linha de tabela, e uma linha de `combat-reference.md` com sua fonte.

- [x] **T4.2** Testes para `CombatTimeline` (plano §4.6). (FR-4, FR-5, FR-9, FR-10)
  *Done when:* todo teste `CombatTimeline_*` do plano §6.1 existe, compila e está ignorado como pendente.

- [x] **T4.3** `CombatTimeline`: momentos de acerto e movimentos. (FR-4)
  *Done when:* os testes da linha FR-4 do plano §6.1 passam.

- [x] **T4.4** `CombatTimeline`: tipos de golpe e números. (FR-5, FR-6)
  *Done when:* os testes da linha FR-5 do plano §6.1 passam.

- [x] **T4.5** `CombatTimeline`: morte após o acerto, movimento de pickup. (FR-9, FR-10)
  *Done when:* os testes `_DeathHeldUntilHit`, `_MonsterHurt250`, `_OwnDeath` e `_PickUpMotion` passam.

- [x] **T4.6** Tipos de arma nas tabelas de composição (plano §4.7). (FR-4, FR-14)
  *Done when:* os testes do builder passam (Main Gauche → short sword, um arco, um id desconhecido → 0); o asset é reconstruído e apenas ele mudou.

- [x] **T4.7** Testes, depois implementação: `AttackMotions` (plano §4.7, D7). (FR-4)
  *Done when:* `AttackMotions_Rows` passa; as linhas estão em `combat-reference.md`.

- [x] **T4.8** Testes, depois implementação: `ProjectileRules` e os projéteis da timeline. (FR-13, FR-14)
  *Done when:* os testes `ProjectileRules_*` passam, com um golpe de cada um dos casos (arco, monstro arqueiro, outro, nenhum) pela timeline.

- [x] **T4.9** `Combat_ZeroAllocation_100Fighting`. (FR-12)
  *Done when:* passa: 0 B ao longo de 600 quadros após o aquecimento.

## Fase 5: Unidades e presenter

- [x] **T5.1** Testes, depois implementação: `UnitClock.FitMs`, `UnitView.PlayFor`. (FR-4)
  *Done when:* `UnitClock_FitMs_*` e `UnitView_PlayFor_*` passam, os testes de clock e view da SPEC-0009 também.

- [x] **T5.2** Testes, depois implementação: `PickRect` de unidades e itens no chão. (FR-2, FR-10)
  *Done when:* o rect de um quadro conhecido é igual ao retângulo de suas camadas (teste), está vazio quando nada é mostrado, e não é calculado em quadros sem `Compose`.

- [x] **T5.3** Presenter: movimentos, animação base, morte após o acerto. (FR-4, FR-9, FR-10)
  *Done when:* `WorldPresenter_PlaysMotionThenBase` e `_DeathAfterHurt` passam, `WorldPresenter_ReadsOnly` e o teste de zero alocação também.

- [x] **T5.4** `CatalogWeaponTypes` e a ligação em `WorldBootstrap` (ordem do plano §2, §5). (FR-4, FR-14)
  *Done when:* um id de view, um id de item e um valor desconhecido dão seus tipos (teste); no servidor local ataques e danos recebidos de monstros e jogadores são vistos (clipe).

## Fase 6: Desenho

- [x] **T6.1** Shader `Uninarok/Overlay` e `QuadMesh`. (FR-6, FR-7, FR-12)
  *Done when:* uma malha de teste de 512 quads é escrita a cada quadro com 0 B e mostra sua textura e cores (captura de tela).

- [x] **T6.2** Testes, depois implementação: `NumberMotion` e os números de `CombatOverlay`. (FR-6)
  *Done when:* `NumberMotion_Table` passa; cada tipo é visto no servidor local ou a partir de pacotes de teste (capturas de tela).

- [x] **T6.3** Barras de HP e SP de `CombatOverlay`. (FR-7)
  *Done when:* `_BarsFollowAtFourTurns` e `_BarHiddenAtFullAndWhenDead` passam; um poring atingido mostra sua barra, um MVP nenhuma, as barras próprias encolhem e reabastecem (capturas de tela).

- [x] **T6.4** Converter `sprite/npc/skel_archer_arrow`; `ProjectileView`. (FR-14)
  *Done when:* a flecha de um arqueiro e a de um archer skeleton voam até seus alvos no servidor local, giradas ao longo do voo em quatro giros de câmera (capturas de tela).

- [x] **T6.5** `CombatOverlay_ZeroAllocation_100Numbers300Units`. (FR-12)
  *Done when:* passa.

## Fase 7: Entrada e restart

- [x] **T7.1** Testes, depois implementação: `UnitPicker`. (FR-2, FR-10)
  *Done when:* `UnitPicker_NearestUnit_PlayerHidesMonster` passa, com o personagem próprio, unidades mortas e itens; 300 unidades não alocam nada.

- [x] **T7.2** `OwnInput` e o cursor de ataque (plano §4.10). (FR-2, FR-8, FR-10)
  *Done when:* os testes de entrada passam para clique, ctrl, hold, shift, jogador, NPC, item, chão durante o ataque, e morto; os testes de entrada da SPEC-0010 também; o cursor de ataque aparece sobre um monstro (quadros verificados como imagens).

- [x] **T7.3** `/noctrl`. (FR-2)
  *Done when:* um teste mostra que ele alterna um clique simples para contínuo e de volta, e o diz.

- [x] **T7.4** Testes, depois implementação: `RestartPrompt`. (FR-8)
  *Done when:* os testes `RestartPrompt_*` passam.

- [x] **T7.5** `RestartPromptView` em UI Toolkit. (FR-8)
  Primeiro verifique a entrada do UI Toolkit com um botão num painel vazio no Bootstrap (plano §9).
  *Done when:* `RestartPromptView_TwoButtons` passa; mouse e Esc funcionam no jogo; rótulos do T0.4, ou marcados como provisórios até ele estar feito.

- [x] **T7.6** Morte própria de ponta a ponta. (FR-8)
  *Done when:* no servidor local: morte para monstros, prompt, cliques e giros não enviam nada (trace), fechar e Esc, voltar ao save point vivo com entrada, `@raise` põe o personagem de pé no lugar e fecha o prompt (evidência).

## Fase 8: Ferramentas de desenvolvimento

- [x] **T8.1** `CombatDebugView` (plano §4.12). (FR-11)
  *Done when:* `CombatDebugView_ListsBlowsAsReceived` passa; durante uma luta seus números são iguais ao trace de pacotes (captura de tela e trace).

- [x] **T8.2** Verificação de release. (FR-8, FR-11)
  *Done when:* os scripts do player sem development não contêm nenhum tipo `Uninarok.World.Dev` e contêm `RestartPromptView` (reflexão, comando e resultado no relatório).

## Fase 9: Verificar e fechar

- [x] **T9.1** Verificações ao vivo com um cliente. (FR-2, FR-3, FR-10)
  *Done when:* registrado em `evidence/`: um poring a 8 células atacado 10 vezes, no máximo uma tentativa com resposta de longe demais; um monstro andando seguido e morto; um arco para a 9 células; um NPC da cidade e o personagem próprio nunca atacados; uma poção a 6 células coletada.

- [x] **T9.2** ~~Verificações ao vivo com um segundo cliente.~~ **Removida pelo dono, 2026-11-23**: o dono roda ambos os clientes e verifica à mão.

- [x] **T9.3** Corrigir as pistas com os resultados do T0.3 e T0.4. (FR-2, FR-4 a FR-10, FR-14)
  *Done when:* nenhuma linha de `combat-reference.md` é uma pista pura; settings, tabelas e testes a seguem; cada regra alterada tem uma nota em Decisions.

- [x] **T9.4** ~~Lado a lado com o cliente original.~~ **Descartada pelo dono, 2026-11-23** (plano D37): o cliente original se conecta ao servidor original; adaptar um para o Hercules dá trabalho demais. FR-6, FR-7, FR-14 e FR-16 são verificados contra as medições do T0.3 (T9.3).

- [x] **T9.5** Custo (plano §6.1). (FR-12)
  300 unidades, 100 lutando, 100 números na tela.
  *Done when:* uma captura do profiler em `evidence/` mostra 0 B de GC por quadro da atualização de combate; seu tempo de quadro é registrado (guia 0,5 ms).

- [x] **T9.7** [core] Cores de multi-hit (D28; spec FR-5, FR-6 revisão 2026-11-23). Testes primeiro, um commit: `CombatTimeline_MultiHit_TotalOnlyOverNonPlayer` (um multi-hit sobre um monstro tem as partes e um `Total`; sobre um jogador as partes e nenhum `Total`) e a escolha de cor de `CombatOverlay` (partes brancas sobre um monstro, vermelhas sobre um jogador; `Total` em `CombatSettings.NumberTotal`, (0,9, 0,9, 0,15)). `CombatSettings.NumberTotal` e seu valor no asset; a linha de `combat-reference.md` já está escrita. Feita após a fase 10; não espera pela execução do T9.6. (FR-5, FR-6)
  *Done when:* os novos testes passam, os testes `CombatTimeline_*` e de overlay existentes passam (um teste que esperava um total sobre um jogador é alterado com uma nota); uma captura de tela de um multi-hit sobre um monstro (partes brancas, total amarelo-esverdeado) e sobre o personagem próprio (partes vermelhas, sem total) está em `evidence/`.

- [x] **T9.6** Execução do §5 da spec e fechar a spec. (todos)
  Bootstrap até prt_fild08, 20 monstros com ataque contínuo, seu loot, morte, save point.
  *Done when:* no máximo uma resposta de longe demais por alvo; HP, SP e EXP próprios iguais a `@stats` e `@exp`; a última barra de todo monstro é igual ao seu HP; nenhuma unidade é deixada para trás; spec, plano e tasks são definidos como `Implemented`; as sobras estão em `BACKLOG.md`.

## Fase 10: Revisão 2026-11-23 (FR-15): famílias de jobs e ambas as mãos

Retrabalho e trabalho novo para o plano §4.6, §4.7, §6.1, §7 e §8 (D18, D20 a D27). Faça **antes do T9.6**: a spec não fecha sem esta fase (dono, 2026-11-23: execute agora, antes de T9.1 a T9.5). Tasks marcadas mantêm seus commits; cada retrabalho é uma nova task que nomeia a task que refaz. Test-first: uma task de testes é commitada com `[Ignore("pending Tn.m")]`, e a task de implementação o remove. T10.3 e T10.4 são um commit cada, porque uma assinatura alterada deve compilar com seus chamadores e seus testes.

- [x] **T10.1** [core] Testes para `JobFamilies` em `EditMode/Units`: `JobFamilies_RowJobOf_Table`, `JobFamilies_RowSexOf_SoulReaperMale`, e `JobFamilies_IsAssassinFamily_EveryIdAndNotRogue` estendido com os ids assassin acima de 4242 (plano §6.1, tabela de famílias do §4.7). Commitados com `[Ignore("pending T10.2")]`. (FR-15)
  *Done when:* os três testes existem e compilam e estão ignorados; o resto da suíte `Units` passa inalterado.

- [x] **T10.2** [critical] `JobFamilies`: a tabela ordenada `(job, rowJob, flag)` como um `ReadOnlySpan<byte>` (sem campo estático), `RowJobOf`, `RowSexOf` (bit 0 da flag, D24), `IsAssassinFamily` = `RowJobOf(job) == 12`. Ids acima de 4242 copiados do roBrowserLegacy (`DB/Jobs/JobConst.js`, `WeaponAction.js`), cada um com seu nome de constante num comentário; as escolhas de Crusader montado da D25 registradas por id. Remove o ignore do T10.1. Referência: `combat-reference.md`, "Attack animation": a tabela de famílias (plano §4.7), os ids acima de 4242 marcados "copied from roBrowserLegacy, not run" (D27), a linha masculina de Soul Reaper (D24), a regra `Attack2` de Taekwon (D22). (FR-15, FR-4)
  *Done when:* os três testes `JobFamilies_*` passam; os testes `WeaponHands` e `IsAssassinFamily` da SPEC-0009 passam inalterados; `combat-reference.md` tem a tabela de famílias; Logs/Editor.log não tem novo warning (UAL0010 verificado).

- [x] **T10.3** [critical] Retrabalho do **T4.7** (`AttackMotions`): `NumberOf(rowJob, sex, weaponType)` sem `secondHand` (D21); linhas 25 a 30 encontradas pelo tipo combinado; job 4046 com qualquer arma → `Attack2` (D22); sem linha para Gangsi, Death Knight, Dark Collector, Wedding, Xmas, Summer (D26); linhas de Druid do roBrowserLegacy; `HitFrameOf` recebe os mesmos argumentos. `AttackMotionsTests` reescrito para a lista do FR-15 do plano §6.1: `AttackMotions_Rows` (alterado), `_JobFamilies_EveryWeaponType`, `_TaekwonFamily_Attack2EveryWeapon`, `_SoulReaper_MaleWizardRowEitherSex`, `_NoRowJobs_Attack1`, `_Hands_EachCase`, `_ShieldNeverChangesMotion`. A única chamada em `CombatTimeline` abandona `secondHand` para o projeto compilar. Referência: as linhas de número de ataque em `combat-reference.md`. Um commit (assinatura e seus testes). (FR-4, FR-15)
  *Done when:* os testes `AttackMotions_*` passam (`_Hands_EachCase` por `WeaponHands.Combine` com mãos sintéticas); `_ShieldNeverChangesMotion` passa para todo job de linha × tipo de arma 0 a 30; os testes `CombatTimeline` do T4.3 e T4.8 ainda passam; as linhas em `combat-reference.md` são iguais à tabela do teste.

- [x] **T10.4** [critical] Retrabalho do **T5.4** (interfaces e `CatalogWeaponTypes`): `IWeaponTypes.TypeOf(job, right, left)` (plano §4.7); `IJobBases` substituída por `IJobRows` (`RowJobOf`, `RowSexOf`). `CatalogWeaponTypes` implementa ambas: `TypeOf(job, right, left)` = `HandsOf(job, right, left).WeaponType` com valores desconhecidos registrados uma vez; `RowJobOf` e `RowSexOf` de `JobFamilies`; `BaseJobOf` e seus dois asserts em `CatalogWeaponTypesTests` removidos. Os fakes de teste migrados (`ProjectileRulesTests.SameTypes`, `WorldPresenterPlayTests.BowWeapons`, e qualquer outro fake de qualquer interface). `CombatTimeline.Weapons` e `Jobs` tipados para as novas interfaces, e `Add` pergunta `TypeOf(job, right, left)`; o resto da timeline segue no T10.6. Testes em `CatalogWeaponTypesTests`: `CatalogWeaponTypes_TypeOf_BothHands_IsHandsOf`, `_LeftShieldViewId_IsShield`, `_RowJobOf_IsJobFamilies` (`NeedsData`). `combat-reference.md`: a frase "the caller maps them" substituída por um ponteiro para a tabela de mãos (plano §4.7) e `composition-reference.md` "Hands". Um commit (interface, implementação, fakes). (FR-15, FR-4)
  *Done when:* o projeto compila; os testes `CatalogWeaponTypes_*` passam (ou são relatados como não executados se seus dados estão ausentes, o que bloqueia a task); os testes `ProjectileRules` e `WorldPresenter` passam; `BaseJobOf` e `IJobBases` sumiram de `Assets` (grep); `git status` não mostra nenhum asset alterado (sem rebuild, plano §7).

- [x] **T10.5** [core] Testes, depois implementação (parte 1): `CombatTimeline_AttackNumber_BothHandsAndRowJob` com `IWeaponTypes` e `IJobRows` falsos: o job do servidor, `Look.Weapon` e `Look.Shield` chegam a `TypeOf`; o job de linha e o sexo de linha chegam a `NumberOf`; o mesmo tipo chega a `ProjectileRules`. Commitado com `[Ignore("pending T10.6")]`. (FR-15, FR-4)
  *Done when:* o teste existe, compila e está ignorado; o resto da suíte `Combat` passa inalterado.

- [x] **T10.6** [critical] Retrabalho do **T4.3** e **T4.8** (`CombatTimeline` ambas as mãos): `Add` calcula o tipo de ambas as mãos uma vez por golpe e o passa a `AttackNumber` (`NumberOf(Jobs?.RowJobOf(job) ?? job, Jobs?.RowSexOf(job, sex) ?? sex, type)`), `HitFrameOf` e `ProjectileRules.Of`; `AddProjectile` recebe o mesmo tipo, não a mão direita sozinha (D23). Remove o ignore do T10.5. (FR-4, FR-14, FR-15)
  *Done when:* `CombatTimeline_AttackNumber_BothHandsAndRowJob` passa; os testes `ProjectileRules_*` e `CombatTimeline_*` do T4.3 e T4.8 passam; `Combat_ZeroAllocation_100Fighting` (T4.9) ainda passa com 0 B ao longo de 600 quadros.

- [x] **T10.7** [core] Replay de dual-wield: `WorldSession_CombatReplay_DualWield` reproduz `fixtures/combat-dual.bin` numa sessão com a timeline e o `CatalogWeaponTypes` real (`NeedsData`). Os movimentos de ataque próprios do assassino são `Attack2` enquanto apenas a mão esquerda segura uma faca, `Attack3` quando ambas as mãos seguram facas, e esses golpes carregam `LeftDamage`. (FR-5, FR-15)
  *Done when:* o teste passa na fixture commitada, e sua sequência de movimentos está escrita no teste com os números de golpe de que é lida (as linhas do servidor da captura estão listadas em `fixtures/README.md`).

- [x] **T10.8** [quick] Retrabalho do **T5.4** (ligação): `WorldBootstrap.UseAssets` define `timeline.Weapons` e `timeline.Jobs` a partir de uma instância de `CatalogWeaponTypes` (plano §7). Apenas as atribuições mudam; nenhuma outra linha do bootstrap é tocada. (FR-15)
  *Done when:* `WorldBootstrap.cs` atribui ambos os membros da mesma instância (o grep mostra ambas as linhas); o projeto compila; Logs/Editor.log não tem novo warning após um refresh.

## Fase 11: Revisão 2026-11-23 (FR-16): a marca de alvo

Trabalho novo para o plano §4.5, §4.8, §6.1 e D29. Independente da fase 10 e de T9.1 a T9.6; faça **antes do T9.6**, porque a spec não fecha sem ele. Test-first como na fase 10.

- [x] **T11.1** [core] Testes, depois implementação: `OwnCombat.MarkedTarget(now)` (plano §4.5). `OwnCombat_Mark_ContinuousStaysSingleExpires`, `_ClearedByGroundClickSitDeathTargetGone`, `_OnlyAttackableMonster`; `CombatSettings.TargetMarkSingleMs` (primeiro valor 0 após o momento do acerto do golpe único, de `evidence/T0.3/README.md`; uma linha de `combat-reference.md`). Um commit: testes, estado e setting. (FR-16)
  *Done when:* os três testes passam, os testes `OwnCombat_*` do T3.3 a T3.5 passam inalterados, e `combat-reference.md` tem a linha.

- [x] **T11.2** [core] A marca em `CombatOverlay` (plano §4.8, D29). Primeiro encontre a imagem: `evidence/T0.3/README.md` a descreve (um diamante branco facetado apontando para baixo, cerca de 22 × 15 px, cerca de 66 px acima do topo do sprite em pé, sem flutuação própria) com os quadros; procure nos dados do cliente extraídos (sprites de efeitos, cursores, a UI) por essa imagem; registre os valores em `combat-reference.md` com sua fonte. Depois desenhe-a com campos de `CombatSettings` (sprite `TargetMark`, `TargetMarkHeight`, `TargetMarkBobPixels`, `TargetMarkBobMs`; `TargetMarkSingleMs` corrigido a partir da filmagem); testes `CombatOverlay_TargetMark_AboveHeadAtFourTurns`, `_OnlyOneMark`, `_HiddenWhenDead` e uma marca dentro de `CombatOverlay_ZeroAllocation_100Numbers300Units`. Se o sprite não puder ser identificado pela filmagem e pelos dados, pare e pergunte ao dono. (FR-16, FR-12)
  *Done when:* os testes de PlayMode passam, o teste de zero alocação ainda passa, e capturas de tela de um ataque contínuo (a marca permanece até a morte) e de um ataque único (a marca some após seu tempo) estão em `evidence/`, ao lado dos quadros do cliente original.

## Fase 12: Bug: segurar para atacar (dono, 2026-11-24)

Relato do dono: pressionar e manter o botão esquerdo sobre um monstro não ataca sem parar (ctrl clique, clique simples e `/noctrl` funcionam). Causa: no alcance o golpe único volta antes de `HoldAttackMs` e o ataque único vai para `Idle`, então a verificação de `TargetId` do hold falha (plano D38). Test-first.

- [x] **T12.1** [critical] Testes, depois correção (plano §4.5, §4.10, D38): `OwnInput_Hold_InRange_BlowBeforeHoldAttackMs_StillContinuous` (visto falhando primeiro), `OwnInput_Hold_Approaching_BecomesContinuous`, `OwnInput_Hold_SitDuringHold_DoesNotAttackAgain`, `OwnCombat_SingleDoneTarget_UntilAnotherAction`; `OwnCombat.SingleDoneTarget`; o hold em `OwnInput` o lê ao lado de `TargetId`. (FR-2)
  *Done when:* os quatro testes passam, os testes `OwnInput_*`, `OwnCombat_*`, `WorldSession*` e `CombatAllocationTests` passam inalterados; Logs/Editor.log não tem novo warning.
