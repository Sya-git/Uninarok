# TASKS-0015: Skills

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Draft |

**Como usar este arquivo**
- Apenas notas específicas da spec: branch, exceções de ordenação, agrupamento de testes, o que fica fora de todo commit. As regras gerais vivem em `.claude/skills/sdd-exec/`; não as repita aqui.
- **Decisões pendentes do responsável (não resolvidas aqui):** os problemas de spec R1 a R6 (plan §9) ainda estão em aberto. As tarefas seguem os padrões declarados do plano: R1/D3 (lista de skills mantida entre mapas de um mesmo map server), R2/D4 (watchdog de resposta em vez de uma resposta "muito longe"), R4 (lista de pacotes como no plan §4.1), R5/D15 (superconjunto de preload dos efeitos de unidades de chão), R6/D17 (texto de recusa sobre o personagem próprio). Decisões do plano com padrões: R7/D7 **não** aplicada (sem `EffectSystem.SetPose`; escala e direção não são aplicadas e são listadas uma vez por id de efeito em nível info, de modo que `Uninarok.Effects` não muda); R8/D14 F7 para o HUD (`/skillhud` não usado); D12 (`SA_FREECAST`, `KN_AUTOCOUNTER` resolvidos por `IdName`); R9 (skills com alvo trap respondem `NotAllowedTarget`); R10 (cada mudança em código implementado é sua própria tarefa). R3 condiciona os números de cura (T5.5, responsável).
- **Sem tarefa (verificações do plano, reportadas como problemas do plano):** a Fase 0 do plan §1 lista verificações, não implementação. T0.1 (layouts de pacotes contra `packets_struct.h` e `packets2022_len_main.h`) está incorporada ao Done when de T1.2. T0.2 (gravações) e T0.4 (configurações do servidor) precisam do servidor do responsável e estão em "Aceitação pelo responsável". T0.3 (ação 10 de cursors.act e a contagem de frames da ação Cast) ainda está em aberto no plano; o código lê o `TargetCursorAction` da SPEC-0014 e a contagem de frames em tempo de execução, então não bloqueia uma tarefa, mas o plano deveria fechá-la.
- Teste primeiro (plan §6.1): a tarefa de teste de cada componente vem antes, com testes marcados `[Ignore("pending Tn.m")]`; a tarefa de implementação remove o atributo. Uma tarefa de teste pode adicionar assinaturas vazias (lançando `NotImplementedException`) dos contratos do §4 que referencia para que o projeto ainda compile.
- Tarefas dependentes do responsável (T5.5, T8.2) são marcadas `(owner)`. Elas **não** bloqueiam fases posteriores; T5.5 não deve rodar até R3 ser decidido, T8.2 só passa com as fixtures no lugar.

---

## Fase 0: Preparar

- [ ] **T0.1** [quick] Adicionar as referências de assembly do plan §7: `Uninarok.World` para `Uninarok.SkillData` e `Uninarok.Audio`; `Uninarok.World.View` para `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Effects`; `Uninarok.World.UI` e `Uninarok.World.Dev` para `Uninarok.SkillData`; os assemblies de teste para `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Audio.Testing`. (FR-19)
  *Done when:* a solution compila, e os testes EditMode existentes passam, incluindo `AudioArchitectureTests` e `SkillDataArchitectureTests`.

- [ ] **T0.2** [core] Extrair `RangeApproach` de `OwnCombat` para `Uninarok.World` (plan §4.3, D9) sem mudança de comportamento; `OwnCombat` o usa. (FR-4)
  *Done when:* todo teste `OwnCombat_*` existente do PLAN-0011 §6.1 passa sem alteração.

- [ ] **T0.3** [core] Tornar `QuadMesh` público (D8); adicionar `MouseCursor.ShowAction(int action)` para qualquer ação de `cursors.act`, com o cache de frames crescendo até a contagem de ações do ACT; `Kind` sem alteração. (FR-4)
  *Done when:* `MouseCursor_ShowAction_AnyAction` passa e os testes de cursor existentes passam.

- [ ] **T0.4** [core] Adicionar `UnitClock.Frozen`, campos de fatia em `UnitClock`, e `UnitView.PlayFrozen(action, frame)` e `UnitView.PlayFor(action, durationMs, mode, sliceFirst, sliceCount)` (plan §4.5); os testes de unidade existentes permanecem como estão. (FR-6)
  *Done when:* `UnitClock_Frozen_DoesNotAdvance` e `UnitView_PlayFor_Slice` passam e os testes existentes de `Uninarok.Units` passam.

