# PLAN-0030: Janela de armazém

| Implements | [spec.md](spec.md) | Status | Approved | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: janelas, arrasto de ícone e `Esc` do [PLAN-0018](../0018-ui-windows/plan.md); inventário, caixa de quantidade, tooltip e descrição do [PLAN-0026](../0026-inventory-window/plan.md); conversa com a Kafra e trava de ação do [PLAN-0028](../0028-npc-dialog/plan.md). Pacotes: [INDEX.md](../0001-networking-core/Packets/INDEX.md) e [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md). rAthena: [RATHENA.md](../RATHENA.md). Caminhos relativos a `Uninarok-client/Assets/`, salvo indicação.

## 1. Restrições e premissas

Base para FR-1 a FR-15.

- UI Toolkit; Unity API só na thread principal; nenhuma biblioteca nova. Arquivos do RO só pela biblioteca GRF, nos importadores.
- **Cabeçalho (título, ícone, X e rodapé de moldura): é o da base de janelas, o mesmo do inventário.** O `UiWindow` (PLAN-0018 §4.5, emenda de 2026-12-11 da SPEC-0019: `skill_upbar_*`, `skill_botbar_*` e `TitleIcon` `sys_base_*`) dá a toda janela essa moldura a partir do `UiSkin`. O armazém e as janelas de filtro **não escolhem imagem de título**: criam `new UiWindow(id, ..., root.Skin)`, como o `InventoryView`. Só o corpo vem de skin própria (`StorageSkin`, §4.8): as 8 abas, os 8 botões de filtro, o livro, a lupa e o marcador de linha vazia. Slot, destaque e alça de redimensionar vêm do `InventorySkin` que já existe.
- A interface não envia pacotes por conta própria: o estado do armazém é do jogo (`OwnStorage`); as janelas o mostram e repassam pedidos.
- **Fontes das regras** (nenhuma documenta o layout da janela): irowiki e browiki, só regras: o armazém é da conta e compartilhado entre os personagens; 600 espaços por padrão (o iRO VIP tem um segundo armazém, fora de escopo); `Alt` + botão direito guarda e retira sem arrastar; só item transferível é guardado; a taxa da Kafra é script do servidor. O **layout** (8 abas em coluna, uma linha por item, rodapé, 8 botões de filtro, 8 a 20 linhas) vem da imagem do cliente original (referência da spec) e do roBrowserLegacy (GPL, só fatos, nenhum código copiado), e é confirmado pelo responsável no jogo (spec §6).
- **Fatos do Hercules** (`Hercules-2026.09/src/map`; onde indicado, rAthena `rathena-master/src/map`, só leitura). Sem fixtures: tudo abaixo vem do fonte.

| # | Fato | Onde |
|---|---|---|
| S1 | Abrir (script `openstorage` ou `@storage`): `0x0B08` (`invType` 2, nome do armazém), listas `0x0B09`/`0x0B39` (`ListType` 2, mesmo registro do inventário, **com o local de equipar**), `0x0B0B` (2) e por último `0x00F2` (itens, limite). Lista vazia é omitida. Com `client_sort_storage` desligado a ordem é a do vetor do servidor | `storage.cpp` 181-214, `clif.cpp` 3175-3318, 4865 |
| S2 | O **índice no fio** do armazém é a posição no vetor + 1 (nas listas, em `0x0B44`, `0x00F6` e nos pedidos). O do inventário continua slot + 2. Posição vazia fica (o vetor tem buracos até o fechamento); o item novo ocupa o primeiro buraco | `clif.cpp` 3254, 4893, 4923; `storage.cpp` 297-306, 14369 |
| S3 | Guardar: `0x0364` (`index.W`, `amount.L`, 8 bytes; o servidor subtrai 2 do índice) e, ao confirmar, `0x07FA` com motivo 4 (já tratado pelo `OwnInventory`) + `0x0B44` (58 bytes: cabeçalho, `index.W`, `amount.L`, `itemId.L`, tipo, identificado, danificado, 4 cartas de 4 bytes, 5 opções de 5 bytes, refino, grau; **sem local de equipar**) + `0x00F2` só se ocupou um espaço novo. Somar a uma pilha existente **não** envia `0x00F2` (FR-7). A quantidade em `0x0B44` é a **acrescentada** | `clif.cpp` 14336, 4882; `storage.cpp` 242-319, 362-392 |
| S4 | Retirar: `0x0365` (`index.W`, `amount.L`, 8 bytes; o servidor subtrai 1). Confirmado: `0x0B41` (já tratado) + `0x00F6` (`index.W`, `amount.L`, 8 bytes; `amount` retirado) e, se esvaziou, `0x00F2` antes. Peso ou inventário cheio: `0x0B41` com resultado ≠ 0, que o `OwnInventory` ignora | `clif.cpp` 14362, 4914; `storage.cpp` 324-353, 401-429 |
| S5 | Recusa de guardar (item não guardável, limite, pilha cheia): só `ZC_MOVE_ITEM_FAILED` (sem tratador no cliente) e a mensagem de chat do servidor. Nada muda no cliente (FR-10). rAthena responde também `0x00F6` com `amount` 0 e índice **do inventário**: o `0x00F6` com quantidade 0 é ignorado | `storage.cpp` 387-390; rAthena `storage.cpp` 356 |
| S6 | Fechar: o cliente envia `0x0193` (`clif_parse_CloseKafra`, já existe); o servidor responde `0x00F8` (2 bytes). O servidor também envia `0x00F8` ao carregar o mapa (`clif.cpp` 9801), então troca de mapa e teleporte chegam como fechamento | `storage.cpp` 512-539, `clif.cpp` 4931, 9801 |
| S7 | Com o armazém aberto o servidor recusa andar, atacar, usar skill em outro e (padrão) usar item; equipar é aceito. O armazém da guild usa os mesmos `0x0B08`, `0x00F2` e `0x0193`, com `invType` 3 | PLAN-0028 H9; `clif.cpp` 3190, 12683-12762, 13560; rAthena `clif.cpp` 9826 |
| S8 | IDs para 20220406: `0x0364` e `0x0365` (pedidos), `0x0B44` (item guardado), `0x00F6` (item tirado), `0x00F8` (fechou). Tipos no fio como PLAN-0026 H9; `IT_CASH` = 18, `IT_SELECTPACKAGE` = 12, ovo de pet e acessório de pet chegam como armadura (4). Calçado é armadura (4) com o bit `EQP_SHOES` (`0x40`) no local de equipar | `packets.h`, `packets2022_len_main.h`, [CATALOG.md](../0001-networking-core/Packets/CATALOG.md) 153, 348-349, `clif.cpp` 109-134 |

