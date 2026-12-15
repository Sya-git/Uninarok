# PLAN-0026: Janela de inventário

| Implements | [spec.md](spec.md) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: janelas, arrasto de ícone, `Esc` e input do [PLAN-0018](../0018-ui-windows/plan.md); barra de atalhos do [PLAN-0020](../0020-hotbar/plan.md) (§4.2 a §4.8); divisão de donos em [ONDA-1.md](../ONDA-1.md) (normativo). Pacotes: [INDEX.md](../0001-networking-core/Packets/INDEX.md) e [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md). Caminhos relativos a `Uninarok-client/Assets/`, salvo indicação.

## 1. Restrições e premissas

Base para FR-1 a FR-20.

- **Pré-requisitos implementados:** tarefa base (ONDA-1 §0), SPEC-0015 (`OwnSkillUse`), SPEC-0018 (`UiWindow`), SPEC-0021 (`ItemDatabase`, `ItemIconCache`, `ItemAdded`) e SPEC-0023 (`UiDialogs`, `UiRoot.ModalLayer`, `UiRoot.Keyboard`). A SPEC-0022 **não** está: os atalhos usam `UiWorldBinder.HotkeysAllowed`. A SPEC-0028 não é pré-requisito.
- UI Toolkit; Unity API só na thread principal; nenhuma biblioteca nova. Arquivos do RO só pela biblioteca GRF, nos importadores.
- A interface não envia pacotes: o inventário é do jogo (`OwnInventory`), a janela e a barra o mostram e repassam pedidos (spec §6).
- **Fatos do Hercules** (`Hercules-2026.09/src/map`, `db/re`; onde indicado, do rAthena `rathena-master`, só por leitura):

| # | Fato | Onde |
|---|---|---|
| H1 | A cada `LoadEndAck`, refresh e reparo: `0x0B08`, `0x0B09`, `0x013C`, `0x0B39`, `0x0B0B`. Lista vazia é omitida; só `invType` 0 é o inventário | `clif.cpp` 3067-3138, 11214 |
| H2 | `0x0B18` e `0x0ADE` saem em `pc_authok` (o cliente já está em `LoadingMap`). Limite = 100 + expansão; máximo 200 | `pc.cpp` 1394-1396, `clif.cpp` 3379, `mmo.h` 185-192 |
| H3 | Uso: `0x01C8` com a quantidade **restante** (o `delitem` não envia nada); o ack de sucesso vai para a área; recusa vem com quantidade 0 | `pc.cpp` 5472-5508, `clif.cpp` 4396 |
| H4 | `0x0999` (vestir) e `0x099A` (retirar): resultado 0 é sucesso. Munição vestida é avisada por `0x013C` | `clif.h` 505-526, `clif.cpp` 4147 |
| H5 | `0x0907`/`0x0908`: tipo 0 = favorito, 1 = normal | `clif.cpp` 20973-21084 |
| H6 | `0x0A35` gasta `611` ou `12325` (`0x07FA`) e responde `0x0179` com resultado 0. Sem lupa, nada | `clif.cpp` 14173, `pc.cpp` 12519, `skill.cpp` 18100 |
| H7 | Lupa (`611`, `12325`) no uso por `0x0439`: roda `itemskill MC_IDENTIFY,1`, que envia `0x0147`. A lista `0x0177` só vem depois que o cliente pede a skill (`0x0438` no próprio). **Quando a lupa é gasta:** Hercules, no uso (`IT_USABLE`: `0x01C8` já com quantidade - 1); rAthena, no pedido da skill (`DelayConsume`: `0x01C8` com a quantidade igual, depois `0x07FA`). Nos dois, antes da lista: cancelar não a devolve, e sem item não identificado ela se perde sem lista | `db/re/item_db.conf` 1293; `script.cpp` 12081; `pc.cpp` 5474-5508. rAthena: `item_db_usable.yml` 1186; `pc.cpp` 6529; `skill.cpp` 8283-8306 |
| H8 | `0x0178` com índice -1 cancela a lista e libera o personagem. Hercules responde `0x0179` (índice `0xFFFF`, resultado 1); rAthena não responde nada | `clif.cpp` 14152; rAthena `clif.cpp` 13428 |
| H11 | Pela skill aprendida, o SP é gasto quando a lista é enviada; pela lupa, não há SP. Sem item não identificado, nada é enviado | `skill.cpp` 8469-8478, 17104-17115; rAthena `itemappraisal.cpp` |
| H12 | Com a lista aberta o servidor recusa usar item, usar skill e falar com NPC; andar é aceito. Troca de mapa e morte descartam a lista no servidor | `clif.cpp` 6890-6892, 11850, 13548; `unit.cpp` 2762; `pc.cpp` 8019 |
| H13 | `MC_IDENTIFY` não devolve pacote de uso de skill: o watchdog do `OwnSkillUse` pediria de novo | `skill.cpp` 8469-8479 |
| H9 | Tipo no fio: arma = **5**; armadura, ovo e acessório de pet = **4**; os demais são o `item_types` do servidor | `clif.cpp` 109-133 |
| H10 | Peso em `0x00B0`: variáveis 24 (atual) e 25 (máximo), em décimos da unidade mostrada | `clif.cpp` 3603, `map.h` 534 |

- **O que já existe:**

| Necessidade | Situação |
|---|---|
| `0x0B09`, `0x0B39`, `0x0B41`, `0x00AF`, `0x0363` | structs existem; as listas e o `0x0B41` pulam campos que esta spec precisa |
| `0x0439`, `0x0ADE`, `0x0B18` | só o doc e o tamanho |
| Uso de skill (`0x0438`, `OwnSkillUse`) | existe; só para skill aprendida, com watchdog de resposta (H13) |
| Demais pacotes do §4.1 | só o tamanho |
| Inventário no cliente | só o `DevInventory` (removido aqui) |
| Atalhos de item | `OwnHotkeys` guarda as entradas; `HotbarModel` as mostra vazias |
| Cores `^RRGGBB` | `RoSkillClientTables.ToRichText` (importador) |

## 2. Arquitetura

Satisfaz FR-1 a FR-20.

