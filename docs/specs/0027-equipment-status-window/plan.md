# PLAN-0027: Janela de equipamento e atributos

| Implements | [spec.md](spec.md) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: janelas, arrasto de ícone, `Esc` e input do [PLAN-0018](../0018-ui-windows/plan.md); inventário, descrição de item, `ItemDragPayload` e `UiResizer` do [PLAN-0026](../0026-inventory-window/plan.md); fronteiras em [ONDA-1.md](../ONDA-1.md) (normativo). Pacotes: [INDEX.md](../0001-networking-core/Packets/INDEX.md) e [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md). Caminhos relativos a `Uninarok-client/Assets/`, salvo indicação.

## 1. Restrições e premissas

Base para FR-1 a FR-14 e FR-20. São **duas janelas independentes** (`Equipamentos` e `Atributos`), cada uma com `UiWindow`, vista, modelo, prefs e binder próprios; só compartilham os dados do mundo (`OwnInventory`, `OwnStatus`, `OwnAttributes`). O `Bônus de Equip` é só layout (spec §3): sem cálculo, sem leitura dos arquivos de propriedades do cliente. A seção `Talentos` é opcional (FR-20): só existe com a opção `WorldSettings.FourthClassStats` ligada (desligada por padrão, §4.9, D15); é só layout e estado, com doze rótulos fixos em `0`.

- **Pré-requisitos implementados:** SPEC-0018 (`UiWindow`, `UiWindowManager`, `UiResizer`, `UiIconDrag`), SPEC-0026 (`OwnInventory`, `ItemDescriptionWindow`, `InventoryBinder`, `ItemDragPayload`), SPEC-0021 (`ItemDatabase`, `ItemIconCache`, `UnitNames`), SPEC-0023 (`UiRoot.Dialogs`), SPEC-0022 (`ShortcutsAllowed`), SPEC-0009 (`UnitView`, `UnitLook`, padrão do `SkillWindowPortrait`).
- UI Toolkit em UXML + USS; o C# só liga eventos e dados. Em código ficam apenas a moldura `UiWindow` (componente comum) e a lista do `Bônus de Equip` (`ListView`, sempre vazio; o motivo de não ser UXML puro é que o `ListView` é o contêiner de itens dinâmicos que a lista futura vai usar, mas a moldura, as abas e a área ficam em UXML). Unity API só na thread principal. Nenhuma biblioteca nova. Arquivos do RO só pela biblioteca GRF, nos importadores (nunca lidos à mão).
- **Dev only:** nenhum comando, tecla ou HUD de dev novo; `docs/devtools-commands.md` não muda. A opção de `Talentos` é um campo do asset `WorldSettings` (não é comando nem UI de dev), então `editor-tools.md` também não muda por ela. Os ganchos de teste (`UseSources`) são `internal`, como no `InventoryBinder`. Os menus dos importadores de skin novos entram em `docs/editor-tools.md`. Os importadores são executados pela IA via Unity MCP (não são tarefa do responsável).
- **Fatos do Hercules** (`Hercules-2026.09/src`, só leitura; rAthena não conferido):

| # | Fato | Onde |
|---|---|---|
| E1 | `EQP_*` (máscara de `Location`/`WornAt`): `HEAD_LOW 0x1`, `HAND_R 0x2`, `GARMENT 0x4`, `ACC_L 0x8`, `ARMOR 0x10`, `HAND_L 0x20`, `SHOES 0x40`, `ACC_R 0x80`, `HEAD_TOP 0x100`, `HEAD_MID 0x200`, `COSTUME_HEAD_TOP 0x400`, `COSTUME_HEAD_MID 0x800`, `COSTUME_HEAD_LOW 0x1000`, `COSTUME_GARMENT 0x2000`, `AMMO 0x8000`, `SHADOW_ARMOR 0x10000`, `SHADOW_WEAPON 0x20000`, `SHADOW_SHIELD 0x40000`, `SHADOW_SHOES 0x80000`, `SHADOW_ACC_R 0x100000`, `SHADOW_ACC_L 0x200000`. Arma de duas mãos tem `HAND_R\|HAND_L` (`EQP_ARMS`): vários bits em `WornAt` = vários slots (FR-4) | `common/mmo.h` 515-539, `pc.cpp` 796, 10292 |
| E2 | A munição vestida **não** vem nas listas: vem só por `0x013C` (índice + 2), no fim das listas e a cada vez que se veste | `clif.cpp` 3104, 4147; `pc.cpp` 10331 |
| E3 | `0x00BD` (44 bytes) na entrada: pontos, seis atributos com o custo do próximo ponto, `atk`, `atk2`, `matk`(rightside), `matk`(leftside), `def`, `def2`, `mdef`, `mdef2`, `hit`, `flee`, `flee2/10`, `crit/10`, `aspd` (= `amotion`), `plusASPD`. Seguem `0x0141` por atributo e `0x013A` | `clif.cpp` 4087-4143 |
| E4 | Mudanças depois: `0x00B0` com `SP_STATUSPOINT 9`, `SP_ATK1 41`, `SP_ATK2 42`, `SP_MATK1 43`, `SP_MATK2 44`, `SP_DEF1 45`, `SP_DEF2 46`, `SP_MDEF1 47`, `SP_MDEF2 48`, `SP_HIT 49`, `SP_FLEE1 50`, `SP_FLEE2 51` (já /10), `SP_CRITICAL 52` (já /10), `SP_ASPD 53`; `0x0141` (`uint tipo`, `int base`, `int bônus`) para `SP_STR 13` a `SP_LUK 18`; `0x00BE` (`ushort tipo`, `byte custo`) para `SP_USTR 32` a `SP_ULUK 37` | `clif.cpp` 3584-3831; `map.h` 515-563 |
| E5 | `0x00BB` (`ushort tipo`, `byte quantidade`) pede o ponto; `0x00BC` (`ushort tipo`, `byte ok`, `byte valor` preso a 255) responde. O valor real vem em `0x0141` | `clif.cpp` 4220-4239, 13381 |
| E6 | `Show Equip`: o cliente manda `0x02D8` (`uint tipo = 0`, `uint valor`); **não há resposta**. O estado inicial vem em `0x02DA` (`byte`), só se `battle_config.display_config_messages & 0x20`; o `0x02D9` do servidor não envia o tipo 0 | `clif.cpp` 10526-10562, 11095, 18907 |
| E7 | `0x00AB` (4 bytes, `ushort índice`) retira; a resposta é o `0x099A` já tratado | `CATALOG.md` 192 |
| E8 | O nome da guild do personagem chega no `UNIT_NAME_ACK` (`0x0A30`) do próprio id | `UnitNames.cs` |

- **Grau e opções aleatórias** (`0x0B39`/`0x0B41`) e o `0x02BB` (peça quebrada) **não são necessários**: FR-2 a FR-7 usam só id, refino, cartas, `Location`, `WornAt` e `Identified`, que o inventário já guarda. Os pacotes seguem como estão (os campos continuam pulados).
- **Imagens do `Bônus de Equip`** (FR-13, FR-14): existem em `Assets/Editor/GRF Resources~/data/texture/유저인터페이스/equipmentpropertieswnd/`: `bg.bmp`, `tab_total_on/off.bmp` e `tab_category1` a `7_on/off.bmp`. Entram pelo GRF no importador de skin (§4.8), nunca por leitura direta do arquivo.

