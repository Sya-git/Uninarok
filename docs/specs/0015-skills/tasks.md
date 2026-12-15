# TASKS-0015: Skills

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**Como usar este arquivo**
- Notas específicas da spec: onde o plano manda teste primeiro (T1.1, T2.1, T4.1, T6.1), a tarefa de teste vem antes e usa stubs que lançam `NotImplementedException` para o projeto compilar; a tarefa de implementação remove o `Ignore`.
- T7.3 foi cancelada (sem fixtures gravadas). R3 está resolvido (2026-12-06): a flag `HealAmount` da SPEC-0014 vem na T7.2a e o número de cura tem movimento próprio (plan §4.5, D16), medido no vídeo do dono; T7.2 deixou de ser do responsável.
- Padrões do plano aplicados sem decisão adicional: R7 não aplicado (escala e direção não são aplicadas; uma linha info por id de efeito); R9 (alvo trap responde `NotAllowedTarget`).
- A Fase 0 do plano (plan §1) não gera tarefas: são verificações de servidor, listadas em "Aceitação pelo responsável".

---

## Fase 0: Preparar

- [x] **T0.1** [quick] Adicionar as referências de assembly do plan §3 e §7 e criar os assemblies de §3 que ainda não existirem; `Uninarok.World.Dev` com `defineConstraints` `UNITY_EDITOR || DEVELOPMENT_BUILD`. (FR-3, FR-14)
  *Done when:* a solution compila e os testes EditMode existentes passam, incluindo `AudioArchitectureTests` e `SkillDataArchitectureTests`.

- [x] **T0.2** [core] Extrair `RangeApproach` de `OwnCombat` sem mudança de comportamento (plan §3, D5) e acrescentar os casos de `CombatTimeline`, `UnitMotion`, `WorldPresenter` e `NumberMotion` do plan §4.5 e §7 (`MotionKind.Cast`/`SkillUse`, `NumberKind.Heal`, campos de fatia, `StartCast`, `StartSkillUse`, `AddSkillBlow`); `CombatSettings.NumberHeal` com sua linha em [combat-reference.md](../0011-combat/combat-reference.md) no mesmo commit. (FR-2, FR-4, FR-8)
  *Done when:* todo teste `OwnCombat_*` existente passa sem alteração; os testes de `CombatTimeline` e `WorldPresenter` existentes passam; um teste mostra que nenhum valor de enum existente mudou de número; `combat-reference.md` tem a linha de `NumberHeal`.

- [x] **T0.3** [core] Movimento de unidade: `UnitClock.Frozen`, campos de fatia, `UnitView.PlayFrozen` e `PlayFor` (plan §4.5, `Uninarok.Units`); `WorldModel.Glide` (plan §4.5, S13); ligar `MotionKind.Cast`/`SkillUse` em `WorldPresenter.Motion` com teste PlayMode (movido de T0.2). (FR-4, FR-8)
  *Done when:* `UnitClock_Frozen_DoesNotAdvance` e `UnitView_PlayFor_Slice` passam; um teste de Glide mostra a célula nova de imediato e a posição mostrada alcançando-a em `durationMs` (±1 frame); os testes existentes de `Uninarok.Units` e `WorldModel` passam.

---

## Fase 1: Pacotes

- [x] **T1.1** [core] Escrever os testes de pacotes (teste primeiro, plan §6.1 e §4.1): tamanho e decodificação de cada pacote de entrada a partir de bytes montados à mão; `UPGRADE_SKILL` com 4 bytes; `SKILL_UNIT_ENTRY` com aviso para outro comprimento; `_ZeroAllocation1000Decodes` dos pacotes quentes. Marcados `[Ignore("pending T1.2")]`. (FR-1, FR-3, FR-15)
  *Done when:* o assembly de teste compila e a execução reporta esses testes como ignorados, não falhos.

- [x] **T1.2** [critical] Implementar os pacotes do plan §4.1 como `readonly struct`s com construtor de payload e entradas em `PacketIds`, incluindo `SKILL_LEVEL_UP` (`0x010E`) e `UPGRADE_SKILL` (`0x0112`, saída); `STATUS_CHANGE` lê só o índice 46 (D10). Cada pacote novo ganha seu doc em [Packets/In/MapServer](../0001-networking-core/Packets/In/MapServer/) ou `Out/MapServer/` no mesmo commit (Packet-Implementation.md); `INDEX.md` e `CATALOG.md` os listam, com `0x0115` anotado como nunca enviado (S7). Remover os `Ignore` de T1.1. (FR-1, FR-3, FR-5, FR-6, FR-8, FR-9, FR-10, FR-11, FR-15)
  *Done when:* todos os testes de T1.1 passam; o tamanho de cada pacote novo bate com `packets2022_len_main.h` e o layout com `packets_struct.h` (conferidos nos testes de tamanho); os cinco pacotes quentes passam `_ZeroAllocation1000Decodes`; cada doc novo existe e está listado em `INDEX.md`.

---

## Fase 2: Modelo de skills

- [x] **T2.1** [core] Escrever os testes de modelo, regras, uso próprio e andar (teste primeiro, plan §6.1): grupos `OwnSkills_*`, `SkillUnits_*`, `SkillRules_*`, `OwnSkillUse_*`, `OwnCharacter_RequestWalk_CastingLocked_*` e `_FreeCast_Sends`. Stubs dos contratos de §4.2 e §4.3 lançando `NotImplementedException`; testes marcados `[Ignore("pending T2.2")]` (modelo) ou `[Ignore("pending T3.1")]` (uso e andar). (FR-1, FR-2, FR-3, FR-4, FR-7, FR-9, FR-11)
  *Done when:* o assembly de teste compila e a execução reporta esses testes como ignorados, não falhos.

