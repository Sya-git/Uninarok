# TASKS-0026: Janela de inventário

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Notas desta spec**
- Pré-requisitos já implementados (tarefa base, 0021, 0023, 0028): nenhuma tarefa os recria. Usar os nomes reais deles; se um nome real mudar o contrato do plano, a tarefa para e reporta.
- Test-first: a tarefa de testes cria stubs mínimos para o projeto compilar; os casos novos ficam `[Ignore("pending Tn.m")]` e a tarefa de implementação indicada remove o `Ignore` e os stubs.
- Pacotes: cada tarefa de pacote atualiza, no mesmo commit, o doc do pacote, a linha de `INDEX.md` (na ordem por ID) e `PacketIds.cs`.
- Docs no mesmo commit do código: `docs/data/` (ItemCards, T1.2), `docs/editor-tools.md` (T3.3), `docs/devtools-commands.md` (T2.8).
- Fora desta spec: migrar os atalhos para `ShortcutsAllowed` (SPEC-0022 inclui `Alt+E`/`Ctrl+E`).
- Nenhuma tarefa depende do responsável: as conferências visuais e o roteiro de release estão em "Aceitação do responsável".

---

## Fase 1: Pacotes (F1)

- [x] **T1.1** [core] Escrever primeiro os testes de pacote da §4.1 do plano em `PacketSizeTests`, `PacketDecodeTests` e `OutgoingTests`: um caso por ID e um caso de `ItemCards.Special` com `Card0` = `0x00FF`, `0x00FE`, `0xFF00` e um valor comum. Os casos usam só IDs e bytes sintéticos, para compilar sem os tipos novos; ficam `[Ignore("pending T1.2")]`, `"pending T1.3"` ou `"pending T1.4"`, conforme o grupo. (FR-4, FR-5, FR-6, FR-10, FR-13, FR-15, FR-16, FR-17)
  *Done when:* os três arquivos têm caso para cada ID da §4.1 do plano; a suíte EditMode compila; os casos novos aparecem como ignorados com o id da tarefa que os implementa.

- [x] **T1.2** [critical] Campos de item e listas de entrada, conforme plano §4.1 e fatos H1 e H9: `ItemCards` (quatro `uint`, indexador, `bool Special`, sem alocação; doc em `docs/data/`); campos novos de `INVENTORY_LIST_NORMAL.Item`, `INVENTORY_LIST_EQUIP.Item` e `ITEM_PICKUP_ACK`; pacotes `0x0B08` (lê só `invType`), `0x0B09` e `0x0B39` (listas), `0x0B0B` (`invType`, `flag`) e `0x013C` (só tamanho 4, ignorado). Docs e `INDEX.md`. (FR-4, FR-5, FR-6, FR-13, FR-15)
  *Done when:* os casos de entrada de T1.1 desses IDs passam sem `Ignore`, incluindo os bits 0, 1 e 2 dos flags e os três valores de `Card0` para `Special`; `0x013C` tem tamanho 4 no teste; `docs/data/` tem o doc de `ItemCards` e os docs dos pacotes estão atualizados.

- [x] **T1.3** [core] Pacotes de entrada de resultado: `0x0B18` (`short expansion`), `0x0ADE` (`uint percent`), `0x01C8` (`USE_ITEM_ACK`), `0x07FA` (`ITEM_DELETE`), `0x0908` (`ITEM_FAVORITE_ACK`), `0x0999` (`EQUIP_ITEM_ACK`), `0x099A` (`UNEQUIP_ITEM_ACK`), `0x0179` (`IDENTIFY_ACK`), `0x0147` (`ITEM_SKILL`, 39 bytes; lê `skillId`, `type` e `level`) e `0x0177` (`IDENTIFY_LIST`, tamanho variável). Docs e `INDEX.md`. (FR-6, FR-10, FR-15, FR-16, FR-17)
  *Done when:* os casos de T1.1 desses IDs passam; `0x0177` com N índices lê os N `ushort` na ordem; `0x0147` lê os três campos e pula o resto.