- [ ] **T0.5** [core] Adicionar `WorldModel.Glide(id, x, y, now, durationMs)`: a célula do servidor de imediato, a posição mostrada movendo-se linearmente durante `durationMs` pelos campos `Off*` existentes (PLAN-0010 D36). (FR-6, FR-12)
  *Done when:* um teste mostra que depois de um Glide a célula do servidor é a nova de imediato, e a posição mostrada alcança a nova célula em `durationMs` (±1 frame), e os testes de `WorldModel` existentes passam.

## Fase 1: Pacotes

- [ ] **T1.1** [core] Escrever os testes de pacotes do plan §6.1 (teste primeiro): tamanho e layout de cada pacote de entrada do plan §4.1 a partir de bytes construídos à mão; `_ZeroAllocation1000Decodes` para `SKILL_CAST`, `SKILL_DAMAGE`, `SKILL_NO_DAMAGE`, `SKILL_UNIT_ENTRY`, `SKILL_UNIT_REMOVE`. Testes marcados `[Ignore("pending T1.2")]`. (FR-1, FR-7, FR-12, FR-15, FR-18)
  *Done when:* o assembly de teste compila com os testes ignorados, e a execução os reporta como ignorados, não falhos.

- [ ] **T1.2** [critical] Implementar os 13 pacotes de entrada do plan §4.1 (`SKILL_LIST`, `SKILL_ADD`, `SKILL_UPDATE`, `SKILL_REMOVE`, `SKILL_CAST`, `SKILL_CAST_CANCEL`, `SKILL_DAMAGE`, `SKILL_NO_DAMAGE`, `SKILL_GROUND`, `SKILL_UNIT_REMOVE`, `SKILL_REFUSED`, `SKILL_COOLDOWN`, `STATUS_CHANGE` (apenas índice 46), `UNIT_SNAP`) como `readonly struct`s com construtores de payload e entradas em `PacketIds`; `SKILL_UNIT_ENTRY` já existe e recebe sua verificação fixa de 23 bytes com um aviso para outros comprimentos. Cada novo pacote recebe seu doc em `docs/specs/0001-networking-core/Packets/In/MapServer/` neste commit; `INDEX.md` e `CATALOG.md` os listam, com a nota de que `0x0115` nunca é enviado nesta versão (S7) e que `0x0983` índice 46 é lido. Remover os atributos `Ignore` do T1.1. (FR-1, FR-7, FR-10, FR-12, FR-13, FR-15, FR-16)
  *Done when:* todo teste do T1.1 passa; o tamanho de cada novo pacote é igual à sua entrada em `packets2022_len_main.h` e seu layout coincide com `packets_struct.h` (verificado pelos tamanhos nos testes); `_ZeroAllocation1000Decodes` passa para os cinco pacotes quentes; todo novo doc existe e está listado em `INDEX.md`.

## Fase 2: Modelo de skills e regras

- [ ] **T2.1** [core] Escrever os testes de modelo e regras do plan §6.1 (teste primeiro): `OwnSkills_ListAddUpdateRemove`, `_KeptAcrossMapsResetOnCharacter`, `_DelayFromPostDelayStatus`, `_CooldownEndsOnTime`, `_VersionBumps`; `SkillUnits_UpsertInPlace_RemoveOnPacketAndMapChange_HiddenKeptNotDrawn`; `SkillRules_TargetOfInf_Table`, `_Allows_OffensiveSupportShift`, `_WalkLocked_FlagsFreeCastGuild`, `_UseHoldMs`, `_CasterKind_DoramRow`. Marcados `[Ignore("pending T2.2")]`. (FR-1, FR-3, FR-4, FR-6, FR-11, FR-13, FR-15)
  *Done when:* o assembly de teste compila com os testes ignorados, e a execução os reporta como ignorados, não falhos.