```mermaid
flowchart LR
    Srv["servidor"] --> Inv["OwnInventory<br/>(Uninarok.World)"]
    Inv -- "pedidos" --> Srv
    Srv --> Status["OwnStatus: peso"]
    Inv --> Model["InventoryWindowModel"]
    Prefs["IInventoryPrefs"] <--> Model
    Model --> View["InventoryView"]
    Status --> View
    Data["ItemDatabase, ItemIconCache (0021)"] --> View
    Data --> Desc["ItemDescriptionWindow"]
    Inv -- "0x0147: usar Identificar" --> Skill["OwnSkillUse"]
    Skill -- "0x0438" --> Srv
    Inv -- "lista 0x0177" --> Ident["IdentifyWindow"]
    Ident -- "escolher, cancelar" --> Inv
    Binder["InventoryBinder"] --> Ident
    Binder --> Model
    Binder --> View
    Binder --> Desc
    View -- "usar, vestir, largar, favoritar, identificar" --> Inv
    View -- "ItemDragPayload" --> Bar["HotbarView"]
    Bar --> Hot["HotbarModel / OwnHotkeys"]
    Hot -- "usar, contar" --> Inv
```

## 3. Assemblies e arquivos

Satisfaz FR-1 a FR-20. Nenhum assembly novo.

| Assembly | Arquivo | Mudança |
|---|---|---|
| `Uninarok.Networking` | `Scripts/Networking/Runtime/Data/ItemCards.cs` (novo); `Packets/In/Map/`, `Packets/Out/Map/`, `PacketIds.cs` | §4.1 |
| `Uninarok.World` | `Scripts/World/Inventory/OwnInventory.cs`, `InventoryItem.cs`, `InventoryWindowModel.cs`, `IInventoryPrefs.cs` (novos) | §4.2, §4.4 |
| | `WorldSession.cs`, `Combat/OwnStatus.cs` | §4.2, §4.3 |
| | `Skills/OwnSkillUse.cs` | §4.11 |
| | `Hotkeys/OwnHotkeys.cs`, `HotbarModel.cs`, `HotbarSlot.cs` | §4.8 |
| `Uninarok.UI` | `Scripts/UI/UiResizer.cs` (novo), `UiWindow.cs`; `UiDialogs` (arquivo da 0023) | §4.5 |
| `Uninarok.World.UI` | `InventoryView.cs`, `InventorySlotView.cs`, `InventoryBinder.cs`, `InventorySkin.cs`, `ItemDescriptionWindow.cs`, `IdentifyWindow.cs`, `ItemDragPayload.cs`, `PlayerPrefsInventoryPrefs.cs` (novos); asmdef ganha `Uninarok.ClientData` | §4.6, §4.7 |
| | `HotbarView.cs`, `HotbarSlotView.cs`, `HotbarTooltip.cs`, `HotbarBinder.cs` | §4.8 |
| `Uninarok.ClientData` | `ItemDatabase` e o asset (da 0021) | §4.9 |
| `Uninarok.RoImport.*` | importador de itens (da 0021); `Editor/RoImport/Core/RoColorCodes.cs` (novo, extraído de `RoSkillClientTables`); `Editor/RoImport/Editor/Ui/RoInventorySkinImporter.cs` (novo) | §4.9 |
| `Uninarok.World.View` | `WorldInputActions.inputactions` | ação `World/InventoryWindow` |
| `Uninarok.World.Dev` | remove `DevInventory.cs`; `DevCommandLine.cs`, `WorldDebugView.cs` | §4.10 |
| Assets | `UI/Inventory/` (`Inventory.uss`, `InventoryWindow.uxml`, `InventorySlot.uxml`, `ItemDescriptionWindow.uxml`, `ItemDescriptionLine.uxml`, `IdentifyWindow.uxml`, `IdentifyRow.uxml`); `Data/UI/InventorySkin.asset` (gerado); cena `Bootstrap` | |

## 4. Contratos

### 4.1 Pacotes (FR-4 a FR-10, FR-13, FR-15 a FR-17)

Um arquivo e um doc por pacote; constante e linha do `INDEX.md` na posição ordenada por ID. Nomes próprios; o nome do Hercules vai no doc.

| ID | Struct | Tamanho | Campos lidos ou escritos |
|---|---|---|---|
| `0x013C` | não implementado | 4 | a janela não precisa saber da munição vestida (FR-4) |
| `0x0147` | `ITEM_SKILL` (in) | 39 | `ushort skillId`, `uint type`, `ushort level`; SP, alcance, nome e o byte final são pulados |
| `0x0177` | `IDENTIFY_LIST` (in) | var | `ushort[] indices` |
| `0x0178` | `IDENTIFY_SELECT` (out) | 4 | `short index` (-1 cancela) |
| `0x0179` | `IDENTIFY_ACK` (in) | 5 | `index`, `result` |
| `0x01C8` | `USE_ITEM_ACK` (in) | 15 | `index`, `itemId`, `accountId`, `amount`, `result` |
| `0x0439` | `USE_ITEM` (out) | 8 | `index`, `accountId` |
| `0x07FA` | `ITEM_DELETE` (in) | 8 | `reason`, `index`, `amount` |
| `0x0907` | `MOVE_ITEM_FAVORITE` (out) | 5 | `index`, `byte type` (H5) |
| `0x0908` | `ITEM_FAVORITE_ACK` (in) | 5 | `index`, `type` |
| `0x0998` | `EQUIP_ITEM` (out) | 8 | `index`, `uint location` |
| `0x0999` | `EQUIP_ITEM_ACK` (in) | 11 | `index`, `location`, `viewSprite`, `result` |
| `0x099A` | `UNEQUIP_ITEM_ACK` (in) | 9 | `index`, `location`, `result` |
| `0x0A35` | `ONECLICK_IDENTIFY` (out) | 4 | `index` |
| `0x0ADE` | `OVERWEIGHT_PERCENT_INFO` (in) | 6 | `uint percent` |
| `0x0B08` | `INVENTORY_START` (in) | var | `invType`; o nome é pulado |
| `0x0B0B` | `INVENTORY_END` (in) | 4 | `invType`, `flag` |
| `0x0B18` | `INVENTORY_EXPANSION_INFO` (in) | 4 | `short expansion` |

Campos acrescentados a structs existentes (docs atualizados no mesmo commit):

