# TASKS-0029: Loja de NPC (comprar e vender)

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing (emenda FR-9 aprovada pelo dono em 2026-12-18: fase 7 em execução; fases 1 a 6 seguem implementadas) |

**How to use this file**
- Caminhos relativos a `Uninarok-client/Assets/`, salvo indicação.
- Fases seguem F1 a F6 do plan §7 (Phase 1 a 6). A Phase 7 é a emenda do FR-9 (plan §7, "Emenda FR-9"), com ids T7.x.
- Testes test-first: o arquivo de teste é commitado com `[Ignore("pending Tn.m")]` e com stubs mínimos de assinatura para o projeto compilar; a tarefa indicada remove o `Ignore`.
- `(owner)`: T3.3 depende do GRF do responsável e **não bloqueia** as fases seguintes (peças ausentes ficam nulas, plan §4.6 e §4.9).
- Testes PlayMode (T5.4 a T5.6) rodam pelo Unity-MCP.
- Nenhuma tarefa de comando ou ferramenta de dev (plan §3): `docs/devtools-commands.md` não muda.

---

## Phase 1: Pacotes (F1)

- [x] **T1.1** [core] Escrever os testes de pacotes da loja com stubs mínimos dos sete structs (plan §4.1, §6): `PacketDecodeTests.NpcShop` e `OutgoingTests.NpcShop` (lista vazia, uma e várias entradas, resto que não fecha o tamanho), e `PacketSizeTests` de `0x00C5`, `0x0B77`, `0x00C7`, `0x00C8`, `0x00C9`, `0x00CA` e `0x00CB`, com `[Ignore("pending T1.2")]`. (FR-1, FR-2, FR-3, FR-6, FR-8)
  *Done when:* o projeto compila e os testes aparecem como ignorados com `pending T1.2`; nenhum falha.

- [x] **T1.2** [core] Implementar os sete pacotes em `Scripts/Networking/Runtime/Packets/In/Map/` (`NPC_BUY_LIST`, `NPC_SELL_LIST`, `NPC_BUY_RESULT`, `NPC_SELL_RESULT`) e `Out/Map/` (`NPC_SHOP_CHOICE`, `NPC_BUY_REQUEST`, `NPC_SELL_REQUEST`), seguindo o molde de `INVENTORY_LIST_NORMAL` para as listas e de `NPC_TEXT_ANSWER` para os pedidos (plan §4.1); adicionar as 7 constantes em `PacketIds.cs`; criar os sete docs em `docs/specs/0001-networking-core/Packets/{In,Out}/MapServer/` e a entrada em `INDEX.md` no mesmo commit; conferir os tamanhos (var, var, 3, 3, 7) em `HerculesPacketTable.g.cs` sem editá-lo; atualizar a linha de 0027 a 0029 em `docs/specs/RATHENA.md` (plan §7); remover os `Ignore` de T1.1. (FR-1, FR-2, FR-3, FR-6, FR-8)
  *Done when:* `PacketDecodeTests.NpcShop`, `OutgoingTests.NpcShop` e `PacketSizeTests` dos sete passam; os sete docs e a entrada no `INDEX.md` existem; `HerculesPacketTable.g.cs` não aparece no diff.

## Phase 2: Modelo da loja (F2)

- [x] **T2.1** [core] Escrever `ShopCartTests`, `ShopFormatTests`, `ShopResultMessageTests` e `ShopWindowModelTests` (plan §6), cobrindo os casos da linha correspondente, com stubs mínimos de `ShopLine`, `ShopCart`, `ShopFormat`, `ShopResultMessage`, `IShopPrefs` e `ShopWindowModel` (plan §4.3 a §4.5). Os testes ficam com `[Ignore("pending T2.2")]` (`ShopCartTests`), `[Ignore("pending T2.3")]` (`ShopFormatTests`, `ShopResultMessageTests`) e `[Ignore("pending T2.4")]` (`ShopWindowModelTests`). (FR-4, FR-5, FR-6, FR-7, FR-8, FR-12)
  *Done when:* o projeto compila e os testes aparecem como ignorados com o `pending` do id certo; nenhum falha.

