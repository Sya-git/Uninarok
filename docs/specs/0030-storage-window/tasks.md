# TASKS-0030: Janela de armazém

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Approved |

**How to use this file**
- Fases seguem o plano §7 (F1 a F7). Testes escritos antes da implementação (test-first) ficam com `[Ignore("pending Tn.m")]`; a tarefa de implementação indicada tira o `Ignore`.
- Uma tarefa de teste só compila quando os tipos que cita existem; quando não existirem, o teste fica ignorado e o projeto continua compilando.
- Cada tarefa de teste de PlayMode roda só as suas classes (regra de testes relevantes); o conjunto completo não roda por tarefa.
- Itens de skin e de layout vêm da imagem do cliente original (plano §4.8). Peça ausente vira nula com `LogWarning`, sem bloquear a tarefa.

---

## Fase 1: Pacotes (plano F1)

- [ ] **T1.1** [core] Escrever os testes dos pacotes do armazém: `0x0B44` de 58 bytes com cartas e refino (opções e grau pulados), `0x00F6`, `0x00F8`, `0x0364` e `0x0365` (bytes de saída), e `INVENTORY_START.Name` vazio no inventário, em `PacketSizeTests`, `PacketDecodeTests` e `OutgoingTests`. Testes de entrada ficam com `[Ignore("pending T1.2")]`, os de saída com `pending T1.3`, o de nome com `pending T1.4`. (FR-1, FR-5, FR-7, FR-8, FR-10)
  *Done when:* EditMode compila e os testes novos aparecem como ignorados, sem falha.

- [ ] **T1.2** [critical] Implementar `STORAGE_ITEM_ADDED` (`0x0B44`, 58 bytes), `STORAGE_ITEM_REMOVED` (`0x00F6`, 8 bytes) e `STORAGE_CLOSED` (`0x00F8`, 2 bytes) em `Scripts/Networking/Runtime/Packets/In/Map/`, com constantes em `PacketIds.cs`, um doc por pacote e as linhas do `INDEX.md`, na ordem de ID. Conferir os tamanhos com `packets2022_len_main.h` (plano §4.1 e fatos S3, S4, S6, S8). Tirar o `Ignore` de T1.1 dos testes de entrada. (FR-1, FR-5, FR-7, FR-8)
  *Done when:* `PacketSizeTests` e `PacketDecodeTests` dos três pacotes passam; os três docs e as linhas do `INDEX.md` existem.

- [ ] **T1.3** [core] Implementar `STORAGE_PUT` (`0x0364`, 8 bytes: `ushort index`, `uint amount`) e `STORAGE_TAKE` (`0x0365`, 8 bytes) como pacotes de saída, com constantes em `PacketIds.cs`, docs e linhas do `INDEX.md`. Tirar o `Ignore` dos testes de saída. (FR-8, FR-10)
  *Done when:* `OutgoingTests` de `0x0364` e `0x0365` passam; os dois docs e as linhas do `INDEX.md` existem.

- [ ] **T1.4** [quick] Acrescentar `string Name` a `INVENTORY_START` (lido com `WireText.ReadString` sobre o resto do pacote; vazio no inventário). Atualizar `INVENTORY_START.md` e `STORAGE_COUNT.md` (deixa de dizer que o cliente não usa `Amount` e `Max`, que são o contador do rodapé). Tirar o `Ignore` de `pending T1.4`. (FR-1, FR-7)
  *Done when:* teste de `INVENTORY_START.Name` passa; os dois docs refletem o campo.

- [ ] **T1.5** [quick] Rodar `PacketSizeTests`, `PacketDecodeTests` e `OutgoingTests` (EditMode).
  *Done when:* os três passam, sem falhas nem testes ignorados desta fase.

## Fase 2: Estado do armazém (plano F2)