- `ItemCards` (`Networking.Data`, doc em `docs/data/`): quatro `uint`, indexador, `bool Special` (os 16 bits baixos de `Card0` são `0x00FF`, `0x00FE` ou `0xFF00`: item forjado, criado ou de pet, não são cartas). Sem alocação.
- `INVENTORY_LIST_NORMAL.Item`: `Location`, `Cards`, `Identified`, `Favorite` (bits 0 e 1 do byte de flags).
- `INVENTORY_LIST_EQUIP.Item`: `Cards`, `Refine`, `Identified`, `Damaged`, `Favorite` (bits 0, 1 e 2).
- `ITEM_PICKUP_ACK`: `Damaged`, `Cards`, `Location`, `Favorite`. O `Refine` já vem da 0021.

### 4.2 `OwnInventory` (FR-4 a FR-7, FR-10, FR-11, FR-13, FR-15, FR-16, FR-17)

```csharp
// Uninarok.World
public readonly struct InventoryItem
{
    public readonly ushort Index;          // índice do servidor (slot + 2); é a ordem (FR-5)
    public readonly uint ItemId;
    public readonly byte Type;             // tipo no fio (H9)
    public readonly ushort Amount;
    public readonly bool Identified, Damaged, Favorite;
    public readonly byte Refine;
    public readonly ItemCards Cards;
    public readonly uint Location, WornAt; // onde pode e onde está vestido (0: não)
    public bool Usable { get; }            // tipo 0, 2, 11, 12, 18
    public bool Equippable { get; }        // tipo 4, 5, 10
    public InventoryTab Tab { get; }       // Fav se favorito; senão pelo tipo
    public bool Listed { get; }            // false: vestido e não é munição (FR-4)
}
public enum InventoryTab : byte { Item, Equip, Etc, Fav }

public sealed class OwnInventory
{
    public const int FirstIndex = 2, Capacity = 200, BaseLimit = 100;
    internal OwnInventory(WorldSession session, INetworkClient client, NetworkFlow flow);
    public int Version { get; }
    public int Count { get; }              // entradas ocupadas, vestidas inclusive (FR-17)
    public int Limit { get; }              // BaseLimit + expansão
    public int OverweightPercent { get; }  // 0: o servidor ainda não disse
    public bool TryGet(ushort index, out InventoryItem item);
    public int CountOf(uint itemId);       // soma, vestidos inclusive (FR-19)
    public event Action<ushort> Added;     // só de ITEM_PICKUP_ACK com sucesso (FR-7)

    public bool Use(ushort index);
    public bool Equip(ushort index);
    public bool Activate(ushort index);    // Use ou Equip conforme o tipo (FR-10)
    public bool ActivateItem(uint itemId); // menor índice que serve (FR-20)
    public bool Drop(ushort index, ushort amount);
    public bool SetFavorite(ushort index, bool favorite);
    public bool Identify(ushort index);    // um clique, 0x0A35 (FR-15)

    public IReadOnlyList<ushort> IdentifyList { get; }   // nulo: nenhuma lista aberta (FR-16)
    public event Action IdentifyChanged;                 // lista recebida, trocada ou encerrada
    public bool ChooseIdentify(ushort index);            // 0x0178; só índice da lista; encerra a lista
    public void CancelIdentify();                        // encerra; em jogo, envia 0x0178 com -1
    internal void DiscardIdentify();                     // encerra sem enviar (fim do mapa, D15)

    internal void Register(Subscriptions subscriptions);
    internal void Reset();
}
```

Tipo para aba (H9): `Item` = 0, 2, 11, 12, 18; `Equip` = 4, 5; `Etc` = o resto (1, 3, 6, 10 e desconhecidos).

**Estado:** array fixo por índice (2 a 201); índice fora da faixa: ignorado, um `LogWarning`.

| Evento | Efeito |
|---|---|
| `0x0B08` `invType` 0 | esvazia e entra em modo lista; `Version` **não** muda |
| `0x0B09`/`0x0B39` com `ListType` 0 | grava as entradas; fora do modo lista, `Version` sobe |
| `0x0B0B` `invType` 0 | sai do modo lista; `Version` sobe uma vez (sem estado parcial na tela) |
| `0x0B41` sucesso | soma se o índice tem o mesmo item, senão grava; `Added` |
| `0x00AF`, `0x07FA` | subtrai; zerou, remove. Quantidade 0 (recusa do `drop`): nada |
| `0x01C8` | só se `accountId` é o próprio e `result != 0`: quantidade = `amount`; 0 remove |
| `0x0999`, `0x099A` | `result == 0`: `WornAt` = local, ou 0 |
| `0x0908` | `Favorite = type == 0` |
| `0x0179` | `result == 0`: `Identified = true`; resultado diferente (o índice `0xFFFF` do cancelamento, H8) é ignorado sem aviso |
| `0x0147` | skill 40 (`MC_IDENTIFY`): `session.SkillUse.UseFromItem(skillId, level)` (§4.11). Outra skill: um `Log`, nada é enviado |
| `0x0177` | grava `IdentifyList` (substitui a anterior) e dispara `IdentifyChanged` (§4.11) |
| `0x0B18`, `0x0ADE` | `Limit`, `OverweightPercent` |

Mudança de refino chega como remoção mais inclusão: nenhum tratamento extra.

**Pedidos:** só em jogo e com o índice ocupado; senão `false`, sem envio. O estado só muda na resposta do servidor (recusa não muda nada, FR-10).

- `Use`: `Usable`; a lupa (`611`, `12325`) é um consumível como os outros, pela janela e pela barra (§4.11).
- `Equip`: `Equippable`, identificado, não danificado, não vestido; envia `Location`.
- `Drop`: `amount` entre 1 e `Amount`; delega a `session.Own.DropItem` (que já checa `CanAct` e envia `0x0363`); o `OwnInventory` é o único chamador (D3).
- `Identify`: só item não identificado; sem lupa o servidor não responde (FR-15, H6).
- `ActivateItem`: menor índice com o `itemId` que é usável, ou vestível agora. Nenhum: `false`.

