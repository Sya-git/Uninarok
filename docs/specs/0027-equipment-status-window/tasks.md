# TASKS-0027: Janela de equipamento e atributos

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**How to use this file**
- As fases seguem as fases F1 a F7 do plan §7 (`Tn.m`, em que `n` é a fase). A F5 (`Atributos`) depende só da F2 e pode andar em paralelo com a F4; a ordem do arquivo é a sugerida.
- Tarefas de teste primeiro declaram os tipos que usam como esqueleto (`NotImplementedException`), só para o projeto compilar. Cada caso fica com `[Ignore("pending Tn.m")]` da tarefa que o implementa, e essa tarefa remove o `Ignore`.
- Os importadores de skin (`RoEquipmentSkinImporter`, `RoStatusSkinImporter`, `RoEquipBonusSkinImporter`) e a geração dos assets são tarefas comuns, executadas pela IA via Unity MCP (`T3.5`, `T5.4`, `T6.3`). Os casos (D) de teste precisam da pasta do GRF; sem ela saem como ignorados, não como falhas.
- Os tamanhos dos pacotes são conferidos contra `packets_len` do PACKETVER 20220406 em T1.2 a T1.4 (R4).
- Nenhuma tarefa `[critical]`: os pacotes de entrada são fixos e testados com buffer sintético contra o tamanho do servidor, e o restante segue contratos do plano.
- A ação de tecla `Alt+Q`/`Alt+A` (`.inputactions`) fica na F7, como no plan §7; até lá, os binders são acionados por `ToggleWindow()` nos testes, e os casos de tecla têm `Ignore("pending T7.2")`.
- Sem tarefas de replay ou fixture. Conferências visuais e o roteiro de servidor são do responsável (ver "Acceptance by the owner").

---

## Fase 1: Pacotes (F1)

- [x] **T1.1** [core] Testes primeiro dos nove pacotes da plan §4.1 em `PacketSizeTests`, `PacketDecodeTests` e `OutgoingTests`, com esqueleto (`NotImplementedException`) dos tipos. Cada caso tem `[Ignore("pending T1.2")]` (saída), `[Ignore("pending T1.3")]` (`0x00BD`) ou `[Ignore("pending T1.4")]` (demais). (FR-2, FR-6, FR-8, FR-9, FR-10)
  *Done when:* os nove pacotes têm casos com tamanho e campos da plan §4.1 (`plusASPD` pulado no `0x00BD`), cada um com o `Ignore` da tarefa que o implementa, e o projeto de testes compila.

- [x] **T1.2** [quick] Pacotes de saída `0x00AB` `UNEQUIP_ITEM` (4 bytes), `0x00BB` `STATUS_UP` (5) e `0x02D8` `CONFIG_SET` (10): structs, constantes em `PacketIds.cs`, linhas no `INDEX.md` e um doc por pacote; remove o `Ignore` dos seus casos. (FR-6, FR-8, FR-10)
  *Done when:* `PacketSizeTests` e `OutgoingTests` desses três passam com os tamanhos conferidos contra `packets_len` (R4); os três docs e as linhas do `INDEX.md` entram no mesmo commit.

- [x] **T1.3** [core] Pacote de entrada `0x00BD` `STATUS_INITIAL` (44 bytes): lê `points`, os seis pares valor/custo, os valores de combate e pula o `plusASPD`, conforme plan §4.1. (FR-8, FR-9)
  *Done when:* `PacketDecodeTests` do `0x00BD` passa com buffer sintético de 44 bytes, com cada campo lido no offset da plan §4.1; `PacketSizeTests` confirma 44 contra `packets_len` (R4); doc do pacote no mesmo commit.

- [x] **T1.4** [core] Pacotes de entrada `0x00BC` `STATUS_UP_ACK` (6 bytes), `0x00BE` `STATUS_COST` (5), `0x0141` `STATUS_VALUE` (14), `0x013C` `ARROW_EQUIP` (4) e `0x02DA` `CONFIG_NOTIFY` (3); remove o `Ignore` dos seus casos. (FR-2, FR-8, FR-9, FR-10)
  *Done when:* `PacketSizeTests` e `PacketDecodeTests` desses cinco passam; docs no mesmo commit; `INDEX.md` com as linhas desta tarefa em ordem de ID.