- [x] **T2.2** [core] Implementar `ShopLine` e `ShopCart` (plan §4.3): `Room` (limite e, na compra, zeny menos total pelo preço final), `TryAdd`, `Remove`, `Clear`, total em `long` com preço final, linha não empilhável acumulando, lista interna reaproveitada; remover o `Ignore` de `ShopCartTests`. (FR-4, FR-6, FR-7)
  *Done when:* `ShopCartTests` passa, incluindo "100z não passa de 100z" e "limite 30000".

- [x] **T2.3** [core] Implementar `ShopFormat` (`Zeny` com `BasicInfoFormat.Thousands`; `Price` com a constante `→` U+2192, plan §4.4), `ShopResultMessage.Id` (tabela do plan §4.5) e as constantes 54, 56, 57, 221 e 3568 em `ChatMessageIds` (a 55 já existe; só acrescentar); remover os `Ignore` de `ShopFormatTests` e `ShopResultMessageTests`. (FR-6, FR-7, FR-8)
  *Done when:* `ShopFormatTests` e `ShopResultMessageTests` passam; `ChatMessageIds` tem as cinco constantes novas e nenhuma existente foi renomeada.

- [x] **T2.4** [core] Implementar `IShopPrefs` e `ShopWindowModel` (plan §4.4): altura de 2 a 9 com padrão 5, `Resize` prende e grava, `SellWholeStack` grava, valor lembrado fora da faixa vira padrão com `LogWarning`; remover o `Ignore` de `ShopWindowModelTests`. (FR-5, FR-12)
  *Done when:* `ShopWindowModelTests` passa, incluindo a opção lembrada entre instâncias com os mesmos prefs.

- [x] **T2.5** [quick] Acrescentar `Shop = 4` em `Scripts/World/Npc/ActionLock.cs` e o caso `Shop` em `ActionLockTests` (trava andar, atacar, pegar e skill; plan §4.2, §6). (FR-10)
  *Done when:* `ActionLockTests` passa com o caso `Shop`, e os valores existentes não mudaram.

- [x] **T2.6** [core] Escrever `OwnNpcShopTests` (plan §6) com stubs de `OwnNpcShop`, `ShopOffer`, `ShopSellOffer` e `ShopMove` (plan §4.2), com `[Ignore("pending T2.7")]`. (FR-1, FR-3, FR-4, FR-5, FR-7, FR-8, FR-9, FR-10)
  *Done when:* o projeto compila e os testes aparecem como ignorados com `pending T2.7`.

- [x] **T2.7** [critical] Implementar `OwnNpcShop` em `Scripts/World/Shop/` (plan §4.2): estágios `Closed`/`Choosing`/`Buying`/`Selling`/`Waiting`; abertura por `0x00C4`, `0x0B77` e `0x00C7`, com substituição de lista; lista de venda sem vestidos, favoritos nem índices fora do inventário; `ChooseBuy`/`ChooseSell` enviam `0x00C5` só em jogo; `PlanAdd`/`PlanRemove`/`Add`/`Remove` com `ShopMove` conforme as regras de compra, venda e devolução; `Confirm` envia `0x00C8` (uma entrada por linha empilhável, N entradas de 1 por linha de equipamento) ou `0x00C9` (uma por índice) e vai a `Waiting`; `0x00CA`/`0x00CB` sempre fecham e escrevem a msg 54 ou a linha de erro pelo `ShopResultMessage`; `Cancel` não envia; `Close`/`Reset` limpam e soltam `ActionLock.Shop`; `Changed` e `Version`. Remover os `Ignore` de `OwnNpcShopTests`. (FR-1, FR-3, FR-4, FR-5, FR-7, FR-8, FR-9, FR-10)
  *Done when:* `OwnNpcShopTests` passa, inclusive "resultado com a loja `Closed` ainda escreve", "`Cancel` em `Waiting` é ignorado" e "`Cancel` não envia e solta a trava".

