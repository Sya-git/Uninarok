# PLAN-0029: Loja de NPC (comprar e vender)

| Implements | [spec.md](spec.md) | Status | Implementing (emenda FR-9 aprovada pelo dono em 2026-12-18; código pendente) | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

Base: conversa e trava de ação do [PLAN-0028](../0028-npc-dialog/plan.md); inventário, quantidade, tooltip e descrição do [PLAN-0026](../0026-inventory-window/plan.md); janelas, arrasto e `Esc` do [PLAN-0018](../0018-ui-windows/plan.md); divisão de donos em [ONDA-1.md](../ONDA-1.md) (normativo). Pacotes: [INDEX.md](../0001-networking-core/Packets/INDEX.md) (normativo, atualizado no mesmo commit do código). Caminhos relativos a `Uninarok-client/Assets/`, salvo indicação.

## 1. Constraints and assumptions

Base para FR-1 a FR-12.

**Pré-requisitos (implementados):** `ActionLock`/`OwnCharacter.SetLock` e `OwnNpcDialog` (0028); `OwnInventory`, `InventoryBinder.ShowDescription`/`ShowDescriptionOf`, `HotbarTooltip`, `ItemDragPayload`, `UiResizer`, `UiDialogs.Amount` (0026); `UiWindow`, `UiWindowManager`, `UiIconDrag`/`IUiDropTarget`, `UiEscapeStack`, `IWindowPositionStore` (0018); `ItemDatabase`/`ItemIconCache` (0021); `OwnChat.AddSystemLine` e `TableText` (0022); `OwnStatus.Zeny` (0022). UI Toolkit, thread principal, nenhuma biblioteca nova, arquivos do RO só pelo GRF nos importadores.

**Pesquisa.** O pedido era pesquisar o visual e o comportamento da loja no browiki e no irowiki. **Esta redação não teve acesso à web**, então a pesquisa **não foi feita**; nada abaixo vem dessas wikis. O que se usou: o fonte do Hercules e do rAthena, os dados do cliente extraídos (`Editor/GRF Resources~/data`: imagens e `msgstringtable_ml.csv`) e os contratos dos planos 0026 e 0028. O que depende de ver o cliente original ou as wikis está marcado como "a confirmar" e listado no §9 (Q1), para ser conferido pelo responsável no jogo (critério de sucesso, spec §5). O comportamento de listas, quantidade e mensagens segue as decisões do responsável (spec §4, §9 e D6, D11, D14 a D16).

**Fatos do servidor** (Hercules `Hercules-2026.09/src/map`; rAthena `rathena-master/src/map`, só leitura; `PACKETVER` 20220406):

| # | Fato | Onde |
|---|---|---|
| H1 | Clicar no NPC de loja envia `0x00C4` (`clif_npcbuysell`). O cliente responde `0x00C5` com `u32 npc` e `u8 tipo` (0 compra, 1 venda); o servidor confere a proximidade (`npc->checknear`), grava `sd->npc_shopid` e envia a lista. Longe do NPC, não responde nada | Hercules `clif.cpp` 2177, 12845-12856; `npc.cpp` 1488-1528. rAthena `clif.cpp` 2223, 12259 |
| H2 | Lista de compra: `0x0B77`, variável, cabeçalho de 4 bytes (`u16 id`, `u16 tamanho`) e itens de 19 bytes: `u32 itemId`, `u32 preço`, `u32 preçoComDesconto`, `u8 tipo`, `u16 viewSprite`, `u32 location`. O preço com desconto vem do servidor (`pc_modifybuyvalue`: skills Desconto e Compulsão, preço mínimo de compra) | Hercules `clif.cpp` 2192-2242, `packets_struct.h` 3068-3086, `pc.cpp` 4503. rAthena `clif.cpp` 2235, `packets_struct.hpp` 3039-3057 |
| H3 | Lista de venda: `0x00C7`, variável, cabeçalho de 4 bytes e itens de 10 bytes: `u16 índice` (slot + 2, o mesmo `InventoryItem.Index`), `u32 preço`, `u32 preçoComSobrepreço` (`pc_modifysellvalue`). O servidor deixa de fora o que não pode ser vendido, os favoritos, os alugados e os presos à conta. Itens vestidos **não** são excluídos pelo servidor: o cliente os tira da lista (FR-3, D14). A quantidade não vai no pacote: vem do inventário | Hercules `clif.cpp` 2246-2285. rAthena `clif.cpp` 2265 |
| H4 | `callshop` do script manda `0x00C4` (flag 0), a lista de compra direto (flag 1) ou a de venda direto (flag 2), sem `0x00C4` antes | Hercules `script.cpp` 20200-20238 |
| H5 | Pedido de compra: `0x00C8`, variável, cabeçalho de 4 bytes e itens de 6 bytes (`u16 quantidade`, `u32 itemId`). Equipamento com quantidade > 1 é reduzido a 1; para levar vários, o mesmo id vai em várias entradas. O servidor aceita o id de vista ou o do item | Hercules `clif.cpp` 12887-12921, `packets_struct.h` 3106-3119, `npc.cpp` 2282-2410. rAthena `clif.cpp` 12298 |
| H6 | Pedido de venda: `0x00C9`, variável, cabeçalho de 4 bytes e itens de 4 bytes (`u16 índice`, `u16 quantidade`). Índice repetido ou quantidade acima da posse recusa tudo | Hercules `clif.cpp` 12944-12977, `npc.cpp` 2898-2991. rAthena `clif.cpp` 12346 |
| H7 | Resultados: `0x00CA` (3 bytes, `u8`: 0 ok, 1 zeny, 2 peso, 3 espaço, 9 quantidade acima do limite, outros) e `0x00CB` (3 bytes, `u8`: 0 ok, 1 falha). Os dois limpam o `npc_shopid`: **a loja acaba com sucesso ou falha**, e nada é cobrado nem entregue na falha. Compra e venda não enviam mais nada além do que o cliente já trata: itens por `0x0B41` e `0x07FA`, zeny por `0x00B1` (`OwnInventory`, `OwnStatus`) | Hercules `clif.cpp` 12871-12939, `npc.cpp` 2371-2378. rAthena `clif.cpp` 12286-12341 |
| H8 | Não existe pacote de cancelamento. **rAthena:** grava `sd->npc_shopid` ao abrir a lista (`npc_buysellsel`, `npc.cpp` ~2408) e `pc_cant_act2` (`pc.hpp` ~1159) o inclui: andar, atacar e clicar em NPC são recusados (`MSI_BUSY`, `clif_parse_NpcClicked`, `clif.cpp` ~12211; no cliente chega `0x0291`) **até chegar uma lista de compra (`0x00C8`) ou de venda (`0x00C9`), mesmo vazia**, que zera o `npc_shopid` e responde `0x00CA`/`0x00CB` (`clif.cpp` ~12304-12324, ~12353-12359). **Hercules:** `pc_cant_act` (`pc.h` ~734) não inclui o `npc_shopid`; não prende. Lista vazia (lido em `npc.cpp` `npc_buylist` 2282-2410, `npc_selllist` 2898-2991, `clif.cpp` 12887-12977): zera o `npc_shopid` e sempre responde, sem entregar, cobrar nem apagar nada (`payzeny`/`getzeny` de 0); **sucesso (0)** em loja comum. Falhas possíveis: compra 2 se o personagem já está acima do peso, 3 se o NPC não está mais perto, 1 sem `npc_shopid`; venda 1 nesses mesmos casos ou com zeny no máximo. Compra não responde nada se o personagem está morto, negociando ou em venda própria (`clif.cpp` 12889). Em ambos, o resultado do cancelamento é 0 ou falha e **não deve virar mensagem** (D13) | Hercules `clif.cpp` 12851-12856, 12887-12977, `npc.cpp`; rAthena `clif.cpp`, `npc.cpp`, `pc.hpp` (linhas aprox.) |
| H9 | Hercules e rAthena têm o mesmo formato e os mesmos IDs em 20220406. Não conferido: a lista de itens alugados do rAthena (preço 0 com `rental_item_novalue`) | ver [RATHENA](../RATHENA.md) |

**Fatos do cliente original** (dados extraídos, conferidos nesta redação):