**`WorldSession`:** só quatro linhas (as três da ONDA-1 §6 mais a da D15): criar `Inventory`, `Inventory.Register(_subscriptions)` em `Subscribe()`, `Inventory.Reset()` junto de `Hotkeys.Reset()` e `Inventory.DiscardIdentify()` junto de `NpcDialog.Close()` em `EndMap`, depois da guarda de modelo nulo (o `BeginMap` passa por ali sem mundo, e a lista que chega durante o carregamento fica). A propriedade é `public OwnInventory Inventory { get; }`. Troca de mapa mantém; o servidor reenvia a lista (H1).

### 4.3 Peso (FR-17)

`OwnStatus` ganha `long Weight, MaxWeight` (`VarWeight = 24`, `VarMaxWeight = 25`) em `SetParameter` e `Reset`. O `WorldSession.OnParameter` não muda.

- Texto: `Weight / 10` `/` `MaxWeight / 10`; espaços: `Count` `/` `Limit`.
- Cor, em inteiros: vermelho com `Weight * 100 >= MaxWeight * 90`; senão laranja com `OverweightPercent > 0` e `Weight * 100 >= MaxWeight * OverweightPercent`. `MaxWeight == 0`: sem cor.

### 4.4 `InventoryWindowModel` (FR-2 a FR-5, FR-7, FR-12, FR-14)

```csharp
// Uninarok.World
public interface IInventoryPrefs
{
    int Tab { get; set; } int Columns { get; set; } int Rows { get; set; }
    bool Collapsed { get; set; } bool DropLocked { get; set; }
}
public sealed class InventoryWindowModel
{
    public const int MinColumns = 6, MaxColumns = 9, MinRows = 3, MaxRows = 8;
    public InventoryWindowModel(IInventoryPrefs prefs);
    public InventoryTab Tab { get; }   public void SelectTab(InventoryTab tab);
    public int Columns { get; }        public int Rows { get; }
    public void Resize(int columns, int rows);
    public bool Collapsed { get; }     public void ToggleCollapsed();
    public bool DropLocked { get; }    public void ToggleDropLock();
    public int Count { get; }          public ushort IndexAt(int position);   // aba atual, por índice
    public bool IsNew(ushort index);   public void MarkNew(ushort index);   public void ClearNew();
    public int Version { get; }
    public bool Sync(OwnInventory inventory);   // só compara inteiros quando nada mudou
}
```

- Padrões: aba `Item`, 7 × 4, aberta, destravada. Valor lembrado fora da faixa: padrão, um `LogWarning`.
- `PlayerPrefsInventoryPrefs`: chaves `Uninarok.Inventory.<nome>`; a posição da janela é a da base (id `inventory`).
- Marcas novas: o binder chama `MarkNew` no `Added` só com a janela aberta (minimizada conta como aberta) e `ClearNew` ao fechar. Índice que esvazia perde a marca. O reenvio da lista não marca nada.

### 4.5 Base de janelas (FR-2, FR-3, FR-11)

```csharp
// Uninarok.UI
public sealed class UiWindow
{
    public VisualElement Footer { get; }   // o rodapé que já existe, agora exposto
    public bool Collapsed { get; set; }    // esconde Content e Footer; classe ui-window--collapsed
}
public sealed class UiResizer : PointerManipulator   // alvo: a alça no canto inferior direito
{
    public UiResizer(Vector2 cell, Vector2Int min, Vector2Int max, Func<Vector2Int> current, Action<Vector2Int> resized);
    internal static Vector2Int Steps(Vector2Int start, Vector2 delta, Vector2 cell, Vector2Int min, Vector2Int max);
}
// UiDialogs (0023), método novo:
void Amount(int max, Action<int> ok, Action cancel);
```

- `UiResizer`: captura o ponteiro com o botão esquerdo; passo = `round(delta / cell)`, preso em `min..max`; chama `resized` só quando o passo muda. Não inicia o arrasto da janela. O reposicionamento na tela é o do `UiDragMover`.
- `Amount`: reaproveita a montagem interna do `Input` da 0023 (que não recebe valor inicial), com o campo já em `max`, só dígitos; confirma com o valor preso em `1..max`; vazio ou 0 não confirma; `Esc` e Cancelar chamam `cancel`.

### 4.6 Vista (FR-3, FR-5, FR-7 a FR-9, FR-11 a FR-13, FR-15, FR-17)

```csharp
// Uninarok.World.UI
public sealed class InventoryView
{
    public InventoryView(UiRoot root, InventorySkin skin, StyleSheet style, VisualTreeAsset windowTree,
        VisualTreeAsset slotTree, ItemIconCache icons, ItemDatabase items);
    public UiWindow Window { get; }
    public void Bind(InventoryWindowModel model, OwnInventory inventory, OwnStatus status);
    public void Refresh();   // só quando uma das versões mudou
    public event Action<ushort> Activated;              // duplo clique
    public event Action<ushort> DescriptionRequested;   // botão direito
    public event Action<ushort> IdentifyRequested;      // Ctrl + botão direito
    public event Action<ushort> DroppedOnGround;
    public event Action<ushort, bool> FavoriteRequested;
}
public sealed class ItemDragPayload { public ushort Index; public uint ItemId; }   // um por slot, reaproveitado
public sealed class InventorySkin : ScriptableObject { /* §4.9 */ }
```

- **Layout:** `UiWindow` "Inventário", `ShowMinimize = true`, `MinimizeClicked` → `ToggleCollapsed`. Conteúdo: coluna de 4 abas verticais à esquerda, `ScrollView` vertical com a grade. Rodapé: peso, espaços, botão da trava e alça de redimensionar.
- **Grade:** `max(colunas × linhas, ceil(Count / colunas) × colunas)` slots, de um pool reaproveitado; a altura visível é `linhas × slot`. Um passo da roda rola uma linha. A câmera não recebe a roda (`ui-blocks-world`).
- **Slot:** ícone (`ItemIconCache`, com `Identified`), quantidade em item empilhável (`Usable` ou `Etc`/munição), destaque de novo. Textos de número só são refeitos quando o valor do slot muda.
- **Tooltip** (FR-8): `ItemDatabase.FullName(id, identified, refine)`; empilhável: `"{nome}: {quantidade}"`. Um `Label` no `Overlay`; o posicionamento do `HotbarTooltip` é reaproveitado por um `Show(string, Vector2)` novo nele.
- **Botão direito:** com `Ctrl` e item não identificado → `IdentifyRequested`; senão `DescriptionRequested`.
- **Duplo clique:** `ClickEvent` com `clickCount == 2`.
- **Arrasto** (`UiRoot.Drag.MakeDraggable` por slot; slot vazio devolve payload nulo):
  - As abas são `IUiDropTarget`: `Fav` aceita item não favorito; as outras aceitam item favorito. O item volta à aba do seu tipo (FR-13).
  - `droppedOutside` → `DroppedOnGround`. Soltar sobre qualquer outra parte da interface não faz nada.