- [x] **T2.8** [core] Ligar a loja ao `WorldSession` (plan §4.2): criar `Shop`; `Shop.Register(_subscriptions)` no `Subscribe()` depois do `NpcDialog`; `Shop.Close()` em `EndMap()` depois da guarda de modelo nulo; `Shop.Close()` em `OnVanish` quando o próprio personagem morre; `Shop.Reset()` junto de `NpcDialog.Reset()`. Acrescentar só o comentário de `OnShop` em `OwnNpcDialog.cs`. (FR-1, FR-9)
  *Done when:* o projeto compila; `WorldSession.Shop` existe; `OwnNpcShopTests` segue verde; `OwnNpcDialog` ganha só o comentário novo.

## Phase 3: Quantidade e skin (F3)

- [x] **T3.1** [core] Acrescentar `int? initial = null` a `UiDialogs.Amount` (plan §4.7): valor inicial preso em `1..max`, sem `initial` o comportamento fica igual; ampliar `UiDialogsTests` com o caso de `initial`. (FR-4)
  *Done when:* `UiDialogsTests` passa com o caso de `initial`, e as chamadas existentes compilam sem mudança.

- [x] **T3.2** [core] Criar `ShopSkin` (ScriptableObject com Comprar, Vender, OK, Cancelar nos estados `_a` e `_b` e a alça, plan §4.9) e `RoShopSkinImporter` no menu `Uninarok/RO Import/Shop skin`, lendo pelo GRF e com peça ausente nula e um aviso por peça; escrever `RoShopSkinImporterTests` com imagens sintéticas; acrescentar o menu em `docs/editor-tools.md` no mesmo commit. (FR-2)
  *Done when:* `RoShopSkinImporterTests` passa (peça ausente fica nula); o menu aparece em `docs/editor-tools.md`.

- [ ] **T3.3** [quick] (owner) Escrever `RoShopSkinImporterGrfTests` (as cinco peças existem no GRF do responsável, plan §6) e rodar o importador no GRF dele para gerar `Data/UI/ShopSkin.asset`. (FR-1, FR-2)
  *Done when:* `RoShopSkinImporterGrfTests` passa na máquina do responsável e `Data/UI/ShopSkin.asset` tem as cinco peças.

## Phase 4: UXML e vistas (F4)

- [x] **T4.1** [quick] Criar em `Assets/UI/Shop/` o `Shop.uss`, `ShopChoice.uxml`, `ShopListWindow.uxml`, `ShopDealWindow.uxml` e `ShopRow.uxml` com a moldura do plan §4.6: botões `shop-buy`, `shop-sell`, `shop-cancel`; `ScrollView` `shop-items`; `Toggle` `sell-all` com o texto `não perguntar a quantidade, vender tudo`; rótulos `Total`, `Zeny`; botões `OK` e `Cancelar`; alça `resize`; classe `shop--buy`. (FR-1, FR-2, FR-3, FR-5, FR-12)
  *Done when:* os cinco arquivos existem, importam sem erro e têm os nomes listados.

- [x] **T4.2** [core] Implementar `ShopChoiceView` (plan §4.6): bloco `Shop.Choice` com `UiDragMover`, classe `ui-blocks-world`, três botões com `focusable = false`, peça nula vira rótulo simples; ligar ao `ShopChoice.uxml` por nome. (FR-1)
  *Done when:* o projeto compila e a escolha montada expõe os botões `shop-buy`, `shop-sell` e `shop-cancel` com foco desligado.

- [x] **T4.3** [quick] Implementar `PlayerPrefsShopPrefs` em `Scripts/World/UI/` com as chaves `Uninarok.Shop.Rows` (padrão 5) e `Uninarok.Shop.SellWholeStack` (padrão desligada), plan §4.4. (FR-5, FR-12)
  *Done when:* o projeto compila e as duas chaves e os padrões estão no arquivo.