| Necessidade | Situação |
|---|---|
| `OwnInventory`, `InventoryItem`, `ItemDescriptionWindow`, `ItemDragPayload`, `UiResizer`, `UiWindow.Collapsed` | existem (0026) |
| `0x013C` | não existe |
| `0x00BB`, `0x00BC`, `0x00BD`, `0x00BE`, `0x0141`, `0x00AB`, `0x02D8`, `0x02DA` | só o tamanho (`CATALOG.md`) |
| `OwnStatus` | só HP, SP, níveis, exp, peso, zeny |
| Retrato do personagem na janela | padrão pronto: `SkillWindowPortrait`, `CharacterPortraits`, camada `UiPortrait` |
| Descrição do item vestido | `ItemDescriptionWindow.Toggle(key, ...)`; o `InventoryBinder` só a abre por índice via evento da vista |
| Skins de `Equipamentos`, `Atributos` e `Bônus de Equip` | não existem (§4.8) |

## 2. Arquitetura

Satisfaz FR-1 a FR-14 e FR-20.

```mermaid
flowchart LR
    Srv["servidor"] --> Inv["OwnInventory (0026)"]
    Srv --> Attr["OwnAttributes"]
    Srv --> Status["OwnStatus"]
    Inv -- "Equip, Unequip" --> Srv
    Attr -- "0x00BB, 0x02D8" --> Srv

    subgraph JanelaEquip["Janela Equipamentos (Alt+Q)"]
        EqModel["EquipmentWindowModel"] --> EqView["EquipmentView"]
        EqPrefs["IEquipmentPrefs"] <--> EqModel
        Portrait["EquipmentPortrait"] --> EqView
        EqSkin["EquipmentSkin"] --> EqView
        EqBinder["EquipmentBinder"] --> EqView
    end
    subgraph JanelaStatus["Janela Atributos (Alt+A)"]
        StModel["StatusWindowModel"] --> StView["StatusView"]
        StPrefs["IStatusPrefs"] <--> StModel
        StSkin["StatusSkin"] --> StView
        StBinder["StatusBinder"] --> StView
    end
    Inv --> EqModel
    Attr -- "ShowEquip" --> EqView
    Attr --> StView
    Status --> StView
    Names["UnitNames (0021)"] -- "guild do próprio" --> StView
    Items["ItemDatabase, ItemIconCache"] --> EqView
    EqBinder --> BonusView["EquipBonusView (layout, lista vazia)"]
    BonusSkin["EquipBonusSkin"] --> BonusView
    EqBinder -- "descrição" --> InvBinder["InventoryBinder (0026)"]
```

Fluxo: o servidor diz, o jogo guarda, as vistas leem por versão (sem evento por frame). Os pedidos (vestir, retirar, subir atributo, `Show Equip`) só enviam; a janela muda na resposta (FR-7), com uma exceção: o `0x02D8` não tem resposta (§4.3, D5). A janela `Bônus de Equip` não lê dado nenhum do jogo (§4.7). As duas janelas principais não se referenciam: abrir, minimizar ou fechar uma não afeta a outra (FR-1).

## 3. Assemblies e arquivos

Satisfaz FR-1 a FR-14 e FR-20. Nenhum assembly novo.

| Assembly | Arquivo | Mudança |
|---|---|---|
| `Uninarok.Networking` | `Packets/In/Map/`, `Packets/Out/Map/`, `PacketIds.cs`, docs | §4.1 |
| `Uninarok.UI` | `UiIconDrag.cs` | propriedade `internal` com o payload do arrasto ativo (§4.6, D16) |
| `Uninarok.World` | `Inventory/OwnInventory.cs` | §4.2 |
| | `Combat/OwnStatus.cs`; `Attributes/OwnAttributes.cs`, `AttributeKind.cs` (novos); `WorldSession.cs` | §4.3 |
| | `Equipment/EquipSlot.cs`, `EquipmentWindowModel.cs`, `IEquipmentPrefs.cs` (novos) | §4.4 |
| | `Attributes/StatusWindowModel.cs`, `IStatusPrefs.cs`, `Equipment/StatusFormat.cs` (novos) | §4.3, §4.9 |
| | `WorldSettings.cs` | campo `FourthClassStats` (§4.9, D15) |
| `Uninarok.World.UI` | `EquipmentView.cs`, `EquipSlotView.cs`, `EquipmentBinder.cs`, `EquipmentPortrait.cs`, `EquipmentSkin.cs`, `PlayerPrefsEquipmentPrefs.cs` (novos) | §4.5, §4.6, §4.8 |
| | `StatusView.cs`, `StatusBinder.cs`, `StatusSkin.cs`, `PlayerPrefsStatusPrefs.cs` (novos) | §4.9, §4.8 |
| | `EquipBonusView.cs`, `EquipBonusSkin.cs`, `IEquipBonusPrefs.cs`, `PlayerPrefsEquipBonusPrefs.cs` (novos) | §4.7, §4.8 |
| | `InventoryBinder.cs` | método público de descrição por índice (§4.6) |
| `Uninarok.RoImport.*` | `Editor/Ui/RoEquipmentSkinImporter.cs`, `Editor/Ui/RoStatusSkinImporter.cs`, `Editor/Ui/RoEquipBonusSkinImporter.cs` (novos) | §4.8 |
| `Uninarok.World.View` | `WorldInputActions.inputactions` | ações `World/EquipmentWindow` (`Alt+Q`), `World/StatusWindow` (`Alt+A`) |
| Assets | `UI/Equipment/` (`Equipment.uss`, `EquipmentWindow.uxml`, `EquipBonusWindow.uxml`); `UI/Status/` (`Status.uss`, `StatusWindow.uxml`); `Data/UI/EquipmentSkin.asset`, `StatusSkin.asset` e `EquipBonusSkin.asset` (gerados); prefab `Prefabs/Entry/Entry.prefab` (usado por `Login` e `Bootstrap`) | |
| Docs | docs de pacote, `docs/editor-tools.md` | mesmo commit do código |

`Uninarok.World.UI` já referencia `Uninarok.Units`; conferir na F4.

## 4. Contratos

### 4.1 Pacotes (FR-2, FR-6, FR-8, FR-9, FR-10)

Um arquivo e um doc por pacote; constante e linha do `INDEX.md` na posição ordenada por ID. Nomes próprios; o do Hercules vai no doc. Tamanhos conferidos em `packets_len` na tarefa F1.

| ID | Struct | Tamanho | Campos |
|---|---|---|---|
| `0x00AB` | `UNEQUIP_ITEM` (out) | 4 | `ushort index` |
| `0x00BB` | `STATUS_UP` (out) | 5 | `ushort statusId`, `byte amount` |
| `0x00BC` | `STATUS_UP_ACK` (in) | 6 | `ushort statusId`, `bool ok`, `byte value` |
| `0x00BD` | `STATUS_INITIAL` (in) | 44 | `short points`; 6 × (`byte value`, `byte cost`); `atk`, `atk2`, `matk`, `matk2`, `def`, `def2`, `mdef`, `mdef2`, `hit`, `flee`, `flee2`, `crit`, `aspd` (`ushort`); o `plusASPD` é pulado |
| `0x00BE` | `STATUS_COST` (in) | 5 | `ushort statusId`, `byte cost` |
| `0x013C` | `ARROW_EQUIP` (in) | 4 | `ushort index` |
| `0x0141` | `STATUS_VALUE` (in) | 14 | `uint statusId`, `int base`, `int bonus` |
| `0x02D8` | `CONFIG_SET` (out) | 10 | `uint type`, `uint value` |
| `0x02DA` | `CONFIG_NOTIFY` (in) | 3 | `bool showEquip` |