## Fase 2: Estado do jogo (F2)

- [x] **T2.1** [core] Testes primeiro dos acréscimos de `OwnInventoryTests` (plan §6): `Unequip` só em jogo e com índice ocupado; `Equip(index, location)` recusa `Location` fora do subconjunto; `0x013C` veste a munição e tira a anterior; recusa não muda nada. Casos com `[Ignore("pending T2.2")]`. (FR-2, FR-4, FR-6, FR-7)
  *Done when:* os casos existem com o `Ignore` e o projeto compila.

- [x] **T2.2** [core] `OwnInventory`: `Unequip(index)` (`0x00AB`), `Equip(index, location)` (`0x0998` com o slot), tratador `0x013C` (munição, E2) e `Version` nas mudanças; `Equip(index)` passa a delegar com `item.Location` (plan §4.2), sem alocação nos tratadores. (FR-2, FR-4, FR-6, FR-7)
  *Done when:* `OwnInventoryTests` passa inteiro; vestir por arrasto num acessório escolhe `ACC_L` ou `ACC_R`; `CanWear` continua igual.

- [x] **T2.3** [core] `OwnStatus`: `StatusPoints` (`SP_STATUSPOINT` 9), os valores de combate (variáveis 41 a 53) em `SetParameter`, `SetCombat(in STATUS_INITIAL)` e `Reset` (plan §4.3, D2), com os casos de `OwnStatusTests` ampliado no mesmo commit. (FR-9)
  *Done when:* `OwnStatusTests` passa (variáveis 9 e 41 a 53, `SetCombat`, `Reset`); `WorldSession.OnParameter` não muda.

- [x] **T2.4** [core] Testes primeiro de `OwnAttributesTests` (plan §6): `0x00BD` grava valores e custos; `0x0141` base e bônus; `0x00BE` custo; `CanRaise` com 3 pontos e custo 2; `Raise` envia `0x00BB` e não muda nada; ack recusado; `ShowEquip` começa falso e `0x02DA` o muda; `SetShowEquip` envia `0x02D8`; fora do jogo não envia; `Reset`; troca de mapa mantém. Casos com `[Ignore("pending T2.5")]`. (FR-8, FR-9, FR-10)
  *Done when:* os casos existem com o `Ignore` e o projeto compila.

- [x] **T2.5** [core] `AttributeKind` e `OwnAttributes` com os tratadores `0x00BD`, `0x0141` (tipos 13 a 18), `0x00BE` (tipos 32 a 37), `0x00BC` (só `LogWarning` quando `ok == 0`) e `0x02DA`; `Raise` (`0x00BB`, quantidade 1); `SetShowEquip` (`0x02D8`, muda o estado ao enviar, D5); `Register`, `Reset`; `WorldSession` com as três linhas (plan §4.3). (FR-8, FR-9, FR-10)
  *Done when:* `OwnAttributesTests` passa inteiro; `ShowEquip` começa `false`; fora do jogo nada é enviado.

- [x] **T2.6** [quick] Testes primeiro de `StatusFormatTests`: `Pair(12, 45)` = `"12 + 45"`, `Aspd(amotion)` = `200 - amotion / 10` e zeros. Casos com `[Ignore("pending T2.7")]`. (FR-9)
  *Done when:* os casos existem com o `Ignore` e o projeto compila.

- [x] **T2.7** [quick] `StatusFormat` (estático em `Uninarok.World`: `Pair`, `Aspd` e inteiros) conforme plan §4.3. A ordem de `Matk1`/`Matk2` e a soma de `Flee2`/`Mdef2` ficam provisórias até a conferência visual (R3). (FR-9)
  *Done when:* `StatusFormatTests` passa.

## Fase 3: Modelo, prefs e skin de equipamento (F3)