- [x] **T4.4** [core] Implementar `ShopListView` (plan §4.4, §4.6): pool de linhas clonadas de `ShopRow.uxml`, com ícone (`ItemIconCache`), nome, quantidade na venda, preço (`ShopFormat.Price`), subtotal; rodapé `Total`/`Zeny` na janela de carrinho; toggle `sell-all` ligado a `SellWholeStack` e escondido na compra; `UiResizer` de 2 a 9 linhas que muda as quatro listas; refresh só quando `Version` muda. (FR-2, FR-3, FR-4, FR-5, FR-6, FR-7, FR-12)
  *Done when:* o projeto compila e a lista de compra monta linhas com nome e preço a partir de um modelo de teste; o teste de altura entra em T5.4.

- [x] **T4.5** [core] Implementar os gestos das linhas (plan §4.6, tabela de gestos): `ShopDragPayload` reaproveitado, `UiRoot.Drag.MakeDraggable` sem `droppedOutside`, janelas como `IUiDropTarget` que aceitam só o payload da outra lista, duplo clique, `Alt`+botão direito na venda, botão direito para a descrição, tooltip pelo `HotbarTooltip`. A vista só repassa o gesto ao binder. (FR-4, FR-5, FR-11)
  *Done when:* o projeto compila e cada gesto da tabela do §4.6 está ligado a um evento da linha, sem regra de quantidade na vista.

- [x] **T4.6** [core] Ajuste visual conforme referências do cliente original (`evidence/ref-1..3.png`; plan §4.6): título azul (`titlebar_*`) e barra de rolagem (`scroll0*`) pelo `ShopSkin`, títulos `Comprar Itens`/`Comprando Itens`/`Itens para venda`/`Vendendo Itens`, linhas com preço `N Z` e quantidade no canto do ícone, rodapés cinza (`Total : N Zeny`, `Comprar`/`Vender` e `Cancelar`, alça, `Não pergunte a quantidade`), escolha com mensagem. (FR-2, FR-5, FR-7)
  *Done when:* `ShopViewPlayTests`, `ShopSellPlayTests`, `ShopAllocationPlayTests`, `ShopFormatTests` e `ShopWindowModelTests` passam e a comparação com as referências está em `evidence/ours-*.png`.

- [x] **T4.7** [core] Segundo ajuste visual: fundo listrado, scroll, caixa de quantidade, altura por janela (`evidence/ref-1..4.png`; plan §4.4, §4.6, §4.7, D9): rodapé e corpo listrados (rodapé da `UiSkin`, corpo `ShopStripes`, lista branca por cima), barra de rolagem dentro da lista e sempre visível, `UiDialogs.Amount` com `label` e `showCancel` usado pela loja (nome do item, só OK), altura por janela (`IShopPrefs.GetRows/SetRows`, `ShopWindowModel.RowsOf/Resize`, carrinhos fixos). (FR-2, FR-4, FR-12)
  *Done when:* `ShopViewPlayTests`, `ShopSellPlayTests`, `ShopAllocationPlayTests`, `ShopFormatTests`, `ShopWindowModelTests`, `RoShopSkinImporterTests` e `UiDialogsTests` passam e `evidence/ours-*.png` (inclusive `ours-quantity.png`) foi comparado com as referências.

- [x] **T4.8** [core] Terceiro ajuste visual: scroll some, borda, alça, fundo do item e slots vazios (`evidence/detail-1..6.png`; plan §4.4, §4.6, D9): barra de rolagem inteira só com o que rolar (`Auto`), sem cor azul atrás das setas, do trilho e do polegar, alça cinza (`btn_resize`) no canto nas quatro janelas, cada uma com altura própria (carrinhos incluídos), fundo de slot do `UiSkin` em toda linha e slots vazios nos carrinhos até a altura da janela. (FR-2, FR-12)
  *Done when:* `ShopViewPlayTests`, `ShopSellPlayTests`, `ShopAllocationPlayTests`, `ShopFormatTests`, `ShopWindowModelTests` e `RoShopSkinImporterTests` passam e `evidence/ours-*.png` foi comparado com `ref-2..4` e `detail-1..6`.

