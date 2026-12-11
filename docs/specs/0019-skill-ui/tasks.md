# TASKS-0019: Janela de skills

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**How to use this file**
- Ramo: `feature/0019-skill-ui`, a partir de `main` depois do merge de `feature/0018-ui-windows`.
- Pré-requisito: todas as tarefas de [SPEC-0018](../0018-ui-windows/tasks.md) feitas antes da Fase 0.
- Os dados do cliente e os dbs do Hercules estão no disco: as tarefas que regeram assets rodam os menus pelo Unity-MCP. Enquanto o asset não for regerado, os testes `NeedsData` são ignorados com mensagem.
- Assets e cena são criados ou editados pelo Unity (Unity-MCP), não à mão.
- Rodar só os testes da tarefa e os grupos da fase. Nenhum código novo é dev-only; o importador da skin é de editor (`UNITY_EDITOR`, pasta `Editor/`).

---

## Phase 0: Pré-requisitos de visibilidade

- [x] **T0.1** [quick] Tornar `UnitSystem.StepOne` e `UnitSystem.Unregister` públicos (SPEC-0009). Plan §4.8, §7. (FR-8)
  *Done when:* os dois são `public` e o projeto compila sem novos warnings.

- [x] **T0.2** [quick] Tornar `WorldPresenter.Loader` público e somente leitura (SPEC-0010). Plan §4.8, §7. (FR-8)
  *Done when:* a propriedade `Loader` existe, é pública, sem setter, e o projeto compila.

- [x] **T0.3** [quick] Criar a camada `UiPortrait` no `TagManager` e excluí-la do `cullingMask` da câmera do mapa (`RoCamera`). Plan §4.8, §7. (FR-8)
  *Done when:* `ProjectSettings/TagManager.asset` tem a camada `UiPortrait` e o `cullingMask` da `RoCamera` não a inclui.

## Phase 1: Dados do cliente e catálogo

- [x] **T1.1** [core] Escrever os testes antes do código, com `[Ignore]` apontando a tarefa que os implementa: casos novos de `RoSkillClientTablesTests` (também os de descrição), `RoSkillDataBuilderTests`, `RoSkillDbTests`, `RoSkillTreeDbTests`, `SkillDatabaseTests`, `SkillDescriptionsTests`, `RoSkillLubMappingTests` e `SkillDataReferenceTests`. Plan §6. (FR-1, FR-4, FR-6, FR-9, FR-10)
  *Done when:* o projeto compila e os casos novos aparecem como ignorados.

- [x] **T1.2** [core] Adicionar a `SkillRecord`, a `SkillCatalogAsset` e às consultas de `SkillDatabase` (`PrerequisitesOf`, `SpCost`, `SlotsOf`, `CastTimesOf`) os campos e a leitura do §4.1 e do §4.10 (`SkillCastTime`, `CastTimes`); asset antigo, com campos vazios, não lança. Plan §4.1, §4.10. (FR-1, FR-6, FR-9, FR-10)
  *Done when:* `SkillDatabaseTests` passa sem `[Ignore]`.

- [x] **T1.3** [core] Ler `bSeperateLv`, `_NeedSkillList`, `SpAmount` e `MaxLv` em `ReadInfoList` (parâmetro `readBase`), com `log.Undecodable` para tipo errado ou par incompleto, e `TreeSlotsByJob` em `ReadTree`. Se o arquivo tiver outro campo de pré-requisito por job, parar e reportar, sem implementar. Plan §4.1. (FR-1, FR-4, FR-6, FR-9)
  *Done when:* `RoSkillClientTablesTests` passa sem `[Ignore]`.

- [x] **T1.4** [core] `RoSkillDataBuilder` copia os campos e arrays novos para `SkillCatalogAsset`; job sem slot na entrada fica com -1; skill só do servidor fica sem SP; tempos de conjuração do db com a regra Renewal de fixa/variável; skill fora do db sem tempos. Plan §4.1, §4.10, §3. (FR-1, FR-6, FR-9, FR-10)
  *Done when:* `RoSkillDataBuilderTests` passa sem `[Ignore]`.

- [x] **T1.5** [core] `RoSkillDb` lê `SPCost`, `CastTime`, `FixedCastTime`, `AfterCastActDelay` e `CoolDown` (`LvN` ou valor único) e a listagem ganha a seção "SP cliente × servidor". Plan §4.1, §4.10. (FR-9, FR-10)
  *Done when:* `RoSkillDbTests` passa sem `[Ignore]`.