- Peça de skin ausente: nula, um `LogWarning`, estilo simples de `Inventory.uss` (abas com texto).
- **UXML** (emenda T7.4): `InventoryWindow.uxml` tem o corpo (`inventory-tabs` com as 4 abas e `inventory-grid`) e o `inventory-footer`; o código leva os dois ao conteúdo e ao rodapé da `UiWindow`. `InventorySlot.uxml` é o template do slot (`InventorySlotView` é `[UxmlElement]`). Os assets ficam em `WindowTree` e `SlotTree` do `InventoryBinder`. O tooltip é `UI/Hotbar/HotbarTooltip.uxml` (compartilhado com a barra, SPEC-0020 §4.7), instanciado em `InventoryWindow.uxml` e `ItemDescriptionWindow.uxml`. Em código ficam: a moldura `UiWindow` (componente comum), as imagens da skin, a largura da janela e da coluna de abas e o tamanho da grade (dependem da skin e do modelo).

### 4.7 Ligação e descrição (FR-1, FR-6, FR-7, FR-9 a FR-12, FR-15)

```csharp
// Uninarok.World.UI
[DefaultExecutionOrder(972)]
public sealed class InventoryBinder : MonoBehaviour
{
    public WorldBootstrap World; public UiWorldBinder Ui; public UiRoot Root; public OwnInput Input;
    public StyleSheet Style; public InventorySkin Skin;
    public void Toggle();
    public void ShowDescription(uint itemId);   // para a barra (FR-20)
}
public sealed class ItemDescriptionWindow : IDisposable
{
    public const string WindowId = "item.description";
    public ItemDescriptionWindow(UiWindowManager windows, UiSkin skin, InventorySkin inventorySkin, StyleSheet style,
        VisualTreeAsset windowTree, VisualTreeAsset lineTree, ItemDatabase items, ItemIconCache icons, Vector2 position);
    public void Toggle(int key, uint itemId, bool identified, int refine, in ItemCards cards, bool equipment);
}
```

- **Rodapé da descrição** (emenda T7.7): o rodapé da `UiWindow` aparece com a skin (`.item-desc .ui-window__footer--skinned`, a borda arredondada de baixo, como no inventário); sem skin continua escondido, pois o rodapé simples não teria o que mostrar.
- **UXML da descrição** (emenda T7.5): `ItemDescriptionWindow.uxml` tem o corpo (ilustração e rolagem) e os 4 encaixes; `ItemDescriptionLine.uxml` é o template de cada linha. Os assets ficam em `DescriptionTree` e `DescriptionLineTree` do `InventoryBinder`, e o construtor os recebe depois de `style`. Em código ficam a moldura `UiWindow`, o `HotbarTooltip`, o título, a ilustração, as imagens da skin e os ícones das cartas.
- **Teclas** (FR-1): ação `World/InventoryWindow` com dois compostos `OneModifier` (`Alt+E`, `Ctrl+E`), lida com `Ui.HotkeysAllowed` (falso com a linha dev aberta ou campo focado). A barra já ignora `E` com `Alt` ou `Ctrl`. A janela nasce na primeira abertura, como a de skills; fecha por X, `Esc` e saída do mundo (base).
- **Dados de item:** `ItemDatabase.LoadAsync()` e `new ItemIconCache(items)` (0021), do próprio binder, liberados no `OnDestroy` (ONDA-1 §4). Antes de carregar, slots sem ícone; ao carregar, `Refresh`.
- **Largar** (FR-11, FR-12): trava ligada → nada. `Amount == 1` → `Drop`. Senão `UiDialogs.Amount`; no OK, relê o item: mesmo `ItemId` → `Drop(min(valor, Amount))`; senão nada.
- **Descrição** (FR-9): mesma `key` (índice; `-itemId` vindo da barra) fecha; outra troca o conteúdo. Mostra a ilustração, `FullName`, as linhas de `Description(id, identified)` e, em equipamento identificado, 4 encaixes: carta presente (ícone, nome no tooltip), livre (`i < SlotCount`) ou desabilitado. `cards.Special` é tratado como sem cartas. A ilustração é carregada ao mostrar e liberada ao trocar. Não fecha junto com o inventário.

### 4.8 Itens na barra de atalhos (FR-18 a FR-20)

```csharp
// Uninarok.World
public bool OwnHotkeys.SetItem(int tab, int index, uint itemId);   // HotkeyEntry(TypeItem, id, 0)
public bool OwnHotkeys.Clear(int tab, int index);                  // agora esvazia qualquer entrada não vazia

public enum HotbarSlotLook : byte { Empty, Ready, NotLearned, Item, ItemMissing }
// HotbarSlot ganha: uint ItemId; int Amount;
public bool HotbarModel.AcceptsItem(ushort inventoryIndex);        // Usable ou Equippable
public void HotbarModel.AssignItem(int index, ushort inventoryIndex);
```

- `Build`: entrada de item com id ≠ 0 → `Amount = CountOf(id)`; 0 → `ItemMissing` (cinza, "0"). `Sync` também reconstrói quando `Inventory.Version` muda.
- `Use(index)`: item → `Inventory.ActivateItem(id)` e devolve `SkillUseResult.NoData` (nenhuma skill foi usada). Vale por tecla e clique, com a janela de inventário fechada.
- A barra guarda o **id**, não a instância: com dois equipamentos iguais, veste o de menor índice.
- `Swap` e arrastar para fora passam a valer para itens como para skills. Todo trecho que hoje testa `Look != Empty` para tratar skill passa a distinguir item de skill (`HotbarView`: `Refresh`, botão direito, tooltip, `SlotDrag`).
- `HotbarView`: recebe `ItemIconCache` e `ItemDatabase`; `SlotDrag.Accepts`/`Drop` tratam `ItemDragPayload`; evento novo `ItemDescriptionRequested(uint)`, ligado pelo `HotbarBinder` a `InventoryBinder.ShowDescription` (campo novo `Inventory`). Identificado = o da instância de menor índice; sem nenhuma, identificado. Os encaixes da descrição vêm dela.
- Tooltip: atalho, nome e quantidade, em linhas.
- `HotbarSlotView`: o rótulo do nível mostra a quantidade; o cinza reaproveita `hotbar-slot__icon--unlearned`. Sem véus de delay.