| # | Fato |
|---|---|
| C1 | Mensagens (`msgstringtable_ml.csv`, colunas em base64, id = linha - 1; conferidas): 54 `MSI_DEAL_SECCESS` ("The deal has successfully completed."), 55 `MSI_INSUFFICIENT_MONEY` (já em `ChatMessageIds.NotEnoughZeny`), 56 `MSI_OVER_WEIGHT`, 57 `MSI_DEAL_FAIL` ("The deal has failed."; é o texto que o Hercules e o rAthena documentam para a falha de venda), 221 `MSI_INSUFFICIENT_OVER_COUNT` ("Out of the maximum capacity, you have too many items."). Para o resultado 9 de compra, o Hercules/rAthena documentam "Amounts are exceeded the possession of the item is not available for purchase." e a tabela não tem esse texto literal; o candidato mais próximo é **3568 `MSI_EXCEED_LIMITED_ITEMNUM`** ("It is impossible to purchase due to exceeding the possession…", coreano "소지 한계량 초과로 구입이 불가능합니다"). Adotado o 3568; se na conferência do responsável o texto não for o esperado, o fallback é o 57 (uma constante, §4.5) |
| C2 | Imagens existentes em `texture/유저인터페이스/`: `btn_buy`, `btn_sell`, `btn_ok`, `btn_cancel`, cada uma com `_a` e `_b` (normal, hover, pressionado); `basic_interface/buy.bmp` e `buy_a.bmp`; `basic_interface/btn_comparison_resize` (alça de tamanho, já usada pelo inventário); molduras de janela já na `UiSkin` (0018). Nenhuma imagem de fundo é identificável como a janela da loja (mesmo caso da conversa, 0028 S-5) |
| C3 | O cliente original tem `MSI_CANT_SELL_OVER_15` (id 304, "You can't sell more than 15 types of Items at one time."). Decisão do responsável: **sem limite de tipos** (spec FR-3); a 304 não é usada |

**Suposições:**

- **[S-1]** Só `0x0B77` é tratado: o `0x00C6` (layout antigo) não é enviado em 20220406. Loja de cash, troca (barter) e mercado usam outros pacotes e estão fora de escopo (spec §3).
- **[S-2]** A identificação do item da loja é o `itemId` do pacote (id de vista ou do item); o `ItemDatabase` da 0021 é indexado pelo mesmo número que o inventário usa.
- **[S-3]** Tipo no fio (0026 H9): arma = 5, armadura/ovo/acessório de pet = 4. Esses dois tipos são **não empilháveis** (o servidor reduz a quantidade a 1); todos os outros são empilháveis.
- **[S-4]** `MAX_AMOUNT` = 30000 por linha de compra (limite do servidor, `pc_checkadditem`); acima disso o servidor responde 9.

## 2. Architecture

Satisfies FR-1 a FR-12.

```mermaid
flowchart LR
    S[Servidor] -- 0x00C4, 0x0B77, 0x00C7, 0x00CA, 0x00CB --> M[OwnNpcShop<br/>Uninarok.World]
    M -- 0x00C5, 0x00C8, 0x00C9 --> S
    M -- SetLock Shop --> C[OwnCharacter]
    M --> K[ShopCart]
    Inv[OwnInventory 0026] --> M
    St[OwnStatus: Zeny] --> M
    M -- sucesso ou falha: linha de chat --> Chat[OwnChat 0022]
    M -- Changed --> B[ShopBinder]
    B --> V1[ShopChoiceView]
    B --> V2[ShopListWindow x2<br/>ShopDealWindow x2]
    V2 -- mover, descrição --> B
    B -- Alt+direito, duplo clique, arrasto --> M
    B -- quantidade --> D[UiDialogs.Amount]
    B -- descrição --> IB[InventoryBinder 0026]
    W[WorldSession] -- Close: mapa, morte --> M
```

- O modelo (`OwnNpcShop`) guarda o estado, as ofertas e o carrinho, envia os pedidos e trava o personagem. É regra pura, testável sem cena. As vistas só desenham e repassam gestos (D1).
- A loja aberta direto pelo servidor (FR-1, H4) é o mesmo caminho sem a etapa de escolha: a lista abre as janelas.
- Compra e venda terminam com um resultado do servidor, de sucesso ou falha (H7): as janelas fecham nos dois casos (FR-8). Cancelar, X e `Esc` fecham a loja; com a lista aberta, enviam antes uma lista vazia (`0x00C8` ou `0x00C9`) para o servidor soltar o personagem (H8, D13, FR-9), e o resultado dessa resposta é descartado sem mensagem (§4.2); na escolha não enviam nada.

```mermaid
stateDiagram-v2
    [*] --> Closed
    Closed --> Choosing: 0x00C4
    Closed --> Buying: 0x0B77
    Closed --> Selling: 0x00C7
    Choosing --> Buying: Comprar (0x00C5, tipo 0) e 0x0B77
    Choosing --> Selling: Vender (0x00C5, tipo 1) e 0x00C7
    Choosing --> Closed: Cancelar, X, Esc (nada enviado)
    Buying --> Closed: Cancelar, X, Esc (envia 0x00C8 vazio)
    Selling --> Closed: Cancelar, X, Esc (envia 0x00C9 vazio)
    Buying --> Waiting: Confirmar (0x00C8)
    Selling --> Waiting: Confirmar (0x00C9)
    Waiting --> Closed: 0x00CA, 0x00CB
    Choosing --> Closed: mapa, morte
    Buying --> Closed: mapa, morte
    Selling --> Closed: mapa, morte
    Waiting --> Closed: mapa, morte
```

`Waiting` (aguardando o resultado) mantém a trava e ignora novos gestos; o `0x00CA`/`0x00CB` sempre chega (o servidor responde até quando a loja já não existe, H7). Um `0x0B77` ou `0x00C7` com a loja já aberta substitui as ofertas e esvazia o carrinho.

```mermaid
sequenceDiagram
    participant J as Jogador
    participant C as Cliente
    participant S as Servidor
    J->>C: clica no vendedor
    C->>S: 0x0090
    S->>C: 0x00C4
    C->>J: Comprar, Vender, Cancelar
    J->>C: Comprar
    C->>S: 0x00C5 (tipo 0)
    S->>C: 0x0B77 (lista com preço e preço final)
    J->>C: arrasta 10 poções (caixa de quantidade)
    J->>C: Confirmar
    C->>S: 0x00C8 (lista toda)
    S->>C: 0x0B41, 0x00B1 (itens e zeny)
    S->>C: 0x00CA (resultado)
    C->>J: fecha a loja; mensagem de sucesso ou de falha no chat
```

## 3. Assemblies and file layout

Nenhum assembly novo; o asmdef de `Uninarok.World.UI` já referencia `Uninarok.ClientData` e `Uninarok.UI`.

| Arquivo | Ação | Assembly |
|---|---|---|
| `Scripts/Networking/Runtime/Packets/In/Map/{NPC_BUY_LIST,NPC_SELL_LIST,NPC_BUY_RESULT,NPC_SELL_RESULT}.cs`, `Out/Map/{NPC_SHOP_CHOICE,NPC_BUY_REQUEST,NPC_SELL_REQUEST}.cs` | novos | `Uninarok.Networking` |
| `Scripts/Networking/Runtime/Packets/PacketIds.cs` | 7 constantes, na posição ordenada | idem |
| `docs/specs/0001-networking-core/Packets/{In,Out}/MapServer/*.md` (7), `INDEX.md` | docs, no mesmo commit | |
| `Scripts/World/Shop/OwnNpcShop.cs`, `ShopCart.cs`, `ShopOffers.cs`, `ShopFormat.cs`, `ShopResultMessage.cs`, `IShopPrefs.cs`, `ShopWindowModel.cs` | novos | `Uninarok.World` |
| `Scripts/World/Npc/ActionLock.cs` | `Shop = 4` | idem |
| `Scripts/World/WorldSession.cs` | `Shop` (criar, registrar, `Close` em `EndMap` e na morte, `Reset` ao sair do servidor de mapa) | idem |
| `Scripts/World/Chat/ChatMessageIds.cs` | constantes 54, 56, 57, 221 e 3568 (a 55 já existe) | idem |
| `Scripts/World/Npc/OwnNpcDialog.cs` | só o comentário de `OnShop` (a loja agora existe; o `Close()` continua) | idem |
| `Scripts/UI/UiDialogs.cs` | `Amount` ganha o valor inicial opcional | `Uninarok.UI` |
| `Scripts/World/UI/Shop/ShopBinder.cs`, `ShopChoiceView.cs`, `ShopListView.cs`, `ShopRowView.cs`, `ShopSkin.cs`, `PlayerPrefsShopPrefs.cs`, `ShopDragPayload.cs` | novos | `Uninarok.World.UI` |
| `UI/Shop/Shop.uss`, `ShopChoice.uxml`, `ShopListWindow.uxml`, `ShopDealWindow.uxml`, `ShopRow.uxml` | novos | |
| `Editor/RoImport/Editor/Ui/RoShopSkinImporter.cs` | novo (menu `Uninarok/RO Import/Shop skin`) | `Uninarok.RoImport.Editor` |
| `Data/UI/ShopSkin.asset` | gerado | |
| `Scenes/Bootstrap.unity` | `ShopBinder` ligado (só na tarefa de ligação) | |
| `docs/editor-tools.md` | o menu novo | |