- [x] **T1.4** [core] Pacotes de saída: `0x0439` (`USE_ITEM`: `index`, `accountId`), `0x0178` (`IDENTIFY_SELECT`: `short index`), `0x0907` (`MOVE_ITEM_FAVORITE`: `index`, `byte type`), `0x0998` (`EQUIP_ITEM`: `index`, `uint location`) e `0x0A35` (`ONECLICK_IDENTIFY`: `index`). Docs e `INDEX.md`. (FR-10, FR-13, FR-15, FR-16)
  *Done when:* os casos de `OutgoingTests` desses IDs passam com os bytes do plano §4.1; `0x0178` com -1 escreve o índice -1.

---

## Fase 2: `OwnInventory`, peso e skill (F2)

- [x] **T2.1** [core] Escrever primeiro `OwnInventoryTests` (todos os casos da linha de plano §6), os casos novos de `OwnSkillUseTests` (`UseFromItem`, `MC_IDENTIFY` no `Tick`) e `OwnStatusTests` e `InventoryWeightTests` (peso e cores). Stubs mínimos para compilar; casos `[Ignore("pending T2.n")]` com o `n` de quem implementa (T2.2 a T2.7). (FR-4 a FR-7, FR-10, FR-11, FR-13, FR-15 a FR-17)
  *Done when:* os arquivos existem, a suíte EditMode compila com os stubs e todos os casos novos estão ignorados com o id da tarefa que os implementa.

- [x] **T2.2** [core] Tipos de item: `InventoryItem`, `InventoryTab` e as regras `Usable`, `Equippable`, `Tab` (favorito vai para `Fav`; senão pelo tipo, H9) e `Listed`; array fixo por índice (2 a 201) em `OwnInventory`, com `Count`, `CountOf` e `TryGet`; índice fora da faixa é ignorado com `LogWarning`. Plano §4.2. (FR-4, FR-5)
  *Done when:* os casos de aba, `Listed`, `Usable`, `Equippable` e índice fora da faixa de `OwnInventoryTests` passam sem `Ignore`; tipos 0, 2, 11, 12 e 18 caem em `Item`; 4 e 5 em `Equip`; os demais em `Etc`.

- [x] **T2.3** [critical] Estado pelos eventos do servidor (plano §4.2, H1, H2, D4): `WorldSession` ganha só três linhas (criar `Inventory`, `Register` em `Subscribe()`, `Reset()` junto de `Hotkeys.Reset()`); `Register` e `Reset`; modo lista entre `0x0B08` e `0x0B0B`, com `Version` subindo uma vez no `0x0B0B` e lista de carrinho ignorada; `0x0B09`/`0x0B39` gravam as entradas; `0x0B41` soma e dispara `Added` só com sucesso; `0x00AF` e `0x07FA` subtraem; `0x01C8` só de conta própria com `result != 0`; `0x0999` e `0x099A` atualizam `WornAt`; `0x0908` atualiza `Favorite`; `0x0B18` e `0x0ADE` atualizam `Limit` e `OverweightPercent`. Os tratadores ficam em `OwnInventory`, não no `WorldSession`. (FR-4, FR-5, FR-6, FR-7, FR-17, FR-19)
  *Done when:* os casos de estado de `OwnInventoryTests` passam sem `Ignore` (lista sobe `Version` uma vez; carrinho ignorado; soma, gasto, largar, vestir, retirar, favoritar; ack de outra conta ignorado; recusas não mudam nada; `Reset`; troca de mapa mantém); `WorldSession` ganhou só as três linhas.

- [x] **T2.4** [core] Pedidos de uso, equipar, largar, favoritar e identificar com um clique (plano §4.2, D3, H6): `Use`, `Equip` (identificado, não danificado, não vestido; envia `Location`), `Drop` (delega a `session.Own.DropItem`), `SetFavorite`, `Identify` (`0x0A35`, só não identificado), `Activate` e `ActivateItem` (menor índice). Fora do jogo ou com índice vazio: `false`, sem envio. (FR-10, FR-11, FR-13, FR-15, FR-20)
  *Done when:* os casos de pedidos de `OwnInventoryTests` passam sem `Ignore`: cada pedido envia o pacote de T1.4 com os campos certos; fora do jogo não envia; não identificado ou danificado não veste; a lupa envia `0x0439`; `ActivateItem` escolhe o menor índice.