- [x] **T3.1** [core] Testes primeiro de `EquipmentWindowModelTests` (plan §6): máscara de cada `EquipSlot`; arco nas duas mãos (`HAND_R|HAND_L`); visual só na aba `Especial`; slot vazio; `Accepts` por `Location`; só duas abas (aba fora da faixa volta ao padrão); prefs ilegíveis; `Sync` só muda com a versão. Casos com `[Ignore("pending T3.2")]`. (FR-2, FR-3, FR-4, FR-6, FR-11)
  *Done when:* os casos existem com o `Ignore` e o projeto compila.

- [x] **T3.2** [core] `EquipSlot`, `EquipSlots` (`Count = 21`, `Mask`, `IsSpecial`), `IEquipmentPrefs` e `EquipmentWindowModel` em `Uninarok.World`, com `Sync` por `inventory.Version` e padrões da plan §4.4. (FR-2, FR-3, FR-4, FR-6, FR-11)
  *Done when:* `EquipmentWindowModelTests` passa inteiro.

- [x] **T3.3** [core] `PlayerPrefsEquipmentPrefs` com as chaves `Uninarok.Equipment.Tab` e `Uninarok.Equipment.Collapsed`; aba fora da faixa vira padrão com `LogWarning` (plan §4.4). (FR-11)
  *Done when:* `PlayerPrefsEquipmentPrefsTests` mostra ida e volta de aba e de minimizado, e uma aba 2 gravada à mão lê como 0 com um `LogWarning`.

- [x] **T3.4** [core] `EquipmentSkin` e `RoEquipmentSkinImporter` (menu `Uninarok/RO Import/Equipment skin`, tabela da plan §4.8, no molde do `RoInventorySkinImporter`); `RoEquipmentSkinImporterTests` com imagens sintéticas (peça ausente fica nula com aviso); menu em `docs/editor-tools.md`. (FR-1, FR-3)
  *Done when:* os casos sintéticos passam e o menu está em `docs/editor-tools.md`.

- [x] **T3.5** [quick] Rodar `RoEquipmentSkinImporter` via Unity MCP e gerar `Data/UI/EquipmentSkin.asset`; rodar os casos (D) de `RoEquipmentSkinImporterTests` (`equipwin_bg2` e `equipwin_special` convertem pelo GRF; segunda execução idêntica). (FR-1, FR-3)
  *Done when:* o asset existe com `Background` e `SpecialBackground` preenchidos; os casos (D) passam; cada peça que falhou tem `LogWarning`.

## Fase 4: Janela Equipamentos (F4)

- [x] **T4.1** [core] Testes primeiro de `EquipmentPortraitPlayTests` e `EquipmentViewPlayTests` (plan §6), com esqueleto (`NotImplementedException`) de `EquipmentPortrait`, `EquipmentView`, `EquipSlotView` e `EquipmentBinder`. Casos com `[Ignore("pending T4.2")]` (retrato), `[Ignore("pending T4.4")]` (exibição), `[Ignore("pending T4.5")]` (interação), `[Ignore("pending T4.6")]` (binder) e o caso `Alt+Q` com `[Ignore("pending T7.2")]`. (FR-1, FR-2, FR-3, FR-4, FR-5, FR-6, FR-7, FR-10, FR-11)
  *Done when:* os casos existem com o `Ignore` certo e o projeto de testes compila.

- [x] **T4.2** [core] `EquipmentPortrait`, cópia do padrão do `SkillWindowPortrait` com as diferenças da plan §4.5 (D3): `FarY = -30000`, `Facing = South`, `Play(PcAnimation.Idle)`, sem giro de cabeça, área própria. A área é medida na imagem `equipwin_bg2` convertida pelo GRF (T3.5). Remove o `Ignore` de `EquipmentPortraitPlayTests`. (FR-5)
  *Done when:* `EquipmentPortraitPlayTests` passa: abre, troca o look, fecha e libera câmera e textura.