- **O que já existe:**

| Necessidade | Situação |
|---|---|
| `0x0B08`, `0x0B09`, `0x0B39`, `0x0B0B` | existem e filtram `invType` 0; `INVENTORY_START` pula o nome |
| `0x00F2` `STORAGE_COUNT`, `0x0193` `STORAGE_CLOSE_REQUEST` | existem; `OwnNpcDialog.OnStorage` fecha o armazém na hora (a 0030 remove este tratador, PLAN-0028 §4) |
| `0x0364`, `0x0365`, `0x0B44`, `0x00F6`, `0x00F8` | nada (só a tabela de tamanhos) |
| Local de equipar | `InventoryItem.Location` (máscara do fio) já existe; `EquipSlot` tem a tabela de máscaras (`Shoes` = `0x40`). Não vem no `0x0B44` (S3) |
| Slot (ícone e quantidade), tooltip, caixa de quantidade, descrição | `InventorySlotView` + `InventorySlot.uxml`, `InventoryView` (tooltip e arrasto próprios da grade), `UiDialogs.Amount(max, ok, cancel, initial)`, `ItemDescriptionWindow` |
| `UiWindow.Title`, guarda de fechamento | não existem (§4.6) |

## 2. Arquitetura

Satisfaz FR-1 a FR-15.

```mermaid
flowchart LR
    Srv["servidor"] --> Sto["OwnStorage<br/>(Uninarok.World)"]
    Sto -- "0x0364, 0x0365, 0x0193" --> Srv
    Sto -- "ActionLock.Storage" --> Own["OwnCharacter"]
    Sto --> Model["StorageWindowModel<br/>(janela principal)"]
    Sto --> FModel["StorageWindowModel.ForTab<br/>(uma por janela de filtro)"]
    Prefs["IStoragePrefs"] <--> Model
    Model --> View["StorageView"]
    FModel --> FView["StorageFilterView"]
    List["StorageListView<br/>(linhas, rolagem, arrasto)"] --> View
    List --> FView
    Slot["InventorySlotView<br/>(ícone e quantidade)"] --> List
    Data["ItemDatabase, ItemIconCache<br/>(do InventoryBinder)"] --> List
    Binder["StorageBinder"] --> View
    Binder --> FView
    Binder --> InvBinder["InventoryBinder<br/>(Show, descrição)"]
    InvView["InventoryView"] -- "Alt+direito, soltar" --> Binder
    List -- "soltar, Alt+direito, direito" --> Binder
    Binder -- "Put, Take, RequestClose" --> Sto
    Inv["OwnInventory"] --> InvView
```

```mermaid
sequenceDiagram
    participant J as Jogador
    participant C as Cliente
    participant S as Servidor
    S->>C: 0x0B08(2, nome), 0x0B09/0x0B39, 0x0B0B(2), 0x00F2
    C->>C: OwnStorage abre, trava o personagem, StorageBinder abre as duas janelas
    J->>C: arrasta 5 de 20 poções
    C->>S: 0x0364 (índice, 5)
    S->>C: 0x07FA (inventário -5), 0x0B44 (+5), 0x00F2 se espaço novo
    J->>C: botão de filtro Armas
    C->>C: abre a janela de filtro (mesmo estado, filtro fixo)
    J->>C: X, Esc ou botão Fechar
    C->>S: 0x0193 (a janela continua aberta)
    S->>C: 0x00F8
    C->>C: OwnStorage fecha, destrava; as janelas fecham
```

Fluxo (FR-1 a FR-3, FR-8 a FR-10, FR-15): o servidor abre; `OwnStorage` guarda o estado e só o muda pelo que o servidor diz; as janelas só enviam pedidos. Nada é otimista.

## 3. Assemblies e arquivos

Satisfaz FR-1 a FR-15. Nenhum assembly novo.

| Assembly | Arquivo | Mudança |
|---|---|---|
| `Uninarok.Networking` | `Scripts/Networking/Runtime/Packets/In/Map/STORAGE_ITEM_ADDED.cs`, `STORAGE_ITEM_REMOVED.cs`, `STORAGE_CLOSED.cs`; `Out/Map/STORAGE_PUT.cs`, `STORAGE_TAKE.cs` (novos); `INVENTORY_START.cs` (campo `Name`); `PacketIds.cs` | §4.1 |
| | docs em `docs/specs/0001-networking-core/Packets/` e `INDEX.md`; `STORAGE_COUNT.md`, `INVENTORY_START.md` atualizados | §4.1 |
| `Uninarok.World` | `Scripts/World/Storage/OwnStorage.cs`, `StorageWindowModel.cs`, `StorageTab.cs`, `IStoragePrefs.cs`, `IStorageItemInfo.cs` (novos) | §4.2, §4.3 |
| | `Npc/ActionLock.cs` (`Storage = 8`), `Npc/OwnNpcDialog.cs` (remove `OnStorage`), `WorldSession.cs` (`Storage`) | §4.2 |
| | `Inventory/OwnInventory.cs` (`Drop` barrado), `Inventory/InventoryItem.cs` (`Stackable`) | §4.2 |
| `Uninarok.UI` | `Scripts/UI/UiWindow.cs` (`Title`, `CloseGuard`), `UiWindowManager.cs` (`TryClose`) | §4.6 |
| `Uninarok.World.UI` | `InventoryView.cs`, `InventoryBinder.cs` (acréscimos, sem extração) | §4.5 |
| | `StorageListView.cs`, `StorageView.cs`, `StorageFilterView.cs`, `StorageBinder.cs`, `StorageSkin.cs`, `StorageDragPayload.cs`, `PlayerPrefsStoragePrefs.cs`, `ItemDatabaseInfo.cs` (novos) | §4.4, §4.7 |
| `Uninarok.RoImport.*` | `Editor/Ui/RoStorageSkinImporter.cs` (novo) | §4.8 |
| Assets | `UI/Storage/StorageWindow.uxml`, `StorageFilterWindow.uxml`, `StorageRow.uxml`, `Storage.uss` (novos); `Data/UI/StorageSkin.asset` (gerado); cena `Bootstrap` | §4.4 |
| Docs | `docs/devtools-commands.md` (linha `@storage`), `docs/editor-tools.md` (menu da skin) | §4.9 |