Sem comando, tecla ou ferramenta de dev nesta spec: `docs/devtools-commands.md` não muda e não há código sob `UNITY_EDITOR || DEVELOPMENT_BUILD`.

## 4. Component contracts

### 4.1 Pacotes

Satisfies FR-1, FR-2, FR-3, FR-6, FR-8. Um struct e um doc por pacote (nome do Hercules no doc); `Frequência: cold`: alocam o array de itens.

| ID | Struct | Tam. | Campos após o cabeçalho |
|---|---|---:|---|
| `0x00C4` | `NPC_SHOP_SELECT` (existe) | 6 | `u32 npc` |
| `0x00C5` (saída) | `NPC_SHOP_CHOICE` (`CZ_ACK_SELECT_DEALTYPE`) | 7 | `u32 npc`, `u8 type` (`Buy = 0`, `Sell = 1`) |
| `0x0B77` | `NPC_BUY_LIST` (`ZC_PC_PURCHASE_ITEMLIST`) | var | `Item[]` de 19 bytes: `u32 ItemId`, `u32 Price`, `u32 DiscountPrice`, `u8 ItemType`, `u16 ViewSprite`, `u32 Location` |
| `0x00C7` | `NPC_SELL_LIST` (`ZC_PC_SELL_ITEMLIST`) | var | `Item[]` de 10 bytes: `u16 Index`, `u32 Price`, `u32 OverchargePrice` |
| `0x00C8` (saída) | `NPC_BUY_REQUEST` (`CZ_PC_PURCHASE_ITEMLIST`) | var | `Entry[]` de 6 bytes: `u16 Amount`, `u32 ItemId` |
| `0x00C9` (saída) | `NPC_SELL_REQUEST` (`CZ_PC_SELL_ITEMLIST`) | var | `Entry[]` de 4 bytes: `u16 Index`, `u16 Amount` |
| `0x00CA` | `NPC_BUY_RESULT` (`ZC_PC_PURCHASE_RESULT`) | 3 | `u8 Result` |
| `0x00CB` | `NPC_SELL_RESULT` (`ZC_PC_SELL_RESULT`) | 3 | `u8 Result` |

- Os de lista seguem o molde de `INVENTORY_LIST_NORMAL` (struct aninhado `Item`, `ItemSize` constante, `PacketFormatException` com resto que não fecha o tamanho do item). Os de pedido seguem `NPC_TEXT_ANSWER` (`WireSize` variável, `Serialize`). O pacote de pedido recebe o array já montado (o `OwnNpcShop` o aloca no envio; é raro).
- Os IDs `0x00C5`, `0x00C7` a `0x00CB` e `0x0B77` já estão na tabela gerada `HerculesPacketTable.g.cs`; conferir os tamanhos lá (var, var, 3, 3, 7) na tarefa de pacotes, sem editar o arquivo gerado.
- `0x0B77` só vale em 20220406 e acima (S-1).
- **Lista vazia (emenda FR-9):** `NPC_BUY_REQUEST` e `NPC_SELL_REQUEST` já codificam `Entries.Length == 0` como só o cabeçalho de 4 bytes (`WireSize = 4`, mínimo do formato variável; bytes `C8 00 04 00` e `C9 00 04 00`); **nenhuma mudança de struct**. Os docs `NPC_BUY_REQUEST.md` e `NPC_SELL_REQUEST.md` já dizem "lista vazia é só o cabeçalho" e ganham, no mesmo commit do código, o uso dela (cancelamento, H8) em "Uso no Hercules"/"Descrição" e a conferência da leitura de `npc_buylist`/`npc_selllist` com lista vazia. Para não alocar a cada cancelamento, o `OwnNpcShop` guarda um array vazio estático por tipo.

### 4.2 `OwnNpcShop`

Satisfies FR-1, FR-3, FR-4, FR-5, FR-6, FR-7, FR-8, FR-9, FR-10. Exposto como `WorldSession.Shop`; tem os próprios tratadores (`NPC_SHOP_SELECT` é assinado também aqui; o `OwnNpcDialog` continua fechando a conversa, e o dispatcher aceita os dois tratadores).

```csharp
// Uninarok.World
public enum ShopStage : byte { Closed, Choosing, Buying, Selling, Waiting }

public readonly struct ShopOffer      // linha da loja (compra)
{
    public readonly uint ItemId, Price, FinalPrice;
    public readonly byte Type;                       // tipo no fio
    public bool Stackable { get; }                   // Type != 4 && Type != 5 (S-3)
    public bool Discounted { get; }                  // FinalPrice != Price
}
public readonly struct ShopSellOffer  // linha de venda; nome, quantidade e ícone vêm do inventário
{
    public readonly ushort Index;
    public readonly uint Price, FinalPrice;
}
public enum ShopMoveKind : byte { None, Direct, Ask }
public readonly struct ShopMove { public readonly ShopMoveKind Kind; public readonly int Max, Initial; }

public sealed class OwnNpcShop
{
    internal OwnNpcShop(WorldSession session, INetworkClient client, NetworkFlow flow);

    public ShopStage Stage { get; }
    public bool IsOpen { get; }                              // Stage != Closed
    public bool Selling { get; }                             // Stage == Selling, ou Waiting vindo de venda
    public IReadOnlyList<ShopOffer> Offers { get; }          // compra
    public IReadOnlyList<ShopSellOffer> SellOffers { get; }  // venda, na ordem do servidor, sem vestidos nem favoritos (D14)
    public bool IsSellable(in ShopSellOffer offer);          // item existe no inventário, WornAt == 0 e !Favorite
    public ShopCart Cart { get; }
    public int Version { get; }                              // sobe a cada mudança de estado, de ofertas ou do carrinho
    public event Action Changed;

    public bool ChooseBuy();                 // 0x00C5 tipo 0; só em Choosing
    public bool ChooseSell();                // 0x00C5 tipo 1
    public void Cancel();                    // Buying/Selling: envia lista vazia (D13) e fecha; Choosing: só fecha. Ignorado em Waiting
    public bool Confirm();                   // 0x00C8 ou 0x00C9; só com carrinho não vazio; vai a Waiting

    public ShopMove PlanAdd(int source, bool wholeStack);   // da lista de origem para o carrinho
    public bool Add(int source, int amount);
    public ShopMove PlanRemove(int line, bool wholeStack);  // do carrinho de volta à lista
    public bool Remove(int line, int amount);

    internal void Register(Subscriptions subscriptions);
    internal void Close();                   // fim da loja (mapa, morte, saída); não envia; solta a trava; zera os descartes pendentes
    internal void Reset();                   // = Close
}
```

**Cancelamento (FR-9, H8, D13).** Estado novo: `int _discardBuy, _discardSell` (resultados `0x00CA`/`0x00CB` ainda por vir que respondem a um cancelamento).

```mermaid
sequenceDiagram
    participant J as Jogador
    participant C as OwnNpcShop
    participant S as Servidor
    J->>C: Cancelar, X ou Esc (Buying)
    C->>S: 0x00C8 vazio (4 bytes)
    Note over C: _discardBuy++ ; fecha e solta a trava
    S->>C: 0x00CA (0 ou falha)
    Note over C: _discardBuy-- ; sem Close, sem mensagem
```