- [x] **T4.3** [core] `EquipSlotView` (`[UxmlElement]`), `EquipmentWindow.uxml` e `Equipment.uss` em `UI/Equipment/`: moldura da `UiWindow` (`ShowMinimize = true`), só as abas `Equip` e `Especial`, área do retrato (`Image`), 21 `EquipSlotView` com nomes fixos `slot-…` (um por `EquipSlot`) nos contêineres de aba, e rodapé com a caixa `Exibir Equip` (nasce desmarcada) e o botão `Bônus de Equip` com esse tooltip. Sem bloco de atributos (plan §4.6). (FR-1, FR-2, FR-3, FR-10, FR-12)
  *Done when:* o UXML abre no UI Builder sem erro (Unity MCP); tem 21 `EquipSlotView` com nomes únicos; a caixa nasce desmarcada; o botão tem o tooltip `Bônus de Equip`.

- [x] **T4.4** [core] `EquipmentView` (exibição): `Bind`, `Refresh` por versões de `model` e de `attributes` (só `ShowEquip`), ícone e nome por slot (`ItemIconCache` com `Identified`; `ItemDatabase.FullName`), troca de aba e de fundo, minimizar, caixa `Show Equip` (sem disparar `ShowEquipChanged` no `Bind`). Conferir que `Uninarok.World.UI` referencia `Uninarok.Units` (plan §3). (FR-1, FR-2, FR-3, FR-4, FR-7, FR-10, FR-11)
  *Done when:* o projeto compila; os casos de exibição de `EquipmentViewPlayTests` passam (faca `+7 [3]` na mão direita; arco nas duas mãos; duas abas; fundo troca entre `equipwin_bg2` e `equipwin_special`; minimizar; `Show Equip` nasce desmarcado), com o `Ignore` removido.

- [x] **T4.5** [core] `EquipmentView` (interação): duplo clique (`ClickEvent.clickCount == 2`) emite `UnequipRequested`; botão direito emite `DescriptionRequested`; cada slot é `IUiDropTarget` com `Accepts` (`ItemDragPayload` e `model.Accepts`) e `Drop` emitindo `EquipRequested`; destaque `equip-slot--target` durante o arrasto, que some ao soltar ou cancelar (plan §4.6). (FR-6, FR-7)
  *Done when:* os casos de duplo clique, descrição, soltar do inventário, destaque e recusa (slot não muda) de `EquipmentViewPlayTests` passam, com o `Ignore` removido.

- [x] **T4.6** [core] `EquipmentBinder` (sem tecla ainda): `ToggleWindow()`, `MinimizeClicked` → `ToggleCollapsed`, aba e minimizado em `PlayerPrefsEquipmentPrefs` (posição pela base, id `equipment`), `ItemDatabase` e `ItemIconCache` do próprio binder liberados no `OnDestroy`, ligação com `OwnInventory` (`Equip`, `Unequip`), `OwnAttributes` (`SetShowEquip`) e `InventoryBinder`; método público `ShowDescriptionOf(index)` no `InventoryBinder`; `BonusClicked` sem janela até a F6. (FR-1, FR-5, FR-6, FR-10, FR-11, FR-12)
  *Done when:* `EquipmentViewPlayTests` passa inteiro, exceto o caso `Alt+Q` (`pending T7.2`); `InventoryBinder` compila com o método novo; o binder só liga eventos e dados.

## Fase 5: Janela `Atributos` (F5)

- [x] **T5.1** [core] Testes primeiro de `StatusWindowModelTests` (plan §6): padrões (minimizado falso, `Talentos` recolhido); `ToggleCollapsed` e `ToggleTalents` gravam nas prefs; prefs ilegíveis; com `talentsEnabled` falso, `TalentsExpanded` falso, `ToggleTalents` sem efeito e nada gravado, mesmo com `true` nas prefs; com `talentsEnabled` verdadeiro, lembra o estado. Esqueleto de `StatusWindowModel`, `StatusView`, `StatusBinder` e `StatusViewPlayTests`: casos de `StatusWindowModelTests` em `[Ignore("pending T5.2")]`, casos de vista (incluindo opção ligada e desligada) em `[Ignore("pending T5.6")]`, os de binder em `[Ignore("pending T5.7")]`, os de passagem do flag em `[Ignore("pending T5.9")]` e o caso `Alt+A` em `[Ignore("pending T7.2")]`. (FR-1, FR-8, FR-9, FR-11, FR-20)
  *Done when:* os testes existem com os `Ignore` certos e o projeto de testes compila.