- [x] **T2.2** [core] Implementar `SkillTarget`, `OwnSkill`, `OwnSkills`, `SkillCasts`, `SkillUnits`, `SkillRules` e `SkillSettings` (plan §4.2, §4.9; asset `Assets/Settings/World/SkillSettings.asset` com os padrões de §4.9). `WorldSession` ganha `Skills`, `Casts`, `SkillUnits` e os handlers de `SKILL_LIST`, `SKILL_ADD`, `SKILL_UPDATE`, `SKILL_LEVEL_UP`, `SKILL_REMOVE`, `STATUS_CHANGE` (46), `SKILL_COOLDOWN`, `SKILL_UNIT_ENTRY` e `SKILL_UNIT_REMOVE`; `Reset` só com personagem novo ou login (S1); `EndMap` limpa `Casts` e `SkillUnits`. Remover os `Ignore` de T2.1 deste grupo. (FR-1, FR-7, FR-9, FR-11, FR-15)
  *Done when:* os testes `OwnSkills_*`, `SkillUnits_*` e `SkillRules_*` passam; os testes existentes de `WorldSession` passam; `SkillSettings.asset` existe com os padrões do plan §4.9.

---

## Fase 3: Uso próprio

- [x] **T3.1** [critical] Implementar `OwnSkillUse` (plan §4.3): `Choose`, `UseOnUnit`, `UseOnCell`, `Cancel`, `Tick`, `WalkLocked`, aproximação por `RangeApproach` (D5), watchdog de resposta (D4), recusa com o texto de `SkillDatabase.TryGetRefusal` e sua linha info, aviso único por id de catálogo ausente. Ligar `SKILL_CAST`, `SKILL_DAMAGE`, `SKILL_NO_DAMAGE`, `SKILL_GROUND` e `SKILL_REFUSED` ao watchdog. Também: `OwnCharacter.RequestWalk`/`WalkFor` retornam `WalkRequestResult.Casting` sem enviar nem cancelar nada enquanto `WalkLocked` (plan §4.3, S14); `OwnCombat.Attack` e andar no chão chamam `OwnSkillUse.Cancel()` com skill armada ou em aproximação; pedido enviado chama `OwnCombat.Cancel()`. Remover os `Ignore` de T2.1 deste grupo. (FR-2, FR-3, FR-5, FR-7, FR-9)
  *Done when:* os testes `OwnSkillUse_*`, `OwnCharacter_RequestWalk_CastingLocked_*`, `_FreeCast_Sends`, `OwnSkillUse_AttackCancelsArmed` e `OwnSkillUse_SendCancelsCombat` passam; todo teste `OwnCombat_*` e de andar de `OwnCharacter` existente passa sem alteração; o build sem dev compila.

---

## Fase 4: Momentos, preloads, timeline e HUD de debug

- [x] **T4.1** [core] Escrever os testes de momentos, preloads e ganchos (teste primeiro, plan §6.1): `SkillMoments_*`, `SkillPreloads_*` e `SkillTimeline_Hooks_*`, com `FakeSoundCentre`, `SkillDatabase.Create` e efeitos e palco falsos. Stubs de §4.4, §4.6 e §4.7; `[Ignore("pending T4.2")]` para momentos e preloads, `[Ignore("pending T4.4")]` para ganchos. (FR-10, FR-11, FR-12, FR-13)
  *Done when:* o assembly de teste compila e a execução reporta esses testes como ignorados, não falhos.

- [x] **T4.2** [core] Implementar `SkillMoments`, `ISkillEffects`, `ISkillStage` e `SkillPreloads` (plan §4.6, §4.7): papéis filtrados por nível, partes com atraso, duplicatas, loop e fixação, sons one-shot pelo `ISoundCentre` na categoria de `SkillSettings`, grupos, arrays fixos com descarte e aviso, preload próprio por `PreloadScope.Map` com liberação na troca de versão, preload no início de cast. Remover os `Ignore` de `SkillMoments_*` e `SkillPreloads_*`. (FR-10, FR-11, FR-12, FR-15)
  *Done when:* todos os testes `SkillMoments_*` e `SkillPreloads_*` passam; no teste, nenhum pedido de preload fica aberto após `OnMapEnded`.

- [x] **T4.3** [core] Implementar o lado de cast e movimento de `SkillTimeline` (plan §4.4 "Cast" e "Fim", §4.5): `Use`, `OnCast` (virar para o alvo, `SkillCasts.Begin`, `CombatTimeline.StartCast` para jogadores e dorams, aura, lock-on ou marcador de célula, rótulo de nome só para jogadores sem `HideName`), fim em `Ends` por `Advance`, `OnCancel` com uma linha info para cancelamento próprio, escolha de movimento por `SkillDatabase.Motion` com linha padrão, Auto Counter por `KN_AUTOCOUNTER` (D12), ganchos `CastStart`, `CastEnd` e `CastCancel`. Escrever junto os testes `SkillTimeline_Motion_*`, `SkillTimeline_Cast_*` e `SkillTimeline_End_*` de cancelamento. (FR-4, FR-5, FR-6, FR-13)
  *Done when:* esses testes passam; os testes existentes de `CombatTimeline` e `WorldPresenter` passam.