- `Cancel()`: `Closed`/`Waiting` → nada. `Choosing` → só fecha (no rAthena o `npc_shopid` ainda não existe: ele nasce com a lista). `Buying`/`Selling` → se `InGame` e o `Send` do pedido vazio deu verdadeiro, incrementa `_discardBuy`/`_discardSell`; **sempre** fecha (fora de jogo ou com `Send` falso o personagem não fica preso na tela; só não há descarte).
- **Distinção do resultado (ordem de chegada):** o servidor processa e responde na ordem dos pedidos, e cada pedido gera exatamente um resultado. Em `OnBuyResult`/`OnSellResult`: se o contador do tipo é `> 0`, decrementa e **retorna sem `Close`, sem mensagem** (não fecha uma loja reaberta no meio). Senão, segue o fluxo normal de `Result`. Isto é a exceção da regra "o resultado que chega com a loja fechada ainda escreve" (§5). Contador por tipo basta: o cancelamento de compra só é respondido por `0x00CA`, o de venda só por `0x00CB`, e um resultado real do mesmo tipo só pode vir depois do descarte (o jogador só reabre e confirma depois do cancelamento, e o servidor responde em ordem). Fila de "ids esperados" não acrescenta nada.
- **Limite:** `Close()` (mapa, morte, saída) zera os dois contadores, porque o servidor pode nunca responder (Hercules não responde à compra de personagem morto, `clif.cpp` 12889) e a resposta de um mapa deixado não vale no seguinte. O `Close()` interno de `Cancel` e de `Result` **não** zera (separar `CloseShop()` privado do `Close()` interno).

**Regras:**

- **Abrir:** `0x00C4` → `Choosing` (guarda o `NpcId`, liga `ActionLock.Shop`). `0x0B77` → `Buying`; `0x00C7` → `Selling` (de `Closed`, de `Choosing` ou de outra lista: substitui as ofertas e esvazia o carrinho). Lista com zero itens abre vazia (o jogador cancela). O `0x00C5` só sai em jogo (`_flow.State == InGame`), como os pedidos do 0026; `Send` falso: a escolha continua na tela.
- **Trava (FR-10):** a primeira transição para aberta liga `ActionLock.Shop`; `Close()` desliga. A trava cobre andar, atacar, pegar e skill pelos pontos já existentes do 0028 §4.3 (nada novo em `OwnCharacter`, `OwnCombat`, `OwnSkillUse`). Clicar em NPC também fica barrado (`OwnNpcDialog.Talk` exige `!Locked`).
- **Compra, regras do carrinho (FR-4, FR-7):** `PlanAdd` calcula `room = ShopCart.Room(...)`; `room <= 0` → `None` (nada acontece: sem zeny para uma unidade ou já no máximo de 30000). Empilhável → `Ask` (`Max = room`, `Initial = 1`); não empilhável → `Direct` de 1. Digitar acima do `Max` é preso a ele pela caixa (30001 vira 30000 numa linha vazia).
- **Lista de venda (FR-3, D14):** ao receber o `0x00C7`, o modelo descarta as entradas cujo índice não está no inventário, cujo item tem `WornAt != 0` ou `Favorite` (o servidor já tira os favoritos; o filtro de favorito é só reforço). Sem limite de tipos por venda. Se um item for vestido com a loja aberta, `IsSellable` passa a falso: a vista esconde a linha e `PlanAdd` devolve `None`; o que já estava no carrinho segue para o servidor (D8).
- **Compra, pergunta (FR-4):** empilhável sempre `Ask`, nunca `Direct` (mesmo com room 1: a caixa abre). Equipamento (tipo 4 e 5) `Direct` de 1, sem caixa.
- **Venda (FR-4, FR-5):** a disponível é `Inventory.Amount - já no carrinho` (relida a cada chamada). `<= 0` → `None`. Não empilhável ou disponível 1 → `Direct` de 1. Senão, com `wholeStack` → `Direct` de toda a disponível; sem ele → `Ask` (`Max = Initial =` disponível). O binder passa `wholeStack = opção lembrada || Alt+botão direito` (D6).
- **Devolver (D7):** `PlanRemove` segue a mesma regra sobre a linha do carrinho: 1 unidade ou não empilhável → `Direct` de 1 (equipamento sai de 1 em 1); senão `wholeStack` na venda → `Direct` de tudo; senão `Ask` (`Max = Initial =` quantidade da linha).
- **Confirmar (FR-8):** `Confirm` só em `Buying`/`Selling` com `Cart.Count > 0`, em jogo. Compra: uma entrada por linha empilhável e **N entradas de quantidade 1** por linha não empilhável de quantidade N (H5). Venda: uma entrada por índice (H6). Envia e vai a `Waiting`; o carrinho não é revalidado contra o inventário (o servidor valida e responde; D8).
- **Resultado:** `0x00CA`/`0x00CB` (em qualquer estágio, inclusive `Closed`), **exceto o que responde a um cancelamento (ver "Cancelamento")**: `Close()`. Resultado 0 acrescenta a msg 54 ao chat (`ChatKind.Notice`); resultado ≠ 0 acrescenta a linha de erro (`ChatKind.Error`) da tabela do §4.5 (FR-8). O inventário e o zeny mudam pelos pacotes que o servidor manda (H7); o modelo não os altera.
- **Fechar:** `Close()` (fim de mapa, morte, saída do servidor de mapa, resultado, cancelar) limpa ofertas e carrinho, desliga a trava e dispara `Changed` se estava aberta.
- `WorldSession`: criar `Shop`; `Shop.Register(_subscriptions)` no `Subscribe()` depois do `NpcDialog`; `Shop.Close()` em `EndMap()` depois da guarda de modelo nulo, junto de `NpcDialog.Close()` (troca de mapa, FR-9); `Shop.Close()` em `OnVanish` quando o próprio personagem morre (FR-9); `Shop.Reset()` no ramo que sai do servidor de mapa, junto de `NpcDialog.Reset()`. A conversa fechada pela troca de mapa e a loja seguem o mesmo critério.

### 4.3 `ShopCart`

Satisfies FR-4, FR-6, FR-7.

```csharp
// Uninarok.World
public readonly struct ShopLine
{
    public readonly uint Key;           // compra: itemId; venda: índice do inventário
    public readonly uint ItemId;
    public readonly uint ListPrice, FinalPrice;   // por unidade
    public readonly byte Type;
    public readonly int Amount;
    public bool Stackable { get; }
}

public sealed class ShopCart
{
    public const int MaxAmount = 30000;                  // S-4
    public ShopCart(bool selling);
    public int Count { get; }
    public ShopLine this[int line] { get; }
    public long Total { get; }                           // soma de FinalPrice * Amount (long)
    public int Version { get; }
    public int AmountOf(uint key);
    public int Room(in ShopLine unit, int limit, long zeny);   // quanto ainda cabe
    public bool TryAdd(in ShopLine unit, int amount, int limit, long zeny);
    public bool Remove(int line, int amount);            // zerou, a linha sai
    public void Clear();
}
```

- `Room`: `limit - AmountOf(key)`; na compra, também `(zeny - Total) / FinalPrice` (preço final zero não limita); nunca negativo. `limit` é `MaxAmount` na compra e a quantidade do inventário na venda. Venda não olha o zeny.
- `TryAdd` soma `min(amount, Room)` (cria a linha ou acrescenta) e devolve `amount > 0`. É daqui que vem "com 100z não passa de 100z" (FR-7); o total sempre usa o preço final (FR-6).
- Não empilhável acumula na mesma linha (quantidade N); o envio a expande (§4.2).
- Sem alocação depois de crescer a lista interna (`List<ShopLine>` reaproveitada).

### 4.4 Formato, preferências e modelo da janela

Satisfies FR-5, FR-6, FR-7, FR-12.

```csharp
// Uninarok.World
public static class ShopFormat
{
    public static string Zeny(long value);                     // BasicInfoFormat.Thousands(value) + "z"
    public static string Price(uint list, uint final);         // "50z" ou "50z → 46z" quando diferem (FR-6)
}
public interface IShopPrefs { int GetRows(string windowId); void SetRows(string windowId, int rows); bool SellWholeStack { get; set; } }
public sealed class ShopWindowModel
{
    public const int MinRows = 2, MaxRows = 9, DefaultRows = 5;
    public ShopWindowModel(IShopPrefs prefs);
    public int RowsOf(string windowId);  public void Resize(string windowId, int rows);   // por janela, preso em 2..9, grava
    public bool SellWholeStack { get; } public void ToggleSellWholeStack();  // grava
}
```