- [ ] **T2.1** [core] Escrever `OwnStorageTests` e o teste de `OwnInventoryTests` em que `Drop` é recusado com o armazém aberto. Cobrir: listas `0x0B09`/`0x0B39` entre `0x0B08` e `0x0B0B` sobem `Version` uma vez; abre só no `0x00F2` com lista; armazém sem lista (guild) é fechado na hora; `0x0B44` grava e soma; `0x0B44` herda o local de equipar da lista ou do `Put`, e 0 se desconhecido; `0x00F6` subtrai, remove e ignora quantidade 0; `Count` e `Limit` só do `0x00F2`; `Put` e `Take` enviam os bytes certos e não mudam o estado; fora de jogo, fechado ou índice vazio não envia; `0x00F8`, `EndMap` e `Reset` fecham e soltam a trava; `ActionLock.Storage` liga e solta. Testes ficam com `pending T2.2`, `T2.3` ou `T2.4`. (FR-1 a FR-4, FR-7, FR-8, FR-10)
  *Done when:* EditMode compila e os testes novos aparecem como ignorados, sem falha.

- [ ] **T2.2** [core] Implementar `OwnStorage` (plano §4.2): estado, listas, `0x00F2`, `0x0B44`, `0x00F6`, `0x00F8`, `Close` e `Reset`, eventos `Opened` e `Closed`, `_locations` para o local de equipar, e o envio de `0x0193` do armazém de guild. Acrescentar `ActionLock.Storage = 8`. Tirar o `Ignore` de `pending T2.2`. (FR-1, FR-3, FR-7, FR-10)
  *Done when:* os testes de estado de `OwnStorageTests` passam.

- [ ] **T2.3** [core] Implementar `Put`, `Take` e `RequestClose` em `OwnStorage` (`0x0364`, `0x0365`, `0x0193`), com as checagens do plano §4.2 (só em jogo, índice ocupado, não vestido, `1 <= amount <= Amount`); o estado nunca muda no pedido. Acrescentar `InventoryItem.Stackable` (`!Equippable || Type == 10`). Tirar os `Ignore` de `pending T2.3`. (FR-8, FR-10)
  *Done when:* os testes de pedidos de `OwnStorageTests` passam.

- [ ] **T2.4** [core] Ligar o armazém à sessão: `WorldSession.Storage`, `Register` em `Subscribe()`, `Reset` junto de `Shop.Reset()`, `Close` em `EndMap` depois da guarda de modelo nulo. Remover `_onStorage` e `OnStorage` de `OwnNpcDialog` (plano §4.2 e §7). Fazer `Drop` do `OwnInventory` devolver falso com `session.Storage.IsOpen`. Ajustar `OwnNpcDialogTests`: o `0x00F2` deixa de enviar `0x0193` no tratador do diálogo. Tirar os `Ignore` de `pending T2.4`. (FR-3, FR-2)
  *Done when:* `OwnNpcDialogTests` e o teste de `Drop` passam; `WorldSession` expõe `Storage`.

- [ ] **T2.5** [quick] Rodar `OwnStorageTests`, `OwnInventoryTests` e `OwnNpcDialogTests` (EditMode).
  *Done when:* os três passam, sem testes ignorados desta fase.

## Fase 3: Base de janelas e skin (plano F3)

- [ ] **T3.1** [core] Escrever os testes de `UiWindowManagerTests` ampliados (guarda recusa X e `Esc` sem fechar; `CloseFront` devolve verdadeiro; `Close` e `CloseAll` fecham sempre; janela sem guarda como antes; `UiWindow.Title`) e `RoStorageSkinImporterTests` (imagens sintéticas; peça ausente fica nula). Ficam com `pending T3.2` e `pending T3.3`. (FR-2, FR-4, FR-15)
  *Done when:* EditMode compila e os testes novos aparecem como ignorados, sem falha.

- [ ] **T3.2** [core] Implementar `UiWindow.Title` (Label `window-title`) e `UiWindow.CloseGuard`; `UiWindowManager.TryClose` respeitando a guarda; X (`CloseRequested`) e `Esc` (`CloseFront`) passam por `TryClose`; `Close` e `CloseAll` seguem fechando sempre. Tirar os `Ignore` de `pending T3.2`. (FR-2, FR-15)
  *Done when:* `UiWindowManagerTests` passam; janelas sem guarda se comportam como antes.