### 4.9 Dados e imagens (FR-1, FR-5, FR-8, FR-9)

```csharp
// Uninarok.ClientData: acréscimos ao ItemDatabase da 0021 (ONDA-1 §4)
IReadOnlyList<string> Description(uint id, bool identified);   // já em rich text
AssetReferenceSprite Illustration(uint id, bool identified);
int SlotCount(uint id);                                        // a 0021 grava `Slots`, mas não o expõe
```

- O importador da 0021 passa a ler `identifiedDescriptionName`, `unidentifiedDescriptionName` e `slotCount` pelo `RoItemTable`, e converte `^RRGGBB` na importação com `RoColorCodes` (extraído de `RoSkillClientTables`, sem mudar o resultado das skills). Ilustração: `texture/유저인터페이스/collection/<resourceName>.bmp`, pela biblioteca GRF, endereçável como os ícones.
- `RoInventorySkinImporter` (menu ao lado do da barra, listado em `docs/editor-tools.md`) gera `InventorySkin.asset`. Candidatas, **escolhidas pelo nome e a conferir na tarefa**: abas `basic_interface/tab_itm_ex_*`; slot `basic_interface/itemwin_mid`; novo `basic_interface/new_item`; trava `inventory/item_drop_lock_on`/`_off`; rodapé `inventory/icon_weight`, `icon_num`; alça `basic_interface/btn_comparison_resize`; encaixes `empty_card_slot`, `disable_card_slot`.

### 4.10 `/drop` sem `DevInventory` (FR-6; dev only)

`DevCommandLine` lê `session.Inventory`: `/drop` lista id e quantidade dos não vestidos; `/drop <item> [amount]` usa o menor índice com o item e `Inventory.Drop`. Remove `UseInventory` e sua chamada no `WorldDebugView`. Continua sob `UNITY_EDITOR || DEVELOPMENT_BUILD`; `docs/devtools-commands.md` troca "inventário de dev" por "inventário".

### 4.11 Identificar pela lupa e pela skill (FR-16)

```mermaid
sequenceDiagram
    participant C as Cliente
    participant S as Servidor
    C->>S: 0x0439 (usar a lupa)
    S->>C: 0x01C8, 0x0147 (itemskill)
    C->>S: 0x0438 (MC_IDENTIFY no próprio)
    S->>C: 0x0177 (lista), se há item não identificado
    C->>S: 0x0178 (índice ou -1)
    S->>C: 0x0179
```

Pela skill aprendida (janela de skills ou barra), o fluxo começa no `0x0438` e o resto é igual.

**Envio da skill** (extensão da SPEC-0015, em `OwnSkillUse`):

```csharp
// Skill vinda de item (0x0147): no próprio, sem exigir a skill aprendida.
internal SkillUseResult UseFromItem(int skillId, int level);
```

- `UseFromItem` passa por `CheckOwn` (fora do jogo, morto, sentado e, depois da SPEC-0028, `Locked`), envia `USE_SKILL_TO_ID(level, skillId, próprio)` e cancela o ataque. Não entra em `Requested` nem usa o watchdog (H13). Não confere cast, delay nem cooldown: o servidor aceita skill de item durante o delay.
- `Choose` de `MC_IDENTIFY` (aprendida, alvo próprio): envia como hoje e volta a `Idle` logo depois do envio, também sem watchdog (H13).

**Janela:**

```csharp
// Uninarok.World.UI
public sealed class IdentifyWindow : IDisposable
{
    public const string WindowId = "inventory.identify";
    public IdentifyWindow(UiWindowManager windows, UiSkin skin, StyleSheet style, VisualTreeAsset windowTree,
        VisualTreeAsset rowTree, OwnInventory inventory, ItemDatabase items, ItemIconCache icons, Vector2 position);
    public void Refresh();   // abre, atualiza ou fecha conforme IdentifyList
}
```

- **UXML da identificação** (emenda T7.6): `IdentifyWindow.uxml` tem a lista e os botões OK e Cancelar; `IdentifyRow.uxml` é o template de cada linha. Os assets ficam em `IdentifyTree` e `IdentifyRowTree` do `InventoryBinder`. Em código ficam a moldura `UiWindow`, os nomes, os ícones e a seleção.
- `UiWindow` da SPEC-0018, criada uma vez e reaproveitada: uma linha por índice da lista (ícone e nome de não identificado), a primeira selecionada; botões OK e Cancelar. OK chama `ChooseIdentify` com a seleção.
- Cancelar, X, `Esc` e `CloseAll` passam por `UiWindowManager.Closed`: com `IdentifyList` não nulo, chamam `CancelIdentify`. O `CloseAll` só acontece na saída do mundo, fora de `InGame`, então nada é enviado. Na troca de mapa não há `CloseAll`: o `EndMap` chama `DiscardIdentify`, que dispara `IdentifyChanged` e fecha a janela sem envio (o servidor já descartou a lista, H12; D15). `OwnInventory.Reset` zera a lista.
- Linhas cujo item saiu do índice ou já está identificado somem; sem linhas, `CancelIdentify`.
- O `InventoryBinder` cria a janela, assina `IdentifyChanged` e chama `Refresh` (também a cada `LateUpdate`, porque um item da lista sai ou é identificado sem `IdentifyChanged`; sem mudança de versão, o `Refresh` só compara); ela abre mesmo com o inventário fechado.
- **Teclado e trava (ONDA-1 §1):** não é modal, não chama `Keyboard.Capture()` e não registra `Enter`; o `Esc` é o de "janela da frente" (prioridade 10). Não liga `ActionLock`: andar segue livre, como no servidor (H12). A trava de conversa e de sala vale para o pedido da skill, por `CheckOwn`.