Não há mudança em `Uninarok.ClientData` nem no importador de itens: o calçado vem do local de equipar que o fio já traz (§4.2), sem reimportar o asset de itens.

## 4. Contratos

### 4.1 Pacotes (FR-1, FR-2, FR-5, FR-7, FR-8, FR-10)

Um arquivo e um doc por pacote; constante e linha do `INDEX.md` na posição ordenada por ID; tamanhos conferidos contra `packets2022_len_main.h` e o fonte (S8). Nomes próprios; o do Hercules vai no doc.

| ID | Struct | Tamanho | Campos |
|---|---|---|---|
| `0x0364` | `STORAGE_PUT` (out) | 8 | `ushort index` (do inventário), `uint amount` |
| `0x0365` | `STORAGE_TAKE` (out) | 8 | `ushort index` (do armazém), `uint amount` |
| `0x0B44` | `STORAGE_ITEM_ADDED` (in) | 58 | `ushort Index`, `uint Amount`, `uint ItemId`, `byte ItemType`, `Identified`, `Damaged`, `ItemCards Cards`, `byte Refine`; opções e grau pulados |
| `0x00F6` | `STORAGE_ITEM_REMOVED` (in) | 8 | `ushort Index`, `uint Amount` |
| `0x00F8` | `STORAGE_CLOSED` (in) | 2 | nenhum |

- `INVENTORY_START` ganha `string Name` (`WireText.ReadString` sobre o resto do pacote). Vazio no inventário.
- `STORAGE_COUNT.md` deixa de dizer que o cliente não usa os valores: `Amount` e `Max` são o contador do rodapé (FR-7).
- As listas `0x0B09` e `0x0B39` já trazem `ListType` e o local de equipar; nada muda nelas.

### 4.2 `OwnStorage` (FR-1 a FR-5, FR-7, FR-8, FR-10, FR-15)

```csharp
// Uninarok.World. O item é o InventoryItem do inventário: Index = índice do fio do armazém (S2), WornAt = 0.
public sealed class OwnStorage
{
    public const int Capacity = 600;                  // MAX_STORAGE; o índice do fio vai de 1 a 600
    public const int FirstIndex = 1;
    internal OwnStorage(WorldSession session, INetworkClient client, NetworkFlow flow);

    public bool IsOpen { get; }                       // abriu com o 0x00F2 depois das listas (S1)
    public string Name { get; }                       // do 0x0B08; vazio: "Armazém"
    public int Version { get; }                       // sobe uma vez por mudança visível
    public int Count { get; }                         // 0x00F2 Amount (FR-7)
    public int Limit { get; }                         // 0x00F2 Max
    public bool TryGet(ushort index, out InventoryItem item);
    public event Action Opened, Closed;               // fecham pelo 0x00F8, pelo Reset e pelo EndMap

    public bool Put(ushort inventoryIndex, ushort amount);   // 0x0364
    public bool Take(ushort storageIndex, ushort amount);    // 0x0365
    public bool RequestClose();                              // 0x0193; o estado só muda no 0x00F8

    internal void Register(Subscriptions subscriptions);
    internal void Close();    // sem envio: troca de mapa
    internal void Reset();
}
```

| Evento | Efeito |
|---|---|
| `0x0B08` `invType` 2 | esvazia, `Name`, modo lista, `_listed = true`. `Version` não muda |
| `0x0B09`/`0x0B39` `ListType` 2 | grava as entradas e o local de cada `ItemId` em `_locations` (`Index` fora de 1 a 600: ignorado, um `LogWarning`) |
| `0x0B0B` `invType` 2 | sai do modo lista; `Version` sobe uma vez |
| `0x00F2` | `Count`, `Limit`. Com `_listed` e fechado: abre (`IsOpen`, `ActionLock.Storage`, `Opened`). Sem `_listed` (armazém da guild, S7): envia `0x0193` na hora, como o PLAN-0028 fazia. Já aberto: só atualiza e sobe `Version` |
| `0x0B44` | mesmo item no índice: soma (limite `ushort`); senão grava, com `Location` de `_locations[ItemId]` (0 se desconhecido). `Version` sobe |
| `0x00F6` | `amount` 0: ignora (S5). Subtrai; zerou, remove; `amount` maior que o guardado: remove e um `LogWarning`. `Version` sobe |
| `0x00F8`, `Close`, `Reset` | limpa entradas, `_locations` e estado, solta `ActionLock.Storage`, `Closed` |

- **Local de equipar (FR-4, calçado):** o `0x0B44` não o traz (S3), então `Put` grava `_locations[ItemId] = item.Location` (do `OwnInventory`, antes do pedido) e as listas o gravam ao abrir. O item guardado nesta sessão e o das listas ficam com o local certo. Item que chega sem local conhecido (só se outro cliente guardar na mesma conta durante a sessão) fica com 0 e cai em Armaduras; o servidor não o reenvia até reabrir.
- **Pedidos** (só em jogo, `IsOpen`, listas completas): `Put` exige o índice ocupado no `OwnInventory`, não vestido, `1 <= amount <= Amount`; `Take` exige a entrada e `1 <= amount <= Amount`. Falso: nada enviado. O estado nunca muda no pedido (FR-10). Sem pedido pendente de resposta: cada pedido é independente; o servidor recusa o excesso.
- `RequestClose` envia `0x0193` a cada chamada (idempotente no servidor) e devolve falso fora de `IsOpen`.
- **`OwnInventory.Drop` devolve falso com `session.Storage.IsOpen`** (FR-3: "não larga"; a trava de ação não barra `Drop`, PLAN-0026 §4.2). `InventoryItem` ganha `bool Stackable` (`!Equippable || Type == 10`, hoje `InventoryView.Stacks`), usado pelas vistas.
- **`WorldSession`:** `public OwnStorage Storage { get; }`; `Storage.Register(_subscriptions)` em `Subscribe()`; `Storage.Reset()` junto de `Shop.Reset()` (saída do servidor de mapa); `Storage.Close()` em `EndMap`, depois da guarda de modelo nulo, junto de `Shop.Close()`. O `OwnNpcDialog` perde `_onStorage` e `OnStorage`.
- **Trava (FR-3):** `ActionLock.Storage = 8`. O `OwnCharacter.Locked` já cobre andar, atacar e pegar (PLAN-0028 FR-8).

### 4.3 `StorageWindowModel` (FR-4, FR-6, FR-11 a FR-13, FR-15)