- [x] **T4.4** [core] Implementar o lado de uso de `SkillTimeline` (plan §4.4 "Uso", "Fast move" e "Ganchos"): `OnDamage` (`Blow.FromSkill`, `AddSkillBlow`, um `Used` por lançador, `Hit` por alvo, papel before-hit), `OnNoDamage` (movimento e papel `Success`, sem número de cura), `OnGround`, `OnUnit` (grupo para unidade visível, placeholder), `OnPositionJump` para fast move, `OnRefused` do personagem próprio e os ganchos de uso. Ligação de sessão (plan §4.9): `WorldSession.UseSkills(settings, db, sounds)`, handlers de `SKILL_CAST`, `SKILL_CAST_CANCEL`, `SKILL_DAMAGE`, `SKILL_NO_DAMAGE`, `SKILL_GROUND`, `SKILL_REFUSED`, `UNIT_SNAP`, `UNIT_SLIDE` e `UNIT_VANISH` (termina o cast), `BeginMap` e `EndMap`. Escrever `SkillTimeline_Blow_*` (exceto cura) e `_UseEndsCast_CastEndBeforeUsed`; remover os `Ignore` de `SkillTimeline_Hooks_*`. (FR-6, FR-8, FR-9, FR-10, FR-11, FR-12, FR-13)
  *Done when:* `SkillTimeline_Blow_*` (exceto `_Heal_GreenNumber`), `_UseEndsCast_CastEndBeforeUsed` e `SkillTimeline_Hooks_*` passam; os testes existentes de `WorldSession` passam.

- [x] **T4.5** [core] Implementar `SkillDebugView` em F7 (plan §4.10; atualização 4 Hz; skills, skill armada, cast e bloqueios, delays, últimos 20 `SkillEvent`s, recusas, unidades à vista), já aqui para conferir cast, cancelamento e ganchos no jogo antes da parte visual. Teste `SkillDebugView_ListsEventsAsReceived`. F7 entra em [devtools-commands.md](../../devtools-commands.md) §2 no mesmo commit. (FR-14)
  *Done when:* o teste passa; `devtools-commands.md` §2 lista F7 para o HUD de skills; o código está sob o define dev.

---

## Fase 5: Visual, entrada e bootstrap

- [x] **T5.1** [core] Implementar `SkillEffectPlayer` (carriers em pool, `Start`/`Stop`/`Advance`, posição só por `Play`, `PlayOn` e `Stop`, plan §4.6, D6), `PresenterSkillStage` (plan §4.6) e `SkillUnitMarkers` (placeholder `QuadMesh` plano em `UnitPlaceholderColour`, D8). Escala e direção não são aplicadas (R7 padrão): cada id de efeito que as tenha aparece uma vez em nível info. Testes PlayMode `SkillEffectPlayer_TravelArrivesAtTarget`, `_HeightCarrierFollowsUnit` e `_StopEndsEffect`. (FR-10, FR-11, FR-15)
  *Done when:* os três testes PlayMode passam; um teste mostra uma única linha info de escala/direção por id de efeito.

- [x] **T5.2** [core] Cursor e clique armado: `QuadMesh` público e `MouseCursor.ShowAction(int)` para qualquer ação de `cursors.act` (plan §3, §4.8); `OwnInput` roteia cliques armados (plan §4.8: `UseOnUnit`, `UseOnCell` só em chão, direito ou Esc cancela, sem andar nem atacar; clique no chão com bloqueio não muda nada); `SkillCursor` troca para `TargetCursorAction` e, em chão, oculta o `CellCursor` e toca `CellMarkerEffect`. Testes `MouseCursor_ShowAction_AnyAction`, `SkillCursor_ArmedShowsTargetActionThenRestores`, `SkillCursor_GroundMarkerFollowsCell` e um PlayMode de clique armado. (FR-2, FR-5, FR-7)
  *Done when:* os testes de cursor e o PlayMode de clique passam (clique esquerdo armado envia um uso; clique direito desarma sem envio); os testes existentes de `OwnInput` e `MouseCursor` passam sem alteração.

- [x] **T5.3** [core] Barra de cast, rótulos e fiação no bootstrap: `CastBarOverlay` (ordem 955, `QuadMesh` de 64 barras, constantes da SPEC-0014 lidas a cada frame, D8) e `SkillLabelsView` (ordem 960, pool de 32 `Label`s, `SkillLabels.uss`), plan §4.8. `WorldBootstrap` ganha o campo `Skills`, `SkillDatabase.LoadAsync()`, `UseSkills` em sucesso (`LogError` e só o modelo em falha), `Release` em `OnDestroy`, marcador `World.Skills` e a ordem por frame do plan §2. Testes PlayMode `CastBarOverlay_BarOverHeadFillsLinearly_ConstantsApplied`, `CastBarOverlay_ZeroAllocation_50Bars` e `SkillLabelsView_NameOverCaster`. (FR-5, FR-9, FR-15)
  *Done when:* os três testes PlayMode passam; a cena Bootstrap abre sem novos erros em `Logs/Editor.log`; `WorldBootstrap.Skills` aponta para `SkillSettings.asset` na cena.

---

## Fase 6: Interface dev

- [x] **T6.1** [core] Escrever os testes dev (teste primeiro, plan §6.1): `SkillDevRows_*` (job e pais, nível 0, `CanLearn`; com catálogo `NeedsData`), `SkillDevWindow_Learn_SendsSkpointThenUpgrade`, `SkillDevWindow_Use_CallsChoose` e `SkillDevCommands_*` (parse e resolução). Stubs de §4.10; testes marcados `[Ignore("pending T6.2")]`. (FR-3)
  *Done when:* o assembly de teste compila e a execução reporta esses testes como ignorados, não falhos.