- [x] **T1.6** [core] Criar `RoSkillTreeDb` (`skill_tree.conf`, caminho em `RoImportSettings.SkillTreePath`, ausente gera `SourceMissing`) e a seção "Pré-requisitos cliente × servidor" com a diferença de `MaxLv`. Plan §4.1. (FR-6)
  *Done when:* `RoSkillTreeDbTests` passa sem `[Ignore]`.

- [x] **T1.7** [core] `RoSkillDataImporter` grava os arrays novos; `docs/original-client-skill-data.md` §5b é atualizado no mesmo commit. Plan §4.1, §7. (FR-1, FR-4, FR-6, FR-9)
  *Done when:* `RoSkillLubMappingTests` passa com os dados do cliente, ou é ignorado com mensagem se eles faltarem; §5b cita `bSeperateLv`, `MaxLv`, `_NeedSkillList`, `SpAmount` e o slot.

- [x] **T1.8** [core] Descrições: `SkillDescriptionAsset`, `SkillDescriptions`, `RoSkillClientTables.ReadDescriptions` (`luafiles514/lua files/skillinfoz/skilldescript.lub`, global `SKILL_DESCRIPT`) e gravação de `Data/Skills/SkillDescriptions.asset` pelo `RoSkillDataImporter`; `original-client-skill-data.md` §5b ganha o formato de `skilldescript.lub` no mesmo commit. Formato e regras no plano: título descartado, cores, ` l ` → ` | ` nas linhas de tabela. Ler só pelo `RoLubReader`/`RoLuaReader`, nunca bytes à mão. Plan §4.10. (FR-10)
  *Done when:* os casos de descrição de `RoSkillClientTablesTests` e `SkillDescriptionsTests` passam sem `[Ignore]`, e o caso `AL_TELEPORT` de `RoSkillLubMappingTests` passa com os dados do cliente.

- [x] **T1.9** [quick] Reimportar `Data/Skills/SkillCatalog.asset` e `Data/Skills/SkillDescriptions.asset` pelo menu `Tools/Ragnarok/Skills/Import Skill Data`, rodado pelo Unity-MCP, com as seções de divergência anexadas à tarefa; os assets regerados vão num commit próprio. Plan §7. (FR-1, FR-4, FR-6, FR-9, FR-10)
  *Done when:* o catálogo tem `Prerequisites`, `SpAmounts` e `SkillSlotsByJob` preenchidos, o catálogo tem os tempos de conjuração, o asset de descrições tem `AL_TELEPORT`, e `SkillDataReferenceTests` passa (inclusive Aumentar Agilidade nível 1 = 200, 800, 1000, 0), sem colisão de slot nos 39 jobs cobertos.
  - **Divergências cliente × servidor** (listagem do import de 2026-12-11; 780 linhas no total, 40 mostradas, 740 omitidas; texto integral no relatório da execução):