```csharp
// Uninarok.World
public enum StorageTab : byte { Item, Kafra, Armor, Hand, Foot, Ammo, Card, Etc }   // ordem das abas e dos botões (FR-4, FR-15)
public enum StorageSort : byte { Server, NameAsc, NameDesc }
public interface IStorageItemInfo { string Name(uint id, bool identified); }
public interface IStoragePrefs { int Tab { get; set; } int Rows { get; set; } }

public sealed class StorageWindowModel
{
    public const int MinRows = 8, MaxRows = 20, DefaultRows = 12;
    public StorageWindowModel(IStoragePrefs prefs);               // janela principal: aba, linhas e busca
    public static StorageWindowModel ForTab(StorageTab tab);      // janela de filtro: aba fixa, sem prefs, sem busca
    public bool Fixed { get; }                                    // filtro: SelectTab e SetSearch não fazem nada
    public StorageTab Tab { get; }       public void SelectTab(StorageTab tab);
    public int Rows { get; }             public void Resize(int rows);   // só grava prefs na principal
    public StorageSort Sort { get; }     public void SetSort(StorageSort sort);
    public string Search { get; }        public void SetSearch(string text);
    public bool Searching { get; }       // texto não vazio: todas as abas, aba selecionada ignorada
    public int Count { get; }            public ushort IndexAt(int position);
    public void SetInfo(IStorageItemInfo info);   // nomes chegaram; refaz a lista
    public int Version { get; }
    public bool Sync(OwnStorage storage);          // só compara inteiros quando nada mudou
    public static StorageTab TabOf(in InventoryItem item);
}
```

- **Abas (FR-4)** por `TabOf`, pelo tipo no fio e pelo local (S8): `Item` = 0, 2, 11, 12; `Kafra` = 18; `Foot` = tipo 4 com o bit `EquipSlot.Shoes` (`0x40`) em `Location`; `Armor` = o resto do tipo 4 (armadura, cabeça, escudo, capa, acessório, sombrio, ovo e acessório de pet); `Hand` = 5; `Ammo` = 10; `Card` = 6; `Etc` = o resto (1, 3, 9, desconhecido). Ovo e acessório de pet chegam como 4 sem local de vestir e caem juntos em `Armor`, o que é o que a spec pede: não há dado de item a consultar. Equipamento sombrio em `Armor` é provisório (a confirmar no jogo, spec FR-4); o calçado sombrio usa outro bit e fica em `Armor`.
- **Lista:** uma passada de 1 a 600 sobre `OwnStorage`, em ordem de índice (ordem do servidor, FR-5). `Searching`: `Name(id, identified)` contém o texto (`StringComparison.CurrentCultureIgnoreCase`), em todas as abas (FR-13); sem dados de item a busca não acha nada. Ordenação por nome (FR-12): `Array.Sort` sobre o vetor de índices com um comparador guardado, nome igual desempata pelo índice; `Server` mantém a ordem de índice. Refazer a lista só ocorre quando uma versão muda (cold), nunca por quadro.
- **Janela de filtro (FR-15):** `ForTab` cria um modelo próprio com a aba fixa, `Sort` = `Server` e `Rows` = `DefaultRows` (altura não lembrada). Todos os modelos leem o mesmo `OwnStorage`; nenhuma cópia dos dados.
- Padrões: aba `Item`, `DefaultRows` linhas (12, como a imagem). Valor lembrado fora da faixa: padrão, um `LogWarning`. Busca e ordenação não são lembradas.
- `PlayerPrefsStoragePrefs`: chaves `Uninarok.Storage.Tab` e `Uninarok.Storage.Rows` (o valor de aba antigo, de 0 a 6, continua válido; fora de 0 a 7: padrão); a posição das janelas é a da base (ids `storage` e `storage-filter-<Tab>`).

### 4.4 Vista e UXML (FR-1, FR-4 a FR-9, FR-12, FR-13, FR-15)

```csharp
// Uninarok.World.UI
// Lista de linhas (FR-5): pool de linhas, rolagem, tooltip, arrasto e cliques. Usada pelas duas janelas.
public sealed class StorageListView
{
    public const int RowHeight = 32;                              // da imagem; a conferir no jogo
    public StorageListView(UiRoot root, ScrollView scroll, StorageSkin skin, InventorySkin inventorySkin,
        VisualTreeAsset rowTree, VisualElement tooltip, ItemIconCache icons, ItemDatabase items);
    public void Bind(StorageWindowModel model, OwnStorage storage);
    public void Layout(int rows);                               // altura = rows * RowHeight; linhas vazias até rows
    internal void SetData(ItemDatabase items, ItemIconCache icons);
    public void Refresh();                                      // só quando uma versão mudou
    public event Action<ushort> DescriptionRequested;           // botão direito
    public event Action<ushort> TakeAllRequested;               // Alt + botão direito
    public event Action<ushort> PutDropped;                     // ItemDragPayload solto na lista (índice do inventário)
}

public sealed class StorageView        // janela principal
{
    public const string WindowId = "storage";
    public StorageView(UiRoot root, StorageSkin skin, InventorySkin inventorySkin, StyleSheet style,
        VisualTreeAsset windowTree, VisualTreeAsset rowTree, ItemIconCache icons, ItemDatabase items);
    public UiWindow Window { get; }
    public StorageListView List { get; }
    public void Bind(StorageWindowModel model, OwnStorage storage);
    public void Refresh();
    public event Action<StorageTab> FilterRequested;            // botão de filtro (FR-15)
    public event Action CloseClicked;                           // botão Fechar
}

public sealed class StorageFilterView  // janela de filtro (FR-15)
{
    public static string WindowId(StorageTab tab) => "storage-filter-" + tab;
    public StorageFilterView(UiRoot root, StorageTab tab, StorageSkin skin, InventorySkin inventorySkin, StyleSheet style,
        VisualTreeAsset windowTree, VisualTreeAsset rowTree, ItemIconCache icons, ItemDatabase items);
    public UiWindow Window { get; }
    public StorageListView List { get; }
    public void Bind(OwnStorage storage);                       // cria StorageWindowModel.ForTab(tab)
    public void Refresh();
}
public sealed class StorageDragPayload { public ushort Index; public uint ItemId; }
public sealed class StorageSkin : ScriptableObject { /* §4.8 */ }
```