Nenhum campo novo nos pacotes existentes: `0x0B39`/`0x0B41` seguem como estão.

### 4.2 `OwnInventory`: acréscimos (FR-2, FR-4, FR-6, FR-7)

`InventoryItem` não muda. Nada do que existe muda de significado.

```csharp
// Uninarok.World, em OwnInventory
public bool Unequip(ushort index);                 // 0x00AB; só item com WornAt != 0, em jogo
public bool Equip(ushort index, uint location);    // 0x0998 com o slot escolhido; location deve ser subconjunto de item.Location
```

| Evento | Efeito |
|---|---|
| `0x013C` | o item do índice recebe `WornAt = AMMO`; outro item com `AMMO` perde (E2) |

- `Equip(index)` (0026) continua e passa a chamar `Equip(index, item.Location)`. A regra `CanWear` é a mesma. Vestir por arrasto num slot de acessório escolhe aquele slot (`ACC_L` ou `ACC_R`).
- A recusa não muda nada (FR-7): o estado só muda no `0x0999`/`0x099A`, como hoje.
- `Version` sobe nas mudanças acima, como em `Change`. Sem alocação nos tratadores.

### 4.3 Atributos e estado de combate (FR-8, FR-9, FR-10)

`OwnStatus` ganha `int StatusPoints` (`SP_STATUSPOINT 9`) e `int Atk1, Atk2, Matk1, Matk2, Def1, Def2, Mdef1, Mdef2, Hit, Flee1, Flee2, Critical, Aspd`, nomeados pelas variáveis do servidor (E4). `SetParameter` e `Reset` os tratam; `WorldSession.OnParameter` não muda. `internal void SetCombat(in STATUS_INITIAL p)` grava o `0x00BD`.

```csharp
// Uninarok.World
public enum AttributeKind : byte { Str, Agi, Vit, Int, Dex, Luk }

public sealed class OwnAttributes
{
    internal OwnAttributes(WorldSession session, INetworkClient client, NetworkFlow flow);
    public int Version { get; }
    public int Base(AttributeKind kind);
    public int Bonus(AttributeKind kind);
    public int Cost(AttributeKind kind);        // 0: o servidor ainda não disse
    public bool CanRaise(AttributeKind kind);   // Cost > 0 && Status.StatusPoints >= Cost
    public bool Raise(AttributeKind kind);      // 0x00BB, quantidade 1; só em jogo e com CanRaise
    public bool ShowEquip { get; }              // começa false
    public bool SetShowEquip(bool value);       // 0x02D8; só em jogo
    internal void Register(Subscriptions subscriptions);
    internal void Reset();
}
```

- Tratadores: `0x00BD` (valores, custos e `Status.SetCombat`), `0x0141` (base e bônus; tipos fora de 13 a 18 ignorados, um `Log`), `0x00BE` (custo; tipos fora de 32 a 37 ignorados), `0x00BC` (só um `LogWarning` quando `ok == 0`; o valor real vem do `0x0141`, E5), `0x02DA` (`ShowEquip`).
- `Raise` não muda nada localmente: pontos, valor e custo chegam do servidor (FR-7, FR-8). Sem debounce: dois cliques seguidos geram dois pedidos e o servidor recusa o que faltar.
- **`ShowEquip` (FR-10):** o `0x02D8` não tem resposta (E6), então `SetShowEquip` atualiza o estado local ao enviar com sucesso (D5). O valor inicial vem do `0x02DA`; sem ele (servidor com a opção desligada), começa **desmarcada** (FR-10).
- `WorldSession`: `Attributes = new OwnAttributes(...)`, `Attributes.Register(_subscriptions)` em `Subscribe()`, `Attributes.Reset()` junto de `Inventory.Reset()` (ONDA-1 §6). Três linhas.
- **`StatusFormat`** (`Uninarok.World`, estático, sem alocação além da string): `Pair(int left, int right)` → `"12 + 45"`; `Aspd(int amotion)` → `200 - amotion / 10`; os demais são inteiros. Qual lado de `Matk1`/`Matk2` é o primeiro número e se `Flee2`/`Mdef2` somam é fixado na tarefa de conferência visual (FR-9) e anotado em §8.
- **Guild (FR-9):** o `StatusBinder` usa `session.Names` com o id do próprio personagem: `Request` ao abrir a janela `Atributos` (no máximo 1/s, regra do `UnitNames`) e `TryGet(...).Guild`, e passa o nome à `StatusView.SetGuild`; é a guild do próprio personagem e não pede pacote novo; vazio esconde a linha (E8, D6).

### 4.4 Slots e modelo da janela `Equipamentos` (FR-2, FR-3, FR-4, FR-11)

```csharp
// Uninarok.World
public enum EquipSlot : byte
{
    HeadTop, HeadMid, HeadLow, Armor, HandRight, HandLeft, Garment, Shoes, AccLeft, AccRight, Ammo,           // aba Equip
    CostumeHeadTop, CostumeHeadMid, CostumeHeadLow, CostumeGarment,                                           // aba Especial
    ShadowArmor, ShadowWeapon, ShadowShield, ShadowShoes, ShadowAccRight, ShadowAccLeft,
}
public static class EquipSlots { public const int Count = 21; public static uint Mask(EquipSlot s); public static bool IsSpecial(EquipSlot s); }

public interface IEquipmentPrefs { int Tab { get; set; } bool Collapsed { get; set; } }

public sealed class EquipmentWindowModel
{
    public EquipmentWindowModel(IEquipmentPrefs prefs);
    public int Tab { get; }  public void SelectTab(int tab);                    // 0 Equip, 1 Especial (só duas abas, FR-1)
    public bool Collapsed { get; }  public void ToggleCollapsed();
    public int Version { get; }
    public ushort IndexAt(EquipSlot slot);          // 0: vazio
    public bool Sync(OwnInventory inventory);       // só compara inteiros quando nada mudou
    public bool Accepts(in InventoryItem item, EquipSlot slot);   // item.Location cobre a máscara e não está vestido
}
```

- `Sync` refaz um `ushort[21]` por varredura das 200 entradas só quando `inventory.Version` muda. Um item com vários bits em `WornAt` ocupa todos os slots (FR-4).
- Padrões: aba `Equip`, não minimizada. Valor lembrado fora da faixa: padrão, um `LogWarning`. `PlayerPrefsEquipmentPrefs`: chaves `Uninarok.Equipment.Tab/Collapsed`; a posição é a da base (id `equipment`).
- `Accepts` serve ao destaque dos slots no arrasto e à validação do `Drop` (FR-6).

### 4.5 Retrato (FR-5)

`EquipmentPortrait` (`Uninarok.World.UI`): cópia do padrão do `SkillWindowPortrait` (câmera ortográfica própria, `RenderTexture` num `Image`, `UnitView` fora do `UnitSystem` na camada `UiPortrait`, só com a janela aberta), com estas diferenças: área própria (`AreaWidth/AreaHeight` da região do personagem em `equipwin_bg2`, a conferir), `FarY = -30000` (distinto de -10000 e -20000), `Facing = UninarokDirection.South`, `Play(PcAnimation.Idle)`, sem o giro de cabeça. `SetLook(in UnitLook)`, `Open(Image)`, `Close()`, `Tick(float)`, `Dispose()`.