- [x] **T6.2** [core] Implementar `SkillDevRows`, `SkillDevCommands` e `SkillDevWindow` (uGUI, plan §4.10, D18, D19): `/skill <id ou nome> [nível]` com resolução e ambiguidade; `/skills` alterna a janela; linhas reconstruídas por `OwnSkills.Version` ou mudança de job; aprender = `OwnCharacter.Command("@skpoint 1")` seguido de `UPGRADE_SKILL` só com `Upgradable`; usar = `OwnSkillUse.Choose(id, nível)` em qualquer nível aprendido, com o resultado na linha. Tudo em `Uninarok.World.Dev`. Em [devtools-commands.md](../../devtools-commands.md), a §1.7 "Skills (SPEC-0015)" com `/skill` e `/skills` e suas sintaxes, no mesmo commit. Remover os `Ignore` de T6.1. (FR-2, FR-3)
  *Done when:* os testes de T6.1 passam; `devtools-commands.md` §1.7 lista `/skill` e `/skills` com a sintaxe; todo o código novo está sob o define dev.

---

## Fase 7: Custo, pendências do responsável e verificação final

- [x] **T7.1** [core] Escrever `Skills_ZeroAllocation_300Units50Casting100Numbers` (plan §6.1: 600 frames após aquecimento, `GC.GetAllocatedBytesForCurrentThread`) e corrigir as alocações que ele achar no código de skills desta spec. (FR-15)
  *Done when:* o teste passa com 0 bytes alocados por frame na atualização de skills.

- [x] **T7.2a** [core] SPEC-0014: flag `HealAmount` (R3). Acrescentar `SkillFlags.HealAmount = 64`, a coluna `HealAmount` no CSV `flags/` (antes de `Source`; as linhas existentes ganham a coluna vazia, a de `LG_EXEEDBREAK` fica `...,1,,Server,0`) e o leitor do importador, e marcar `AL_HEAL`, `AB_HIGHNESSHEAL`, `SU_TUNABELLY` e `HLIF_HEAL` (`skill.cpp` do Hercules, plan §1 S8) nos dados autorados; atualizar a referência de dados da SPEC-0014 se ela listar as colunas e os testes de flags da SPEC-0014 (spec e plano da SPEC-0014 já foram revisados em 2026-12-06). (FR-8)
  *Done when:* um teste mostra que `HealAmount` liga em Heal e fica desligada em Increase AGI e Bash, e que mudar a linha de dados muda a consulta sem mudar código; os testes existentes de `SkillData` e do importador (`Uninarok.SkillData.Tests`, `Uninarok.RoImport.Tests` que leem flags) passam; nenhum valor existente de `SkillFlags` mudou.

- [x] **T7.2** [core] Números de cura (R3, D16, plan §4.5). `SKILL_NO_DAMAGE` resultado 1 de uma skill com `HealAmount`: `level` é a quantidade curada e vira `NumberKind.Heal` verde no alvo; `NumberMotion` do `Heal` ganha o movimento próprio medido no vídeo do dono (surge ~3x maior, encolhe até o normal em ~350 ms, sobe devagar ~35 px/s, esmaece nos últimos ~400 ms, vida ~2,3 s), com os valores em `CombatSettings` (`HealStartScale`, `HealShrinkMs`, `HealRiseSpeed`, `HealLifeMs`, `HealFadeMs`) e `combat-reference.md` atualizado no mesmo commit (as linhas `NumberHeal` e "números de cura" hoje dizem "mesmo tamanho e arco": corrigir). Escrever `SkillTimeline_Heal_GreenNumber` e `NumberMotion_Heal_*`. (FR-8)
  *Done when:* `SkillTimeline_Heal_GreenNumber` passa com uma linha `HealAmount` e uma linha sem a flag não mostra número de cura; os testes de `NumberMotion` mostram o tamanho inicial ~3x, o tamanho normal aos ~350 ms, a subida lenta e o esmaecimento; os testes existentes de `NumberMotion`, `CombatTimeline` e `CombatOverlay` passam sem alteração, salvo duas exceções por D16/D22: `NumberMotion_Heal_SameSizeAndArcAsADamageNumber_Green` virou `NumberMotion_Heal_Green_BothOwners` (só a cor) e `CombatTimeline_AddHeal_ShowsAtItsMoment_GreenAndHoldsNoDeath` passa a usar a vida de `HealLifeMs` (ambos afirmavam o arco e a vida do dano, que D16 removeu).

- [~] **T7.3** [core] (cancelada) Testes com dados reais (plan §6.2): `WorldSession_SkillReplay_<fixture>` para as fixtures (a) a (f) (lista final de skills, unidades, ordem de ganchos de um Fire Bolt, SP igual a `@stats`) e `SkillDataBinding_SuccessSetComplete`; marcados `NeedsData` e ignorados com mensagem quando faltarem fixtures ou assets. (FR-1, FR-4, FR-9, FR-10, FR-11, FR-13)
  *Done when:* os testes estão escritos; sem fixtures ou assets, cada um aparece como ignorado com a sua mensagem.
  *Cancelada em 2026-12-06 (dono):* sem fixtures gravadas; o dono as fornece quando quiser ou ao achar um erro. O servidor Hercules fica de pé e o código dele está no projeto, então os pacotes são conferidos direto nele. Não bloqueia o fechamento.

- [x] **T7.4** [quick] Verificação final: rodar as suítes EditMode e PlayMode de `Uninarok.World`, `Uninarok.Units`, `Uninarok.Networking` e os testes de skills (`NeedsData` reportados como ignorados); gerar o build de release via Unity-MCP sem `DEVELOPMENT_BUILD` e sem o define do editor. (FR-3, FR-14)
  *Done when:* as suítes passam, com as contagens reportadas; o build de release é bem-sucedido e não contém `SkillDevRows`, `SkillDevWindow`, `SkillDevCommands` nem `SkillDebugView`, e `/skill` é comando desconhecido nele.