```text
SP cliente × servidor (671)
  WZ_EARTHSPIKE nível 1: cliente 14, servidor 12
  WZ_EARTHSPIKE nível 2: cliente 18, servidor 14
  WZ_EARTHSPIKE nível 3: cliente 22, servidor 16
  WZ_EARTHSPIKE nível 4: cliente 26, servidor 18
  WZ_EARTHSPIKE nível 5: cliente 30, servidor 20
  TF_PICKSTONE nível 1: cliente 2, servidor 3
  AM_CP_HELM nível 1: cliente 20, servidor 25
  AM_CP_HELM nível 2: cliente 20, servidor 25
  AM_CP_HELM nível 3: cliente 20, servidor 25
  AM_CP_HELM nível 4: cliente 20, servidor 25
  AM_CP_HELM nível 5: cliente 20, servidor 25
  CR_GRANDCROSS nível 7: cliente 78, servidor 79
  SA_MONOCELL nível 1: cliente 0, servidor 1
  SA_CLASSCHANGE nível 1: cliente 0, servidor 1
  SA_SUMMONMONSTER nível 1: cliente 0, servidor 1
  SA_REVERSEORCISH nível 1: cliente 0, servidor 1
  SA_DEATH nível 1: cliente 0, servidor 1
  SA_FORTUNE nível 1: cliente 0, servidor 1
  SA_TAMINGMONSTER nível 1: cliente 0, servidor 1
Pré-requisitos cliente × servidor (107)
  Novice ALL_INCCARRY: MaxLv cliente 10, servidor 1
  Merchant ALL_BUYING_STORE: MaxLv cliente 2, servidor 1
  Merchant ALL_BUYING_STORE: pré-requisitos cliente [], servidor [MC_VENDING 1]
  Priest MG_SAFETYWALL: pré-requisitos cliente [MG_NAPALMBEAT 7, MG_SOULSTRIKE 5], servidor [PR_ASPERSIO 4, PR_SANCTUARY 3]
  Crusader AL_CURE: pré-requisitos cliente [AL_HEAL 2], servidor [CR_TRUST 5]
  Crusader AL_DP: pré-requisitos cliente [], servidor [AL_CURE 1]
  Crusader AL_HEAL: pré-requisitos cliente [], servidor [AL_DEMONBANE 5, CR_TRUST 10]
  Sage WZ_EARTHSPIKE: pré-requisitos cliente [MG_STONECURSE 1], servidor [SA_SEISMICWEAPON 1]
  Sage WZ_HEAVENDRIVE: pré-requisitos cliente [WZ_EARTHSPIKE 3], servidor [WZ_EARTHSPIKE 1]
  Rogue AC_VULTURE: pré-requisitos cliente [AC_OWL 3], servidor []
  Rogue AC_DOUBLE: pré-requisitos cliente [], servidor [AC_VULTURE 10]
  Rogue HT_REMOVETRAP: pré-requisitos cliente [HT_LANDMINE 1], servidor [AC_DOUBLE 5]
  Bard BD_LULLABY: pré-requisitos cliente [], servidor [BA_WHISTLE 10]
  Bard BD_DRUMBATTLEFIELD: pré-requisitos cliente [], servidor [BA_APPLEIDUN 10]
  Bard BD_ROKISWEIL: pré-requisitos cliente [], servidor [BA_ASSASSINCROSS 10]
  Bard BD_SIEGFRIED: pré-requisitos cliente [], servidor [BA_POEMBRAGI 10]
  Dancer BD_LULLABY: pré-requisitos cliente [], servidor [DC_HUMMING 10]
  Dancer BD_DRUMBATTLEFIELD: pré-requisitos cliente [], servidor [DC_SERVICEFORYOU 10]
  Dancer BD_ROKISWEIL: pré-requisitos cliente [], servidor [DC_DONTFORGETME 10]
```


## Phase 2: Pontos de skill e sessão

- [x] **T2.1** [core] Escrever `OwnStatusSkillPointTests` antes do código, com `[Ignore]`. Plan §6. (FR-2)
  *Done when:* o projeto compila e os testes aparecem como ignorados.

- [x] **T2.2** [core] `OwnStatus` ganha `SkillPoints` (variável 12, `CharInfo.SkillPoint`, `Reset`) e `PARAMETER_CHANGE.md` é atualizado no mesmo commit. Plan §4.2, §7. (FR-2)
  *Done when:* `OwnStatusSkillPointTests` passa sem `[Ignore]`, e `PARAMETER_CHANGE.md` documenta a variável 12.

- [x] **T2.3** [quick] Acrescentar `WorldSession.CharacterId`, `OwnSkills.ListReceived` e tornar `WorldBootstrap.SkillDb` público (só leitura). Plan §3, §4.3, §7. (FR-1, FR-4)
  *Done when:* `WorldSessionTests` (ampliado) passa e `ListReceived` vira `false` no `Reset`.

## Phase 3: Modelo da janela (Uninarok.World, puro)

- [x] **T3.1** [core] Criar os tipos e assinaturas do §4.3 e do §4.4 (`SkillTab`, `SkillCell`, `SkillCellLook`, `SkillWindowModel`, `ISkillLevelStore`, `SkillTabs`, `SkillPending`) com corpo vazio, e escrever `SkillWindowModelTests` e `SkillPendingTests` com `[Ignore]` por tarefa. Plan §4.3, §4.4, §6. (FR-1 a FR-9)
  *Done when:* o projeto compila e os testes aparecem como ignorados.

- [x] **T3.2** [core] Implementar abas e células: cadeia por `Parent`, abas visíveis e `CurrentClassTab`, slots com colisão e `LogWarning`, aba `Etc`, linhas. Plan §4.3. (FR-1, FR-7)
  *Done when:* os casos de abas de `SkillWindowModelTests` passam sem `[Ignore]`.