- [x] **T2.5** [core] Skill vinda de item em `OwnSkillUse` (extensão da SPEC-0015, plano §4.11, H13, D13): `UseFromItem(skillId, level)` passa por `CheckOwn`, envia `USE_SKILL_TO_ID` no próprio, cancela o ataque e não entra em `Requested` nem no watchdog. `Choose` de `MC_IDENTIFY` volta a `Idle` logo após o envio, sem watchdog. (FR-16)
  *Done when:* os casos novos de `OwnSkillUseTests` passam sem `Ignore` (`UseFromItem` sem a skill aprendida envia no próprio; `MC_IDENTIFY` não é pedida de novo pelo `Tick`); os casos antigos de `OwnSkillUseTests` continuam passando.

- [x] **T2.6** [core] Identificação no `OwnInventory` (plano §4.2 e §4.11, H7, H8): `0x0147` com `MC_IDENTIFY` chama `UseFromItem`, outra skill só gera `Log`; `0x0177` grava `IdentifyList` (substitui a anterior) e dispara `IdentifyChanged`; `0x0179` com `result == 0` marca `Identified` e resultado diferente é ignorado; `ChooseIdentify` envia `0x0178` com o índice da lista e encerra a lista; `CancelIdentify` envia `0x0178` com -1; `Reset` zera a lista. (FR-15, FR-16)
  *Done when:* os casos de identificação de `OwnInventoryTests` passam sem `Ignore` (`0x0177` publica a lista; escolher e cancelar enviam `0x0178`; `0x0147` de `MC_IDENTIFY` envia `0x0438` no próprio e outra skill não; `0x0179` com índice `0xFFFF` é ignorado).

- [x] **T2.7** [core] Peso no `OwnStatus` (plano §4.3, H10): `Weight` e `MaxWeight` (`VarWeight` 24 e `VarMaxWeight` 25) em `SetParameter` e `Reset`; texto `atual / máximo` em unidades de um décimo; cor em inteiros: vermelho com `Weight * 100 >= MaxWeight * 90`, laranja com `OverweightPercent > 0` e `Weight * 100 >= MaxWeight * OverweightPercent`, sem cor com `MaxWeight == 0`. (FR-17)
  *Done when:* `OwnStatusTests` (peso) e `InventoryWeightTests` passam sem `Ignore`, incluindo cores em 49, 50, 89 e 90% e o caso sem `0x0ADE` (sem laranja).

- [x] **T2.8** [core] `/drop` sobre o `OwnInventory` (plano §4.10): `DevCommandLine` lê `session.Inventory`; `/drop` lista id e quantidade dos não vestidos; `/drop <item> [amount]` usa o menor índice e chama `Inventory.Drop`. Remove `DevInventory.cs` e `UseInventory` com a chamada no `WorldDebugView`. Continua sob `UNITY_EDITOR || DEVELOPMENT_BUILD`. Troca "inventário de dev" por "inventário" em `docs/devtools-commands.md`. (FR-6, FR-11)
  *Done when:* `DevToolsTests` (`/drop` sobre o `OwnInventory`) passa; uma busca por `DevInventory` em `Uninarok-client/Assets` não acha nada; `docs/devtools-commands.md` atualizado.

---

## Fase 3: Dados de item e skin (F3)

- [x] **T3.1** [quick] Extrair `RoColorCodes` de `RoSkillClientTables` para `Editor/RoImport/Core/RoColorCodes.cs`, sem mudar o resultado das skills (plano §4.9, D6). (FR-9)
  *Done when:* os testes existentes de `RoSkillClientTables` passam sem alteração nos casos.

- [x] **T3.2** [core] Descrição, ilustração e encaixes no `ItemDatabase` (plano §4.9, D7): o importador lê `identifiedDescriptionName`, `unidentifiedDescriptionName` e `slotCount` pelo `RoItemTable`, converte `^RRGGBB` com `RoColorCodes` e grava no asset; expõe `Description(id, identified)`, `Illustration(id, identified)` (`texture/유저인터페이스/collection/<resourceName>.bmp`, pela biblioteca GRF) e `SlotCount(id)`. O asset é regenerado pelo importador, sem edição à mão. (FR-9)
  *Done when:* `RoItemTableTests` (descrição, cores, encaixes, ilustração) passa; os testes da 0021 do importador continuam passando; no asset regenerado, uma arma com encaixe tem `SlotCount` maior que 0 e a descrição sai sem `^RRGGBB`.