- [ ] **T3.3** [core] Implementar `StorageSkin` (`ScriptableObject` de `Scripts/UI/...`, plano §4.8, com `Tabs[8]`, `Filters[8]`, `Book`, `Search`, `EmptyRow`) e `RoStorageSkinImporter` (menu `Tools > Ragnarok > UI > Storage skin`), que gera `Data/UI/StorageSkin.asset`. Buscar as peças pelos nomes candidatos do plano §4.8; as que faltarem ficam nulas com `LogWarning`. Nenhuma imagem de título, rodapé de moldura, X ou fundo de slot é importada. Acrescentar a linha do menu em `docs/editor-tools.md`, no mesmo commit. Tirar os `Ignore` de `pending T3.3`. (FR-4)
  *Done when:* `RoStorageSkinImporterTests` passam; o asset é gerado; `docs/editor-tools.md` tem a linha do menu.

- [ ] **T3.4** [quick] Rodar `UiWindowManagerTests` e `RoStorageSkinImporterTests` (EditMode).
  *Done when:* os dois passam, sem testes ignorados desta fase.

## Fase 4: Acréscimos ao inventário (plano F4)

- [ ] **T4.1** [core] Acrescentar a `InventoryView` (aditivo, sem refatoração): `event Action<ushort> AltRightClicked` (Alt + direito dispara só ele, antes de Ctrl e da descrição) e `IUiDropTarget ExternalDrop { set; }` ligado ao `userData` do `ScrollView` da grade, aceitando `StorageDragPayload`. Criar `StorageDragPayload` (`Scripts/...` do `Uninarok.World.UI`, `Index` e `ItemId`) aqui, porque o alvo o usa. (FR-8, FR-9)
  *Done when:* o projeto compila; `AltRightClicked` dispara só com Alt e não abre a descrição.

- [ ] **T4.2** [core] Acrescentar a `InventoryBinder`: `public void Show()` (abre sem alternar), `internal ItemDatabase Items`, `internal ItemIconCache Icons`, e `public void ShowItemDescription(int key, uint itemId, bool identified, int refine, in ItemCards cards, bool equipment)` (chave `1000 + índice do armazém`). (FR-5, FR-14)
  *Done when:* o projeto compila; `Show()` abre o inventário já fechado sem fechá-lo quando aberto.

- [ ] **T4.3** [quick] Rodar `InventoryPlayTests` e `InventoryDragPlayTests` (PlayMode), uma vez ao fim da fase.
  *Done when:* os dois têm o mesmo resultado de antes das tarefas da fase 4.

## Fase 5: Janela principal (plano F5)

- [ ] **T5.1** [core] Escrever `StorageWindowModelTests` (test-first): cada tipo na aba certa (poção, faca, bota pelo local de equipar, flecha, carta, ovo e acessório de pet em Armaduras, cash, sombrio em Armaduras); `ForTab` fixa a aba e ignora `SelectTab` e `SetSearch`; busca sem diferença de maiúsculas, em todas as abas, e volta à aba ao limpar; A-Z, Z-A e volta ao padrão, com nome igual desempatando pelo índice; limites de linhas (8 a 20, padrão 12); prefs fora da faixa; versão estável quando nada muda. Ficam com `pending T5.2`. (FR-4, FR-6, FR-11 a FR-13, FR-15)
  *Done when:* EditMode compila e os testes aparecem como ignorados, sem falha.

- [ ] **T5.2** [core] Implementar `StorageTab`, `StorageSort`, `IStorageItemInfo`, `IStoragePrefs` e `StorageWindowModel` (plano §4.3): `TabOf`, lista em ordem de índice, busca, ordenação por nome, `ForTab`, `Rows` com `Resize`, `Sync` e `Version`. Refazer a lista só quando a versão muda. Tirar os `Ignore` de `pending T5.2`. (FR-4, FR-6, FR-11, FR-12, FR-13, FR-15)
  *Done when:* `StorageWindowModelTests` passam.