- [x] **T5.2** [core] `IStatusPrefs`, `StatusWindowModel(IStatusPrefs prefs, bool talentsEnabled)` (`Uninarok.World`) e `PlayerPrefsStatusPrefs` (chaves `Uninarok.Status.Collapsed` e `Uninarok.Status.TalentsExpanded`; padrão minimizado falso e `Talentos` recolhido; valor ilegível vira padrão com `LogWarning`). Com `talentsEnabled` falso, `TalentsExpanded` é sempre falso, `ToggleTalents` não faz nada e o valor lembrado nem é lido nem gravado (plan §4.9). (FR-11, FR-20)
  *Done when:* `StatusWindowModelTests` passa inteiro, com `talentsEnabled` falso e verdadeiro.

- [x] **T5.3** [core] `StatusSkin` e `RoStatusSkinImporter` (menu `Uninarok/RO Import/Status skin`, tabela da plan §4.8: `Background`, `Background0`, `ExpandedBackground`, `PlusNormal`, `PlusOver`, `PlusPress`, `PlusDisable`); `RoStatusSkinImporterTests` com imagens sintéticas (peça ausente fica nula com aviso); menu em `docs/editor-tools.md`. (FR-1, FR-8, FR-20)
  *Done when:* os casos sintéticos passam e o menu está em `docs/editor-tools.md`.

- [x] **T5.4** [quick] Rodar `RoStatusSkinImporter` via Unity MCP e gerar `Data/UI/StatusSkin.asset`; rodar os casos (D) de `RoStatusSkinImporterTests` (`w_statwin_bg`, `statwin0_bg`, `w_ex_statwin_bg` e as quatro `btn_plus_*` convertem pelo GRF; segunda execução idêntica). (FR-1, FR-8, FR-20)
  *Done when:* o asset existe com as peças preenchidas; os casos (D) passam; cada peça que falhou tem `LogWarning`.

- [x] **T5.5** [core] `StatusWindow.uxml` e `Status.uss` em `UI/Status/`: moldura da `UiWindow` (`ShowMinimize = true`); seis linhas de atributo (valor, bônus, custo e botão `+` com nome `raise-str` etc.); valores de combate, pontos e guild; seção `Talentos` (opcional, FR-20) com rótulo `talents-label`, botão `talents-toggle` e área `talents-area`; a área tem os doze rótulos `POD`, `STA`, `SAB`, `FEI`, `CON` e `CRV` (atributos) e `P.ATQ`, `S.ATQ`, `C.MAIS`, `T.CRÍT`, `TEN` e `TENM` (derivados), nomes `talent-pod` etc., todos com valor `0` e sem botão `+`. A visibilidade fica no código (T5.6). Os valores reais de `Talentos` não entram (spec §3). (FR-1, FR-8, FR-9, FR-20)
  *Done when:* o UXML abre no UI Builder sem erro; tem seis linhas com `raise-*`; existem `talents-label`, `talents-toggle` e `talents-area`; a área tem os doze rótulos com `0` e nenhum botão `+`.

- [x] **T5.6** [core] `StatusView` (exibição): `Bind`, `SetGuild` (vazio esconde a linha), `Refresh` por versões de `status`, `attributes` e da guild; valores e custos por `StatusFormat`; `+` ativo só com `CanRaise` (emite `RaiseRequested`); `Bind` segue `model.TalentsEnabled`: desligada, esconde `talents-label`, `talents-toggle` e `talents-area` (`display: none`) e a janela fica sempre com `w_statwin_bg` + `statwin0_bg`; ligada, clique em `talents-toggle` chama `model.ToggleTalents()` e a vista troca fundo (`w_ex_statwin_bg` quando expandido) e tamanho pela skin. (FR-1, FR-8, FR-9, FR-20)
  *Done when:* os casos de exibição de `StatusViewPlayTests` passam: valores e custos; `+` ativo só com 3 pontos e custo 2; guild do próprio na linha; com a opção ligada, `Talentos` expande e recolhe, troca o fundo, rótulos com `0` e sem `+`; com a opção desligada, rótulo e botão ausentes, nenhum dos doze rótulos visível e fundo recolhido.