- [x] **T3.3** [core] `InventorySkin` e `RoInventorySkinImporter` (`Editor/RoImport/Editor/Ui/`), com o menu ao lado do da barra, gerando `Data/UI/InventorySkin.asset` (plano §4.9): abas `basic_interface/tab_itm_ex_*`; slot `basic_interface/itemwin_mid`; novo `basic_interface/new_item`; trava `inventory/item_drop_lock_on` e `_off`; rodapé `inventory/icon_weight` e `icon_num`; alça `basic_interface/btn_comparison_resize`; encaixes `empty_card_slot` e `disable_card_slot`. Peça não encontrada fica nula, com `LogWarning` que a nomeia. Menu listado em `docs/editor-tools.md`. (FR-1, FR-9, FR-12, FR-17)
  *Done when:* `RoInventorySkinImporterTests` (imagens sintéticas; peça ausente fica nula) passa; o menu gera `Data/UI/InventorySkin.asset`; `docs/editor-tools.md` lista o menu.

---

## Fase 4: Janela de inventário (F4)

- [x] **T4.1** [core] Escrever primeiro `UiResizerTests` (`Steps`: `round(delta / cell)` preso em `min..max`) e `InventoryWindowModelTests` (abas por tipo, favorito só em `Fav`, vestido fora e munição dentro, ordem por índice, limites de tamanho, prefs ilegíveis, marcas novas). Stubs mínimos; casos `[Ignore("pending T4.2")]` e `[Ignore("pending T4.4")]`. (FR-3, FR-4, FR-5, FR-7, FR-14)
  *Done when:* os arquivos existem, a suíte EditMode compila e os casos novos estão ignorados com o id certo.

- [x] **T4.2** [core] `UiResizer : PointerManipulator` (plano §4.5, D9): alça no canto inferior direito; captura o botão esquerdo; passo `round(delta / cell)` preso em `min..max`; chama `resized` só quando o passo muda; não inicia o arrasto da janela. Remove o `Ignore` de T4.2. (FR-3)
  *Done when:* os casos de `UiResizerTests` passam sem `Ignore`.

- [x] **T4.3** [core] `UiWindow` (plano §4.5): expõe `Footer`; `Collapsed` esconde `Content` e `Footer` e põe a classe `ui-window--collapsed`; restaurar devolve o mesmo tamanho e aba. (FR-2, FR-3)
  *Done when:* `UiWindowPlayTests` (`Collapsed`; restaura tamanho) passa.

- [x] **T4.4** [core] `InventoryWindowModel`, `IInventoryPrefs` e `PlayerPrefsInventoryPrefs` (plano §4.4, D11): padrões aba `Item`, 7 × 4, aberta, destravada; faixas `6..9` colunas e `3..8` linhas; valor lembrado fora da faixa vira padrão com `LogWarning`; chaves `Uninarok.Inventory.<nome>`; `Sync` compara só inteiros; `MarkNew`, `ClearNew` e índice que esvazia perde a marca; `IndexAt` pela aba atual. Remove o `Ignore` de T4.1 do modelo. (FR-3, FR-4, FR-5, FR-7, FR-14)
  *Done when:* `InventoryWindowModelTests` passa sem `Ignore`.

- [x] **T4.5** [core] `UiDialogs.Amount(max, ok, cancel)` em `UiDialogs.cs` (da 0023, plano §4.5): reaproveita a montagem do `Input`, com o campo já em `max` e só dígitos; confirma com o valor preso em `1..max`; vazio ou 0 não confirma; `Esc` e Cancelar chamam `cancel`. (FR-11)
  *Done when:* teste PlayMode de `UiDialogs`, acrescido nesta tarefa, cobre: campo em `max`; OK com 3 chama `ok(3)`; OK com 0 não confirma; valor acima de `max` confirma `max`; `Esc` chama `cancel`.