---

## Fase 8: Revisão FR-16 (contexto dos efeitos e golpes alinhados)

> Revisão 2026-12-07 (plan §4.11, §6.1, §7, D23 a D25, R16 a R18). **Ordem entre specs:** (1) revisão da SPEC-0012 (`EffectSystem.Play(path, in EffectContext, loop)`, `UsesHits`, `TryGetHitTime`, `PresenterEffectEntities`); (2) revisão da SPEC-0014 (`EffectPartKind` Part, Ring, Spr, Shake e Sound, e o importador); (3) esta fase. Nenhuma tarefa desta fase começa antes de (1) e (2) estarem concluídas. `SkillMoments` nunca chama o efeito para uma parte `Sound` (R16): só toca o cue.
> Tarefas marcadas (`[x]`) não mudam; o código que esta revisão altera entra como **rework** com o id da tarefa original. A ordem das tarefas desta fase é a de dependência; cada uma deixa o projeto compilando.

- [x] **T8.1** [quick] Acrescentar `HitAlignWaitMs` = 1000 ms a `SkillSettings` (acréscimo a T2.2) e ao asset `Assets/Settings/World/SkillSettings.asset` (acréscimo a T5.3), como valor de engenharia e não por skill (plan §4.9). (FR-16)
  *Done when:* o asset `SkillSettings.asset` tem `HitAlignWaitMs` com valor 1000 e o projeto compila.

- [x] **T8.2** [core] Testes primeiro do FR-16 (plan §6.1, §7): acrescentar os contratos de §4.11 para o assembly de teste compilar: `SkillPlace` com `Hits` e `Align` (padrões 1 e 0); `ISkillEffects` com `UsesHits` e `TryGetHitTime`, com `SkillEffectPlayer` delegando a `EffectSystem.UsesHits` e `EffectSystem.TryGetHitTime` (SPEC-0012 revisada) e `FakeSkillEffects` (`SkillMomentsKit.cs`) e `CountingEffects` (`SkillZeroAllocationTests.cs`) retornando false por padrão; `SkillPartFilter` e `SkillHitTimes`; `SkillMoments.StartEffect` com filtro, `UsesHits`, `HitTimes` e `Forget`; `CombatTimeline.HoldSkillBlow` e `ReleaseSkillBlow`, com stubs que lançam `NotImplementedException`. Escrever `SkillMoments_Filter_*`, `SkillMoments_HitTimes_*` e `SkillMoments_SoundPart_DoesNotCallEffect` (R16), marcados `[Ignore("pending T8.3")]`; `CombatTimeline_HoldSkillBlow_*`, `[Ignore("pending T8.4")]`; `SkillEffectPlayer_Context_*` (PlayMode), `[Ignore("pending T8.5")]`; `SkillTimeline_Context_*` das pontas por papel, `[Ignore("pending T8.6")]`; `SkillTimeline_Context_UsesHits_*` (início uma vez por resultado, números na chegada, prazo, falha no início, menos objetos que golpes, retidos cheios), `[Ignore("pending T8.7")]`. (FR-8, FR-10, FR-13, FR-16)
  *Done when:* o assembly de teste (EditMode e PlayMode) compila e a execução reporta esses testes como ignorados, não falhos; os testes existentes de `SkillMoments_*`, `SkillEffectPlayer_*` e `SkillTimeline_*` passam sem alteração.

- [x] **T8.3** [core] Rework de T4.2 (`SkillMoments`, plan §4.11 "Pontas por papel" e "Revisão FR-16", R16): `StartEffect` aplica o `SkillPartFilter` por parte (`HitsOnly` só partes `UsesHits`, `NoHits` só as demais); `UsesHits(effectId)` consulta `ISkillEffects.UsesHits` por parte, sem carregar asset; na cópia 0 de uma parte `UsesHits` com `Align ≠ 0`, guarda (align, token, início) em array fixo de 512 (cheio → `Failed` para esse align); `Start` negativo → `Failed`; `HitTimes(align, into)`: sem registro → `Waiting`, senão `TryGetHitTime` por golpe, `Ready` quando o golpe 0 responde, convertido por início + segundos × 1000; mais de uma parte `UsesHits` no mesmo resultado vale a primeira registrada; `Forget(align)` libera o registro. Parte `Sound` nunca chama `ISkillEffects.Start` (só o cue pelo `ISoundCentre`). Remover os `Ignore` de `pending T8.3`. (FR-10, FR-15, FR-16)
  *Done when:* os testes `SkillMoments_Filter_*`, `SkillMoments_HitTimes_*` e `SkillMoments_SoundPart_DoesNotCallEffect` passam; os testes existentes de `SkillMoments_*` passam sem alteração.

- [x] **T8.4** [core] Acréscimo ao `CombatTimeline` da SPEC-0011 (plan §4.11 "CombatTimeline", D25): `HoldSkillBlow(blow, m, holdMs, deadline)` guarda o `Blow` em array fixo de 256 golpes retidos e chama `StartSkillUse`, sem agendar números; sem vaga, retorna 0 e o golpe segue como `AddSkillBlow`; retidos contam em `PendingOn` (a morte do alvo espera); `ReleaseSkillBlow(token, hitAt)` chama `AddNumbers` com os momentos dados (parte i do multi-hit em `hitAt[i]`, total junto; mão esquerda relativa a `hitAt[0]`), e com `hitAt` vazio usa a temporização da SPEC-0011; `Advance` solta pelo prazo um retido esquecido, a partir de `now`; `Clear` esquece os retidos. `AddSkillBlow` não muda. Remover os `Ignore` de `pending T8.4`. (FR-8, FR-16)
  *Done when:* os testes `CombatTimeline_HoldSkillBlow_*` passam (sem números até soltar, morte segurada, multi-hit e total nos momentos dados, prazo, `Clear`); os testes existentes de `CombatTimelineTests` passam sem alteração.