- **Escolha:** classe nova em vez de generalizar o `SkillWindowPortrait` (D3): este está implementado e testado, e as constantes de enquadramento e a pose sentada são dele.
- O `EquipmentBinder` lê o look como o `SkillWindowBinder.TryOwnLook` (`WorldModel`, `EntityLookMapping.ToUnitLook`) e só chama `SetLook` quando o look muda (FR-5: trocar de chapéu atualiza pelo `UNIT_LOOK_CHANGE` que o modelo já aplica). Aparência invisível: área vazia.

### 4.6 Vista e binder da janela `Equipamentos` (FR-1 a FR-7, FR-10 a FR-12)

```csharp
// Uninarok.World.UI
public sealed class EquipmentView
{
    public EquipmentView(UiRoot root, EquipmentSkin skin, StyleSheet style, VisualTreeAsset windowTree,
        ItemIconCache icons, ItemDatabase items);
    public UiWindow Window { get; }
    public Image PortraitImage { get; }
    public void Bind(EquipmentWindowModel model, OwnInventory inventory, OwnAttributes attributes);   // attributes só para ShowEquip
    public void Refresh();                                   // só quando uma das versões mudou
    public event Action<ushort> UnequipRequested;            // duplo clique no slot
    public event Action<ushort> DescriptionRequested;        // botão direito
    public event Action<ushort, EquipSlot> EquipRequested;   // soltar do inventário
    public event Action<bool> ShowEquipChanged;
    public event Action BonusClicked;                        // botão do rodapé (FR-12)
}
public sealed class EquipSlotView : VisualElement   // [UxmlElement]: ícone, nome, destaque
{
    public EquipSlot Slot { get; }
}

[DefaultExecutionOrder(973)]
public sealed class EquipmentBinder : MonoBehaviour
{
    public WorldBootstrap World; public UiWorldBinder Ui; public UiRoot Root; public OwnInput Input;
    public InventoryBinder Inventory;                         // descrição do item vestido
    public StyleSheet Style; public EquipmentSkin Skin;
    public EquipBonusSkin BonusSkin;
    public VisualTreeAsset WindowTree, BonusTree;
    public void ToggleWindow();        // Alt+Q
}
```

- **UXML (`EquipmentWindow.uxml`):** só as abas `Equip` e `Especial` (sem `Título` nem `Dano`, FR-1), a área do retrato (`Image`) e os 21 slots como `EquipSlotView` com nome fixo (`slot-head-top` etc.), em dois contêineres de aba; o fundo é `equipwin_bg2` na aba `Equip` e `equipwin_special` na aba `Especial` (troca de `backgroundImage` pela skin ao mudar de aba); o rodapé (caixa `Exibir Equip` / `Show Equip`, que **nasce desmarcada**, e botão `Bônus de Equip` com esse tooltip). Não há bloco de atributos aqui. O código leva o conteúdo e o rodapé à `UiWindow` (como o `InventoryView`) e só preenche textos.
- **Slot:** ícone (`ItemIconCache`, com `Identified`) e nome (`ItemDatabase.FullName(id, identified, refine)`, que já traz `+7` e `[3]`). Os dois só são refeitos quando o item do slot muda (0 B por frame). - **Interações (FR-6):** duplo clique (`ClickEvent.clickCount == 2`) → `UnequipRequested(index)`; botão direito → `DescriptionRequested(index)`. Cada slot é `IUiDropTarget`: `Accepts` = `payload is ItemDragPayload` e `model.Accepts(item, slot)`; `Drop` → `EquipRequested(index, slot)`. Com um arrasto de `ItemDragPayload` ativo, a vista destaca (classe `equip-slot--target`) os slots em que `Accepts` vale; o destaque some ao soltar ou cancelar. A vista lê `UiRoot.Drag` por uma propriedade `internal` só de leitura, o payload do arrasto ativo (nulo sem arrasto), e compara o valor em `Refresh`, sem alocar (D16).
- **Binder:** `EquipRequested` → `inventory.Equip(index, EquipSlots.Mask(slot))`; `UnequipRequested` → `inventory.Unequip`; `DescriptionRequested` → `InventoryBinder.ShowDescriptionOf(index)` (método público novo que chama o `Describe(index, in item)` existente, mesma `key` do inventário); `BonusClicked` → abre ou fecha a `EquipBonusView` (§4.7); `ShowEquipChanged` → `Attributes.SetShowEquip`.
- **Teclas (FR-1):** ação `World/EquipmentWindow` (`Alt+Q`), `OneModifier` Alt, lida com `Ui.ShortcutsAllowed && !UiWorldBinder.AltAndCtrlPressed`; abre ou fecha só a janela `Equipamentos`. A tecla `Alt+A` é do `StatusBinder` (§4.9). A hotbar já ignora letras com `Alt` (0020 D6); sem conflito com as teclas das specs existentes.
- **Minimizar (FR-1, FR-11):** `ShowMinimize = true`; `MinimizeClicked` → `ToggleCollapsed` (usa `UiWindow.Collapsed` da 0026). Aba e minimizado vão a `IEquipmentPrefs` na hora da mudança.
- **Dados:** como o `InventoryBinder`: `ItemDatabase.LoadAsync()` e `new ItemIconCache(items)` do próprio binder, liberados no `OnDestroy` (ONDA-1 §4). A janela nasce na primeira abertura (`Root.Windows` só vale depois do `Awake` do `UiRoot`).
- **Valores:** `LateUpdate` com a janela aberta: `Refresh` compara `model.Version` e `attributes.Version` (só `ShowEquip`); textos só são regravados quando o valor muda.

### 4.7 Janela `Bônus de Equip`: só layout (FR-12, FR-13, FR-14)

Sem modelo de dados, sem cálculo e sem leitura dos arquivos de propriedades do cliente (spec §3). A lista é sempre vazia.

```csharp
// Uninarok.World.UI
public interface IEquipBonusPrefs { int Width { get; set; } int Height { get; set; } }   // 0: sem valor lembrado

public sealed class EquipBonusView : IDisposable
{
    public const string WindowId = "equipment.bonus";
    public const int TabCount = 8;                          // Tud, Atb, Bon, Bat, Efe, Raç, Hab, Etc
    public EquipBonusView(UiRoot root, EquipBonusSkin skin, UiSkin uiSkin, StyleSheet style,
        VisualTreeAsset windowTree, IEquipBonusPrefs prefs);
    public UiWindow Window { get; }
    public int SelectedTab { get; }                         // 0 = Tud; não é lembrada
    public void SelectTab(int tab);
    public void Dispose();
}
```