- [x] **T5.7** [core] `StatusBinder`: `ToggleWindow()`, `MinimizeClicked` → `model.ToggleCollapsed`, `RaiseRequested` → `OwnAttributes.Raise`; guild do próprio personagem: `session.Names` com o id do personagem, `Request` ao abrir (no máximo 1/s) e `TryGet(...).Guild` passado a `SetGuild` (D6); `StatusWindowModel` com `Collapsed` e `TalentsExpanded` lembrados, criado com `talentsEnabled` falso até a T5.9 (o campo de `WorldSettings` só entra depois, na ordem de execução); `OnDestroy` libera os próprios handles. (FR-1, FR-8, FR-9, FR-11, FR-20)
  *Done when:* os casos do binder de `StatusViewPlayTests` passam, exceto o caso `Alt+A` e o de minimizar entre janelas (`pending T7.2`) e os de passagem do flag (`pending T5.9`); minimizado lembrado ao recriar a janela.

- [x] **T5.8** [quick] `WorldSettings.FourthClassStats` (`bool`, falso por padrão, com o tooltip da plan §4.9 e R7) no grupo "Client rules"; caso "`FourthClassStats` é falso por padrão" em `WorldSettingsTests`. (FR-20)
  *Done when:* o caso de padrão falso de `WorldSettingsTests` passa e o campo tem o tooltip; o asset `WorldSettings.asset` não muda.

- [x] **T5.9** [core] Passagem do flag: `StatusBinder` lê `World.Settings.FourthClassStats` e cria o `StatusWindowModel` com esse valor (plan §4.9); a mudança da opção vale na próxima execução. Tira o `Ignore` dos casos de passagem do flag em `StatusViewPlayTests`: opção desligada (rótulo, botão e área ausentes) e ligada (presentes, expande e recolhe, doze rótulos com `0`; `Talentos` expandido lembrado ao recriar). (FR-20)
  *Done when:* os casos de opção ligada e desligada de `StatusViewPlayTests` passam (desligada com o padrão do asset, ligada com o flag ligado no teste); `StatusWindowModelTests` continua passando.

## Fase 6: Janela `Bônus de Equip` (F6)

- [x] **T6.1** [core] Testes primeiro de `EquipBonusViewPlayTests` (plan §6), com esqueleto (`NotImplementedException`) de `EquipBonusView`: casos de abas, lista vazia, redimensionar e tamanho lembrado com `[Ignore("pending T6.5")]`; caso do botão com `[Ignore("pending T6.6")]`. (FR-12, FR-13, FR-14)
  *Done when:* os casos existem com os `Ignore` certos e o projeto de testes compila.

- [x] **T6.2** [core] `EquipBonusSkin` e `RoEquipBonusSkinImporter` (menu `Uninarok/RO Import/Equipment bonus skin`, tabela da plan §4.8: `Background`, `TabOn`/`TabOff` de `Tud` e de `category1..7`); `RoEquipBonusSkinImporterTests` com casos sintéticos; menu em `docs/editor-tools.md`. (FR-13, FR-14)
  *Done when:* os casos sintéticos passam e o menu está em `docs/editor-tools.md`.

- [x] **T6.3** [quick] Rodar `RoEquipBonusSkinImporter` via Unity MCP e gerar `Data/UI/EquipBonusSkin.asset`; rodar os casos (D) de `RoEquipBonusSkinImporterTests` (17 peças convertidas, peça ausente nula com aviso, segunda execução idêntica). (FR-13, FR-14)
  *Done when:* o asset existe; os casos (D) passam (sem a pasta do GRF saem como ignorados).

- [x] **T6.4** [core] `IEquipBonusPrefs` e `PlayerPrefsEquipBonusPrefs` (chaves `Uninarok.EquipBonus.Width` e `Height`; valor ilegível ou fora da faixa vira padrão com `LogWarning`); `EquipBonusWindow.uxml` e USS em `UI/Equipment/` com a moldura, as abas `tab-0` a `tab-7` e o `ListView` (plan §4.7). (FR-13, FR-14)
  *Done when:* o UXML abre sem erro com oito abas e um `ListView`; os prefs gravam e leem largura e altura.