- [x] **T8.5** [core] Rework de T5.1 (`SkillEffectPlayer`, plan §4.11 "Sem deslocamento duplicado", D23): `Start` escolhe o modo pelo `EffectPart.Kind`, nunca pela skill. Partes `Str`, `Sprite`, `Quad`, `Cylinder` e `Model` seguem como hoje (carrier de trajeto com lerp no `Travel`, carrier de altura ou `PlayOn` da unidade). Partes `Procedural`, `Part`, `Ring`, `Spr` e `Shake` usam o modo contexto: `EffectSystem.Play(asset, new EffectContext(âncora, outra, hits), loop)`, com âncora `EffectEnd.Entity(UnitId)` (Unit, Travel) ou `EffectEnd.At(stage.Cell(X, Y))` (Cell), e outra `EffectEnd.Entity(FromId)` ou `default`; sem carrier e sem lerp. `HeightOffset` ≠ 0 nesse modo gera uma linha info por asset. O slot do token continua para `Stop`, `IsActive` e `TryGetHitTime`. Remover os `Ignore` de `pending T8.5`. (FR-10, FR-16)
  *Done when:* os testes PlayMode `SkillEffectPlayer_Context_*` passam (`Procedural` em `Travel` sem carrier nem lerp; `Str` em `Travel` ainda com lerp; `TryGetHitTime` repassado; altura em modo contexto gera uma linha info); `SkillEffectPlayer_TravelArrivesAtTarget`, `_HeightCarrierFollowsUnit` e `_StopEndsEffect` passam sem alteração.

- [x] **T8.6** [core] Rework de T4.3 e T4.4 (`SkillTimeline`, plan §4.11 "Pontas por papel" e "Revisão FR-16"): `FromId` passa a ser a outra ponta em todo tipo de `SkillPlace`; cada papel e efeito recebe âncora, outra ponta e `Hits` conforme a tabela de §4.11 (cast, aura, lock-on, marcador de célula, `Casting`, `Release`, `Caster`, `PerBlow`, `ToTarget`, `BeforeHit`, `Target`, `Hit`, `Success`, `Ground` e efeito de unidade de chão); `StartRoles` recebe o filtro de partes; `StartCastEffects`, `BeginUse`, `PerBlowEffect`, `OnNoDamage`, `OnGround` e `OnUnit` passam as pontas. Sem retenção nesta tarefa: resultado sem parte `UsesHits` segue o caminho atual. Remover os `Ignore` de `pending T8.6`. (FR-10, FR-16)
  *Done when:* os testes `SkillTimeline_Context_*` das pontas passam (tabela de §4.11, inclusive cada `0x0117` do Meteor Storm e o efeito de unidade de chão); os testes existentes de `SkillTimeline_*` passam sem alteração.

- [x] **T8.7** [core] Rework de T4.4 (`SkillTimeline`, plan §4.11 "Uma vez por resultado", D24, D25, R17): resultado com parte `UsesHits` é retido. `OnDamage` pergunta `RolesUseHits` (laço sobre as refs, sem alocar); se sim, `HoldSkillBlow` com `deadline = first + HitAlignWaitMs`, `align` novo (contador ≠ 0), `ToTarget` agora e `BeforeHit`/`Target`/`Hit` do golpe 0 com `SkillPartFilter.HitsOnly`, `Hits = count`, `Align = align`. `HeldResult` em array fixo de 256 (cheio → caminho atual com um aviso por sessão). `Advance`, antes de `_moments.Advance`, consulta `HitTimes(align, stackalloc uint[64])`: `Ready` → esses momentos; `Failed` ou prazo vencido → `now + i × MultiHitGapMs`; golpe sem tempo próprio usa o anterior + `MultiHitGapMs`; momentos nunca antes de `now` nem fora de ordem. Então `ReleaseSkillBlow`, `BeforeHit` (momento − lead, nunca antes de `now`), `Target` e `Hit` de cada golpe com `SkillPartFilter.NoHits`, ganchos `Hit` (FR-13) nos momentos, e `Forget(align)`. Remover os `Ignore` de `pending T8.7`. (FR-8, FR-10, FR-13, FR-15, FR-16)
  *Done when:* `SkillTimeline_Context_UsesHits_StartsOncePerResult`, `_NumbersAtArrival`, `_FallbackAtDeadline`, `_StartFailed_FallsBackNow`, `_FewerObjectsThanHits` e `_HeldFull_UsesServerTiming` passam; os testes existentes `SkillTimeline_Blow_*` e `SkillTimeline_Hooks_*` passam sem alteração.

- [x] **T8.9** [core] Rework de T8.7 (plan §4.11 passo 2, D27): num resultado retido, `OnDamage` também inicia o papel `ToTarget` com `SkillPartFilter.NoHits`, no momento do pacote, com o mesmo `Travel` (`launches` = agora, `arrives` = primeiro acerto) e sem `Align`. Teste primeiro: `SkillTimeline_Context_UsesHits_PlainToTargetPartStartsAtPacket`, com uma parte comum e uma parte `Sound` em `ToTarget` junto de uma parte `UsesHits`. Feita antes da T8.8. (FR-10, FR-16)
  *Done when:* o teste novo passa (cada parte de `ToTarget` começa uma única vez; o cue do `Sound` toca no pacote) e os testes existentes de `SkillTimeline_*` passam sem alteração.