## 5. Threading e ciclo de vida

Satisfaz FR-6, FR-14 e o critério de alocação da spec §5.

- Tudo na thread principal (dispatcher da sessão).
- `OwnInventory` vive com a `WorldSession`; `Reset` só em outro personagem ou login. Modelo, vista e caches vivem com o `InventoryBinder`; `OnDestroy` libera os handles.
- Parado, com inventário cheio, janela e barras visíveis: comparação de versões e de inteiros, 0 B por frame. Alocações aceitas: listas de inventário (cold), criação da vista, primeiro ícone, descrição, tooltip e textos quando o valor muda.

## 6. Plano de testes

Satisfaz FR-1 a FR-20. Nenhum precisa de servidor nem dos dados do cliente (cliente falso, bytes sintéticos, prefs em memória). Rodar só os testes da tarefa.

**Test-first:** pacotes, `OwnInventoryTests`, `InventoryWindowModelTests`, `UiResizerTests`, casos novos de `OwnSkillUseTests`, `OwnHotkeysTests` e `HotbarModelTests`.

| Teste | Tipo | Cobre |
|---|---|---|
| `PacketSizeTests`, `PacketDecodeTests`, `OutgoingTests` (ampliados) | EditMode | §4.1; `ItemCards.Special` |
| `OwnInventoryTests`: lista entre `START`/`END` sobe `Version` uma vez; lista de carrinho ignorada; soma, gasto, largar, vestir, retirar, favoritar, identificar; ack de uso de outra conta ignorado; recusas não mudam nada; lupa envia `0x0439`; `0x0147` de `MC_IDENTIFY` envia `0x0438` no próprio e outra skill não; `0x0177` publica a lista; escolher e cancelar enviam `0x0178`; fora do jogo não envia; não identificado ou danificado não veste; `Reset`; troca de mapa mantém | EditMode | FR-4 a FR-7, FR-10, FR-11, FR-13, FR-15, FR-16 |
| `OwnSkillUseTests` (ampliado): `UseFromItem` sem a skill aprendida; `MC_IDENTIFY` não é pedida de novo pelo `Tick` | EditMode | FR-16 |
| `IdentifyWindowPlayTests`: duas armas listadas; OK identifica; Cancelar, X e `Esc` avisam o servidor uma vez; abre com o inventário fechado; troca de mapa fecha sem envio | PlayMode | FR-16 |
| `OwnStatusTests` (peso) e `InventoryWeightTests` (cores em 49, 50, 89, 90% e sem `0x0ADE`) | EditMode | FR-17 |
| `InventoryWindowModelTests`: abas por tipo, favorito só em `Fav`, vestido fora e munição dentro, ordem por índice, limites de tamanho, prefs ilegíveis, marcas novas | EditMode | FR-3, FR-4, FR-5, FR-7, FR-14 |
| `UiResizerTests` (`Steps`); `UiWindowPlayTests` (`Collapsed`, restaura tamanho) | EditMode / PlayMode | FR-2, FR-3 |
| `RoItemTableTests`/importador de itens (descrição, cores, encaixes, ilustração); `RoInventorySkinImporterTests` (imagens sintéticas; peça ausente fica nula) | EditMode | FR-9 |
| `InventoryPlayTests`: `Alt+E`/`Ctrl+E`; linha dev não abre; minimizar; redimensionar e rolar; tooltip; duplo clique; `Ctrl`+direito; item recebido aparece sem reabrir | PlayMode | FR-1 a FR-3, FR-5 a FR-8, FR-10, FR-15 |
| `InventoryDragPlayTests`: chão com quantidade, cancelar, trava, favoritar e desfavoritar, para a barra | PlayMode | FR-11 a FR-13, FR-18 |
| `ItemDescriptionPlayTests`: abre, troca, fecha no mesmo item; encaixes e carta | PlayMode | FR-9 |
| `OwnHotkeysTests`, `HotbarModelTests` (ampliados; o caso "`Clear` de item não envia" é invertido): `SetItem`, total, cinza com 0 e volta, uso e veste pelo slot | EditMode | FR-18 a FR-20 |
| `HotbarDragPlayTests` (ampliado): item troca e esvazia; tooltip; botão direito abre a descrição | PlayMode | FR-18, FR-20 |
| `DevToolsTests` (`/drop` sobre o `OwnInventory`) | EditMode | §4.10 |
| `InventoryAllocationPlayTests`: inventário cheio, janela e barras paradas, 0 B | PlayMode | spec §5 |

O visual e o roteiro em build de release no servidor local (spec §5) são do responsável.

## 7. Migração e compatibilidade

Satisfaz FR-1 a FR-20.

- **Fases**, cada uma revisável sozinha:

| Fase | Conteúdo | Depende |
|---|---|---|
| F1 | Pacotes, `ItemCards`, docs e `INDEX.md` | nada |
| F2 | `OwnInventory`, peso, `WorldSession`, envio da skill em `OwnSkillUse`, fim do `DevInventory` | F1 |
| F3 | Descrição, ilustração e encaixes no `ItemDatabase`; `InventorySkin` | 0021 |
| F4 | Modelo, `UiResizer`, `Collapsed`, `Amount`, vista e binder | F2, F3, 0023 |
| F5 | Janela de descrição; janela de identificação | F4 |
| F6 | Itens na barra (`OwnHotkeys`, `HotbarModel`, vistas) | F2, F4, F5 |
| F7 | Cena `Bootstrap`, `.inputactions`, alocação | F4 a F6, com a `main` integrada |

- **SPEC-0020:** `Clear` passa a esvaziar itens e o slot de item deixa de aparecer vazio (spec §6).
- **Arquivos compartilhados** (ONDA-1 §9): `PacketIds.cs`, `INDEX.md`, `WorldSession.cs`, `OwnStatus.cs`, `HotbarBinder.cs` e vistas, `UiDialogs.cs`, `OwnSkillUse.cs` (também da 0028), `.inputactions`, `DevCommandLine.cs`, `WorldDebugView.cs`, cena. `ITEM_PICKUP_ACK` e `ItemDatabase` são também da 0021: acrescentar sem renomear.
- **SPEC-0022:** ao migrar os atalhos, inclui `Alt+E`/`Ctrl+E` em `ShortcutsAllowed`.
- **SPEC-0038:** não trata a identificação (os FR-5 e FR-6 dela remetem a esta spec).
- **SPEC-0015:** `Choose` de `MC_IDENTIFY` deixa de usar o watchdog (§4.11).
- Docs no mesmo commit do código: pacotes, `devtools-commands.md`, `editor-tools.md`.