- **Janela (FR-13):** `UiWindow` "Bônus de Equip", `ShowMinimize = false`, posição lembrada pela base (id `equipment.bonus`), segue a SPEC-0018. Moldura, abas e a área da lista em `EquipBonusWindow.uxml`; o fundo é o `bg` do original (§4.8).
- **Abas (FR-14):** oito elementos verticais por nome (`tab-0` a `tab-7`), com a imagem ligada ou desligada. `SelectTab` liga a escolhida e desliga a anterior (troca as classes `tab--on`/`tab--off` e o `backgroundImage` pela skin); a primeira (`Tud`) nasce ligada. Sem conteúdo por aba.
- **Lista (FR-13):** um `ListView` do UI Toolkit com `itemsSource` vazio e rolagem. O `makeItem` devolve um `Label` (nunca chamado enquanto vazio). Motivo do `ListView`: é o contêiner que a lista futura vai usar (D7); hoje só ocupa a área e mostra a rolagem quando houver itens.
- **Redimensionar (FR-13):** `UiResizer` (0026) pela alça no canto inferior direito, `cell = (1, 1)` (passo de 1 px), mínimo e máximo em pixels. Ao fim do arrasto grava `style.width/height` da janela e `IEquipBonusPrefs`. Na criação, aplica o tamanho lembrado. Sem valor lembrado (0), a largura é a do fundo e a altura é a maior entre a do fundo e a necessária para as oito abas em tamanho original, com o fundo esticado; essa altura é também o mínimo do `UiResizer` (D18). A base reenquadra a janela na tela quando ela cresce.
- **Botão (FR-12):** `EquipmentView.BonusClicked` → o `EquipmentBinder` abre ou fecha a janela (`windows.Open/Close`). A janela nasce no primeiro clique; fecha com o mundo (`CloseAll` da base) e pelo `Esc` como "janela da frente".
- **Prefs:** `PlayerPrefsEquipBonusPrefs`, chaves `Uninarok.EquipBonus.Width/Height`; valor ilegível ou fora da faixa: padrão e um `LogWarning`.

### 4.8 Imagens e skins (FR-1, FR-3, FR-8, FR-13, FR-14, FR-20)

Skins são `ScriptableObject` gerados por importador no molde do `RoInventorySkinImporter` (tabela peça, arquivo, destino; conversão pela sessão GRF `session.Context.Texture`; peça cuja conversão falha fica nula, com um `LogWarning` por peça; nunca editados à mão). Peça nula → estilo simples do `Equipment.uss`. Os menus entram em `docs/editor-tools.md`.

- **`EquipBonusSkin`** (`Data/UI/EquipBonusSkin.asset`), importador `RoEquipBonusSkinImporter` (menu `Uninarok/RO Import/Equipment bonus skin`). Origem: `texture/유저인터페이스/equipmentpropertieswnd/`, via GRF:

| Peça | Arquivo | Campo |
|---|---|---|
| Fundo | `bg.bmp` | `Background` |
| Aba `Tud` | `tab_total_on.bmp`, `tab_total_off.bmp` | `TabOn[0]`, `TabOff[0]` |
| Abas `Atb` a `Etc` | `tab_category1_on/off.bmp` a `tab_category7_on/off.bmp` | `TabOn[1..7]`, `TabOff[1..7]` |

  A associação `category1..7` → `Atb`, `Bon`, `Bat`, `Efe`, `Raç`, `Hab`, `Etc` é pela ordem numérica; conferir contra a captura do original na tarefa visual (R1). A pasta não tem peça de alça: o importador do bônus converte a mesma imagem do inventário (`btn_comparison_resize`) para o campo `ResizeHandle` da `EquipBonusSkin` (D17); peça nula → alça simples do uss.
- As imagens abaixo foram **decididas pelo responsável** (não há mais candidatas). Pasta-base: `Assets/Editor/GRF Resources~/data/texture/유저인터페이스/`, lida só pelo GRF (`session.Context.Texture`).

| Skin / importador | Peça | Arquivo | Campo |
|---|---|---|---|
| `EquipmentSkin` (`Data/UI/EquipmentSkin.asset`), `RoEquipmentSkinImporter` (menu `Uninarok/RO Import/Equipment skin`) | Fundo da aba `Equip` | `basic_interface/equipwin_bg2` | `Background` |
| | Fundo da aba `Especial` | `basic_interface/equipwin_special` | `SpecialBackground` |
| `StatusSkin` (`Data/UI/StatusSkin.asset`), `RoStatusSkinImporter` (menu `Uninarok/RO Import/Status skin`) | Fundo da janela `Atributos` | `statuswnd/w_statwin_bg` e `basic_interface/statwin0_bg` | `Background`, `Background0` |
| | Fundo com `Talentos` expandido | `statuswnd/w_ex_statwin_bg` | `ExpandedBackground` |
| | Botão de aumentar | `shortcut/btn_plus_normal`, `_over`, `_press`, `_disable` | `PlusNormal`, `PlusOver`, `PlusPress`, `PlusDisable` |

  Peça nula (conversão falhou) → estilo simples do uss, com um `LogWarning` por peça. Como `w_statwin_bg` e `statwin0_bg` se compõem (qual é moldura e qual é corpo) é fixado na conferência visual (R5). O botão de expandir/recolher `Talentos` não tem imagem decidida: usa o estilo simples do uss até haver decisão (R6). Com a opção de `Talentos` desligada, `ExpandedBackground` não é usado (a janela fica sempre com `Background` + `Background0`). Os importadores são rodados pela IA via Unity MCP, no mesmo commit do asset gerado.
- O tamanho inicial da janela de bônus sai do retângulo do sprite `Background` (o GRF entrega a textura convertida; nada de ler o `.bmp` à mão).

### 4.9 Janela `Atributos` (FR-1, FR-8, FR-9, FR-11, FR-20)

```csharp
// Uninarok.World
public interface IStatusPrefs { bool Collapsed { get; set; } bool TalentsExpanded { get; set; } }

public sealed class StatusWindowModel
{
    public StatusWindowModel(IStatusPrefs prefs, bool talentsEnabled);   // talentsEnabled = WorldSettings.FourthClassStats
    public bool Collapsed { get; }        public void ToggleCollapsed();
    public bool TalentsEnabled { get; }                                  // fixo na criação; falso: sem seção Talentos
    public bool TalentsExpanded { get; }                                 // sempre false com TalentsEnabled == false
    public void ToggleTalents();                                         // sem efeito se !TalentsEnabled; senão grava nas prefs na hora
}

// Uninarok.World, em WorldSettings (grupo "Client rules"), FR-20
[Tooltip("Habilita a seção Talentos (atributos de 4ª classe) na janela Atributos; desligada para servidor anterior à 4ª classe (SPEC-0027 FR-20).")]
public bool FourthClassStats;   // false por padrão

// Uninarok.World.UI
public sealed class StatusView
{
    public StatusView(UiRoot root, StatusSkin skin, StyleSheet style, VisualTreeAsset windowTree);   // a seção Talentos segue model.TalentsEnabled (no Bind)
    public UiWindow Window { get; }
    public void Bind(StatusWindowModel model, OwnStatus status, OwnAttributes attributes);
    public void SetGuild(string name);
    public void Refresh();                                   // só quando uma versão mudou
    public event Action<AttributeKind> RaiseRequested;
}

[DefaultExecutionOrder(974)]
public sealed class StatusBinder : MonoBehaviour
{
    public WorldBootstrap World; public UiWorldBinder Ui; public UiRoot Root; public OwnInput Input;
    public StyleSheet Style; public StatusSkin Skin; public VisualTreeAsset WindowTree;
    public void ToggleWindow();        // Alt+A
}
```