- [ ] **T5.3** [core] Implementar `PlayerPrefsStoragePrefs` (chaves `Uninarok.Storage.Tab` e `Uninarok.Storage.Rows`; aba de 0 a 7 válida; linhas fora de 8 a 20 ou aba fora de 0 a 7 caem no padrão com `LogWarning`) e `ItemDatabaseInfo` (`IStorageItemInfo` sobre `ItemDatabase`). (FR-11)
  *Done when:* o projeto compila; sem chaves gravadas, `Rows` é 12 e a aba é `Item`.

- [ ] **T5.4** [quick] Criar `UI/Storage/StorageWindow.uxml`, `StorageRow.uxml` e `Storage.uss` conforme o plano §4.4: `storage-body` com `storage-tabs` (8 áreas `storage-tab-<Tab>`), `storage-list`, `storage-filters` (8 `Button storage-filter-<Tab>`), `storage-footer` com `storage-book`, `storage-count`, `storage-search`, `storage-search-button`, `storage-sort` (`DropdownField`), `storage-close` e `storage-resize`; instância de `Hotbar/HotbarTooltip.uxml`. A linha tem uma instância de `Inventory/InventorySlot.uxml`, `row-name` e `row-empty`. Largura fixa no USS.
  *Done when:* os três arquivos existem; os nomes batem com o plano §4.4; a janela abre no UI Builder sem erro.

- [ ] **T5.5** [core] Implementar `StorageListView` (plano §4.4): pool de linhas (criado sob demanda, nunca destruído), `Bind`, `Layout(rows)` com `RowHeight` 32, `Refresh` só quando a versão muda, tooltip próprio sobre `HotbarTooltip`, origem de arrasto com `StorageDragPayload`, alvo de soltar que dispara `PutDropped`, e os eventos `DescriptionRequested` (direito) e `TakeAllRequested` (Alt + direito). Linha vazia mostra `row-empty`. (FR-5, FR-8, FR-9)
  *Done when:* o projeto compila; a lista é criada sem erro no UXML da T5.4.

- [ ] **T5.6** [core] Implementar `StorageView` (janela principal, plano §4.4): `new UiWindow(WindowId, Name, root.Skin)` sem imagem de título; abas por `SelectTab`; campo de busca e lupa; `DropdownField` de ordem (`Padrão`, `A-Z`, `Z-A`); rodapé com `n/600` e livro; `Button storage-close`; redimensionar na altura de 8 a 20 linhas com `UiResizer`, sem mudar a largura; eventos `FilterRequested(tab)` e `CloseClicked`. (FR-1, FR-2, FR-4, FR-6, FR-7, FR-12, FR-13, FR-15)
  *Done when:* o projeto compila; a janela é criada com o `StorageWindow.uxml` e sem a imagem de título.

- [ ] **T5.7** [core] Implementar `StorageBinder` da janela principal (plano §4.7): assina `Session.Storage.Opened`, cria a janela na primeira abertura, abre o inventário com `Show()`, usa `Storage.Name` como título; `Closed` fecha a principal e as de filtro; `CloseGuard` chama `RequestClose()` e devolve falso; botão `Fechar` chama `RequestClose()`; soltar `ItemDragPayload` na lista ou Alt + direito no inventário guarda (pilha de 1 direto, mais de 1 pela caixa `UiDialogs.Amount` com o total, cancelar não envia); soltar `StorageDragPayload` na grade ou Alt + direito no armazém retira; direito sem modificador abre a descrição; `LateUpdate` chama `Refresh` e `SetInfo` quando as referências mudam; `OnDestroy` solta as assinaturas. Acrescentar a linha `@storage` em `docs/devtools-commands.md`, no mesmo commit, dentro de `#if UNITY_EDITOR || DEVELOPMENT_BUILD` no código do armazém. (FR-1, FR-2, FR-3, FR-8, FR-9, FR-14)
  *Done when:* o projeto compila; `docs/devtools-commands.md` tem a linha `@storage`.