- [ ] **T2.2** [core] Implementar `SkillTarget`, `OwnSkill`, `OwnSkills`, `SkillCasts`, `SkillUnits`, `SkillRules` e `SkillSettings` (ScriptableObject com os padrões do plan §4.10, asset em `Assets/Settings/World/SkillSettings.asset`); `WorldSession` ganha `Skills`, `Casts`, `SkillUnits` e handlers para `SKILL_LIST`, `SKILL_ADD`, `SKILL_UPDATE`, `SKILL_REMOVE`, `STATUS_CHANGE` (46), `SKILL_COOLDOWN`, `SKILL_UNIT_ENTRY`, `SKILL_UNIT_REMOVE`; `Reset` em `_entered`; `EndMap` limpa `SkillUnits` e `Casts`. Remover os atributos `Ignore` do T2.1. (FR-1, FR-11, FR-13, FR-15)
  *Done when:* todo teste do T2.1 passa e os testes de `WorldSession` existentes passam; `SkillSettings.asset` existe com os padrões do plano.

## Fase 3: Uso de skills próprio

- [ ] **T3.1** [core] Escrever os testes de uso próprio do plan §6.1 (teste primeiro): `OwnSkillUse_MissingCatalogId_WarnsOnce`, `_Self_SendsOnceNoArm`, `_Self_DuringDelayCastSitDead_SendsNothing`, `_Choose_LevelTooHighAndPassive_Refused`, `_Unit_Arms`, `_IncreaseAgi_OwnOtherPlayerShiftMonster_OneEach_NoShiftNothing`, `_Ground_SendsCell`, `_Cancel_Disarms`, `_Approach_StopsAtSkillRange`, `_AsksWhileWalkingOnceInRange`, `_Silence_AsksAgainThenStricterThenIdle`, `_TargetDies_Idle`, `_SendCancelsCombat`, `_AttackCancelsArmed`, `_Refused_TableTextInfoOnceNothingArmed`. Marcados `[Ignore("pending T3.2")]`. (FR-2, FR-3, FR-4, FR-5, FR-13)
  *Done when:* o assembly de teste compila com os testes ignorados, e a execução os reporta como ignorados, não falhos.

- [ ] **T3.2** [core] Implementar `OwnSkillUse` (plan §4.3): `Choose`, `UseOnUnit`, `UseOnCell`, `Cancel`, `Tick`, `WalkLocked`, aproximação por `RangeApproach`, o watchdog de resposta (`ReplyWatchMs`, `ReplyRetries`, cautela de uma célula), tratamento de recusa com o texto de `SkillDatabase.TryGetRefusal` e sua linha info, o único aviso por id de catálogo ausente; `OwnCombat` não é alterado aqui. Ligar as respostas `SKILL_CAST`, `SKILL_DAMAGE`, `SKILL_NO_DAMAGE`, `SKILL_GROUND`, `SKILL_REFUSED` ao watchdog. Remover os atributos `Ignore` do T3.1. (FR-2, FR-3, FR-4, FR-5, FR-13)
  *Done when:* todo teste do T3.1 passa; o build sem dev compila.

- [ ] **T3.3** [core] Bloqueio de andar: `OwnCharacter.RequestWalk` e `WalkFor` retornam o novo `WalkRequestResult.Casting` (acrescentado) sem enviar enquanto `OwnSkillUse.WalkLocked` for true, e não mudam nada (sem cancelar combate, sem cancelar cast); o bloqueio segue o FR-11 e `SkillRules.WalkLocked` (D12). Escrever os testes `OwnCharacter_RequestWalk_CastingLocked_SendsNothingKeepsCast` e `_FreeCast_Sends` nesta tarefa. (FR-11)
  *Done when:* ambos os testes passam, e os testes de andar de `OwnCharacter` existentes passam sem alteração.

- [ ] **T3.4** [core] `OwnCombat.Attack` e um andar no chão chamam `OwnSkillUse.Cancel()` quando uma skill está armada ou em aproximação (plan §4.3 interação com combate); um pedido de skill enviado chama `OwnCombat.Cancel()` (já no caminho de uso do T3.2, conferido aqui). (FR-4)
  *Done when:* `OwnSkillUse_AttackCancelsArmed` e `OwnSkillUse_SendCancelsCombat` passam e todo teste `OwnCombat_*` passa sem alteração.

## Fase 4: Testes da timeline e mudanças na timeline de combate

