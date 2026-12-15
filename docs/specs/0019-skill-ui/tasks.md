# TASKS-0019: Janela de skills

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |
| **Emenda** | 2026-12-11, aprovada pelo responsável (Fases 6 a 8) |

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

## Phase 6: Emenda da revisão visual (2026-12-11)

Emenda aprovada. Referência visual: as capturas 1:1 do responsável (`C:\Users\catdo\AppData\Local\Temp\claude\d9c463d6049f2734\db7775bc-3f3b-4c2d-90d8-de191da1ebc2\images\`: `2.png` lista de referência, `3.png` grade de referência, `1.png` a nossa antes da emenda). Cada tarefa lê só o seu FR (spec §4) e as seções do plano citadas.

- [x] **T6.1** [core] Moldura moderna na skin base: trocar na tabela de peças do `RoUiSkinImporter` (`Editor/RoImport/Editor/Ui/`) `titlebar_*` e `btnbar_*` por `skill_upbar_left/mid/right` e `skill_botbar_left/mid/right`; criar o slot `TitleIcon` em `UiSkin` (`sys_base_off`, `sys_base_on`); `UiWindow` põe o ícone à esquerda do título; `Window.uss` remove a borda azul de 1 px (`rgb(90, 110, 150)`, linhas ~7-8) e ajusta `.ui-window__title` para 20 px e `.ui-window__footer` para 32 px; atualizar `RoUiSkinImporterTests` (caso `Pieces`) e os testes da `UiSkin`. `docs/editor-tools.md` e o PLAN-0018 §4.5 já foram emendados. Plan §4.7 (moldura da base), D35; PLAN-0018 §4.5. (FR-1, FR-9)
  *Done when:* `RoUiSkinImporterTests` e os testes de `UiSkin`/`UiWindow` passam; o importador não cita mais `titlebar_*` nem `btnbar_*`; o projeto compila sem warnings novos.

- [x] **T6.2** [quick] Regerar `Data/UI/UiSkin.asset` pelo menu `Tools/Ragnarok/UI/Import UI Skin`, rodado pelo Unity-MCP, e commitar o asset gerado. Plan §4.7, §7. (FR-1, FR-9)
  *Done when:* todas as peças não nulas da tabela do importador estão preenchidas, incluindo `TitleIcon`, e nenhuma textura é magenta.

- [x] **T6.3** [core] Medidas, fontes e textos da janela de skills: medir em `3.png` e `2.png` o que o plano marca com "medir" e anotar os números no plano §4.5 e §4.9; ajustar `SkillWindow.uss`, `SkillWindowView`, `SkillCellView` e `SkillRowView`: larguras das janelas (grade 561, lista 332 × 405), passo das células (cerca de 80) e das linhas (cerca de 30), `font-size` de nome e nível (grade 10-11 px, lista 11-12 px), nível sem negrito em `rgb(85, 85, 85)` e rosa `rgb(255, 60, 128)` só em `.skill-cell__chosen--lower`, rodapé de 32 px com `Pontos de Habilidade: N`, Aplicar e Resetar de cerca de 58 × 18, colunas `Nv : 3 / 3` e `Sp : 65` com vão, barra de rolagem fina e clara desenhada em USS. Plan §4.5, §4.9, D39, D40. (FR-1, FR-9)
  *Done when:* `SkillWindowPlayTests` e `SkillWindowListPlayTests` seguem passando e há asserções novas nas medidas (título 20, rodapé 32, larguras 561 e 332, texto do rodapé, botões, nível sem negrito).

- [x] **T6.4** [core] Personagem 1:1: `SkillWindowPortrait` com câmera ortográfica (`orthographicSize = (AreaHeight / 2) / 70`), `AreaWidth = 56` e `AreaHeight = 80`, `LookHeight` refeito para os pés ficarem perto da base da área; `.skill-portrait` com o mesmo `width`/`height`; atualizar as constantes de `SkillWindowPortraitPlayTests`. Plan §4.8, D36. (FR-8)
  *Done when:* `SkillWindowPortraitPlayTests` passa, com a caixa do personagem renderizado de cerca de 49 × 70 px, a 6 px da borda esquerda; `SkillWindowAllocationPlayTests` segue com 0 B por frame.

- [x] **T6.5** [core] `SkillIconCache`: quando o registro não tem `Still` e tem animação, carregar a animação e usar `Animation.Sprites[0]` como ícone, guardando o handle e liberando-o no `Dispose`; criar o teste. Plan §4.5, D37. (FR-1)
  *Done when:* o teste novo (`SkillIconCachePlayTests`, ou EditMode se o `SpriteCatalog` de teste permitir) mostra que um registro só com animação, como o de Habilidades Básicas (skill 1), devolve um ícone; o com `Still` não muda; `Dispose` libera o handle; `SkillWindowAllocationPlayTests` segue passando.

- [x] **T6.6** [quick] Comparação visual: abrir o editor, abrir a janela em grade e em lista (sessão de teste ou real), capturar as telas (ferramentas de captura do Unity-MCP) e montar imagens lado a lado com as capturas de referência (`3.png` grade, `2.png` lista), mostrando moldura, fontes, personagem e o ícone de Habilidades Básicas; enviar ao responsável. Plan §4.5, §4.8, §4.9. (FR-1, FR-8, FR-9)
  *Done when:* existem as imagens de comparação da grade e da lista e foram enviadas ao responsável, que confirma ou aponta ajustes.
  *Resultado:* as capturas sintéticas do teste não serviram; o responsável comparou a janela no editor contra as referências em três revisões (Fases 6, 7 e 8) e aprovou em 2026-12-11.

- [x] **T6.7** [quick] Rodar os grupos de teste desta spec classe a classe (como na T5.1) e conferir no `Logs/Editor.log` que não há warnings novos. Plan §6. (FR-1 a FR-10)
  *Done when:* todos os grupos passam sem `[Ignore]` pendente desta spec e o log não tem warning novo.
  *Resultado (2026-12-11):* 33 classes EditMode e 10 PlayMode, uma a uma, todas verdes e sem testes ignorados (ex.: SkillDatabaseTests 30, RoSkillDataBuilderTests 75, SkillDataReferenceTests 47, SkillWindowModelTests 23, SkillPendingTests 20; PlayMode SkillWindowPlayTests 11, SkillWindowListPlayTests 11, SkillWindowPortraitPlayTests 5, SkillWindowAllocationPlayTests 2, SkillDescriptionPlayTests 14). No log, os erros de compilação antigos de `SkillWindowBinder.cs`, `SkillWindowPlayTests.cs` e `SkillWindowPortrait.cs` são anteriores à última compilação limpa; nenhum warning novo em arquivo desta spec. Os warnings CS0618 de `SoundListenerPlayTests.cs` e `SoundLoadDriverTests.cs` são pré-existentes e não tocados por esta spec.

## Phase 7: Emenda da 2ª revisão visual (2026-12-11)

Emenda aprovada pelo responsável ao pedir a correção. Plan §4.5 (nota da 2ª revisão). Referência: `images\3.png` (grade) e `2.png` (lista) das capturas do responsável.

- [x] **T7.1** [core] Moldura arredondada e contínua: raiz `.ui-window` transparente quando a skin está aplicada (`Window.uss` / `UiWindow`); borda lateral de 3 px cinza `rgb(194, 194, 194)` / branco / cinza no corpo, à esquerda e à direita, desenhada em USS na grade e na lista (`SkillWindow.uss`, `SkillWindowView`; `pickingMode` Ignore, conteúdo com 3 px de folga); rodapé com `\u00A0` após os dois pontos. Plan §4.5. (FR-1, FR-9)
  *Done when:* testes novos mostram a raiz transparente no modo com skin, as bordas laterais com 3 px e o texto `Pontos de Habilidade: N` com espaço no rótulo do rodapé; `UiSkinPlayTests`, `UiWindowPlayTests`, `SkillWindowPlayTests` e `SkillWindowListPlayTests` passam.

- [x] **T7.2** [core] Abas laterais visíveis: reparentar o contêiner dos cabeçalhos do `TabView` para a janela (`SkillWindowView`) e ajustar `SkillWindow.uss` (`left: -17px`, `top: 6px`, o `top` de agora era relativo ao conteúdo); descobrir no teste qual ancestral cortava, se algum. Plan §4.5. (FR-1)
  *Done when:* teste novo mede em PlayMode que os cabeçalhos `1a`, `2a` e `Etc` têm `worldBound` fora da borda esquerda da janela (x = janela − 17), 17 px de largura, e nenhum ancestral com `overflow` `Hidden` os corta; troca de aba segue passando.

- [x] **T7.3** [core] Barra de rolagem da lista sem vazar: `SkillWindow.uss` com `overflow: hidden` e `width: 9px` no scroller, no slider, no drag-container e no tracker (`min-width: 0`, sem margem). Plan §4.9. (FR-9)
  *Done when:* teste novo mede em PlayMode que o `worldBound` do scroller e dos seus filhos fica dentro da janela (xMax ≤ borda direita da janela − 4) em lista; `SkillWindowListPlayTests` segue passando.

- [x] **T7.4** [quick] Rodar as classes `SkillWindowPlayTests`, `SkillWindowListPlayTests`, `SkillWindowPortraitPlayTests`, `SkillWindowAllocationPlayTests`, `SkillDescriptionPlayTests`, `SkillIconCachePlayTests`, `UiSkinPlayTests`, `UiWindowPlayTests` e conferir no `Logs/Editor.log` que não há warnings novos. (FR-1, FR-9)
  *Done when:* todas passam e o log não tem warning novo.
  *Resultado:* PlayMode, 8/8 classes passando (SkillWindowPlayTests 13/13; SkillWindowListPlayTests 12/12; SkillWindowPortraitPlayTests 5/5; SkillWindowAllocationPlayTests 2/2; SkillDescriptionPlayTests 14/14; SkillIconCachePlayTests 3/3; UiSkinPlayTests 2/2; UiWindowPlayTests 8/8; 0 falhas, 0 ignorados). Log: nenhum warning nos arquivos alterados.

## Phase 8: Emenda da 3ª revisão visual, personagem (2026-12-11)

Emenda a pedido do responsável ao ver o personagem cortado na cabeça e girando sem parar. Plan §4.8 (nota da 3ª revisão). Referência: captura 3.png (sentado olhando para baixo e à direita).

- [x] **T8.1** [core] Personagem da janela: (a) reproduzir em teste o giro sem parar com o mouse parado numa skill (contar `Doridori()` e `HoverChanges` em 3 s) e achar a causa (por exemplo a dica sob o mouse alternando enter e leave); (b) `HoverChanges` conta só a entrada de nenhuma skill para uma skill (`SkillWindowModel`); (c) `/doridori` do portrait vira um ciclo único de 0,3 s (`DoridoriSeconds`); (d) `_view.Facing = SouthEast` e conferir na imagem renderizada que olha para baixo e à direita; (e) `AreaHeight = 96` (`SkillWindowPortrait`, `.skill-portrait`), `LookHeight` refeito para os pés ficarem 13 px acima da base e testes de caixa atualizados. Plan §4.8. (FR-8)
  *Done when:* teste novo mostra que passar o mouse de nenhuma skill para uma skill dá um ciclo de doridori (esquerda, direita, reta) e que com o mouse parado nela não há giro depois de 1 s; de skill para skill não gira; a caixa renderizada de um personagem com cabelo e cobertura de cabeça não toca a linha de cima da área (folga de 2 px ou mais) e os pés ficam a 13 ± 3 px da base; as classes `SkillWindowPortraitPlayTests`, `SkillWindowPlayTests`, `SkillWindowListPlayTests`, `SkillWindowAllocationPlayTests` e `SkillWindowModelTests` passam; o relatório traz a imagem renderizada do personagem.
  *Resultado:* medido antes da correção, mouse parado 3 s sobre Curar: `HoverChanges` +0, `Doridori()` 0, 1 enter e 0 leave (a dica já era `pickingMode = Ignore`: a hipótese da dica roubando o ponteiro foi descartada); o giro sem parar vinha da semântica antiga (cada passada de skill para skill dava 2 s de giro). Depois: nenhuma→skill = `HoverChanges` +1 e `Doridori()` 1, nenhum giro depois de 1 s, skill→skill 0. `SouthEast` (olha para baixo e à direita), área 56 × 96, `LookHeight` 0,44 e `ShiftX` 0,10; noviço: pés a 13 px da base, folga em cima 7, caixa 55 × 76; homem com cobertura: pés 13, folga 4; mulher com cobertura: folga 2 (o corpo feminino senta com a âncora ~10 px mais alta). PlayMode: SkillWindowPortraitPlayTests 6/6, SkillWindowPlayTests 14/14, SkillWindowListPlayTests 12/12, SkillWindowAllocationPlayTests 2/2 (0 de 120 quadros alocam); EditMode: SkillWindowModelTests 23/23, SkillPendingTests 20/20.

## Phase 9: Migração para UXML

- [x] **T9.1** [core] Migrar a janela de skills (com os templates de célula e de linha) para UXML (emenda de FR-1, plano §4.5): `UI/Skills/SkillWindow.uxml`, `SkillCell.uxml` e `SkillRow.uxml`, `SkillWindow.uss` movido para a mesma pasta, assets no `SkillWindowBinder`; sem mudança de visual nem de comportamento. A janela de descrição fica para depois. (FR-1)
  *Done when:* os testes PlayMode da janela passam e os três `.uxml` abrem no UI Builder.

- [x] **T9.2** [core] Migrar a janela de descrição de skill e a de "Informação de Conjuração" para UXML (emenda de FR-10, plano §4.10): `UI/Skills/SkillDescriptionWindow.uxml`, `SkillDescriptionLine.uxml`, `SkillCastWindow.uxml` e `SkillCastRow.uxml`, assets no `SkillWindowBinder`; sem mudança de visual nem de comportamento. (FR-10)
  *Done when:* `SkillDescriptionPlayTests` passa e os quatro `.uxml` abrem no UI Builder.

- [x] **T9.3** [core] Corrigir a janela de descrição de skill (emenda de FR-10, plano §4.10): mostrar o rodapé da skin (borda arredondada de baixo) e trocar o botão de relógio, que era um `Button` de 13 px com "@" cortado na borda esquerda, pela imagem do cliente original (`skilldelayinfo/btn_sd_*`) logo antes do X; `SkillWindowSkin` e o importador ganham as 3 peças. (FR-10)
  *Done when:* `SkillDescriptionPlayTests` e `RoSkillWindowSkinImporterTests` passam, e a captura mostra o rodapé e o relógio.

- [x] **T9.4** [core] Mostrar o rodapé (borda arredondada de baixo) na janela "Informação de Conjuração" (emenda de FR-10, plano §4.10): `SkillWindow.uss` deixa de esconder o rodapé quando a skin está aplicada. (FR-10)
  *Done when:* `SkillDescriptionPlayTests` passa, com o rodapé da skin fechando a janela embaixo.

## Acceptance by the owner (not tasks)

- Emenda 2026-12-11: a comparação visual (moldura, fontes, tamanho do personagem, ícone de Habilidades Básicas) ao lado das capturas de referência é a aceitação; só o responsável marca os FRs 1, 8 e 9 como Concluído. `Alt+S` no editor do Unity abre o menu Services: limitação conhecida, ignorada por decisão do responsável (BACKLOG; em build funciona).
- Visual no jogo contra as capturas: fontes, cores dos fundos azul e vermelho, abas desenhadas, enquadramento do personagem, medidas da lista e aparência dos botões (plan §8, P6).
- Draw calls com a janela aberta, na grade e na lista, na Frame Debugger (plan §6).
- Roteiro num Hercules local em build de release: um novice sobe de nível, aprende skills pela janela e as usa (spec §5).
- Janelas de descrição de Teleporte e de conjuração de Aumentar Agilidade contra as capturas 17 e 18 (plan P7).
- Curar aprendida no nível 5: a lista mostra `Nv : 5 / 5` com setas e `Sp : 25`.