- [x] **T4.9** [core] Quarto ajuste visual: moldura simples no rodapé e no corpo (plan §4.6, §4.9): no cliente original a borda lateral é uma só linha cinza, contínua do corpo ao rodapé; o rodapé da loja deixa as peças `skill_botbar_*` (moldura dupla, escondidas só na loja) e ganha o listrado do corpo com moldura de 1 px, 29 px de altura e cantos de baixo chanfrados no `Shop.uss`; sai a linha interna do corpo (`.shop-border`). (FR-2)
  *Done when:* `ShopViewPlayTests`, `ShopSellPlayTests` e `ShopAllocationPlayTests` passam e as laterais e os cantos de baixo das quatro janelas em `evidence/ours-buy.png` e `ours-sell.png` foram comparados com a referência (linha lateral única).

## Phase 5: ShopBinder, cena e alocação (F5)

- [x] **T5.1** [core] Implementar `ShopBinder` (plan §4.8, `DefaultExecutionOrder(973)`): cria escolha e as quatro `UiWindow` (`shop.buy.list`, `shop.buy.deal`, `shop.sell.list`, `shop.sell.deal`) na primeira vez; assina `Shop.Changed` e abre/fecha por `Stage`; `UiWindowManager.Closed` de janela da loja chama `Shop.Cancel()` com guarda de reentrada; `Esc` com prioridade 9 na escolha, consumido só em `Choosing`; posições padrão em fração da tela; `LateUpdate` atualiza as listas abertas. (FR-1, FR-2, FR-9, FR-12)
  *Done when:* o projeto compila e abrir a loja pelo `0x00C4` mostra a escolha, com `Cancelar` e `Esc` fechando-a sem envio (verificado em T5.4).

- [x] **T5.2** [core] Implementar as ações do `ShopBinder` (plan §4.6, §4.8): `PlanAdd`/`PlanRemove` com `wholeStack = SellWholeStack || Alt`; `Direct` chama `Add`/`Remove` com `Initial`; `Ask` abre `UiDialogs.Amount(Max, ok, null, Initial)` e, no OK, relê a oferta antes de `Add`/`Remove`; botões `OK` (`Confirm`) e `Cancelar` (`Cancel`); descrição por `InventoryBinder.ShowDescription`/`ShowDescriptionOf`. (FR-4, FR-5, FR-8, FR-11)
  *Done when:* o projeto compila e nenhuma regra de quantidade fica na vista (todas passam pelo modelo); T5.4 e T5.5 passam.

- [x] **T5.3** [quick] Ligar o `ShopBinder` na cena `Scenes/Bootstrap.unity` pelo Unity-MCP, com `World`, `Ui`, `Root`, `Inventory`, `Skin`, `Style`, `ChoiceTree`, `ListTree`, `DealTree` e `RowTree` preenchidos, sem mudar outros objetos da cena (plan §3). (FR-1)
  *Done when:* o componente existe em `Bootstrap` com as referências preenchidas, a cena está salva e o log não ganha warning novo.

- [x] **T5.4** [core] Escrever e rodar `ShopViewPlayTests` (PlayMode, plan §6): escolha com três botões; compra com duas janelas, ícone, nome e preço; duplo clique e arrasto; caixa na compra com `Initial = 1` e total somado; `preço → final`; não passa do zeny; `OK` envia; `Cancelar`, X e `Esc` fecham sem envio; botão direito abre a descrição; altura pela alça muda as quatro e é lembrada. (FR-1, FR-2, FR-4, FR-6, FR-7, FR-8, FR-9, FR-11, FR-12)
  *Done when:* `ShopViewPlayTests` passa.