- **Cabeçalho = base.** `new UiWindow(WindowId, storage.Name, root.Skin)` (sem `titleStyle`); `ShowMinimize` falso. O título do armazém acompanha `OwnStorage.Name` por `UiWindow.Title` (§4.6); o da janela de filtro é o nome do armazém seguido da categoria.
- **UXML** (`UI/Storage/`): `StorageWindow.uxml` tem `storage-body` com a coluna `storage-tabs` (8 áreas `storage-tab-<Tab>`, com texto de reserva), o `ScrollView storage-list` e a fileira `storage-filters` (8 `Button storage-filter-<Tab>`); `storage-footer` com o livro (`storage-book`), `Label storage-count`, `TextField storage-search`, `Button storage-search-button` (lupa), `DropdownField storage-sort` (`Padrão`, `A-Z`, `Z-A`), `Button storage-close` (`Fechar`) e `storage-resize`; instância de `Hotbar/HotbarTooltip.uxml`. `StorageFilterWindow.uxml` tem só o `ScrollView storage-list`, o rodapé com o contador e `storage-resize`, e o tooltip. `StorageRow.uxml` é a linha: uma instância de `Inventory/InventorySlot.uxml` (ícone e quantidade, o mesmo `InventorySlotView`), o `Label row-name` e o marcador `row-empty`. O código leva corpo e rodapé ao `Content` e ao `Footer` da `UiWindow` (como o inventário), tira o texto de reserva quando há a imagem e fixa a altura da lista (`Rows * RowHeight`); a largura é fixa no `Storage.uss`.
- **Código em vez de UXML** só para o que depende de dados: as linhas do pool (clonadas de `StorageRow.uxml`), as imagens da skin e as medidas. A moldura fica em UXML.
- **Lista:** `max(Rows, Count)` linhas, a rolagem do `ScrollView` por linha. As linhas sem item mostram `row-empty` (marcador discreto); as com item, ícone, quantidade (`Stackable`) e nome. Tooltip como o do inventário (`FullName`, mais `: quantidade` em empilhável; FR-5): a lista tem o próprio ponteiro/tooltip sobre `HotbarTooltip`, sem depender da grade do `InventoryView`.
- **Abas:** clique chama `SelectTab`. Com `Searching`, a aba selecionada fica apagada e a lista é a da busca. A busca é um `TextField` com callback de mudança de valor mais a lupa (aplica o texto atual); o `DropdownField` chama `SetSort`. Os botões de filtro chamam `FilterRequested(tab)`.
- **Redimensionar (FR-6):** `UiResizer` com altura em passos de `RowHeight`, de 8 a 20 linhas; a largura nunca muda. `Resize(rows)` grava a preferência (só na principal). A janela de filtro tem o mesmo redimensionador, sem lembrar.
- **Arrasto e cliques (FR-5, FR-8, FR-9, FR-15):** cada linha com item é origem (`UiRoot.Drag.MakeDraggable`) de um `StorageDragPayload`, com o ícone do item como imagem do arrasto; o `ScrollView` da lista é `IUiDropTarget` que aceita `ItemDragPayload` e dispara `PutDropped`. Botão direito sem modificador: `DescriptionRequested`; com `Alt`: `TakeAllRequested`. Soltar fora da interface não faz nada (o armazém não larga no chão). A retirada por arrasto vem do alvo na grade do inventário (§4.5); soltar o `StorageDragPayload` na própria lista é recusado.
- Peça de skin ausente: nula, um `LogWarning`, abas e botões simples em `Storage.uss` (texto), como o inventário.

### 4.5 Reuso do inventário (FR-5, FR-8, FR-9, FR-14)

- **Sem extração.** O armazém é uma lista de uma linha por item e não compartilha a grade do `InventoryView` (pool de slots 32x32, colunas, abas do inventário). Reaproveita só o que serve a uma linha: o `InventorySlotView` (ícone e quantidade, via `InventorySlot.uxml` instanciado no `StorageRow.uxml`), `ItemIconCache`, `ItemDatabase`, o tooltip `HotbarTooltip`, `UiDialogs.Amount` e a descrição. O `InventoryView` fica sem refatoração, o que dispensa rodar o inventário antes e depois.
- **`InventoryView` ganha (aditivo):**
  - `event Action<ushort> AltRightClicked`: botão direito com `Alt` (antes de `Ctrl` e da descrição) dispara só ele, sem abrir a descrição.
  - `IUiDropTarget ExternalDrop { set; }`, ligado ao `userData` do `ScrollView` da grade: aceita `StorageDragPayload`.
- **`InventoryBinder` ganha:** `public void Show()` (abre sem alternar, FR-14), `internal ItemDatabase Items` e `internal ItemIconCache Icons` (o armazém não carrega os dados de novo), `public void ShowItemDescription(int key, uint itemId, bool identified, int refine, in ItemCards cards, bool equipment)` (para a descrição de item guardado; a chave é `1000 + índice do armazém`, fora das do inventário `2..201`, da barra `-itemId` e do equipamento da SPEC-0027) e `internal InventoryView View`, que já existe.
- **`StorageBinder`** (§4.7) assina `InventoryBinder.View.AltRightClicked` e liga o alvo do inventário.

### 4.6 Base de janelas (FR-1, FR-2, FR-15)

```csharp
// Uninarok.UI
public sealed class UiWindow
{
    public string Title { get; set; }          // o Label window-title
    public Func<bool> CloseGuard { get; set; } // nulo ou true: fecha; false: o pedido de fechar é recusado
}
public sealed class UiWindowManager
{
    public bool TryClose(UiWindow window);     // respeita CloseGuard
}
```

- O X (`CloseRequested`) e o `Esc` (`CloseFront`) passam por `TryClose`; `Close` e `CloseAll` fecham sempre (saída do mundo). `CloseFront` devolve verdadeiro mesmo quando a guarda recusa, para o `Esc` não cair no menu do jogo. Janela sem guarda: nada muda (PLAN-0018 §4.1).
- O armazém principal usa a guarda para pedir `RequestClose()` e devolver falso: a janela só fecha no `0x00F8` (FR-2). **A janela de filtro não tem guarda:** X e `Esc` a fecham na hora (FR-15), e o armazém continua aberto. Com uma janela de filtro à frente, o `Esc` fecha só ela.

### 4.7 Ligação (FR-1 a FR-3, FR-8, FR-9, FR-11, FR-14, FR-15)

```csharp
// Uninarok.World.UI
[DefaultExecutionOrder(973)]
public sealed class StorageBinder : MonoBehaviour
{
    public WorldBootstrap World; public UiRoot Root; public InventoryBinder Inventory;
    public StyleSheet Style;        // Storage.uss
    public StorageSkin Skin;        // Data/UI/StorageSkin.asset
    public InventorySkin InventorySkin;
    public VisualTreeAsset WindowTree;   // UI/Storage/StorageWindow.uxml
    public VisualTreeAsset FilterTree;   // UI/Storage/StorageFilterWindow.uxml
    public VisualTreeAsset RowTree;      // UI/Storage/StorageRow.uxml
}
```