- [ ] **T4.1** [core] Acréscimos a `CombatTimeline` (plan §4.5): acrescentar `MotionKind.Cast` e `SkillUse`, `NumberKind.Heal`; `UnitMotion` ganha `Action`, `SliceFirst`, `SliceCount`, `PlayMs`; `StartCast`, `StartSkillUse`, `AddSkillBlow` como declarados; `WorldPresenter.Motion` e `NumberMotion.LifeMs` recebem os novos casos; `CombatSettings.NumberHeal` com sua linha em `combat-reference.md` (mesmo commit). (FR-6, FR-12)
  *Done when:* todo teste existente de `CombatTimeline` e `WorldPresenter` passa sem alteração, e um teste mostra que os novos valores de enum são acrescentados (nenhum valor existente muda de número).

- [ ] **T4.2** [core] Escrever os testes de momentos e preload do plan §6.1 (teste primeiro): `SkillMoments_Roles_AtTheirMoments`, `_PerBlowRule`, `_MissingRow_NothingAndOneLine`, `_CancelEndsCastingAtOnce`, `_Duplicates_Interval`, `_Loop_UntilGroupEnd`; `SkillMoments_PartSound_DelayPlaceOneShotEffectsCategory`, `_Attached_PlayOn`, `_NoCue_NoCall`, `_DuplicateAndLoop_NoRepeat`, `_FiveTargets_FiveRequestsOneFrame`, `_EndGroup_DoesNotStopSound`; `SkillMoments_Unit_EffectOrPlaceholder`; `SkillPreloads_MapLoad_OneRequestOwnSkills`, `_LearnSkill_NewRequestReleasesOld`, `_MonsterCastStart_PreloadsNotHeld`, `_MapChange_NoneOpen`. Usar `FakeSoundCentre` e um `SkillDatabase` construído à mão (`SkillDatabase.Create`) e efeitos e palco falsos. Marcados `[Ignore("pending T5.1")]` ou `[Ignore("pending T5.2")]`. (FR-8, FR-14, FR-15, FR-20, FR-21)
  *Done when:* o assembly de teste compila com os testes ignorados (assinaturas do §4.6 e §4.8 podem ser stubs vazios), e a execução os reporta como ignorados, não falhos.

- [ ] **T4.3** [core] Escrever os testes da timeline do plan §6.1 (teste primeiro): `SkillTimeline_Motion_FromRows`, `_CastFrozenFrame0ForCastTime`, `_UseHeldMaxAttackMt400`, `_AttackStretchedToAttackMt`, `_NoUseActionIdle`, `_MonsterNoCastPose`, `_FastMove_GlidesToServerCell`; `SkillTimeline_CastStart_TurnsBarAuraLockOn`, `_CellMarkerForGround`, `_ZeroCastTime_NoBar`, `_HideCastBarHideCastAura`, `_AutoCounter_StanceNoBar`, `_Name_PlayerOnly_NotHidden_Seconds`; `SkillTimeline_Cancel_EndsBarPoseAuraLockOn_OwnInfoOnce`, `_UseEndsCast_CastEndBeforeUsed`; `SkillTimeline_Blow_SpecTiming`, `_DoubleStrafe_TwoNumbersThenTotal`, `_MagnumBreak_NumberOnEach`, `_Miss_Endure`, `_IncreaseAgi_MotionAndEffectsOnly`; `SkillTimeline_Hooks_FireBoltOrder`, `_FireWall_GroundUsedAndOneAppearPerUnit`, `_ListenerThrows_OthersRun`. Marcados `[Ignore("pending T5.3")]` ou `[Ignore("pending T5.4")]`. O teste de cura está no T5.5. (FR-6, FR-7, FR-8, FR-9, FR-10, FR-12, FR-14, FR-16)
  *Done when:* o assembly de teste compila com os testes ignorados (assinaturas do §4.4 podem ser stubs vazios), e a execução os reporta como ignorados, não falhos.

## Fase 5: Momentos, preloads e timeline

- [ ] **T5.1** [core] Implementar `SkillMoments` e `ISkillEffects`/`ISkillStage` (plan §4.6): papéis para momentos a partir das linhas de `SkillDatabase` filtradas por nível, partes com duplicatas, loops e fixação, sons de parte por `ISoundCentre` (one-shot, `SkillSettings.EffectsCategory`, sem busca de nome), grupos, arrays fixos com listas livres, um array cheio descarta o pedido mais novo com um aviso por sessão, linha info `[Skills] no effect row for skill N` uma vez por id. Remover os atributos `Ignore` dos testes do T4.2 para momentos. (FR-8, FR-14, FR-15, FR-18, FR-20)
  *Done when:* todo teste `SkillMoments_*` do T4.2 passa.