- [x] **T5.5** [core] Escrever e rodar `ShopSellPlayTests` (PlayMode, plan §6): item vestido e favorito fora da lista; venda de pilha pergunta a quantidade; caixa `não perguntar a quantidade, vender tudo` ligada move a pilha sem caixa e a escolha fica lembrada; `Alt`+direito move tudo com a opção ligada ou não; equipamento de 1 em 1; digitar 30001 na compra vira 30000. (FR-3, FR-4, FR-5)
  *Done when:* `ShopSellPlayTests` passa.

- [x] **T5.6** [core] Escrever e rodar `ShopAllocationPlayTests` (PlayMode, plan §6): as quatro janelas abertas e paradas não alocam por frame, medido pelo marcador `GC.Alloc` como nos demais testes de alocação; corrigir o que alocar no `ShopBinder` e nas vistas. (FR-1, FR-2)
  *Done when:* `ShopAllocationPlayTests` passa com 0 B por frame nas quatro janelas.

## Phase 6: Verificação (F6)

- [x] **T6.1** [quick] Rodar só os grupos de teste desta spec: EditMode `PacketDecodeTests.NpcShop`, `OutgoingTests.NpcShop`, `PacketSizeTests`, `ShopCartTests`, `ShopFormatTests`, `ShopWindowModelTests`, `ShopResultMessageTests`, `OwnNpcShopTests`, `ActionLockTests`, `UiDialogsTests`, `RoShopSkinImporterTests`; PlayMode `ShopViewPlayTests`, `ShopSellPlayTests`, `ShopAllocationPlayTests`. Conferir `Logs/Editor.log` sem warning novo. (FR-1 a FR-12)
  - Evidência: EditMode ShopCartTests 13, OwnNpcShopTests 73, ShopFormatTests 5, ShopWindowModelTests 16, ShopResultMessageTests 12, UiDialogsTests 21, RoShopSkinImporterTests 4, PacketSizeTests 95, ActionLockTests 18, PacketDecodeTests 264, OutgoingTests 52, OwnNpcDialogTests 52 (dois testes da SPEC-0028 ajustados: a trava agora é da loja); PlayMode ShopViewPlayTests 14, ShopSellPlayTests 7, ShopAllocationPlayTests 1. Todos verdes.
  *Done when:* todos passam, nenhum `Ignore` de `pending` sobra nos testes desta spec, e o log não ganha warning novo.

## Phase 7: Emenda FR-9, cancelamento envia lista vazia (F7)

- [x] **T7.1** [core] Escrever os testes da emenda FR-9 (plan §4.2 "Cancelamento", §6, §7 "Emenda FR-9"), sem stub: a API usada já existe. Em `OwnNpcShopTests` (EditMode): cancelar em `Buying` envia `C8 00 04 00` e solta a trava; cancelar em `Selling` envia `C9 00 04 00`; o resultado do cancelamento (`0x00CA` ou `0x00CB`, sucesso ou falha) não escreve no chat e não fecha uma loja reaberta; cancelar, reabrir, confirmar e receber o resultado real: só o real escreve e fecha; comprar depois de cancelar funciona; o descarte de compra não consome o resultado de venda e vice-versa; troca de mapa, morte e `Reset` zeram os descartes (o resultado seguinte escreve). Esses casos ficam com `[Ignore("pending T7.2")]`. Sem `Ignore` (já passam e devem seguir passando): cancelar com `InGame` falso ou `Send` recusado fecha sem enviar e não conta descarte; `Cancel` em `Choosing` não envia. Ajustar os existentes: `Cancel_WithACart_SendsNothing_EmptiesItAndUnlocks` (afirma `C8 00 04 00` com `AssertOnlySent(BuyBytes())`), `EmptyList_OpensEmpty` (o `Cancel` envia `C8 00 04 00`) e `OpenShop_RefusesWalkAndTalk` (confere `C8 00 04 00` logo após o `Cancel`, antes do andar); os três ficam com `[Ignore("pending T7.2")]`. Em `ShopViewPlayTests` (PlayMode, `Tests/PlayMode/World/UI/`), `Cancel_CloseButtonAndEscape_CloseEverythingWithoutSending`: cada cancelamento (botão, X, `Esc`) envia `C8 00 04 00`, o teste entrega em seguida o resultado do servidor (`BuyResult(0)`) e confere que nada entra no chat; `AssertClosedWithoutSending` deixa de afirmar "nada enviado". Esse teste fica com `[Ignore("pending T7.2")]`. (FR-9)
  *Done when:* o projeto compila (EditMode e PlayMode); os testes listados aparecem como ignorados com `pending T7.2`; os que não têm `Ignore` passam; nenhum falha.