- **Janela:** `UiWindow` "Atributos", id `status`, `ShowMinimize = true`, posição lembrada pela base. UXML `StatusWindow.uxml`: seis linhas (valor, bônus, custo, botão `+` por nome `raise-str` etc.), valores de combate (`Atk`, `Matk`, `Hit`, `Critical`, `Def`, `Mdef`, `Flee`, `Aspd`), pontos, guild e a seção `Talentos` (opcional, abaixo). Fundo: `w_statwin_bg` + `statwin0_bg` recolhido; `w_ex_statwin_bg` com `Talentos` expandido (troca de `backgroundImage` e de tamanho da janela pela skin). Botão `+` com as quatro imagens da skin; desativado por `!CanRaise` (FR-8).
- **Tecla (FR-1):** ação `World/StatusWindow` (`Alt+A`), mesma regra de `ShortcutsAllowed`/`AltAndCtrlPressed` do §4.6; abre ou fecha só esta janela. Sem relação com o `Alt+Q`.
- **Opção de `Talentos` (FR-20, D15):** vive em `WorldSettings.FourthClassStats` (asset `Settings/World/WorldSettings.asset`, já o lugar das regras de servidor/cliente; `WorldBootstrap.Settings` é público). O `StatusBinder` lê `World.Settings.FourthClassStats` ao criar o modelo (`new StatusWindowModel(prefs, flag)`); mudar a opção vale na próxima execução (sem recarga a quente). Sem comando nem tecla de dev.
- **Talentos desligada (padrão):** o `StatusView.Bind` esconde o rótulo `Talentos`, o botão de expandir e a área dos doze rótulos (`display: none`, nomes `talents-label`, `talents-toggle`, `talents-area`); a janela fica sempre recolhida (`Background` + `Background0`), sem como expandir. A tela não reserva espaço para a seção.
- **Talentos ligada (FR-20):** o botão da seção chama `ToggleTalents`; o estado vai a `IStatusPrefs` na hora (FR-11) e a vista troca fundo (`ExpandedBackground`) e tamanho. Os doze rótulos ficam **estáticos no UXML com `0`**, sem botão `+` e sem ligação a dado do jogo (D13): `POD`, `STA`, `SAB`, `FEI`, `CON`, `CRV` (atributos) e `P.ATQ`, `S.ATQ`, `C.MAIS`, `T.CRÍT`, `TEN`, `TENM` (derivados), nomes `talent-pod` etc. Nenhum pacote novo.
- **Minimizar (FR-1, FR-11):** `MinimizeClicked` → `ToggleCollapsed`; `Collapsed` e `TalentsExpanded` vão às prefs na mudança. `PlayerPrefsStatusPrefs`: chaves `Uninarok.Status.Collapsed/TalentsExpanded`; padrão minimizado falso e `Talentos` recolhido; valor ilegível: padrão e um `LogWarning`. Com a opção desligada o `TalentsExpanded` lembrado é ignorado (não lido, não gravado): a janela abre recolhida mesmo que um valor antigo esteja nas prefs (FR-11).
- **Valores (FR-8, FR-9):** `LateUpdate` com a janela aberta: `Refresh` compara `status.Version`, `attributes.Version` e a versão do nome da guild; textos só são regravados quando mudam (0 B/frame). Formatos por `StatusFormat` (§4.3). O `StatusBinder` pede a guild do próprio ao abrir (§4.3) e a passa por `SetGuild`.
- **Escolha:** `StatusBinder` próprio, não parte do `EquipmentBinder` (D11): as janelas são independentes (FR-1) e não precisam de ícones nem do inventário.

## 5. Threading e ciclo de vida

Satisfaz FR-6, FR-7, FR-13, FR-20 e o critério de alocação da spec §5.

- Tudo na thread principal (dispatcher da sessão e Unity).
- `OwnAttributes` vive com a `WorldSession`; `Reset` em outro personagem ou login (junto de `Inventory.Reset`); a troca de mapa mantém.
- Modelos, vistas, caches e o retrato de `Equipamentos` vivem com o `EquipmentBinder`; os de `Atributos` vivem com o `StatusBinder`; o `OnDestroy` de cada um libera os próprios handles. Câmera e `RenderTexture` do retrato existem só com a janela `Equipamentos` aberta.
- **Janelas abertas e paradas: 0 B/frame.** Só comparação de versões e inteiros; textos só mudam quando o valor muda; o `ListView` vazio não gera trabalho; expandir `Talentos` só troca estilo. Alocações aceitas: criação das vistas, primeira carga de ícone, cold packets.
- `Esc`, `Alt` e travas: nenhuma das janelas captura o teclado, é modal ou liga `ActionLock` (como a de inventário).

## 6. Plano de testes

Satisfaz FR-1 a FR-14 e FR-20. Nenhum precisa de servidor; **os marcados (D) precisam dos dados extraídos do cliente (GRF)**. Cliente falso, bytes sintéticos e prefs em memória. Rodar só os testes da tarefa.

**Test-first:** pacotes, `OwnInventoryTests` (acréscimos), `OwnAttributesTests`, `EquipmentWindowModelTests`, `StatusWindowModelTests`, `StatusFormatTests`.

| Teste | Tipo | Cobre |
|---|---|---|
| `PacketSizeTests`, `PacketDecodeTests`, `OutgoingTests` (ampliados): os 9 pacotes novos | EditMode | §4.1; FR-2, FR-6, FR-8 a FR-10 |
| `OwnInventoryTests` (ampliado): `Unequip` e `Equip(index, location)` só em jogo e com índice ocupado; `Location` fora do subconjunto recusado; `0x013C` veste a munição e tira a anterior; recusa não muda nada | EditMode | FR-2, FR-4, FR-6, FR-7 |
| `OwnStatusTests` (ampliado): variáveis 9 e 41 a 53; `SetCombat`; `Reset` | EditMode | FR-9 |
| `OwnAttributesTests`: `0x00BD` grava valores e custos; `0x0141` base e bônus; `0x00BE` custo; `CanRaise` com 3 pontos e custo 2; `Raise` envia `0x00BB` e não muda nada; ack recusado; `ShowEquip` começa falso e `0x02DA` o muda; `SetShowEquip` envia `0x02D8`; fora do jogo não envia; `Reset`; troca de mapa mantém | EditMode | FR-8, FR-9, FR-10 |
| `StatusFormatTests`: `"12 + 45"`, `Aspd`, zeros | EditMode | FR-9 |
| `EquipmentWindowModelTests`: máscara de cada `EquipSlot`; arco nas duas mãos; visual só na aba Especial; slot vazio; `Accepts` por `Location`; só duas abas (aba fora da faixa volta ao padrão); prefs ilegíveis; `Sync` só muda com a versão | EditMode | FR-1 a FR-4, FR-6, FR-11 |
| `StatusWindowModelTests`: padrões; `ToggleCollapsed` e `ToggleTalents` gravam nas prefs; prefs ilegíveis; opção desligada: `TalentsExpanded` falso, `ToggleTalents` sem efeito e nada gravado, mesmo com `true` nas prefs; opção ligada: lembra o estado | EditMode | FR-11, FR-20 |
| `WorldSettingsTests` (ampliado): `FourthClassStats` é falso por padrão | EditMode | FR-20 |
| `EquipmentViewPlayTests`: `Alt+Q` abre e fecha só `Equipamentos` (sem abrir `Atributos`); linha dev não abre; duas abas apenas; fundo troca entre `Equip` e `Especial`; minimizar; faca `+7 [3]` na mão direita; duplo clique retira; botão direito abre a descrição; soltar do inventário veste e destaca os slots; recusa não muda o slot; `Show Equip` nasce desmarcado; aba e minimizado lembrados | PlayMode | FR-1 a FR-7, FR-10, FR-11 |
| `StatusViewPlayTests`: `Alt+A` abre e fecha só `Atributos`; minimizar uma janela não afeta a outra; botão `+` ativo só com pontos (3 pontos, custo 2); guild do próprio na linha; opção desligada (padrão): rótulo e botão `Talentos` ausentes, nenhum dos doze rótulos visível, fundo `w_statwin_bg` + `statwin0_bg`; opção ligada: rótulo e botão presentes, o clique expande e recolhe, o fundo troca para `w_ex_statwin_bg`, os doze rótulos (`POD`, `STA`, `SAB`, `FEI`, `CON`, `CRV`, `P.ATQ`, `S.ATQ`, `C.MAIS`, `T.CRÍT`, `TEN`, `TENM`) aparecem com `0` e sem botão `+`; minimizado lembrado ao recriar, e `Talentos` expandido lembrado só com a opção ligada | PlayMode | FR-1, FR-8, FR-9, FR-11, FR-20 |
| `EquipmentPortraitPlayTests`: abre, troca o look, fecha e libera câmera e textura | PlayMode | FR-5 |
| `EquipBonusViewPlayTests`: botão do rodapé abre e fecha a janela (tooltip `Bônus de Equip`); oito abas, a primeira ligada; clicar liga a escolhida e desliga a anterior; lista sempre vazia; redimensionar pelo canto respeita mínimo e máximo; tamanho e posição lembrados ao recriar | PlayMode | FR-12 a FR-14 |
| `RoEquipBonusSkinImporterTests` (D): as 17 peças de `equipmentpropertieswnd` convertem pelo GRF; peça ausente fica nula com aviso; segunda execução idêntica | EditMode | FR-13, FR-14 |
| `RoEquipmentSkinImporterTests` (D): `equipwin_bg2` e `equipwin_special` convertem pelo GRF; peça ausente fica nula com aviso | EditMode | FR-1, FR-3 |
| `RoStatusSkinImporterTests` (D): `w_statwin_bg`, `statwin0_bg`, `w_ex_statwin_bg` e as quatro `btn_plus_*` convertem pelo GRF; peça ausente fica nula com aviso; segunda execução idêntica | EditMode | FR-1, FR-8, FR-20 |
| `EquipmentAllocationPlayTests`: as duas janelas abertas e paradas (com a opção ligada e `Talentos` expandido, e com a opção desligada), 0 B | PlayMode | spec §5 |