- `Price` reaproveita `BasicInfoFormat.Thousands` (separador `.`, sem depender da cultura). O `→` é U+2192; se a fonte do painel não o tiver, o rótulo usa `->` (conferir na tarefa da vista; é só a constante de `ShopFormat`).
- `PlayerPrefsShopPrefs` (`Uninarok.World.UI`): chaves `Uninarok.Shop.Rows.<id da janela>` (uma por janela, as quatro, padrão 5) e `Uninarok.Shop.SellWholeStack` (opção `Não pergunte a quantidade`, FR-5; padrão desligada; lembrada neste computador). Valor lembrado fora da faixa: padrão, um `LogWarning`. **A altura é por janela** (`shop.buy.list`, `shop.buy.deal`, `shop.sell.list`, `shop.sell.deal`; D9). As posições das janelas são as da base (ids abaixo), lembradas por `IWindowPositionStore`.

### 4.5 Mensagens de resultado no chat

Satisfies FR-8. O `OwnNpcShop` acrescenta `_session.Chat.AddSystemLine(kind, _session.Chat.TableText(id))`, o mesmo caminho de `OwnFriends`/`OwnParty`. Nenhuma tabela nova de texto. Função pura `ShopResultMessage.Id(bool selling, byte result)` em `Uninarok.World` (testável).

| Resultado | Id (C1) | Texto original | Kind |
|---|---:|---|---|
| compra 0 / venda 0 | 54 | sucesso | `Notice` |
| compra 1 | 55 (`NotEnoughZeny`) | falta de zeny | `Error` |
| compra 2 | 56 | peso acima do limite | `Error` |
| compra 3 | 221 | itens demais (sem espaço) | `Error` |
| compra 9 | 3568 (a conferir, C1; fallback 57) | acima do limite de quantidade | `Error` |
| compra, outro valor ≠ 0 | 57 | falha na negociação | `Error` |
| venda 1 e outro valor ≠ 0 | 57 | falha na negociação | `Error` |

As constantes 54, 56, 57, 221 e 3568 entram em `ChatMessageIds` (arquivo da 0022: só acrescentar). Sem a tabela carregada, `TableText` devolve `[msg N]`, como no resto do chat.

### 4.6 Vistas e UXML

Satisfies FR-1, FR-2, FR-3, FR-4, FR-5, FR-6, FR-7, FR-11, FR-12. Moldura de cada tela em UXML + USS (CLAUDE.md); em código só as linhas das listas (itens dinâmicos, clonadas de `ShopRow.uxml`) e a moldura `UiWindow` (componente comum, 0018 §2).

- **Escolha** (`ShopChoiceView`): bloco na `HudLayer` com `UiDragMover` (id `Shop.Choice`, não é `UiWindow`), classe `ui-blocks-world`: caixa branca de 280 px com título azul (peças `titlebar_*` do `ShopSkin`, sem texto), a mensagem `Selecione o tipo de negociação.` e um rodapé cinza com `Comprar`, `Vender`, `Cancelar` à direita. `focusable = false` nos botões, como na 0028 §4.5.
- **Botões** (T4.6): desenhados no `Shop.uss` (cinza em relevo, texto em português). As imagens `btn_buy`, `btn_sell`, `btn_ok` e `btn_cancel` do cliente trazem o texto desenhado ("comp", "OK"), não servem; saíram do `ShopSkin` e do importador.
- **Quatro janelas** `UiWindow`, criadas na primeira vez do modo e reaproveitadas: `shop.buy.list`, `shop.buy.deal`, `shop.sell.list`, `shop.sell.deal`; `ShowMinimize` falso; arrastáveis; posição lembrada. Títulos do cliente original: `Comprar Itens`, `Comprando Itens`, `Itens para venda`, `Vendendo Itens`. Título azul: `UiTitleStyle` com as peças `titlebar_*` (as do grupo, 0031 §4.12); a classe `shop-frame` esconde só o X. **Fundo listrado (T4.7, T4.9):** o conteúdo da loja (total, botões, caixa, alça) vai dentro do `UiWindow.Footer` (o `ShopListView` move o rodapé do UXML para lá); corpo e rodapé têm o mesmo listrado (`ShopStripes`, textura 4 x 4 de duas linhas 242 e duas 255), o corpo com 19 px sobrando à esquerda e 2 px à direita, e a lista branca fica por cima: só ela rola. **Moldura (T4.9):** como no cliente original, uma só linha cinza (198) em volta: a borda lateral do corpo continua na do rodapé; o rodapé tem 29 px, separador em cima, base e cantos de baixo chanfrados (`border-radius` de 3 px), tudo no `Shop.uss`. As peças `skill_botbar_*` da `UiSkin` (moldura dupla) ficam escondidas só nas janelas da loja (`.shop-frame`); as outras janelas não mudam.
- **Barra de rolagem** (T4.6): as peças `scroll0*` (as da 0019 §4.9) no `ShopSkin`, postas no `Scroller` por `ShopScrollSkin`; `vertical-scroller-visibility = Auto`: sem o que rolar, trilho, setas e polegar somem (T4.8, reverte o AlwaysVisible do T4.7). As peças têm cantos transparentes e o fundo do original é branco: o `Shop.uss` não põe cor azul atrás das setas, do trilho nem do polegar (nem nos estados hover/active/focus do tema), era isso que vazava como borda azul; as cores de reserva só valem com a classe `shop-scroller--plain` (sem as imagens). O trilho tem margem de 13 px em cima e embaixo (entre as setas).
- **Janela de lista** (`ShopListWindow.uxml`, `ShopListView`): `ScrollView` branca com as linhas e rodapé cinza com a alça de tamanho (`UiResizer`, FR-12) colada no canto inferior direito (`#resize` absoluto, `right`/`bottom` 3 px; imagem `btn_resize`, cinza, a mesma do cliente; a azul `btn_comparison_resize` era a errada). Na venda, o rodapé tem a caixa (`Toggle`, nome `sell-all`) com o texto `Não pergunte a quantidade` (FR-5), ligada a `ShopWindowModel.SellWholeStack` (classe `shop--buy` a esconde na compra). Linha de 32 px: fundo de slot (`UiSkin.Slot`, `itemwin_mid`, o mesmo do inventário e do equipamento, posto por `ShopListView` no elemento `slot` de `ShopRow.uxml`), ícone de 24 px a 4 px das bordas com a quantidade pequena no canto inferior esquerdo (venda), nome e o preço à direita (`ShopFormat.Price`, `1,000 Z`).
- **Janela do carrinho** (`ShopDealWindow.uxml`): mesmas linhas, com o subtotal à direita no lugar do preço; com alça e altura própria (padrão 5 linhas, D9). Com menos itens que linhas, `ShopListView` mostra **slots vazios** (linhas do pool só com o fundo do slot, `Active = false`: sem gestos, tooltip nem contagem) até `RowsOf(id)` linhas; refeitos quando a altura muda, no mesmo `Refresh` por versões (sem alocar parado). Rodapé cinza: `Total : N Zeny` à esquerda, com o zeny do jogador em letra pequena e cinza embaixo (FR-7; o cliente original não o mostra), e à direita `Comprar` ou `Vender` (chama `Confirm`) e `Cancelar` (`Cancel`).
- **Altura** (FR-12): `UiResizer(cell = (1, linha), min = (1, 2), max = (1, 9))` nas quatro janelas; só o eixo y varia e só a janela arrastada muda (`ShopWindowModel.Resize(id, linhas)`, D9). A altura da `ScrollView` é `RowsOf(id) * alturaDaLinha`; a barra de rolagem entra quando há mais itens. Altura da linha: a do ícone mais folga (a medir no UI Builder).
- **Gestos** (FR-4, FR-5, FR-11):

| Gesto | Efeito |
|---|---|
| duplo clique (`clickCount == 2`) numa linha | mover para a outra lista (`PlanAdd`/`PlanRemove` com `wholeStack` da opção) |
| arrastar a linha para a janela da outra lista | o mesmo; cada janela é um `IUiDropTarget` que só aceita o `ShopDragPayload` da outra |
| `Alt` + botão direito (venda, só na lista do jogador) | mover a pilha inteira daquele item (`wholeStack = true`), com a opção ligada ou não; sem `Alt`, o botão direito segue abrindo a descrição |
| botão direito | descrição, `InventoryBinder.ShowDescription(itemId)` (compra) ou `ShowDescriptionOf(index)` (venda), como o inventário (FR-11) |
| ponteiro parado | tooltip pelo `HotbarTooltip`: `ItemDatabase.FullName`; empilhável com quantidade: `"{nome}: {quantidade}"` |