## 8. Decisões

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | `OwnInventory` separado de `InventoryWindowModel` | Um só: a barra e o `/drop` dependeriam do estado da janela |
| D2 | A lupa é usada com `0x0439`; o `0x0147` pede a skill e o `0x0177` abre a janela (FR-16) | Não enviar nada ao usar a lupa e cancelar a lista: contraria o FR-16 |
| D3 | `Drop` delega a `OwnCharacter.DropItem` | Mover o envio: mexeria em `OwnCharacter`, que a 0028 altera, e duplicaria a regra de `CanAct` |
| D4 | `Version` só sobe no `0x0B0B` | Subir a cada lista: a tela mostraria o inventário pela metade |
| D5 | Espaços usados contam os itens vestidos, como o servidor | Só os listados: o contador não bateria com o limite |
| D6 | Cores `^RRGGBB` convertidas na importação | `RoColorText` em runtime: criaria dependência da 0028 |
| D7 | Descrições no mesmo asset do `ItemDatabase` (ONDA-1 §4) | Asset separado sob demanda: mudaria o contrato; é o fallback se o tamanho pesar (§9) |
| D8 | Slot de item grava `count` 0; o total é sempre `CountOf` | Gravar o total: um `0x0B21` a cada poção gasta |
| D9 | `UiResizer` próprio | O UI Toolkit de runtime não tem redimensionamento de janela |
| D10 | Grade com pool de elementos, sem virtualização | `ListView`/`GridView`: no máximo 200 itens, e não há grade de runtime pronta que dê o arrasto por slot |
| D11 | Tamanho padrão 7 × 4 (ajustável pelo responsável) | A spec só fixa os limites |
| D12 | O `0x0147` só é atendido para `MC_IDENTIFY` | Atender toda skill de item: pergaminhos pedem alvo, e nenhum FR os cobre |
| D13 | Pedido da skill por `OwnSkillUse.UseFromItem`, sem watchdog | `Choose`: recusa skill não aprendida. Enviar o `0x0438` do `OwnInventory`: duplicaria as regras de estado e a trava |
| D14 | `IdentifyWindow` não modal e sem trava própria | Caixa modal na `ModalLayer`: capturaria o teclado; a spec pede a janela e não pede trava |
| D15 | A troca de mapa descarta a lista pelo `WorldSession.EndMap` (`DiscardIdentify`, sem envio). A §4.11 supunha que a troca de mapa chamava `CloseAll`, mas só a saída do mundo chama (`WorldLeft` não dispara em `LoadingMap` nem `ConnectingToMap`), e a janela ficaria com a lista antiga. Aprovado pelo responsável | Fazer o `WorldBootstrap` disparar `WorldLeft` na troca de mapa: fecharia todas as janelas |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| Nomes reais da 0021 (`ItemIconCache`, carga do `ItemDatabase`) e da 0023 (`UiDialogs`) diferentes do suposto aqui | Conferir antes de F3 e F4 e anotar neste §8 |
| Descrições de todos os itens num só asset aumentam memória e carga | Medir na F3; fallback D7, registrando no ONDA-1 |
| `ClickEvent` com `clickCount == 2` afetado pela captura do `UiIconDrag` | Teste PlayMode na F4 |
| Consumível de pacote com escolha (tipo 12) exige outro pedido; ovo e acessório de pet ficam na aba `Equip` e o servidor recusa o que não veste | Fora do escopo; o duplo clique não muda nada |
| Peças de skin escolhidas pelo nome | Conferir as imagens na F3; fallback de estilo simples |
| Hercules não limpa o `workinprogress` quando a lista é descartada por troca de mapa ou morte (H12): item, skill e NPC podem ficar recusados até relogar | Lado do servidor; o cliente não tem como evitar (o cancelamento chegaria tarde e é ignorado). Conferir no jogo |
| Usar um pergaminho ou outro item de skill com alvo gasta o item sem efeito (D12) | Lacuna de spec, a decidir pelo responsável |
| rAthena diferente em H2, H7 ou H8 | Só lido no fonte, não testado; captura antes de migrar |

## 10. Rastreabilidade

| FR | Seções |
|---|---|
| FR-1 | 4.6, 4.7, 4.9, 6 |
| FR-2 | 4.4, 4.5, 4.6, 6 |
| FR-3 | 4.4, 4.5, 4.6, 6, 8 (D9, D10, D11) |
| FR-4 | 4.2, 4.4, 6 |
| FR-5 | 4.1, 4.2, 4.6, 4.9, 6 |
| FR-6 | 1 (H1, H3, H4), 4.1, 4.2, 4.10, 6, 8 (D4) |
| FR-7 | 4.2, 4.4, 4.6, 6 |
| FR-8 | 4.6, 4.9, 6 |
| FR-9 | 4.1, 4.7, 4.9, 6, 8 (D6, D7) |
| FR-10 | 4.1, 4.2, 4.6, 6 |
| FR-11 | 4.2, 4.5, 4.6, 4.7, 6, 8 (D3) |
| FR-12 | 4.4, 4.6, 4.7, 6 |
| FR-13 | 4.1, 4.2, 4.6, 6 |
| FR-14 | 4.4, 5, 6 |
| FR-15 | 1 (H6), 4.1, 4.2, 4.6, 6 |
| FR-16 | 1 (H7, H8, H11 a H13), 2, 3, 4.1, 4.2, 4.11, 6, 7, 8 (D2, D12 a D14) |
| FR-17 | 1 (H2, H10), 4.2, 4.3, 6, 8 (D5) |
| FR-18 | 4.8, 6 |
| FR-19 | 4.8, 6, 8 (D8) |
| FR-20 | 4.2, 4.7, 4.8, 6 |