A conferência visual contra o cliente original (formatos de FR-9, aparência de FR-1, FR-13, FR-14 e FR-20, composição `w_statwin_bg` + `statwin0_bg`, ordem das abas do bônus) e o roteiro em build de release no servidor local (spec §5) são do responsável. Não há tarefa de fixtures.

## 7. Migração e compatibilidade

Satisfaz FR-1 a FR-14 e FR-20.

| Fase | Conteúdo | Depende |
|---|---|---|
| F1 | Pacotes, docs e `INDEX.md` | nada |
| F2 | Acréscimos do `OwnInventory`; `OwnStatus`; `OwnAttributes`; `StatusFormat`; `WorldSession` | F1 |
| F3 | `EquipSlot`, `EquipmentWindowModel`, prefs; `EquipmentSkin` e importador | F2 |
| F4 | `EquipmentView`, retrato, `EquipmentBinder` (botão de bônus ainda sem janela) | F3 |
| F5 | `StatusWindowModel`, prefs; `StatusSkin` e importador; `StatusView`, `StatusBinder`, `Talentos` | F2 (independe de F3 e F4) |
| F6 | `EquipBonusSkin` e importador; `EquipBonusView` (abas, `ListView` vazio, redimensionar, prefs); botão ligado | F4 |
| F7 | Cena `Bootstrap`, `.inputactions`, alocação | F4, F5, F6, com a `main` integrada |

F1 a F4 entregam FR-1 a FR-7, FR-10 e FR-11 (`Equipamentos`); F5 entrega FR-8, FR-9, FR-20 e o FR-1/FR-11 de `Atributos`; F6 entrega FR-12 a FR-14. F5 e F4 podem andar em paralelo.

- **SPEC-0026:** o `OwnInventory` só ganha (§4.2); `0x0B39`/`0x0B41` não mudam. `InventoryBinder` ganha um método público.
- **SPEC-0038 (quebrado):** nada de `0x02BB` ou `Damaged` aqui; a 0038 trata o que precisar.
- **SPEC-0037:** o nome da guild vem do `UnitNames`; ela pode trocar a fonte pelo `0x02F7`.
- **SPEC-0022:** ao migrar os atalhos, inclui `Alt+Q` e `Alt+A` em `ShortcutsAllowed` (já é o que o binder lê).
- **Arquivos compartilhados** (ONDA-1 §9): `PacketIds.cs`, `INDEX.md`, `WorldSession.cs` (3 linhas), `OwnStatus.cs`, `.inputactions`, `InventoryBinder.cs` (só F4), prefab `Entry` (só F7; os dois binders entram juntos).
- Docs no mesmo commit do código: pacotes e `editor-tools.md`.

## 8. Decisões

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | `OwnAttributes` separado, com os próprios tratadores | Pôr tudo no `OwnStatus` e no `WorldSession`: cresceria o `WorldSession` (ONDA-1 §6) |
| D2 | O estado de combate entra no `OwnStatus` (variáveis `0x00B0`) e o `0x00BD` por `SetCombat` | Modelo de atributos separado para os valores de combate: duplicaria o `SetParameter` |
| D3 | `EquipmentPortrait` novo, no padrão do `SkillWindowPortrait` | Generalizar o `SkillWindowPortrait`: já implementado e testado, e a pose e o enquadramento são dele |
| D4 | `0x013C` tratado no `OwnInventory`, aqui | Esperar a 0038: o slot de munição (FR-2) depende dele |
| D5 | `SetShowEquip` muda o estado ao enviar, porque o `0x02D8` não tem resposta; começa falso | Esperar uma resposta: ela não existe (E6); o estado ficaria sempre falso |
| D6 | A guild vem do `UnitNames` do próprio | Pacote `0x02F7`: é da 0037 e não está implementado |
| D7 | `Bônus de Equip` só layout, com `ListView` vazio, sem modelo de dados (spec §3) | Calcular os bônus ou ler os arquivos de propriedades do cliente: fora do escopo até a pesquisa das funções Lua; um `VisualElement` simples no lugar do `ListView`: a lista futura teria de trocar o contêiner |
| D8 | `UiResizer` da 0026 com passo de 1 px | Novo redimensionador: o existente atende; só a célula muda |
| D9 | `Equip(index, location)` por slot de destino | Só `Equip(index)`: o arrasto num acessório não escolheria o lado |
| D10 | Valor do `0x00BC` ignorado (preso a 255); vale o `0x0141` | Usar o ack: erraria acima de 255 |
| D11 | `EquipmentBinder` dono de `Equipamentos` e `Bônus de Equip` (o botão está no rodapé de `Equipamentos`); `StatusBinder` dono de `Atributos` | Um binder único para tudo: as janelas são independentes (FR-1) e `Atributos` não usa ícones nem inventário. Um binder por janela, inclusive o do bônus: o botão e a janela ficariam repartidos |
| D12 | `EquipBonusSkin` separada da `EquipmentSkin`, gerada pelo GRF no molde das outras skins | Mesma skin para as duas janelas: pastas e ciclos de importação diferentes; ler os `.bmp` à mão: proibido |