- [x] **T3.3** [core] Implementar nível escolhido (`Step`, `CanStep`, store por `CharacterId`, limite ao `ListReceived`) e `Use` (`Choose` com o nível escolhido; passiva e não aprendida não enviam). Plan §4.3, §4.4. (FR-4, FR-5)
  *Done when:* os casos de escolha e uso de `SkillWindowModelTests` passam sem `[Ignore]`.

- [x] **T3.4** [core] Implementar o modo lista no modelo: `RowCount`, `RowCell`, SP do nível escolhido, `Raisable` e passiva sem SP. Plan §4.3. (FR-9)
  *Done when:* os casos de lista de `SkillWindowModelTests` passam sem `[Ignore]`.

- [x] **T3.5** [core] Implementar pendentes: `Click` com pré-requisitos na ordem, `Remaining`, azul, `ResetPending`, e a limpeza por mudança de fora (pontos, lista, job ou personagem). Plan §4.4. (FR-3)
  *Done when:* os casos de pendentes de `SkillPendingTests` passam sem `[Ignore]`.

- [x] **T3.6** [critical] Implementar o Aplicar: fila enviada um pedido por vez com `OwnSkillUse.Learn`, avanço por `SKILL_LEVEL_UP` e `SKILL_LIST`, para sem resposta em `ApplyReplyMs` mantendo a fila, e fechar durante o Aplicar sem enviar mais nada. Plan §4.4, D8, D25, D26. (FR-3)
  *Done when:* os casos de Aplicar de `SkillPendingTests` passam sem `[Ignore]`.

- [x] **T3.7** [core] Implementar o hover: cadeia de pré-requisitos em `Red` com `NeedLevel`, `TabMissing` só por pré-requisito não adquirido, `HoverChanges` ao trocar de skill. Plan §4.4. (FR-6, FR-7, FR-8)
  *Done when:* os casos de hover de `SkillPendingTests` passam sem `[Ignore]`.

## Phase 4: Vista, personagem e ligação

- [x] **T4.1** [core] Criar `SkillWindowSkin` e `RoSkillWindowSkinImporter` (menu `Uninarok/RO Import/Skill window skin`, mesma conversão e regra de peça nula da base) e listar o menu em `docs/editor-tools.md` no mesmo commit. Plan §4.7, D4. (FR-1, FR-4, FR-9)
  *Done when:* `RoSkillWindowSkinImporterTests` passa (peça ausente fica nula com um aviso; nenhuma textura magenta) e o menu está em `docs/editor-tools.md`.

- [x] **T4.2** [quick] Gerar `Data/UI/SkillWindowSkin.asset` pelo menu da T4.1, rodado pelo Unity-MCP, e commitar o asset gerado. Plan §7. (FR-1, FR-9)
  *Done when:* o asset existe e todas as peças da tabela do §4.7 não nulas estão preenchidas.

- [x] **T4.3** [core] Criar `SkillIconCache`, `PlayerPrefsSkillLevelStore` (chave `Uninarok.Skills.ChosenLevel.<characterId>`) e `PlayerPrefsSkillWindowModeStore` (chave `Uninarok.UI.SkillWindow.Mode`). Plan §4.5, §4.9. (FR-4, FR-9)
  *Done when:* `PlayerPrefsSkillLevelStoreTests` passa (ida e volta, personagens separados, valor ilegível ignorado com `LogWarning`) e o modo sem valor vira grade.

- [x] **T4.4** [core] Criar `SkillWindowView` na grade: `SkillWindow.uss`, abas verticais, grade em pool por aba, célula, rodapé, tooltip com um `Label`, textos fixos. Plan §4.5. (FR-1, FR-2, FR-3, FR-6, FR-7)
  *Done when:* os casos de nome com reticências, rodapé `0(1) / 1` e tooltip de `SkillWindowPlayTests` passam; os de `Alt+S` ficam `[Ignore]` até a T4.5.