- `ShopDragPayload { Side Origin; int Index }` (um por linha, reaproveitado), `UiRoot.Drag.MakeDraggable(linha, begin, droppedOutside: null)`: soltar fora da interface não faz nada. Linha vazia devolve payload nulo.
- Efeito do `PlanXxx` no binder: `None` → nada; `Direct` → `Add`/`Remove` com `Initial`; `Ask` → `Root.Dialogs.Amount(Max, ok, null, Initial, nome completo do item, showCancel: false)` (§4.7), e no OK relê a oferta (mesmo item) antes de `Add`/`Remove` (a quantidade pode ter mudado com a caixa aberta, como o `Drop` do 0026).
- Refresh: só quando `Shop.Version`, `Inventory.Version`, `Status.Version` (zeny) ou `ItemIconCache.Version` mudam; parado, só compara inteiros e não aloca. As linhas são um pool reaproveitado (D4).
- Peça de skin ausente: nula, um `LogWarning`, estilo simples de `Shop.uss`.

### 4.7 `UiDialogs.Amount` com valor inicial

Satisfies FR-4. Acréscimo compatível em arquivo da 0023 (ONDA-1 §9, só acrescentar):

```csharp
public void Amount(int max, Action<int> ok, Action cancel, int? initial = null, string label = null, bool showCancel = true);   // initial null: max (como hoje)
```

O campo nasce com `initial` preso em `1..max`; o resto (só dígitos, `Esc`, vazio e 0 não confirmam) não muda. A compra pede `Initial = 1`; venda e devolução, a quantidade toda. **Caixa da loja (T4.7):** `label` (o `ItemDatabase.FullName` do item) troca o título `Quantidade`, liga a classe `ui-dialog__box--compact` (moldura clara arredondada, campo estreito com o valor selecionado, OK à direita) e `showCancel = false` deixa só o OK; `Enter` confirma e `Esc` cancela como sempre. Sem `label`, nada muda (inventário).

### 4.8 `ShopBinder`

Satisfies FR-1, FR-8, FR-9, FR-10, FR-12.

```csharp
// Uninarok.World.UI
[DefaultExecutionOrder(973)]
[DisallowMultipleComponent]
public sealed class ShopBinder : MonoBehaviour
{
    public WorldBootstrap World; public UiWorldBinder Ui; public UiRoot Root;
    public InventoryBinder Inventory;          // descrição dos itens (FR-11)
    public ShopSkin Skin; public StyleSheet Style;
    public VisualTreeAsset ChoiceTree, ListTree, DealTree, RowTree;
}
```

- Como o `InventoryBinder`: vistas e janelas nascem na primeira vez (`Root.Windows`, `Root.Skin`, `Positions` só valem depois do `Awake` do `UiRoot`); `Listen(session)` assina `Shop.Changed`; carrega o próprio `ItemDatabase`/`ItemIconCache` e os libera no `OnDestroy`. No `LateUpdate`, atualiza as listas abertas (§4.6).
- `Changed`: abre ou fecha conforme `Stage` (`Choosing` mostra a escolha; `Buying`/`Selling`/`Waiting` mostram o par de janelas do modo; `Closed` fecha tudo, escolha e janelas). Nada de `Ask` ou de envio aqui: os botões chamam o modelo.
- `UiWindowManager.Closed` (X, `Esc`, `CloseAll`) de uma janela da loja → `Shop.Cancel()` (que fecha as outras pelo `Changed`); guarda contra reentrada. A saída do mundo fecha tudo pelo `CloseAll` já existente.
- `Esc`: as janelas aproveitam o `CloseFront` (prioridade 10 da pilha); a escolha, que não é janela, registra a prioridade 9 em `Ui.Escape` e consome só com `Stage == Choosing` (`Cancel`). Não há `Enter` nem `Espaço` na loja (nada na spec).
- Posições padrão em fração da tela (a lembrada vale mais): escolha ao centro; lista da loja e lista do carrinho lado a lado no terço esquerdo e central.

### 4.9 Imagens do cliente

Satisfies FR-1, FR-2, FR-3.

- `ShopSkin : ScriptableObject` (só botões e a alça), gerado por `RoShopSkinImporter` no molde do `RoNpcSkinImporter` (menu `Uninarok/RO Import/Shop skin`; peça ausente fica nula, um aviso por peça):

| Peça | Origem (`texture/유저인터페이스/`, `.bmp`) | Estados |
|---|---|---|
| Comprar | `btn_buy` | `_a` hover, `_b` pressionado |
| Vender | `btn_sell` | idem |
| OK | `btn_ok` | idem |
| Cancelar | `btn_cancel` | idem |
| Alça de tamanho | `basic_interface/btn_comparison_resize` | única |

- Os nomes vêm da listagem dos dados (C2) e são **a conferir contra o cliente original** na tarefa do importador (o responsável confere o visual). Moldura e rodapé das janelas: `Shop.uss` (moldura simples, §4.6, T4.9; as peças do rodapé da `UiSkin` não são usadas na loja); título: `titlebar_*` do `ShopSkin`. Fundo das linhas e do bloco de escolha: `Shop.uss` (D5).

## 5. Threading and lifecycle

Satisfies FR-9, FR-10 e o critério de alocação da spec §5.

- Tudo na thread principal (o dispatcher da sessão e o UI Toolkit).
- `OwnNpcShop` vive com a `WorldSession` (como o `OwnNpcDialog`); `Reset` só ao sair do servidor de mapa. O carrinho vive com a loja aberta e some no `Close`. Vista, modelo da janela e caches vivem com o `ShopBinder`; `OnDestroy` solta os handles de `ItemDatabase` e `ItemIconCache`.
- Pacotes de lista e de pedido são frios (alocam arrays na decodificação e no envio). Loja aberta e parada: comparação de versões e de inteiros, 0 B por frame; textos de preço e de total só são refeitos quando o valor muda.
- Troca de mapa e morte fecham a loja sem enviar nada (o servidor de mapa deixado ou o personagem morto já não prendem; H8); o resultado de uma compra em curso (`Waiting`) que chegue depois do fechamento ainda mostra a falha no chat (§4.2). A exceção é o resultado de um cancelamento, descartado em silêncio (§4.2, D13). O envio da lista vazia é frio e raro (um array estático, sem alocar).

## 6. Test plan

Todos rodam sem servidor e sem dados do cliente, salvo onde indicado (cliente falso, bytes sintéticos, prefs em memória). Rodar só os testes da tarefa. **Test-first:** pacotes, `ShopCartTests`, `OwnNpcShopTests`, `ShopFormatTests`, `ShopWindowModelTests`, `ShopResultMessageTests` (tabela do §4.5, EditMode, FR-8).