- [x] **T4.6** [core] `InventoryView`, estrutura (plano §4.6): `UiWindow` "Inventário" com `ShowMinimize`; coluna de 4 abas verticais; `ScrollView` vertical com grade de pool reaproveitado (`max(colunas × linhas, ceil(Count / colunas) × colunas)` slots; altura visível `linhas × slot`; uma roda rola uma linha; `ui-blocks-world`); slot com ícone (`ItemIconCache`, com `Identified`), quantidade em empilhável e destaque de novo; rodapé com peso, espaços, botão da trava e alça (`UiResizer`); `Refresh` só quando a versão muda; `Inventory.uss`. Peça de skin ausente: nula, `LogWarning` e estilo simples. (FR-3, FR-4, FR-5, FR-7, FR-12, FR-17)
  *Done when:* compila; com 20 poções, um slot mostra `20` (caso de `InventoryPlayTests`, T4.9); a grade tem o número de slots da fórmula.

- [x] **T4.7** [core] `InventoryView`, interação (plano §4.6): tooltip com `ItemDatabase.FullName` e, em empilhável, `"{nome}: {quantidade}"`, pelo `HotbarTooltip.Show(string, Vector2)` novo; duplo clique (`clickCount == 2`) → `Activated`; botão direito → `DescriptionRequested`; `Ctrl` + botão direito em não identificado → `IdentifyRequested`; arrasto por slot (`UiRoot.Drag.MakeDraggable`, um `ItemDragPayload` por slot; slot vazio devolve nulo); abas são `IUiDropTarget` (`Fav` aceita não favorito, as outras aceitam favorito); `droppedOutside` → `DroppedOnGround`; `FavoriteRequested`. (FR-8, FR-9, FR-10, FR-11, FR-13, FR-15)
  *Done when:* compila; os casos de tooltip, duplo clique, `Ctrl` + direito e arrasto de `InventoryPlayTests` (T4.9) passam.

- [x] **T4.8** [core] `InventoryBinder` (plano §4.7, ONDA-1 §4): `[DefaultExecutionOrder(972)]`; ação `World/InventoryWindow` no `WorldInputActions.inputactions` com `Alt+E` e `Ctrl+E` (`OneModifier`), lida com `Ui.HotkeysAllowed`; `Toggle` cria a janela na primeira abertura e fecha por X, `Esc` e saída do mundo; liga o modelo ao `Inventory` e chama `Refresh` quando as versões mudam; `ItemDatabase.LoadAsync()` e `ItemIconCache` próprios, liberados no `OnDestroy`; `MarkNew` no `Added` só com a janela aberta (minimizada conta) e `ClearNew` ao fechar; `Largar`: trava ligada não faz nada, `Amount == 1` chama `Drop`, senão `UiDialogs.Amount` e, no OK, relê o item e envia `Drop(min(valor, Amount))` se o `ItemId` for o mesmo. (FR-1, FR-6, FR-7, FR-11, FR-12, FR-14)
  *Done when:* compila; `Alt+E` e `Ctrl+E` abrem e fecham (caso de `InventoryPlayTests`, T4.9).

- [x] **T4.9** [core] `InventoryPlayTests` (PlayMode, plano §6): `Alt+E`/`Ctrl+E` abrem e fecham; campo focado não abre; linha de dev não abre; minimizar; redimensionar e rolar; tooltip; duplo clique; `Ctrl` + direito em item não identificado envia `0x0A35`; item recebido aparece sem reabrir a janela. Cliente falso, sem servidor. (FR-1, FR-2, FR-3, FR-5, FR-6, FR-7, FR-8, FR-10, FR-15)
  *Done when:* todos os casos listados passam.

---

## Fase 5: Descrição e identificação (F5)