- [ ] **T5.2** [core] Implementar `SkillPreloads` (plan §4.8): o pedido próprio a partir das linhas das skills próprias (todos os papéis e níveis, efeitos padrão por golpe e de exceção, os efeitos de unidades de chão como o superconjunto, padrão R5), uma lista reutilizável, `Preload(list, PreloadScope.Map)`, liberação do pedido substituído em uma nova versão da lista, preload no início de cast por skill por mapa, `OnMapEnded` limpa handles e o conjunto mantido. Remover os atributos `Ignore` dos testes `SkillPreloads_*` do T4.2. (FR-21)
  *Done when:* todo teste `SkillPreloads_*` do T4.2 passa e nenhum pedido fica aberto após `OnMapEnded` no teste.

- [ ] **T5.3** [core] Implementar o lado de cast de `SkillTimeline` (plan §4.4) e sua ligação à sessão: `Use` com os modelos e `SkillDatabase`, `OnCast` (virar para alvo ou célula, `SkillCasts.Begin`, `StartCast` para jogadores e dorams, aura, lock-on ou marcador de célula, rótulo de nome para jogadores), fim de cast em `Ends` por `Advance`, `OnCancel` (`CastCancel`, uma linha info para um cancelamento próprio), `SKILL_CAST_CANCEL` e a ligação de `EndMap`/`BeginMap` (`Clear`, `Preloads.OnMapBegun`, `OnMapEnded`); `WorldSession.UseSkills(settings, db, sounds)` e as assinaturas dos pacotes do T1.2 para cast e cancelamento; ganchos `CastStart`, `CastEnd`, `CastCancel` disparados em ordem. Remover os atributos `Ignore` dos testes de cast e cancelamento do T4.3 (e dos testes `SkillTimeline_Hooks` para esses tipos). (FR-6, FR-7, FR-8, FR-9, FR-10, FR-14, FR-16, FR-21)
  *Done when:* os testes de cast, cancelamento e ordem dos ganchos do T4.3 passam e os testes de `WorldSession` existentes passam.

- [ ] **T5.4** [core] Implementar o lado de uso de `SkillTimeline` (plan §4.4): `OnDamage` (`Blow.FromSkill`, `Model.Strike`, `CombatTimeline.AddSkillBlow`, um `Used` por lançador por `startTime`, `Hit` por alvo, papel before-hit em hit − 200), `OnNoDamage` (movimento de uso e papel `Success`, ainda sem número de cura), `OnGround` (movimento do lançador, `GroundUsed`, papel `Ground`), `OnUnit` surgimento e remoção (grupo `SkillMoments` por unidade visível, placeholder por `SkillUnitMarkers` depois), fast move (`UNIT_SNAP` e `UNIT_SLIDE` por `OnPositionJump` com `FastMoveWindowMs`), escolha de movimento de `SkillDatabase.Motion` com a linha padrão, Auto Counter (`KN_AUTOCOUNTER` conforme D12), `OnRefused` para o personagem próprio (texto mantido para os rótulos). Remover os atributos `Ignore` dos testes de uso do T4.3 (não o teste de cura). (FR-5, FR-6, FR-12, FR-14, FR-15, FR-16)
  *Done when:* todo teste de uso do T4.3 passa (cura excluída) e os testes de `WorldSession` existentes passam.

- [ ] **T5.5** [core] (owner) Números de cura: `SKILL_NO_DAMAGE` com uma skill de quantidade de cura (flag da SPEC-0014, R3) mostra a quantidade como um número `NumberKind.Heal` verde no momento de uso, mesmo tamanho e arco dos números de dano (D16). Remover o atributo `Ignore` de `SkillTimeline_Heal_GreenNumber`; esse teste é escrito nesta tarefa. Não bloqueia fases posteriores; não rodar até R3 ser decidido. (FR-12)
  *Done when:* `SkillTimeline_Heal_GreenNumber` passa com uma linha marcada como quantidade de cura, e uma linha sem a flag não mostra número de cura.

## Fase 6: View