| Teste | Tipo | Cobre |
|---|---|---|
| `PacketDecodeTests.NpcShop` e `OutgoingTests.NpcShop` (Networking): decodificação de `0x0B77` e `0x00C7` (vazia, uma, várias, resto torto), bytes de `0x00C5`, `0x00C8`, `0x00C9` (inclusive **lista vazia: 4 bytes, `WireSize = 4`, para os dois**); `PacketSizeTests` dos sete | EditMode | FR-1, FR-2, FR-3, FR-6, FR-8 |
| `ShopCartTests`: soma por linha e total, preço final, `Room` limitado pelo zeny (100z não passa de 100z), limite 30000, venda limitada pela posse, não empilhável acumula, remover parte e remover tudo, `Clear` | EditMode | FR-4, FR-6, FR-7 |
| `OwnNpcShopTests`: `0x00C4` abre a escolha e liga a trava; `ChooseBuy`/`ChooseSell` enviam o `0x00C5`; `0x0B77` e `0x00C7` abrem direto, sem `0x00C4`; lista nova substitui; `PlanAdd`/`PlanRemove` (empilhável em compra pergunta, equipamento direto, venda com e sem `wholeStack`, disponível 1, `None` sem zeny); `Confirm` monta os bytes (equipamento ×3 vira 3 entradas) e vai a `Waiting`; carrinho vazio não envia; fora de `InGame` não envia; resultado 0 (compra e venda) fecha e escreve a msg 54; resultados 1, 2, 3, 9 e venda 1 fecham e escrevem a linha certa (`ShopResultMessage`, inclusive 3568 e 57); lista de venda `0x00C7` com item vestido, favorito ou índice ausente do inventário fica fora de `SellOffers`; sem limite de tipos (20 linhas); compra de empilhável com room 1 pergunta; resultado com a loja `Closed` ainda escreve; `Cancel` em `Choosing` não envia e solta a trava; **`Cancel` em `Buying` envia `C8 00 04 00` e em `Selling` envia `C9 00 04 00`, e solta a trava (emenda FR-9); `Cancel` sem jogo (`InGame` falso) ou com `Send` falso fecha sem enviar e sem contar descarte; o `0x00CA`/`0x00CB` que responde ao cancelamento (sucesso ou falha) não escreve no chat nem fecha uma loja reaberta; cancelar, reabrir (`0x00C4`, `0x0B77`), receber o resultado do cancelamento e depois confirmar e receber o resultado real: só o real escreve e fecha; comprar depois de cancelar funciona; o descarte de compra não consome o resultado de venda e vice-versa; troca de mapa, morte e `Reset` zeram os descartes (o resultado seguinte escreve);** `Cancel` em `Waiting` é ignorado; troca de mapa, morte e `Reset` fecham sem enviar; com a loja aberta `Talk` e andar recusados | EditMode | FR-1, FR-3, FR-4, FR-5, FR-7 a FR-10 |
| `ActionLockTests` (ampliado): `Shop` trava andar, atacar, pegar e skill, e destrava ao fechar | EditMode | FR-10 |
| `ShopFormatTests`: milhar, `preço → final`, igual não mostra a seta | EditMode | FR-6, FR-7 |
| `ShopWindowModelTests`: altura por janela 2..9, independente entre janelas, fora da faixa volta ao padrão, opção lembrada (persiste entre instâncias com os mesmos prefs) | EditMode | FR-5, FR-12 |
| `UiDialogsTests` (ampliado): `Amount` com `initial` | EditMode | FR-4 |
| `RoShopSkinImporterTests`: imagens sintéticas; peça ausente fica nula | EditMode | FR-2 |
| `RoShopSkinImporterGrfTests`: as cinco peças existem no GRF do responsável | EditMode, **dados do cliente** | FR-1, FR-2 |
| `ShopViewPlayTests`: a escolha mostra os três botões; compra abre duas janelas com ícone, nome e preço; duplo clique e arrasto movem; caixa de quantidade na compra (`Initial = 1`) e total somado; `preço → final`; não passa do zeny; `OK` envia; `Cancelar`, X e `Esc` fecham (com a lista aberta, o pedido vazio sai; sem outro envio); botão direito abre a descrição; alça (lista e carrinho) muda só a altura da própria janela e é lembrada por janela; a barra de rolagem só aparece com o que rolar; carrinho vazio mostra slots vazios até a altura; as linhas trazem o fundo de slot do `UiSkin` | PlayMode | FR-1, FR-2, FR-4, FR-6 a FR-9, FR-11, FR-12 |
| `ShopSellPlayTests`: item vestido e favorito não aparecem; venda de pilha pergunta a quantidade; a caixa `Não pergunte a quantidade` ligada move a pilha sem caixa e a escolha é lembrada; `Alt`+direito move tudo com a opção ligada ou não; equipamento de 1 em 1; digitar 30001 na compra vira 30000 | PlayMode | FR-3, FR-4, FR-5 |
| `ShopAllocationPlayTests`: as quatro janelas abertas e paradas, 0 B por frame | PlayMode | spec §5 |
| Manual, **rAthena local** (emenda FR-9): abrir compra e venda, fechar por Cancelar/X/`Esc`, andar e clicar em NPC logo depois sem aviso de ocupado; reabrir e comprar depois de cancelar. Sem fixtures de captura | critérios §5 | **sim (servidor)** |
| Manual, Hercules local, build de release: vendedor de ferramentas (compra de poções e de uma arma), Mercador com Desconto, venda de parte de uma pilha, falha de peso, falha de zeny, troca de mapa e morte com a loja aberta, `callshop` direto, comparação visual com o cliente original | critérios §5 | **sim (servidor)** |

## 7. Migration and compatibility

Satisfies FR-1 a FR-12.

- **Fases** (cada uma compila e passa sozinha; tarefas pequenas dentro de cada uma):

| Fase | Conteúdo | Depende |
|---|---|---|
| F1 | Pacotes, constantes, docs e `INDEX.md` | nada |
| F2 | `ShopCart`, `ShopFormat`, `ShopWindowModel`, `ActionLock.Shop`, `OwnNpcShop`, linhas no `WorldSession`, `ChatMessageIds` | F1 |
| F3 | `UiDialogs.Amount` com valor inicial; `ShopSkin` e importador | nada |
| F4 | UXML e USS; vistas (escolha, listas, carrinho); gestos e arrasto | F2, F3 |
| F5 | `ShopBinder`, cena `Bootstrap` (com a `main` integrada), alocação | F2 a F4 |
| F6 | Verificação manual e visual com o responsável | F5 |

- **Emenda FR-9 (trabalho já entregue que muda):** `Scripts/World/Shop/OwnNpcShop.cs` (`Cancel`, `OnBuyResult`/`OnSellResult`/`Result`, `Close`, contadores); `Tests/EditMode/World/Shop/OwnNpcShopTests.cs` (`Cancel_WithACart_SendsNothing_EmptiesItAndUnlocks` passa a esperar o pedido vazio; `EmptyList_OpensEmpty` e `OpenShop_RefusesWalkAndTalk`, que cancelam com lista aberta, conferir o envio); comentário de classe do `OwnNpcShop` ("Cancelar não envia nada"); `ShopBinder.cs` não muda (só chama `Shop.Cancel()`); `ShopViewPlayTests` (afirmação "fecham sem enviar"). Pacotes `NPC_BUY_REQUEST.cs`/`NPC_SELL_REQUEST.cs` não mudam. **Docs normativos no mesmo commit do código:** `docs/specs/0001-networking-core/Packets/Out/MapServer/NPC_BUY_REQUEST.md` e `NPC_SELL_REQUEST.md` (uso da lista vazia) e, se o texto de uso do `INDEX.md` os citar, ele também. [RATHENA](../RATHENA.md): registrar a diferença de prisão (H8) junto da linha da loja. Nenhum outro assembly, cena ou asset.
- **0028:** a escolha `0x00C4` deixa de ser só descartada. O `OwnNpcDialog` continua a fechar a conversa (o dispatcher entrega o pacote aos dois). `0x00C5` (ONDA-1 §6, linha do `NPC_CLICK`) passa a existir.
- **0026:** nenhum contrato muda. A loja só lê `OwnInventory` e chama `InventoryBinder.ShowDescription`/`ShowDescriptionOf`.
- **Arquivos compartilhados** (ONDA-1 §9): `PacketIds.cs`, `INDEX.md`, `WorldSession.cs`, `ActionLock.cs`, `ChatMessageIds.cs`, `UiDialogs.cs`, cena `Bootstrap`. Só acrescentar, sem renomear.
- **Docs no mesmo commit do código:** os sete docs de pacote e o `INDEX.md`; `docs/editor-tools.md` (menu novo). `docs/devtools-commands.md` não muda.
- **rAthena:** mesmos IDs e formatos (H9); sem diferença conhecida de protocolo ([RATHENA](../RATHENA.md) não precisa mudar, exceto a linha "0027 a 0029 ... pacotes novos não conferidos", que passa a dizer "loja conferida só por leitura").