- [x] **T8.8** [core] Estender `Skills_ZeroAllocation_*` (extensão de T7.1) com resultados retidos: 50 lançadores com partes `UsesHits` (`CountingEffects` com `UsesHits` verdadeiro), além da carga de 300 unidades, 50 lançando e 100 números; 600 frames após aquecimento com `GC.GetAllocatedBytesForCurrentThread`; corrigir no código de skills e de `CombatTimeline` desta revisão o que o teste achar. (FR-15, FR-16)
  *Done when:* `Skills_ZeroAllocation_300Units50Casting100Numbers` e a variante com resultados retidos passam com 0 bytes alocados por frame na atualização de skills.

---

## Fase 9: Pose de Fingir de Morto (FR-4)

- [x] **T9.1** [core] Testes primeiro e implementação no mesmo commit (plan §4.4, D28): pacote `0x0196` com a referência de pacotes atualizada, ícone 29 de qualquer unidade em `STATUS_CHANGE` e `0x0196`, pose de morto sem ganchos de morte e volta a de pé. (FR-4)
  *Done when:* os testes cobrem ligar e desligar na própria unidade e em outra, unidade que entrou na visão como morta e voltou, e nenhum som ou efeito de morte; em um servidor local o personagem deita e levanta, e a linha `NV_TRICKDEAD` do `visual-check.md` é atualizada.
  *Conferido em 2026-12-11:* `TrickDeadTests` passam; no servidor local o personagem próprio deitou e levantou. A visão de outro jogador fica na aceitação pelo responsável.

---

## Fase 10: Correções da conferência visual (FR-5, FR-10)

- [x] **T10.1** [core] Testes primeiro (plan §4.4, D30): um uso que chega como dano e sem dano toca `Caster` e anuncia `Used` uma vez, nas duas ordens; dois usos seguidos pelo mesmo tipo de pacote continuam dois; `UsedMergeMs` em `SkillSettings` e no asset. (FR-10)
  *Done when:* os testes passam; Magnum Break com e sem alvo toca a cúpula uma vez.

- [x] **T10.2** [core] Testes primeiro (plan §4.6, D29): refs `Casting` sem laço forçado; aura, lock-on e marcador em laço; parte `Loop` termina no fim do cast. Conferir que cada id usado em `Casting` que precisa durar o cast tem a parte marcada `Loop`. (FR-5)
  *Done when:* os testes passam; o clarão de Disparo Violento toca uma vez no cast; a lista de ids de `Casting` conferidos vai no relatório.

## Fase 11: Correções da conferência do Mercador (FR-5, FR-8)

- [x] **T11.1** [core] Testes primeiro (plan §4.4, D31): skill sem tempo de cast mostra o rótulo no uso, uma vez (dano, sem dano e chão); com tempo de cast não repete; `HideName` e monstros não mostram. (FR-5)
  *Done when:* os testes de timeline passam, inclusive o de alocação zero.

- [x] **T11.2** [core] Testes primeiro (plan §4.4, D32): pacote com `Damage == -30000` anuncia o uso e o movimento, sem golpe, número, `Hit` nem efeitos de acerto; o pacote de dano seguinte funciona normal. (FR-8)
  *Done when:* os testes de timeline passam.

## Fase 12: Correções da conferência do Ladrão (FR-4)

- [x] **T12.1** [core] Testes primeiro (plan §4.4, D33): linha com `CastFrozen` falso toca a ação de cast uma vez e segura o último frame; as linhas atuais (verdadeiro) seguem no frame 0; dados de `TF_PICKSTONE` em `motions/thief.csv`: `Cast` = `PickUp`, `CastFrozen` = 0, `Use` = `None`; reimportar. (FR-4)
  *Done when:* os testes passam e nenhuma outra skill com ação de cast fica com `CastFrozen` falso.

## Fase 13: Pendentes das primeiras classes (FR-11)

Depende da T17.1 da SPEC-0014 (`EffectPart.Once`, `GroundUnitHidden`). A Fire Ball (FR-16) não pede código aqui: vem da T17.3 da SPEC-0014.

- [x] **T13.1** [core] Testes primeiro (plan §4.6, revisão 2026-12-10, D34): modo de unidade em `SkillMoments` e em `SkillTimeline.OnUnit`; `UnitRestartLeadMs` = 128 em `SkillSettings` e no asset. (FR-11)
  *Done when:* os testes mostram uma parte de 640 ms recomeçando a cada 512 ms até o `EndGroup`, uma parte `Once` tocando uma vez, uma parte sem duração em laço e o `EndGroup` parando as cópias em curso; o teste de alocação zero passa; a Fire Wall (25) fica acesa até a unidade sair.

- [x] **T13.2** [quick] Testes primeiro (plan §4.6, D35): `SkillUnitMarkers` e `OnUnit` não desenham o tipo com `GroundUnitHidden`; o tipo sem linha segue com o marcador. (FR-11)
  *Done when:* os testes passam; Escudo Sagrado, Tempestade de Raios e Chuva de Flechas não mostram quadrado laranja.

## Fase 14: Cavaleiro (FR-5, FR-8, FR-10)

Depende da T19.1 da SPEC-0014 (`FirstHit`, `Interrupted`, `NameOnUse`, `AutoCounterMsPerLevel`). Os dados das skills vêm das T19.2 e T19.3 de lá.