- [x] **T6.5** [core] `EquipBonusView`: `UiWindow` "Bônus de Equip" (`ShowMinimize = false`, id `equipment.bonus`, posição pela base); `SelectTab` (classes `tab--on`/`tab--off` e `backgroundImage` da skin; a primeira aba nasce ligada); `ListView` vazio com `makeItem` que devolve `Label`; `UiResizer` com passo de 1 px, mínimo e máximo, tamanho lembrado (0 = tamanho do fundo); `Dispose` (plan §4.7). (FR-13, FR-14)
  *Done when:* os casos de abas, lista vazia, redimensionar e tamanho lembrado de `EquipBonusViewPlayTests` passam (`pending T6.5` removido).

- [x] **T6.6** [quick] Ligar o botão: `EquipmentBinder.BonusClicked` abre e fecha `EquipBonusView` (`windows.Open/Close`) e sai o placeholder da T4.6. (FR-12)
  *Done when:* o caso do botão de `EquipBonusViewPlayTests` passa (um clique abre, outro fecha, tooltip `Bônus de Equip`).

## Fase 7: Cena, teclas e alocação (F7)

- [x] **T7.1** [quick] `WorldInputActions.inputactions`: ações `World/EquipmentWindow` (`Alt+Q`) e `World/StatusWindow` (`Alt+A`), com modificador `OneModifier` Alt. Nenhuma tecla existente muda. (FR-1)
  *Done when:* o asset lista as duas ações com tecla e modificador; as ações existentes mantêm as mesmas teclas.

- [x] **T7.2** [core] Teclas: `EquipmentBinder` e `StatusBinder` leem `World/EquipmentWindow` e `World/StatusWindow` com `Ui.ShortcutsAllowed && !UiWorldBinder.AltAndCtrlPressed`, e abrem ou fecham só a própria janela. Tira o `Ignore` dos casos `Alt+Q` e `Alt+A` e inclui o caso de minimizar uma sem afetar a outra. (FR-1, FR-11)
  *Done when:* os casos `Alt+Q` (só `Equipamentos`), `Alt+A` (só `Atributos`) e minimizar uma sem afetar a outra passam.

- [x] **T7.3** [quick] Prefab `Entry` (corrigido após o fechamento: na cena `Bootstrap` os binders não existiam no jogo, que começa na `Login`): `EquipmentBinder` com as referências World, Ui, Root, Input, Inventory, Style, Skin, BonusSkin, WindowTree e BonusTree; `StatusBinder` com World, Ui, Root, Input, Style, Skin e WindowTree. Os assets das F3, F5 e F6 já estão gerados. (FR-1, FR-12)
  *Done when:* a cena carrega sem erro e sem referência nula nos dois binders (checado pelo Unity MCP); em Play, `Alt+Q` abre `Equipamentos`.

- [x] **T7.4** [core] `EquipmentAllocationPlayTests`: as duas janelas abertas e paradas por vários frames, nos dois casos da opção (ligada, com `Talentos` expandido; desligada), não alocam (plan §5 e §6; spec §5). (FR-1, FR-13, FR-20)
  *Done when:* os dois casos passam, medidos com 0 B por frame, rodados sozinhos.

---

## Acceptance by the owner (not tasks)

- Visual das abas `Equip` e `Especial`, do retrato e da área do personagem, comparado com o cliente original.
- Formatos de `Atk`, `Matk`, `Flee` e `Mdef` contra o original: lado de `Matk1`/`Matk2` e soma de `Flee2`/`Mdef2` (R3). Anotar a conclusão em PLAN-0027 §8.
- Composição de `w_statwin_bg` com `statwin0_bg` e relação com `w_ex_statwin_bg` (R5). Imagem e rótulos do botão de `Talentos` (R6).
- Aparência da janela `Bônus de Equip` e ordem das abas `tab_category1` a `7` (R1).
- Servidor local com `display_config_messages & 0x20` ligado, para conferir `Show Equip` (R2).
- Roteiro em build de release contra o Hercules local (spec §5): desequipar e equipar uma arma e uma armadura, gastar pontos e conferir que os valores batem com o servidor.