- [x] **T7.2** [core] Implementar a emenda em `OwnNpcShop` (plan §4.1 "Lista vazia", §4.2 "Cancelamento" e "Regras", §5, §8 D13): `Cancel` em `Buying`/`Selling`, em jogo e com envio aceito, envia o pedido vazio (array estático por tipo, sem alocar), incrementa `_discardBuy`/`_discardSell` e sempre fecha; `Cancel` e `OnBuyResult`/`OnSellResult` fecham pelo `CloseShop()` privado, que não zera os contadores; `Close()` e `Reset()` os zeram; em `OnBuyResult`/`OnSellResult`, com o contador do tipo acima de zero, decrementa e retorna sem fechar nem escrever no chat, senão segue `Result`. Atualizar o resumo de classe (hoje diz "Cancelar não envia nada"). Docs normativos no mesmo commit: `docs/specs/0001-networking-core/Packets/Out/MapServer/NPC_BUY_REQUEST.md` e `NPC_SELL_REQUEST.md` (uso da lista vazia para cancelar, H8, e a conferência da leitura de `npc_buylist`/`npc_selllist` com lista vazia) e `docs/specs/RATHENA.md` (na linha da loja: rAthena prende o personagem até chegar uma lista, Hercules não). `INDEX.md` só muda se o texto de uso dele citar esses dois pacotes. Os structs de pacote e `HerculesPacketTable.g.cs` não mudam. Remover os `Ignore` de T7.1. (FR-9)
  *Done when:* `OwnNpcShopTests` passa por completo, sem `Ignore`; `ShopViewPlayTests.Cancel_CloseButtonAndEscape_CloseEverythingWithoutSending` passa (PlayMode, só esse teste); os dois docs de pacote mostram o cancelamento com `C8 00 04 00` e `C9 00 04 00`; `RATHENA.md` registra a diferença de prisão; o diff não toca nos structs de pacote nem em `HerculesPacketTable.g.cs`.

- [ ] **T7.3** [quick] Rodar só as classes afetadas pela emenda: EditMode `OwnNpcShopTests` e PlayMode `ShopViewPlayTests` (pelo Unity-MCP); conferir `Logs/Editor.log` sem warning novo. (FR-9)
  *Done when:* as duas classes passam por completo, nenhum `Ignore` de `pending T7.` sobra nelas, e o log não ganha warning novo.

---

## Acceptance by the owner (not tasks)

- Hercules local, build de release: comprar poções e uma arma no vendedor de ferramentas; comprar com Mercador com Desconto e ver `preço → final`; vender parte de uma pilha; falha de peso; falha de zeny; troca de mapa e morte com a loja aberta; `callshop` direto.
- Comparação visual com o cliente original: layout, títulos, colunas, alça e botões; ajustes no UI Builder.
- Texto da falha de quantidade acima do limite (msg 3568, plan §4.5): se não for o esperado, trocar para 57.
- Itens vestidos e favoritos somem da lista de venda.
- Comportamento das listas, quantidade e altura conferido no jogo (spec §6).
- FR-9 (emenda): rAthena local, abrir compra e venda, fechar por Cancelar, X e `Esc`, depois andar e clicar em NPC sem aviso de ocupado, reabrir e comprar. Hercules local: o cancelamento não mostra falha no chat e o NPC volta a falar. Observação conforme a spec (FR-9); sem fixtures de captura.