- **Abrir (FR-1, FR-14):** assina `Session.Storage.Opened`. Cria a janela na primeira abertura (como o inventário), `windows.Open`, e chama `Inventory.Show()`. O título é `Storage.Name`. Fechar: `Closed` fecha a janela principal e **todas as de filtro** com `windows.Close` (o inventário fica como está).
- **Filtros (FR-15):** `FilterRequested(tab)` cria (uma vez por aba, num dicionário, até 8) ou reabre a `StorageFilterView` da aba; clicar de novo com ela aberta a traz para a frente. As janelas de filtro ligam os mesmos eventos da lista principal aos mesmos métodos de guardar, retirar e descrever abaixo.
- **`LateUpdate`:** com as janelas abertas, `Refresh()` de cada uma; compara as referências de `Inventory.Items` e `Inventory.Icons` e chama `SetData`/`model.SetInfo(new ItemDatabaseInfo(items))` quando mudam.
- **Guardar (FR-8):** soltar `ItemDragPayload` na lista do armazém (principal ou filtro), ou `Alt` + direito no inventário (`FR-9`, pilha inteira, sem caixa). Pilha de 1: direto. Mais de 1: `Root.Dialogs.Amount(item.Amount, ok, null, initial: item.Amount)`; no OK relê o índice e, com o mesmo `ItemId`, `Storage.Put(index, min(valor, atual))`. Cancelar não envia.
- **Retirar (FR-8, FR-9):** soltar `StorageDragPayload` na grade do inventário, ou `Alt` + direito no item do armazém (qualquer das janelas). Mesma caixa e mesma releitura, com `Storage.Take`.
- **Descrição (FR-5):** direito sem modificador chama `Inventory.ShowItemDescription(1000 + índice, ...)` com os dados da entrada.
- **Fechar (FR-2):** `Window.CloseGuard = () => { Storage.RequestClose(); return false; }` na janela principal; o botão `Fechar` (`CloseClicked`) chama `RequestClose()`. O `Esc` e o X chegam à guarda pela base (§4.6).
- Teclas: nenhuma tecla abre o armazém; só o servidor (spec §6). O `Esc` é o da base. A busca focada bloqueia atalhos pelo `UiWorldBinder.HotkeysAllowed`, como nas outras janelas.
- `OnDestroy`: solta as assinaturas. Os dados de item são do `InventoryBinder` e não são liberados aqui.

### 4.8 Dados e imagens (FR-1, FR-4, FR-7, FR-13, FR-15)

```csharp
// Uninarok.World.UI
public sealed class StorageSkin : ScriptableObject
{
    public Sprite[] Tabs = new Sprite[8];      // coluna de abas com a aba selecionada, na ordem de StorageTab
    public Sprite[] Filters = new Sprite[8];   // ícones dos 8 botões de filtro, na mesma ordem
    public Sprite Book, Search, EmptyRow;      // livro do contador, lupa, marcador de linha vazia
}
```

- **Sem dados novos de item.** O calçado vem de `InventoryItem.Location` (§4.2); não há `PetArmor`, nem mudança em `ItemTableAsset`, `ItemDatabase` ou `RoItemDb`, e o asset de itens não é reimportado.
- `RoStorageSkinImporter` (`Tools > Ragnarok > UI > Storage skin`, listado em `docs/editor-tools.md`) gera `Data/UI/StorageSkin.asset`. Candidatas, **pelo nome e a conferir na tarefa**: `texture/유저인터페이스/basic_interface/tab_itm_ex_*` para a coluna de abas (o importador do inventário a descreve assim; a tarefa confere se são 8 imagens ou 7); as do botão de filtro, livro, lupa e marcador de linha ficam por achar na `data.grf` (a tarefa lista as candidatas pela imagem de referência). Peça ausente: nula, um `LogWarning`, e a janela usa o estilo simples. **Nenhuma imagem de título, rodapé de moldura, X ou fundo de slot é importada aqui:** vêm do `UiSkin` e do `InventorySkin`.

### 4.9 Docs e dev (FR-1)

- Nenhum código de dev novo: `@storage 1` na linha dev usa o caminho `@` que já existe (chat para o servidor, SPEC-0010 FR-20) e vale só em build de desenvolvimento, como as demais. `docs/devtools-commands.md` ganha uma linha de `@storage` (abre o armazém; exige grupo com o comando, spec §6), no mesmo commit do código da janela.
- `docs/editor-tools.md`: a linha do menu da skin do armazém.
- Referência de pacotes: docs e `INDEX.md` no mesmo commit de cada pacote.

## 5. Threading e ciclo de vida

Satisfaz FR-1 a FR-3, FR-6, FR-15 e o critério de alocação da spec §5.

- Tudo na thread principal (dispatcher da sessão).
- `OwnStorage` vive com a `WorldSession`; fecha em `EndMap` e zera em `Reset`. Modelos e vistas vivem com o `StorageBinder`; as janelas de filtro são criadas sob demanda e fechadas junto do armazém.
- Parado, 600 itens, janelas abertas: comparação de versões e inteiros, 0 B por quadro. Alocação aceita (cold): listas decodificadas, nome do armazém, criação das vistas, ordenação e busca ao mudar, caixa de quantidade, tooltip e descrição.
- O pool de linhas de cada lista vai até 600; criado sob demanda, nunca destruído.

## 6. Plano de testes

Satisfaz FR-1 a FR-15. Nenhum precisa de servidor nem dos dados do cliente (cliente falso, bytes sintéticos, prefs e dados de item em memória). Rodar só os testes da tarefa.

**Test-first:** pacotes, `OwnStorageTests`, `StorageWindowModelTests`, guarda de fechamento em `UiWindowManagerTests`, `OwnInventoryTests` (`Drop`).