- [ ] **T6.1** [core] Implementar `SkillEffectPlayer` (carriers em pool, `Start`/`Stop`/`Advance`, posicionamento apenas por `Play`, `PlayOn`, `Stop` da SPEC-0012), `PresenterSkillStage` (`TryUnit`, `Cell`, `TryUnitPosition`), `SkillUnitMarkers` (placeholder `QuadMesh` plano por unidade visível sem efeito, cor `UnitPlaceholderColour`). Escala e direção não são aplicadas (padrão R7); cada id de efeito com elas é listado uma vez em nível info. Testes PlayMode `SkillEffectPlayer_TravelArrivesAtTarget`, `_HeightCarrierFollowsUnit`, `_StopEndsEffect`. (FR-14, FR-15, FR-18)
  *Done when:* os três testes PlayMode passam, e a linha info de escala e direção aparece uma vez por id de efeito em um teste.

- [ ] **T6.2** [core] `OwnInput` roteia cliques armados (plan §4.9): enquanto armada, um pressionar esquerdo em uma unidade → `UseOnUnit(id, shift)`, em uma célula para uma skill de chão → `UseOnCell`, o andar e o ataque não são executados; pressionar direito ou Esc → `Cancel` (pressionar e soltar sem arrastar cancela). Um clique no chão durante um cast bloqueado não muda nada. Testes de input existentes passam sem alteração. (FR-4, FR-5, FR-11)
  *Done when:* os testes de `OwnInput` existentes passam e um teste PlayMode mostra que um clique esquerdo armado envia um uso e um clique direito desarma sem envio.

- [ ] **T6.3** [core] Implementar `SkillCursor` (plan §4.9): armada → `MouseCursor.ShowAction(TargetCursorAction)` no tempo de frame próprio dessa ação, `ShowAction(-1)` restaura o tipo; skill de chão armada → o `CellCursor` de andar é ocultado e `CellMarkerEffect` toca em loop em um carrier na célula selecionada, parado ao desarmar. Testes PlayMode `SkillCursor_ArmedShowsTargetActionThenRestores`, `_GroundMarkerFollowsCell`. (FR-4, FR-5)
  *Done when:* ambos os testes PlayMode passam.

- [ ] **T6.4** [core] Implementar `CastBarOverlay` (ordem 955; um `QuadMesh` de 64 barras, posicionado sobre a cabeça projetada em tamanho de tela constante, constantes lidas a cada frame das constantes da barra de cast da SPEC-0014) e `SkillLabelsView` (UI Toolkit, ordem 960; pool de 32 rótulos, texto definido apenas no início, `SkillLabels.uss`) para nomes "<nome> !!" e texto de recusa. Testes PlayMode `CastBarOverlay_BarOverHeadFillsLinearly_ConstantsApplied`, `_ZeroAllocation_50Bars`, `SkillLabelsView_NameOverCaster`. (FR-7, FR-9, FR-13, FR-18)
  *Done when:* os três testes PlayMode passam.

## Fase 7: Bootstrap e ferramentas dev

- [ ] **T7.1** [core] `WorldBootstrap`: campo `Skills` (`SkillSettings`), `SkillDatabase.LoadAsync()` em `Start`, `Session.UseSkills(Skills, db, SoundSystem.Centre)` em caso de sucesso (um `LogError` e só o modelo em caso de falha), as partes de view criadas, `OnDestroy` → `db.Release()`, marcador de profiler `World.Skills` em torno da parte de skills de `LateUpdate`, ordem por frame do plan §2 (`OwnSkillUse.Tick`, `SkillTimeline.Advance`, `SkillEffectPlayer.Advance`, `CastBarOverlay` 955, `SkillLabelsView` 960). O `WorldBootstrap.Skills` da cena Bootstrap aponta para `SkillSettings.asset`. (FR-18, FR-19)
  *Done when:* a cena Bootstrap abre sem novos erros em `Logs/Editor.log` (verificado pela regra de warnings do projeto), e `WorldBootstrap.Skills` está definido na cena.

- [ ] **T7.2** [core] Somente dev, atrás de `#if UNITY_EDITOR || DEVELOPMENT_BUILD` (`defineConstraints` do assembly): `SkillDevCommands` (`/skill <id ou nome> [nível]`, resolução por id, `IdName` com ou sem prefixo, nome em inglês sem espaços, ambiguidade listada; mensagens `LevelTooHigh` e `Passive`), `/skills` alternando `SkillListView` (nome, ícone, nível, SP, alcance, tipo). Adicionar as linhas `/skill`, `/skills` em uma nova §1.7 "Skills (SPEC-0015)" de `docs/devtools-commands.md` neste commit. Testes EditMode `SkillDevCommands_ParseIdNameLevel` e `_ResolvesByIdNameAndDisplayName` (plan §6.1). (FR-2)
  *Done when:* ambos os testes `SkillDevCommands_*` passam e `devtools-commands.md` §1.7 lista ambos os comandos com sua sintaxe.