- [x] **T5.1** [core] `ItemDescriptionWindow` (plano §4.7, `WindowId` `item.description`): `Toggle(key, itemId, identified, refine, cards, equipment)`; mostra ilustração (carregada ao mostrar, liberada ao trocar), `FullName`, as linhas de `Description` e, em equipamento identificado, 4 encaixes (carta com ícone e nome no tooltip; livre se `i < SlotCount`; desabilitado no resto); `cards.Special` é sem cartas; mesma `key` fecha, outra troca o conteúdo; não fecha com o inventário. Liga `InventoryBinder.ShowDescription(uint)` e `DescriptionRequested`. (FR-9)
  *Done when:* `ItemDescriptionPlayTests` (abre, troca, fecha no mesmo item; encaixes e carta de uma arma com 1 carta) passa.

- [x] **T5.2** [core] `IdentifyWindow` (plano §4.11, `WindowId` `inventory.identify`): `UiWindow` criada uma vez; uma linha por índice da `IdentifyList` (ícone e nome de não identificado), a primeira selecionada; OK chama `ChooseIdentify`; Cancelar, X, `Esc` e `CloseAll` passam por `UiWindowManager.Closed` e, com lista não nula, chamam `CancelIdentify`; linhas cujo item saiu ou já está identificado somem, e sem linhas chama `CancelIdentify`. Não é modal, não captura teclado, não registra `Enter` e não liga `ActionLock`. O `InventoryBinder` cria a janela, assina `IdentifyChanged` e chama `Refresh`; abre com o inventário fechado. (FR-16)
  *Done when:* `IdentifyWindowPlayTests` (duas armas listadas; OK identifica; Cancelar, X e `Esc` avisam o servidor uma vez; abre com o inventário fechado; troca de mapa fecha sem envio) passa.

---

## Fase 6: Itens na barra de atalhos (F6)

- [x] **T6.1** [core] Escrever primeiro os casos novos de `OwnHotkeysTests` e `HotbarModelTests` (plano §6): `SetItem`, total, cinza com 0 e volta, uso e veste pelo slot. O caso que hoje afirma que `Clear` de item não faz nada passa a afirmar que esvazia o slot. Stubs de `SetItem`, `Clear`, `AcceptsItem` e `AssignItem`; casos `[Ignore("pending T6.2")]`. (FR-18, FR-19, FR-20)
  *Done when:* os casos novos existem, a suíte compila e estão ignorados com `T6.2`.

- [x] **T6.2** [core] Itens na barra, modelo (plano §4.8, D8, SPEC-0020 §6): `OwnHotkeys.SetItem` (`HotkeyEntry(TypeItem, id, 0)`); `Clear` esvazia qualquer entrada não vazia; `HotbarSlot` ganha `ItemId` e `Amount`; `HotbarSlotLook` ganha `Item` e `ItemMissing`; `HotbarModel.Build` usa `Amount = CountOf(id)` e `ItemMissing` com 0; `Sync` também reconstrói quando `Inventory.Version` muda; `AcceptsItem` (`Usable` ou `Equippable`); `AssignItem`; `Swap` e arrastar para fora valem para item; `Use` chama `ActivateItem(id)` e devolve `SkillUseResult.NoData`; com dois iguais, veste o de menor índice. Remove o `Ignore` de T6.1. (FR-18, FR-19, FR-20)
  *Done when:* `OwnHotkeysTests` e `HotbarModelTests` passam sem `Ignore`.

- [x] **T6.3** [core] Vistas da barra, arrasto (plano §4.8): `HotbarView` recebe `ItemIconCache` e `ItemDatabase`; `SlotDrag.Accepts` e `Drop` tratam `ItemDragPayload`; `Refresh`, botão direito, tooltip e `SlotDrag` distinguem item de skill (sem testar `Look != Empty`); `HotbarBinder` liga `ItemDescriptionRequested(uint)` a `InventoryBinder.ShowDescription` pelo campo `Inventory`. (FR-18)
  *Done when:* em `HotbarDragPlayTests`, o caso "item troca de slot e esvazia" passa.

- [x] **T6.4** [core] Visual e tooltip da barra (plano §4.8): `HotbarTooltip` mostra atalho, nome e quantidade, em linhas; `HotbarSlotView` põe a quantidade no rótulo do nível e usa `hotbar-slot__icon--unlearned` para o cinza, sem véus de delay; botão direito no slot de item abre a descrição. (FR-19, FR-20)
  *Done when:* em `HotbarDragPlayTests`, passam os casos de tooltip, de botão direito abrindo a descrição e de slot cinza com 0 que volta ao receber outra poção.