| Teste | Tipo | Cobre |
|---|---|---|
| `PacketSizeTests`, `PacketDecodeTests`, `OutgoingTests` (ampliados): `0x0B44` de 58 bytes com cartas e refino, `0x00F6`, `0x00F8`, `0x0364`, `0x0365`, `INVENTORY_START.Name` | EditMode | §4.1 |
| `OwnStorageTests`: listas entre `0x0B08` e `0x0B0B` sobem `Version` uma vez; abre só no `0x00F2` com lista; armazém da guild (sem lista) é fechado na hora; `0x0B44` grava e soma; `0x0B44` herda o local de equipar da lista ou do `Put`, 0 se desconhecido; `0x00F6` subtrai, remove, ignora quantidade 0; `Count` e `Limit` só do `0x00F2`; `Put` e `Take` enviam os bytes certos e não mudam o estado; fora de jogo, fechado ou índice vazio não envia; `0x00F8`, `EndMap` e `Reset` fecham e soltam a trava; `ActionLock.Storage` liga e solta; `Drop` do inventário recusado com o armazém aberto | EditMode | FR-1 a FR-4, FR-7, FR-8, FR-10 |
| `OwnNpcDialogTests` (ajustado): `0x00F2` deixa de enviar `0x0193` no tratador do diálogo | EditMode | §4.2 |
| `StorageWindowModelTests`: cada tipo na aba certa (poção, faca, bota por `Location`, flecha, carta, ovo e acessório de pet em Armaduras, cash, sombrio); `ForTab` fixa a aba e ignora `SelectTab` e `SetSearch`; busca sem diferença de maiúsculas, em todas as abas, e voltar à aba ao limpar; A-Z, Z-A e volta ao padrão; limites de linhas; prefs ilegíveis; versão estável quando nada muda | EditMode | FR-4, FR-6, FR-11 a FR-13, FR-15 |
| `UiWindowManagerTests` (ampliado): guarda recusa X e `Esc` sem fechar, `CloseFront` devolve verdadeiro, `Close` e `CloseAll` fecham, janela sem guarda como antes; `UiWindow.Title` | EditMode | FR-2, FR-15 |
| `RoStorageSkinImporterTests` (imagens sintéticas; peça ausente fica nula) | EditMode | FR-4 |
| `StoragePlayTests`: servidor abre, janela e inventário abrem (inventário já fechado); título é o nome recebido; X, botão `Fechar` e `Esc` enviam `0x0193` e a janela só fecha no `0x00F8`; 8 abas, ordem, uma linha por item e marcadores vazios; busca pela lupa e pelo campo; lista suspensa de ordem; rodapé `n/600`; redimensionar de 8 a 20 sem mudar a largura; rolagem; tooltip; botão direito abre a descrição | PlayMode | FR-1, FR-2, FR-4 a FR-7, FR-12 a FR-14 |
| `StorageFilterPlayTests`: cada um dos 8 botões abre a janela só com a categoria; X e `Esc` fecham só a de filtro; fechar o armazém (`0x00F8`) fecha todas; tooltip, descrição, retirar por arrasto, `Alt` + direito e guardar por arrasto na janela de filtro | PlayMode | FR-15 |
| `StorageDragPlayTests`: guardar 5 de 20 por arrasto com caixa já em 20 e cancelar; retirar; `Alt` + direito nos dois lados sem caixa; recusa do servidor (nada muda); soltar fora do armazém não faz nada | PlayMode | FR-8 a FR-10 |
| `InventoryPlayTests`, `InventoryDragPlayTests` (existentes): rodar uma vez ao fim da F4 (acréscimos aditivos), sem mudança de resultado | PlayMode | §4.5 |
| `StorageAllocationPlayTests`: 600 itens, janela principal, uma de filtro e inventário parados, 0 B | PlayMode | spec §5 |

O visual comparado ao cliente original e o roteiro em build de desenvolvimento no Hercules local (spec §5) são do responsável.

## 7. Migração e compatibilidade

Satisfaz FR-1 a FR-15.

| Fase | Conteúdo | Depende |
|---|---|---|
| F1 | Pacotes, `INVENTORY_START.Name`, docs e `INDEX.md` | nada |
| F2 | `OwnStorage`, `ActionLock.Storage`, `WorldSession`, `Drop` barrado, remoção do `OnStorage` do `OwnNpcDialog` | F1 |
| F3 | `UiWindow.Title`/`CloseGuard`, `UiWindowManager.TryClose`; `RoStorageSkinImporter` | nada |
| F4 | `AltRightClicked`, `ExternalDrop` e métodos novos do `InventoryBinder` (aditivos) | F3 |
| F5 | `StorageWindowModel`, `StorageListView`, `StorageView`, UXML/USS, `StorageBinder` (janela principal) | F2, F3, F4 |
| F6 | `StorageFilterView`, `StorageFilterWindow.uxml`, botões de filtro no binder | F5 |
| F7 | Cena `Bootstrap`, docs de dev e de editor, alocação, verificação no Hercules local | F6 |

- **Arquivos compartilhados** (ONDA-1 §9): `PacketIds.cs`, `INDEX.md`, `WorldSession.cs`, `ActionLock.cs`, `OwnNpcDialog.cs` (PLAN-0028), `InventoryView.cs`, `InventoryBinder.cs`, `OwnInventory.cs`, `UiWindow.cs`, `UiWindowManager.cs`, cena. Acrescentar sem renomear.
- **SPEC-0028:** o armazém deixa de ser fechado na hora; o PLAN-0028 §4 já previa que a 0030 remove o tratador. Fora de `invType` 2 (guild), o comportamento antigo se mantém.
- **SPEC-0026:** `Drop` passa a recusar com o armazém aberto; o `InventoryView` só ganha um evento e um alvo de soltar, sem refatoração.
- **SPEC-0018:** `CloseGuard` e `Title` são acréscimos; janelas existentes não mudam.
- **rAthena:** mesmos IDs e layouts para 20220406; ver S5 (`0x00F6` com quantidade 0) e S7 (guild). Armazéns premium não são tratados (fora de escopo).
- Docs no mesmo commit do código: pacotes, `devtools-commands.md`, `editor-tools.md`.