- [x] **T4.5** [core] Criar `SkillWindowBinder` na cena `Bootstrap`: ação `World/SkillWindow` em `WorldInputActions.inputactions`, `Toggle`, `Closed` chamando `ResetPending` e `portrait.Close()`, `LateUpdate` com `Sync` e `Refresh`, `OnDestroy`. Plan §4.6, D6, D15. (FR-1, FR-3)
  *Done when:* `SkillWindowPlayTests` passa sem `[Ignore]` (`Alt+S` abre e fecha, `S` sozinho não, `HotkeysAllowed` falso ignora, `CloseAll` descarta pendentes, fechar com pendentes não envia nada).

- [x] **T4.6** [core] Criar `SkillWindowPortrait` (cópia de `UnitView` na camada `UiPortrait`, câmera e `RenderTexture` por abertura, `Sit`, `Doridori` por `Tick`, `SetLook`) e ligá-lo ao binder. Plan §4.8, D20-D22. (FR-8)
  *Done when:* `SkillWindowPortraitPlayTests` passa: câmera criada e destruída, `Sit`, `Doridori` alterna a cabeça a cada 150 ms por 2 s, e o `UnitView` do mapa e o modelo não mudam.

- [x] **T4.7** [core] Modo lista: `SkillRowView`, `ScrollView` com barra visível, `ShowMinimize` e `MinimizeClicked` alternando o modo e gravando-o, canto superior esquerdo no lugar, personagem só na grade. Plan §4.5, §4.6, §4.9, D27, D28. (FR-9)
  *Done when:* `SkillWindowListPlayTests` passa (linha de Curar com `◄ Nv : 5 / 5 ►` e `Sp : 25`, `Lv UP` só nas `Raisable`, modo lembrado ao reabrir).

- [x] **T4.8** [core] Escrever e passar `SkillWindowAllocationPlayTests`: janela aberta e parada, na grade com o personagem e na lista, sem alocação por frame. Plan §5, §6. (FR-1, FR-8, FR-9)
  *Done when:* o teste passa com 0 B por frame nos dois modos.

- [x] **T4.9** [core] Criar `SkillDescriptionWindow`, com o botão de relógio e a janela "Informação de Conjuração", e ligá-la ao `SkillWindowBinder` (`Descriptions`, `ShowDescription`, clique direito na célula e na linha, fechar com o dono pelo evento `Closed`). Plan §4.5, §4.6, §4.10, D31, D33. (FR-10)
  *Done when:* `SkillDescriptionPlayTests` passa (abre com o título, troca de conteúdo, `Esc` e X fecham, fecha com a janela de skills, dono nulo não fecha, clique direito não soma pendente, relógio abre a conjuração por nível, desabilitado sem dado, fecha com a de descrição).

## Phase 5: Verificação

- [x] **T5.1** [quick] Rodar os grupos de teste desta spec (`Tests/*/SkillData`, `RoImport/Skills`, `World`, `World/Skills`, `World/UI`) e conferir no `Logs/Editor.log` que não há warnings novos. Plan §6. (FR-1 a FR-10)
  *Done when:* todos os grupos passam sem `[Ignore]` pendente desta spec e o log não tem warning novo.
  *Resultado (2026-12-11):* 36 classes EditMode e 7 PlayMode, uma a uma, todas verdes e sem testes ignorados (ex.: SkillDatabaseTests 30, RoSkillDataBuilderTests 75, SkillDataReferenceTests 47, SkillWindowModelTests 23, SkillPendingTests 20; PlayMode SkillWindowPlayTests 9, ListPlayTests 10, PortraitPlayTests 4, AllocationPlayTests 2, SkillDescriptionPlayTests 14). Um UAL0010 novo em `SkillWindowKit.cs` foi corrigido com `[NoAutoStaticsCleanup]`; os warnings que restam no log são de arquivos que esta spec não tocou (SkillDevTests, SkillTestKit, SkillTimelineUseTests, SoundLoadDriverTests).

## Acceptance by the owner (not tasks)

- Visual no jogo contra as capturas: fontes, cores dos fundos azul e vermelho, abas desenhadas, enquadramento do personagem, medidas da lista e aparência dos botões (plan §8, P6).
- Draw calls com a janela aberta, na grade e na lista, na Frame Debugger (plan §6).
- Roteiro num Hercules local em build de release: um novice sobe de nível, aprende skills pela janela e as usa (spec §5).
- Janelas de descrição de Teleporte e de conjuração de Aumentar Agilidade contra as capturas 17 e 18 (plan P7).
- Curar aprendida no nível 5: a lista mostra `Nv : 5 / 5` com setas e `Sp : 25`.