- [ ] **T5.8** [core] Escrever `StoragePlayTests` e `StorageDragPlayTests` (PlayMode, plano §6): servidor abre, janela e inventário abrem com o inventário fechado; título é o nome recebido; X, `Fechar` e `Esc` enviam `0x0193` e a janela só fecha no `0x00F8`; 8 abas, ordem, uma linha por item e marcadores vazios; busca pela lupa e pelo campo; ordem da lista suspensa; rodapé `n/600`; redimensionar de 8 a 20 sem mudar a largura; rolagem; tooltip; direito abre a descrição; guardar 5 de 20 por arrasto com a caixa já em 20, e cancelar; retirar; Alt + direito nos dois lados sem caixa; recusa do servidor não muda nada; soltar fora do armazém não faz nada. (FR-1, FR-2, FR-4 a FR-14)
  *Done when:* os dois arquivos compilam.

- [ ] **T5.9** [quick] Rodar `StoragePlayTests` e `StorageDragPlayTests` (PlayMode).
  *Done when:* os dois passam. Se algum falhar, a correção vai para a tarefa de implementação correspondente, não para o teste.

## Fase 6: Janelas de filtro (plano F6)

- [ ] **T6.1** [quick] Criar `UI/Storage/StorageFilterWindow.uxml` conforme o plano §4.4: `storage-list`, rodapé com contador e `storage-resize`, e a instância do tooltip.
  *Done when:* o arquivo existe com esses nomes e abre no UI Builder sem erro.

- [ ] **T6.2** [core] Implementar `StorageFilterView` (plano §4.4 e §4.7): `ForTab` (aba fixa, altura padrão, sem lembrar), mesma `StorageListView`, id `storage-filter-<Tab>`, redimensionar sem lembrar, sem `CloseGuard`. No `StorageBinder`, `FilterRequested(tab)` cria uma vez por aba (até 8, em dicionário) ou traz à frente a já aberta; X e `Esc` fecham só a de filtro; `Closed` fecha todas. Os botões de filtro do binder ligam os mesmos métodos de guardar, retirar e descrever. (FR-15)
  *Done when:* o projeto compila; cada um dos 8 botões abre uma janela só com a categoria.

- [ ] **T6.3** [core] Escrever `StorageFilterPlayTests` (PlayMode): cada um dos 8 botões abre só a categoria; X e `Esc` fecham só a de filtro; `0x00F8` fecha todas; tooltip, descrição, retirar por arrasto, Alt + direito e guardar por arrasto na janela de filtro. (FR-15)
  *Done when:* o arquivo compila.

- [ ] **T6.4** [quick] Rodar `StorageFilterPlayTests` (PlayMode).
  *Done when:* passa.

## Fase 7: Cena e alocação (plano F7)

- [ ] **T7.1** [quick] Gerar `Data/UI/StorageSkin.asset` pelo menu da T3.3 e ligar o `StorageBinder` na cena `Bootstrap` (`World`, `Root`, `Inventory`, `Style`, `Skin`, `InventorySkin`, `WindowTree`, `FilterTree`, `RowTree`). Conferir no Editor.log que não houve aviso novo além das peças ausentes previstas.
  *Done when:* a cena está salva; entrar em Play sem erro de referência nula.

- [ ] **T7.2** [core] Escrever `StorageAllocationPlayTests` (PlayMode, spec §5): 600 itens, janela principal, uma de filtro e inventário parados, medindo 0 B por quadro na parte parada.
  *Done when:* o arquivo compila.

- [ ] **T7.3** [quick] Rodar `StorageAllocationPlayTests` (PlayMode).
  *Done when:* passa, com 0 B por quadro parado.

---

## Acceptance by the owner (not tasks)

- Comparar o visual da janela principal e das janelas de filtro com o cliente original (abas, linhas, rodapé, botões de filtro, altura de 8 a 20 linhas).
- Confirmar no jogo a classificação dos itens fora da imagem: equipamentos sombrios em Armaduras, calçado sombrio, e itens de cash com tipo 2 na aba Kafra.
- Confirmar no jogo o mínimo de 8 linhas e as constantes de linha (12 padrão, 32 px).
- Confirmar que o grupo de teste tem `@storage` em `conf/groups.conf`.
- Roteiro em build de desenvolvimento com Hercules local: abrir o armazém, guardar parte de uma pilha e um equipamento, fechar, reentrar, retirar os dois e ver o inventário voltar ao que era.