- [x] **T14.1** [core] Testes primeiro (plan §4.4 e §4.6, revisão 2026-12-10, Cavaleiro; D36, D37): papel `FirstHit` no acerto 0 de cada resultado, pelo caminho do `Hit` (alinhamento do §4.11 incluído); postura do Auto Counter armada por slot desde o `SKILL_CAST` até `AutoCounterMsPerLevel` × nível do `0x09CB` (antes dele, `AutoCounterStanceMs`); `OnCancel` com a postura armada e sem cast toca o `Interrupted` da skill da postura no lançador e desarma; com cast em curso, o `Interrupted` da skill do cast. (FR-10)
  *Done when:* os testes mostram um resultado de 3 golpes tocando `FirstHit` uma vez e `Hit` três vezes; um `0x01B9` 1,5 s depois de uma postura de nível 5 tocando o `Interrupted` uma vez, e nenhum depois de desarmada ou passado o tempo; um cast cancelado sem linha `Interrupted` sem efeito; o teste de alocação zero passa.

- [x] **T14.2** [quick] Testes primeiro (plan §4.4, D38, D39): skill com `NameOnUse` não mostra o nome no cast e mostra no uso; `SKILL_DAMAGE` com `Count` -3 dá três golpes, com a mesma divisão do número que o `Count` 3. (FR-5, FR-8)
  *Done when:* os testes de timeline passam; a Brandir Lança mostra o nome só no uso e três números por alvo.

## Fase 15: Golpe recebido (FR-10)

Depende da T20.1 da SPEC-0014 (`Struck`).

- [x] **T15.1** [core] Testes primeiro (D40): `OnDamage` toca o `Struck` da skill no alvo no momento do pacote, uma vez por resultado, com ou sem resultado retido; nada no acerto. (FR-10)
  *Done when:* os testes de timeline mostram um resultado de 3 golpes tocando `Struck` uma vez no pacote e `FirstHit` uma vez no acerto 0; o teste de alocação zero passa.

## Fase 16: Lançador virado para o alvo no uso (FR-4)

- [x] **T16.1** [core] Testes primeiro (D41): o primeiro anúncio de um uso (`SKILL_DAMAGE` ou `0x09CB`, sem cast antes) vira o lançador para o alvo; em si mesmo não vira; o segundo pacote do mesmo uso não vira de novo. (FR-4)
  *Done when:* os testes de timeline passam; o teste de alocação zero passa.

---

## Fase 17: Marcador ao mirar desligado (FR-2)

- [x] **T17.1** [quick] `WorldSettings.AimGroundMarker` (desligado) decide se o `SkillCursor` recebe o `CellMarkerEffect`. (FR-2)
  *Done when:* o projeto compila, os testes de `SkillCursor` passam e, em jogo, mirar uma skill de chão mostra só o cursor de alvo.

## Fase 18: Rótulos de skill em UXML (FR-5)

- [x] **T18.1** [core] `SkillLabelsView` em UXML: a camada `UI/Skills/SkillLabels.uxml` e um `SkillLabel.uxml` clonado por posição do pool ao ligar a vista; campos `LayerTree` e `LabelTree`, ligados na cena Bootstrap. Sem mudança de comportamento nem de visual. (FR-5)
  *Done when:* `SkillLabelsViewPlayTests` e `SkillZeroAllocationViewPlayTests` passam (0 B por frame).

## Pendências na SPEC-0014 (não são tarefas desta spec)

FR-5, FR-10 e FR-11 seguem **Implementando** porque parte do texto deles é entregue por tarefas abertas em [tasks.md da SPEC-0014](../0014-skill-data/tasks.md):

- FR-5: marcador de célula com a largura da área da skill (T23.7).
- FR-10: pacote de dano com nível -2 sem o efeito *target* (T27.3).
- FR-11: modelo das armadilhas e disparo pela troca de aparência da unidade (T24.2, T24.3).

---

## Aceitação pelo responsável (não são tarefas)

- Conferir no servidor `display_status_timers`, `display_skill_fail`, `skill_add_range` e `@showdelay` e registrar com a evidência (plan §1, Fase 0). `@skpoint` exige conta GM (R14).
- Confirmar no jogo o cursor de alvo (ação 10 de `cursors.act`) e a manutenção do frame 0 da ação de cast; conferir que dano durante o cast não substitui a pose de cast (plan §4.5).
- Confirmar no jogo o movimento do número de cura (valores aproximados do vídeo, em `CombatSettings`), decidir R9 (alvo trap) e confirmar o padrão R7 (escala e direção não aplicadas).
- Executar os critérios de sucesso da spec §5 em um servidor local, com screenshots de movimento, barra, efeito e som em `evidence/`, e a captura do profiler de FR-15.
- (FR-16, plan §6.1 manual) Em um servidor local: Fire Bolt nível 5 com 5 lanças, cada número saindo quando a lança chega, e as lanças acompanhando o alvo que anda; Fire Ball saindo do conjurador e explodindo no alvo; Soul Strike com uma alma por golpe; Meteor Storm com um meteoro em cada célula que o servidor avisa. Evidência em `evidence/`.
- (FR-16, R17) Medir no jogo o atraso entre o início do efeito e a chegada dos números, e ajustar `HitAlignWaitMs` em `SkillSettings.asset` se necessário.
- (FR-16, R18, resolvido em 2026-12-10) Confirmar no jogo que a explosão e o número da Fire Ball saem na chegada das bolas (T17.3 da SPEC-0014).