- [ ] **T7.3** [core] Somente dev: `SkillDebugView` em F7 (padrão R8; atualizado quatro vezes por segundo; skills e níveis próprios, skill armada e estado, bloqueio de cast e de andar, delays e cooldowns contando para baixo, os últimos 20 `SkillEvent`s com linhas de movimento e de efeito, recusas, unidades de skill à vista). F7 é adicionado a `docs/devtools-commands.md` §2 neste commit. Teste `SkillDebugView_ListsEventsAsReceived`. (FR-17)
  *Done when:* o teste passa e a §2 de `devtools-commands.md` lista F7 para o HUD de skills.

- [ ] **T7.4** [quick] Verificação de release: gerar o player sem `DEVELOPMENT_BUILD` e sem o define do editor, e confirmar que o build não tem nenhum de `SkillDevCommands`, `SkillListView`, `SkillDebugView`, e que `/skill` é um comando desconhecido ali. (FR-2, FR-17)
  *Done when:* o build de release é bem-sucedido e o relatório de build ou o assembly não lista nenhum dos três tipos.

## Fase 8: Custo e execução completa

- [ ] **T8.1** [core] Escrever `Skills_ZeroAllocation_300Units50Casting100Numbers` (plan §6.1: sessão, uso próprio, timeline, momentos com efeitos falsos e `FakeSoundCentre`, 600 frames após o aquecimento, `GC.GetAllocatedBytesForCurrentThread`) e corrigir qualquer alocação que ele encontrar no código de skills desta spec. (FR-18)
  *Done when:* o teste passa com 0 bytes alocados por frame pela atualização de skills.

- [ ] **T8.2** [core] (owner) Escrever `WorldSession_SkillReplay_<fixture>` (cada fixture do plan §6.2 em uma sessão sem cena: lista final de skills, unidades de skill no fim, a sequência de ganchos de um Fire Bolt, SP igual a `@stats`) e `SkillDataBinding_SuccessSetComplete` (assets reais da SPEC-0014). Ambos são marcados `NeedsData` e ignorados com uma mensagem quando suas fixtures ou assets estão ausentes. Não bloqueia fases posteriores. (FR-1, FR-6, FR-13, FR-14, FR-15, FR-16, FR-19, FR-20)
  *Done when:* ambos os testes estão escritos, e cada um é reportado como ignorado com sua mensagem quando as fixtures estão ausentes.

- [ ] **T8.3** [quick] Rodar todas as suítes EditMode e PlayMode de `Uninarok.World`, `Uninarok.Units`, `Uninarok.Networking` e os novos testes de skills. (FR-19)
  *Done when:* as suítes passam, com os testes `NeedsData` reportados como ignorados; as contagens são reportadas.

---

## Aceitação pelo responsável (não são tarefas)

- Gravar as fixtures (a) a (f) do plan §6.2 no servidor do responsável com o capture tee, com o README e as linhas do plugin (T0.2 do plano); necessário apenas para o T8.2.
- Conferir as configurações do servidor do responsável (`display_status_timers`, `display_skill_fail`, `skill_add_range`, `@showdelay`) e registrá-las com a evidência (T0.4 do plano).
- Confirmar o cursor de alvo (ação 10 de `cursors.act`) e a manutenção do frame 0 da ação de cast no jogo.
- Decidir R1 a R6 e R7 (`EffectSystem.SetPose`), R8 (F7 ou `/skillhud`), R9 (alvos trap), R3 (flag de cura, T5.5) e R5 (superconjunto de preload de unidades de chão); as tarefas acima seguem os padrões até lá.
- Executar os critérios de sucesso da spec §5 em prt_fild08 e salvar os screenshots de movimentos, barras de cast, efeitos e sons em `evidence/`, com as capturas do profiler do FR-18.
- Conferir que um dano durante um Cast não substitui a pose de cast (plan §4.5, verificação do responsável de T6).