| D13 | `Talentos` com doze rótulos estáticos no UXML, valor `0`, estado expandido em `IStatusPrefs` (FR-20, spec §3) | Ligar a `OwnAttributes` ou criar modelo de 4ª classe: os valores não funcionam nesta spec e o contrato seria especulativo |
| D15 | Opção `WorldSettings.FourthClassStats` (bool, falso), lida pelo `StatusBinder` e passada ao `StatusWindowModel` na criação (FR-20) | Avaliados os `ScriptableObject` de configuração existentes (`UiSettings`, `ChatSettings`, `TargetUiSettings`, `CombatSettings`, `SkillSettings`): `UiSettings` é só escala da interface; `WorldSettings` já guarda as regras do servidor/cliente (grupos "Server rules"/"Client rules") e chega ao binder por `WorldBootstrap.Settings`. Rejeitados: `PlayerPrefs` (é escolha do projeto/servidor, não do jogador, e FR-11 é só estado de janela); constante ou `#if` (exigiria recompilar); asset novo só para um bool; ler do servidor (o pacote não diz se a 4ª classe existe) |
| D14 | `EquipmentSkin` e `StatusSkin` separadas, com imagens fixadas pelo responsável | Uma skin só: ciclos de importação e janelas independentes; manter candidatas "a conferir": o responsável já decidiu |
| D16 | `UiIconDrag` (SPEC-0018) ganha uma propriedade `internal` só de leitura com o payload do arrasto ativo, lida pela `EquipmentView` para o destaque (FR-6); decisão do responsável em 2026-12-15 | Eventos de início e fim de arrasto no `UiIconDrag`: mexem mais num componente comum; entregar sem destaque: deixaria o FR-6 parcial |
| D17 | A alça de redimensionar do `Bônus de Equip` vem de `EquipBonusSkin.ResizeHandle`, convertida de `btn_comparison_resize` pelo importador do bônus; decisão do responsável em 2026-12-15 | Passar a `InventorySkin` à `EquipBonusView` e ao binder: muda a assinatura e acopla à skin do inventário; alça só em uss: perde a imagem original. A `UiSkin` não tem essa peça |
| D18 | A janela `Bônus de Equip` abre com altura suficiente para as oito abas em tamanho original (o fundo de 280x200 é esticado), e essa é a altura mínima; decisão do responsável em 2026-12-15 | Abrir em 280x200 como o sprite: as abas (272 px no total) encolhem e distorcem; sobrepor as abas: esconde parte dos rótulos das imagens |

**Nota (revisão da spec, 2026-12-15, equipamento e atributos em duas janelas e FR-20):** `Equipamentos` e `Atributos` viraram janelas independentes (FR-1); saíram de `EquipmentWindowModel` o `AttributesVisible` e do `EquipmentView` os eventos/valores de atributos, que foram para `StatusWindowModel`/`StatusView`/`StatusBinder` (§4.9); o `Alt+A` virou abre/fecha simples (antes alternava a visibilidade do bloco). Fases renumeradas (F5 `Atributos`, F6 `Bônus`, F7 cena). Prefs por janela (FR-11); guild do próprio (FR-9); `Show Equip` já nascia desmarcado (FR-10). Alternativa rejeitada: manter o bloco de atributos dentro de `Equipamentos` com visibilidade alternável (D11).

**Nota (revisão da spec, 2026-12-15, FR-20 opcional):** `Talentos` passou a existir só com a opção de configuração ligada (desligada por padrão); doze rótulos conhecidos; `FR-11` lembra `TalentsExpanded` só com a opção ligada. Mudou: `StatusWindowModel` (recebe `talentsEnabled`), `WorldSettings` (`FourthClassStats`), `StatusView`/`StatusBinder` (visibilidade), testes, R5-R7 (D15). Alternativa rejeitada: `Talentos` sempre presente (servidor pode ser anterior à 4ª classe).

**Nota (revisão da spec anterior, 2026-12-15):** FR-15 a FR-19 saíram e o `Bônus de Equip` virou só layout (D7, D12). Saíram: fase F0, `EquipmentRules`, `EquipmentBonusCalculator`, `EquipBonusModel`, `RoEquipmentRulesImporter`, leitura de `equipmentproperties`/`OptionInfo`, `Grade`/`ItemOptions` e `0x02BB`/`Damaged` (só serviam ao cálculo), riscos de esquema Lua e dados. Alternativa rejeitada: manter o modelo de dados vazio para a lista futura (especular sobre um contrato desconhecido). FR-10 e FR-9 ajustados (D5, D6).

## 9. Riscos

| Risco | Mitigação |
|---|---|
| **R1** Ordem das abas do bônus: `tab_category1..7` pode não corresponder a `Atb` a `Etc` na ordem numérica | Conferir contra a captura do original na tarefa visual; é só a tabela do importador |
| **R2** `0x02DA` só vem com `display_config_messages & 0x20`; sem ele `Show Equip` abre desmarcado mesmo ligado no servidor | Conferir a configuração do servidor local; rAthena não conferido |
| **R3** Lado de `Matk1`/`Matk2` e soma de `Flee2`/`Mdef2` no formato `12 + 45` | Conferência visual contra o original (FR-9); anotar em §8 |
| **R4** Número do `0x00BD` (44 bytes) e demais tamanhos | Conferir `packets_len` do PACKETVER 20220406 na F1 |
| **R5** Composição de `w_statwin_bg` + `statwin0_bg` (qual é moldura/cabeçalho e qual é corpo) e a relação com `w_ex_statwin_bg`; com a opção desligada o fundo recolhido é o único visível, e os dois fundos precisam caber sem a área de `Talentos` | Conferir contra a captura do original na F5, com a opção desligada e ligada; é só o uss e a tabela da skin |
| **R6** A spec não nomeia a imagem do botão expandir/recolher de `Talentos` (os doze rótulos agora são conhecidos, FR-20) | Estilo simples até haver decisão; pedir a imagem ao responsável se a captura não bastar |
| **R7** A opção só vale na próxima execução e é por projeto (não por jogador); esquecer de ligá-la com servidor de 4ª classe esconde `Talentos` | Tooltip no campo; documentar na descrição do `WorldSettings`; sem recarga a quente |

## 10. Rastreabilidade

| FR | Seções |
|---|---|
| FR-1 | 1 (E1), 2, 4.4, 4.6, 4.8, 4.9, 6, 8 (D11, D14) |
| FR-2 | 1 (E1, E2), 4.1, 4.2, 4.4, 4.6, 6, 8 (D4) |
| FR-3 | 4.4, 4.6, 4.8, 6 |
| FR-4 | 1 (E1), 4.2, 4.4, 6 |
| FR-5 | 4.5, 4.6, 6, 8 (D3) |
| FR-6 | 1 (E7), 4.1, 4.2, 4.4, 4.6, 6, 8 (D9) |
| FR-7 | 2, 4.2, 4.3, 4.6, 6 |
| FR-8 | 1 (E3 a E5), 4.1, 4.3, 4.8, 4.9, 6, 8 (D1, D10) |
| FR-9 | 1 (E3, E4, E8), 4.1, 4.3, 4.9, 6, 8 (D2, D6), 9 (R3) |
| FR-10 | 1 (E6), 4.1, 4.3, 4.6, 6, 8 (D5), 9 (R2) |
| FR-11 | 4.4, 4.6, 4.9 (`TalentsExpanded` só com a opção ligada), 6 |
| FR-12 | 4.6, 4.7, 6, 8 (D11) |
| FR-13 | 4.7, 4.8, 6, 8 (D7, D8, D12) |
| FR-14 | 4.7, 4.8, 6, 8 (D7, D12), 9 (R1) |
| FR-20 | 1, 3, 4.8, 4.9, 5, 6, 8 (D13, D15), 9 (R5, R6, R7) |