- [x] **T6.5** [core] `InventoryDragPlayTests` (PlayMode, plano §6): arrasto para o chão com quantidade (valor preso no total); cancelar não larga; trava ligada não larga; favoritar e desfavoritar por arrasto (o item volta à aba do seu tipo); arrasto de consumível para a barra guarda o item no slot. (FR-11, FR-12, FR-13, FR-18)
  *Done when:* todos os casos listados passam.

---

## Fase 7: Cena e alocação (F7)

- [x] **T7.1** [core] Ligação na cena `Bootstrap` (plano §7, ONDA-1 §8), com a `main` já integrada: `InventoryBinder` com `World`, `Ui`, `Root`, `Input`, `Style` e `Skin` (`InventorySkin.asset`); campos novos do `HotbarBinder`; `Inventory.uss` no `UiRoot`. (FR-1, FR-18)
  *Done when:* a cena abre sem campos `Missing` nos componentes novos e `Logs/Editor.log` não ganhou aviso novo.

- [x] **T7.2** [core] `InventoryAllocationPlayTests` (PlayMode, plano §6): inventário cheio, janela e barras paradas por N frames, com 0 B de alocação por frame. (FR-3, FR-6)
  *Done when:* o teste passa com 0 B por frame.

- [x] **T7.3** [quick] Rodar só os grupos de teste desta spec (EditMode: pacotes, `OwnInventoryTests`, `OwnSkillUseTests`, peso, `InventoryWindowModelTests`, `UiResizerTests`, importadores, `OwnHotkeysTests`, `HotbarModelTests`, `DevToolsTests`; PlayMode: os das fases 4 a 7) e conferir `Logs/Editor.log` sem aviso novo. (FR-1 a FR-20)
  *Done when:* os grupos passam; o log não tem aviso novo.

- [x] **T7.4** [core] Migrar a janela de inventário para UXML (emenda de FR-3, plano §4.6): `UI/Inventory/InventoryWindow.uxml` e `InventorySlot.uxml`, assets no `InventoryBinder`; sem mudança de visual nem de comportamento. (FR-3)
  *Done when:* os testes PlayMode da janela passam e os dois `.uxml` abrem no UI Builder.

- [x] **T7.5** [core] Migrar a janela de descrição de item para UXML (emenda de FR-9, plano §4.7): `UI/Inventory/ItemDescriptionWindow.uxml` e `ItemDescriptionLine.uxml`, assets no `InventoryBinder`; sem mudança de visual nem de comportamento. (FR-9)
  *Done when:* `ItemDescriptionPlayTests` passa e os dois `.uxml` abrem no UI Builder.

- [x] **T7.6** [core] Migrar a janela de identificação para UXML (emenda de FR-16, plano §4.11): `UI/Inventory/IdentifyWindow.uxml` e `IdentifyRow.uxml`, assets no `InventoryBinder`; sem mudança de visual nem de comportamento. (FR-16)
  *Done when:* `IdentifyWindowPlayTests` passa e os dois `.uxml` abrem no UI Builder.

- [x] **T7.7** [core] Mostrar o rodapé (borda arredondada de baixo) na janela de descrição de item (emenda de FR-9, plano §4.7): `Inventory.uss` deixa de esconder o rodapé quando a skin está aplicada. (FR-9)
  *Done when:* `ItemDescriptionPlayTests` passa, com o rodapé da skin visível logo abaixo do conteúdo.

---

## Aceitação do responsável (não são tarefas)

- Comparar o visual da janela, do rodapé, dos encaixes e da barra com o cliente original.
- Confirmar no jogo o tamanho padrão de 7 × 4 e os limites de 6 a 9 colunas e 3 a 8 linhas.
- Roteiro de release no Hercules local: pegar, usar, identificar, equipar, favoritar, largar parte de uma pilha e reentrar com o mesmo inventário.
- Após troca de mapa ou morte com a lista de identificação aberta, conferir se item, skill e NPC voltam a ser aceitos (lado do servidor, H12).
- Decidir se pergaminhos com alvo (D12) entram nesta spec ou em outra.