## 8. Decisões

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | O título, o X e o rodapé de moldura vêm do `UiWindow` com `root.Skin`, iguais aos do inventário, nas duas janelas | Imagens de título próprias do armazém: o `UiSkin` já dá a toda janela as peças `skill_upbar_*` e `skill_botbar_*`; trocá-las quebraria a regra base-wide da SPEC-0019 |
| D2 | `OwnStorage` separado do `OwnInventory` | Um único dono dos dois: o índice do fio é outro (S2) e o armazém tem ciclo de vida de abrir e fechar |
| D3 | Reusar `InventoryItem` como entrada do armazém | Struct própria: mesmos campos, mais código e dois conversores nas vistas |
| D4 | O armazém só abre no `0x00F2` depois das listas; sem lista, é fechado na hora | Abrir no `0x0B08`: a janela abriria pela metade e o armazém da guild (S7) abriria uma janela de pessoal |
| D5 | Sem estado otimista: nada muda até `0x0B44`, `0x00F6` ou `0x07FA` | Mover na hora e desfazer na recusa: a recusa não tem pacote próprio (S5) |
| D6 | `Count` e `Limit` só do `0x00F2` | Contar as entradas: o número deixaria de ser o do servidor (FR-7), e somar a uma pilha não deve mudá-lo (S3) |
| D7 | `CloseGuard` na base, em vez de a janela esconder o X | Remover o X: a spec o pede; fechar na hora e reabrir se não confirmar: a janela piscaria |
| D8 | **Não** extrair `ItemGridView` do `InventoryView`: a lista é de uma linha por item, sem colunas, e tem pool, tooltip e arrasto próprios (`StorageListView`), reusando só `InventorySlotView` e `InventorySlot.uxml` para o ícone e a quantidade. Isso também dispensa mexer no código implementado da SPEC-0026 | Extrair a grade (decisão anterior, aceita só se ainda servisse): a grade de 9 colunas de slots não serve a uma lista de linhas; extrair um pedaço comum (pool + callbacks) obrigaria a refatorar o inventário e rodar seus testes antes e depois por pouco reuso |
| D9 | Tipo no fio para as abas; calçado pelo bit `EQP_SHOES` do `InventoryItem.Location`; ovo e acessório de pet juntos em Armaduras (FR-4) | `PetArmor` no asset, importador e `RoItemDb` para separar ovo e acessório: a spec os põe na mesma aba, então não há o que separar e dispensa reimportar os itens. Local de equipar vindo do `item_db.conf`: o fio já o traz nas listas |
| D10 | Local de equipar do `0x0B44` por `_locations[ItemId]` (listas e `Put`) | Item sem local no `0x0B44` cair em Armaduras: o calçado recém-guardado apareceria na aba errada; pedir a lista de novo: o servidor não tem pedido para isso |
| D11 | Uma linha por item, 12 linhas padrão e máximo de 20 (das imagens; o mínimo de 8 é palpite), largura fixa no USS | Grade de 9 colunas (plano anterior): a spec e a imagem pedem lista |
| D12 | Busca (campo e lupa) e ordem (`DropdownField`) no rodapé, em controles simples do UI Toolkit, sem imagem do cliente além de livro, lupa e filtros | Barra no alto do corpo: a imagem põe os controles no rodapé; botão que alterna a ordem: a spec pede lista suspensa |
| D13 | Guardar pela lista como alvo de arrasto; retirar pelo alvo na grade do inventário | Alvo em toda a janela de inventário: as abas do inventário já são alvos e recusariam, e o arrasto não sobe até a janela |
| D14 | `Alt` + direito do inventário dispara só `AltRightClicked`, sem abrir a descrição | Abrir a descrição e guardar juntos: o gesto da spec é de mover |
| D15 | Janela de filtro: mesma `StorageListView` e `StorageWindowModel.ForTab` (aba fixa), um id por categoria, sem `CloseGuard` | Janela só de leitura: a spec a quer completa; um segundo modelo de dados: duplicaria o estado, e os dois modelos já leem o mesmo `OwnStorage`; filtro que troca a aba da principal: a spec pede outra janela |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| `tab_itm_ex_*` pode não ter as 8 imagens esperadas ou outro nome; as imagens de filtro, livro, lupa e marcador não têm nome conhecido | Conferir na tarefa contra a imagem de referência; fallback de estilo simples; o responsável confirma o visual |
| Aba `Kafra` ("itens de cash"): o fio só marca o tipo 18; item de cash comum (tipo 2) cairia em `Item` | A confirmar no jogo; se preciso, dado no importador |
| Local de equipar ausente no `0x0B44` (S3): item guardado por outro meio durante a sessão cai em Armaduras | Aceito (D10); corrige-se ao reabrir; o servidor não tem como reenviar |
| Equipamento sombrio e calçado sombrio ficam em Armaduras (FR-4, "a confirmar") | O responsável confirma no jogo; é uma linha em `TabOf` |
| 12 linhas padrão, o máximo de 20, 32 px por linha e a largura vêm das imagens, não da spec | O responsável ajusta no jogo; são constantes |
| `@storage` sem grupo, ou o servidor recusa abrir com o personagem em estado impedido | Do servidor; verificar com o grupo certo no `conf/groups.conf` |
| Troca de mapa: o `0x00F8` ao carregar (S6) pode chegar depois do `EndMap` | `Close` é idempotente; `0x00F8` sem armazém aberto é ignorado |
| Hercules com `client_sort_storage` ligado manda a lista ordenada por item | A ordem exibida é a do servidor (FR-12 padrão); sem efeito no cliente |
| Várias janelas de filtro abertas multiplicam o pool (até 9 listas) | Pool sob demanda e só o necessário (`max(Rows, Count)`); alocação medida em `StorageAllocationPlayTests` |

## 10. Rastreabilidade

| FR | Seções |
|---|---|
| FR-1 | 1, 2, 4.1, 4.2, 4.4, 4.6, 4.7, 4.8, 4.9, 6, 8 (D1, D4) |
| FR-2 | 2, 4.1, 4.2, 4.4, 4.6, 4.7, 6, 8 (D7) |
| FR-3 | 1 (S7), 4.2, 6 |
| FR-4 | 1 (S8), 4.2, 4.3, 4.4, 4.8, 6, 8 (D9, D10) |
| FR-5 | 1 (S1, S2), 4.1, 4.2, 4.4, 4.5, 4.7, 6, 8 (D8, D11) |
| FR-6 | 4.3, 4.4, 5, 6, 8 (D11) |
| FR-7 | 1 (S3), 4.1, 4.2, 4.4, 6, 8 (D6) |
| FR-8 | 1 (S3, S4), 4.1, 4.2, 4.5, 4.7, 6, 8 (D13) |
| FR-9 | 4.4, 4.5, 4.7, 6, 8 (D14) |
| FR-10 | 1 (S3 a S5), 4.2, 6, 8 (D5) |
| FR-11 | 4.3, 6 |
| FR-12 | 4.3, 4.4, 6, 8 (D12) |
| FR-13 | 4.3, 4.4, 4.8, 6, 8 (D12) |
| FR-14 | 4.5, 4.7, 6 |
| FR-15 | 2, 4.3, 4.4, 4.6, 4.7, 4.8, 5, 6, 7 (F6), 8 (D15) |