## 8. Decisions

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | `OwnNpcShop` com estado e vistas burras | Estado nas vistas: não testável sem cena (ONDA-1 §6) |
| D2 | `OwnNpcShop` à parte do `OwnNpcDialog`; os dois assinam o `0x00C4` | Pôr a loja dentro da conversa: a loja não é conversa, tem trava, janelas e ciclo próprios; e a conversa já trata o `0x00C4` fechando-se |
| D3 | Trava nova `ActionLock.Shop` | Reaproveitar `NpcDialog`: soltar a trava da conversa (`Close`) destravaria a loja |
| D4 | Linhas em pool de elementos clonados de `ShopRow.uxml`, em `ScrollView` | `ListView`: virtualização e arrasto por linha não combinam (0026 D10); a lista é de no máximo algumas centenas |
| D5 | Fundo e bordas das linhas e da escolha em USS; imagens só para botões e alça | Procurar a "janela da loja" no GRF: nenhuma imagem é identificável (C2, 0028 D15); o responsável confere o visual |
| D6 | `wholeStack = opção lembrada ou Alt+botão direito`, só na venda; a opção é uma caixa de marcar no rodapé da lista de venda | Valer também na compra: a spec (FR-5) restringe à venda. Botão `Pilha inteira`: a spec pede uma opção marcável com esse texto |
| D7 | Devolver ao carrinho/lista segue a mesma regra de perguntar (empilhável com mais de 1) | Retirar a linha toda sem perguntar: a spec diz "move um item entre as duas listas" nos dois sentidos, com a mesma pergunta |
| D8 | O carrinho de venda não é revalidado contra o inventário no `Confirm`; o servidor valida e a falha vai ao chat | Revalidar e cortar quantidades: regra a mais; a falha deixa tudo como estava (FR-8) |
| D9 | Altura por janela (as quatro, id da janela, chave própria, padrão 5 linhas), cada uma com alça (T4.8) | Uma altura para as quatro janelas (primeira versão): o responsável pediu efeito individual por janela |
| D10 | Fechar as janelas em qualquer resultado (`0x00CA`/`0x00CB`), inclusive falha | Manter aberta na falha: o servidor já encerrou a loja (H7), um novo pedido falharia |
| D11 | Sucesso mostra a msg 54 no chat (`Notice`); falhas em `Error` (§4.5) | Sucesso sem linha: a spec (FR-8) pede a mensagem |
| D12 | Quantidade inicial 1 na compra e total na venda e devolução, por `Amount(initial)`; compra de empilhável sempre pergunta | Sempre o máximo (como hoje): na compra o máximo é o que o zeny alcança. Pular a caixa com room 1: a spec (FR-4) diz "sempre pergunta" |
| D14 | Itens vestidos e favoritos filtrados no cliente ao receber o `0x00C7` (`WornAt != 0`, `Favorite`) | Mostrar tudo o que o servidor lista: vender vestido o tira sem aviso (decisão do responsável, FR-3) |
| D15 | Sem limite de tipos por venda (msg 304 não usada) | Impor 15 tipos como o cliente original: decisão do responsável |
| D16 | Resultado 9 usa a 3568 (a conferir), fallback 57; venda falha usa a 57 | Inventar texto próprio: toda mensagem vem da tabela do cliente |
| D13 | **Emenda FR-9 (2026-12-18, dono; substitui "`Cancel` não envia nada").** `Cancel` em `Buying`/`Selling` envia lista vazia de compra (`0x00C8`) ou de venda (`0x00C9`) e descarta, sem fechar a loja nem escrever no chat, o `0x00CA`/`0x00CB` que a responde (contador por tipo, §4.2); em `Choosing` não envia; `Waiting` segue ignorando. Motivo: o rAthena prende o personagem até receber uma lista (H8); observado no rAthena local | Não enviar (comportamento anterior): rAthena prende. `0x0146`: é do script e não limpa o `npc_shopid`. Enviar só no rAthena: exige detectar o servidor, que o cliente não sabe; o Hercules aceita a lista vazia sem efeito (H8). Distinguir o resultado por fila de ids: sem ganho sobre o contador, pois a resposta é por tipo e em ordem |

## 9. Risks

**Decisões do responsável (só Q1 segue em aberto, e é uma conferência no jogo; ela não bloqueia o plano nem a implementação):**

| # | Questão | Padrão deste plano |
|---|---|---|
| Q1 | Fidelidade visual: a pesquisa no browiki/irowiki não foi feita (§1). Layout, títulos, colunas, alça, desconto (`preço → final`) e botões são conferidos pelo responsável no jogo contra o cliente original | Layout e títulos propostos no §4.6; tudo em UXML/USS, ajustável no UI Builder sem código |
| Q2 | Itens vestidos na lista de venda | **Decidido:** filtrados (`WornAt != 0`, favoritos fora), D14 |
| Q3 | Limite de tipos por venda (msg 304) | **Decidido:** sem limite, D15 |
| Q4 | Mensagem de sucesso e de falhas | **Decidido:** msg 54 no chat; falhas pelo §4.5, D11 |
| Q5 | Resultado 9 e falha de venda | **Decidido:** cliente trava a linha em 30000; texto do 9 = 3568 (a conferir, fallback 57); venda = 57, D16 |
| Q6 | Altura por janela de lista (D9), padrão de 5 linhas | **Decidido:** individual por janela (ajuste T4.7) |
| Q7 | Pergunta de quantidade | **Decidido:** compra sempre pergunta (equipamento de 1 em 1); venda com caixa `Não pergunte a quantidade` lembrada e `Alt`+direito (FR-5), D6, D12 |

**Riscos técnicos:**

| Risco | Efeito | Tratamento |
|---|---|---|
| Longe do NPC o servidor não responde ao `0x00C5` (H1) | A escolha fica na tela com o personagem travado | `Cancelar`, X e `Esc` funcionam; a escolha só aparece depois de o clique ter sido aceito, então o cenário é raro (NPC que se afasta) |
| Zeny muda com a loja aberta (outra fonte) | Total maior que o zeny; o servidor recusa com o resultado 1 | Mensagem de falta de zeny; `Room` sempre usa o zeny atual |
| `→` ausente na fonte do painel | Seta como quadrado | Constante única em `ShopFormat` (§4.4) |
| `OwnNpcDialog` e `OwnNpcShop` tratam o mesmo `0x00C4` | Ordem dos tratadores | A conversa só fecha e a loja só abre; a ordem não importa (a trava é outra flag) |
| `0x0B77` de loja de cash, troca (barter) ou mercado | Aberto como compra comum | São outros pacotes e outros fluxos, fora de escopo; nenhum é tratado aqui |
| Resultado da compra perdido (queda de rede) | `Waiting` para sempre | A queda de conexão passa por `Reset` (saída do servidor de mapa); sem tempo limite próprio |
| Texto da msg 3568 para o resultado 9 não ser o esperado | Mensagem levemente diferente do cliente original em um caso raro (o cliente já trava em 30000) | Trocar a constante para 57 (§4.5) |
| **Resposta ao cancelamento (emenda FR-9)** chega depois de a loja ser reaberta, ou o servidor responde falha em vez de sucesso (Hercules: 2 acima do peso, 3 longe do NPC, 1 sem `npc_shopid`) | Fechar a loja nova ou escrever "falha" sem o jogador ter pedido nada | Contador de descarte por tipo, ordem do servidor; descarta qualquer valor sem mensagem (§4.2). Se o servidor não responder ao cancelamento (Hercules, personagem negociando ou com venda própria; morto já zera pelo `Close`), o contador fica 1 e engole o próximo resultado real do tipo, deixando aquele pedido em `Waiting` sem fechar. Probabilidade muito baixa (a loja trava as ações); sem tempo limite, como no risco do resultado perdido. Decisão humana: aceitar ou pedir um tempo limite |
| Cancelar com `Send` falso ou fora de `InGame` | rAthena segue prendendo o personagem | Raro (sem conexão a sessão cai e passa por `Reset`); aceito, sem retentativa |
| Item da lista de venda cujo índice saiu do inventário | Linha sem nome | A vista pula a linha; o servidor recusa a venda se ela entrar no carrinho |

## 10. Traceability

| FR | Plan sections |
|---|---|
| FR-1 | 1 (H1, H4), 2, 4.1, 4.2 (abrir, escolher), 4.6 (escolha), 4.8, 4.9, 6 |
| FR-2 | 1 (H2, C2), 4.1, 4.6 (janelas), 4.9, 6 |
| FR-3 | 1 (H3, C3), 4.1, 4.2 (lista de venda), 4.6, 6, 8 (D14, D15) |
| FR-4 | 4.2 (regras), 4.3, 4.6 (gestos), 4.7, 6, 8 (D7, D12) |
| FR-5 | 4.2 (venda), 4.4 (preferência), 4.6 (caixa no rodapé, `Alt`+direito), 6, 8 (D6) |
| FR-6 | 1 (H2, H3), 4.1, 4.3, 4.4, 4.6, 6 |
| FR-7 | 4.3 (`Room`), 4.4, 4.6 (zeny e total), 6 |
| FR-8 | 1 (H5, H6, H7), 4.1, 4.2 (confirmar, resultado), 4.5, 6, 8 (D8, D10, D11, D16) |
| FR-9 | 1 (H8), 2, 4.1 (lista vazia), 4.2 (cancelamento, fechar, `WorldSession`), 4.8, 5, 6, 7 (emenda), 8 (D13), 9 |
| FR-10 | 4.2 (trava), 5, 6, 8 (D3) |
| FR-11 | 4.6 (gestos), 4.8, 6 |
| FR-12 | 4.4, 4.6 (altura), 6, 8 (D9) |
</content>
