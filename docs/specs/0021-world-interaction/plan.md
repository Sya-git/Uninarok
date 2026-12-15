# PLAN-0021: Interação no mundo

| Implements | [spec.md](spec.md) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Fronteiras com os planos 0022, 0023, 0026 e 0028: [ONDA-1](../ONDA-1.md), normativo. Pacotes: [INDEX](../0001-networking-core/Packets/INDEX.md). Caminhos relativos a `Uninarok-client/Assets/`, salvo indicação.

## 1. Restrições e premissas

- `PACKETVER` 20220406, Hercules (rAthena: mesmos pacotes). UI Toolkit. Tudo na thread principal.
- Sem biblioteca nova. Sem comando, tecla ou ferramenta de dev nova.
- A trava de conversa também impede pegar item e usar skill (SPEC-0028 FR-8). Ela é da 0028, que a checa em `OwnCombat.PickUp` e `OwnSkillUse` (a repetição do pedido morre com o `Combat.Cancel()` de `SetLock`). Este plano não a implementa.

Fatos conferidos no código e no servidor:

| Fato | Onde |
|---|---|
| O id de mensagem do servidor é o índice (base 0) da linha de `msgstringtable_ml.csv` | `messages_main.h` contra o CSV: ids 0, 52, 53, 56, 153, 220, 221 batem |
| Textos usados: 183 `%s : %d un` (FR-9), 696 ` - %d obtido.` (FR-13), 52, 53, 220, 221, 279 (FR-14) | CSV, coluna 7 (pt) |
| Jogador responde com `0x0A30`; NPC, monstro comum, pet e companheiros respondem com **`0x0ADF`** (58 bytes), ainda sem doc | `clif.cpp` (`clif_*name_ack`), `packets_struct.h` |
| Monstro com `show_mob_info` responde `0x0A30` com nível/HP em `party_name`; guardião usa `guild_name` e `position_name` (castelo) | `clif_mobname_*` |
| O servidor reenvia o nome quando muda (grupo, guild, cargo, nome de NPC, HP de monstro) | `clif->charnameupdate`, `clif->blname_ack(0, …)` |
| Coleta recusada gera uma única resposta `0x0B41` com o motivo | `pc_takeitem`, `clif_parse_TakeItem` |
| Portal é unidade NPC com job 45 (`WARP_CLASS`); 139 é portal oculto | `npc.h` |

A confirmar durante a execução (marcados **Lead** no texto): numeração das ações de `cursors.act`, mapeamento resultado → mensagem, cores dos nomes, posição do nome, formato de `titletable_ptbr.lub`.

## 2. Arquitetura

```mermaid
flowchart TB
    subgraph Editor
        IMP[RoImport: mensagens, títulos, itens, ícones]
    end
    IMP --> CD[Uninarok.ClientData]
    subgraph World
        NET[pacotes] --> WS[WorldSession]
        WS --> UN[UnitNames]
        WS --> OC[OwnCombat]
        TR[TargetRules, TargetNameFormat]
    end
    subgraph World.View
        CP[CellPicker] --> OI[OwnInput]
        UP[UnitPicker] --> OI
        TR --> UP
        OI --> MC[MouseCursor]
        OI --> OC
        OI -->|NpcPressed| S28[0028]
    end
    subgraph World.UI
        TB[TargetBinder] --> NV[TargetNamesView]
        TB --> PV[PickupNoticeView]
    end
    OI -->|HoverTarget| TB
    UN --> NV
    WS -->|ItemAdded| PV
    OC -->|PickupRefused| PV
    CD --> TB
    WS -.->|ItemAdded| S22[0022 e 0026]
```

Por frame: `OwnInput` acha a célula, depois o alvo (`UnitPicker` + `TargetRules`), decide cursor e clique e publica `HoverTarget`. As vistas (`LateUpdate`, depois da câmera) leem `HoverTarget` e o alvo do ataque e posicionam os nomes. Satisfaz FR-1 a FR-16.

## 3. Assemblies e arquivos

| Caminho | Assembly | Conteúdo | Fase |
|---|---|---|---|
| `Scripts/ClientData/` (novo, refs `Unity.Addressables`, `Unity.ResourceManager`) | `Uninarok.ClientData` | `ClientMessageTable`, `ClientText`, `ClientDataKeys` | 0 |
| `Scripts/UI/UiRoot.cs` | `Uninarok.UI` | `WorldLayer`, `ModalLayer` | 0 |
| `Editor/RoImport/Core/Skills/RoMsgStringTable.cs` | RoImport.Core | leitura de todas as linhas | 0 |
| `Editor/RoImport/Editor/ClientData/` | RoImport.Editor | `RoClientMessageImporter` (0); `RoClientTitleImporter`, `RoItemDataImporter`, `RoClientDataAddressables` (1) | 0, 1 |
| `Scripts/ClientData/` | `Uninarok.ClientData` | `ItemTableAsset`, `ItemDatabase`, `ClientTitleTable` | 1 |
| `Editor/RoImport/Core/Catalog/Tables/RoItemTable.cs` | RoImport.Core | nomes e `slotCount` | 1 |
| `Scripts/World/UI/ItemIconCache.cs` | `World.UI` | ícones de item | 1 |
| `Scripts/World/Targeting/TargetRules.cs` | `World` | regras puras de alvo | 2 |
| `Scripts/World/Combat/PickupMessages.cs` | `World` | resultado da coleta para id de mensagem | 5 |
| `Scripts/World/WorldSession.cs`, `Networking/.../In/Map/ITEM_PICKUP_ACK.cs` | vários | `Names`, `ItemAdded`, `Refine` | 4, 5 |
| `Scripts/World/View/Combat/UnitPicker.cs` | `World.View` | reescrito | 2 |
| `Scripts/World/View/OwnInput.cs`, `WorldSettings.cs`, `Combat/CombatSettings.cs` | `World.View`, `World` | clique, hover, áreas; remove `PickMinPx` | 2 |
| `Scripts/World/View/MouseCursor.cs`, `CameraRig/RoCameraInput.cs`, `World/OwnCharacter.cs`, `Combat/OwnCombat.cs` | vários | cursores, rotação, virar para o item | 3 |
| `Scripts/Networking/Runtime/Packets/` | `Networking` | `REQUEST_UNIT_NAME`, `UNIT_NAME_ACK`, `UNIT_NAME_ACK_NPC` | 4 |
| `Scripts/World/Names/UnitNames.cs`, `TargetNameFormat.cs` | `World` | cache e texto de nomes | 4 |
| `Scripts/World/UI/TargetNamesView.cs`, `TargetUiSettings.cs`, `UI/Target.uss`, `UI/Target/TargetNames.uxml`, `TargetName.uxml` | `World.UI` | nomes (emenda T7.9: a moldura e cada rótulo são UXML, campos `NamesTree` e `NameTree` do `TargetBinder`, ligados na cena; o código só liga texto, cor e posição) | 4 |
| `Scripts/World/UI/PickupNoticeView.cs`, `TargetBinder.cs`, `UI/Target/PickupNotice.uxml` | `World.UI` | aviso e ligação (emenda T7.8: o bloco é UXML, campo `PickupTree` do `TargetBinder`, ligado na cena) | 5 |
| `Scenes/Bootstrap.unity`, `Settings/World/TargetUiSettings.asset` | | ligação | 6 |

`Uninarok.World.asmdef` (por `TargetNameFormat`; a 0022 também o usa), `Uninarok.World.UI.asmdef`, `Uninarok.RoImport.Editor.asmdef` e os de teste passam a referenciar `Uninarok.ClientData`. Testes novos do assembly em `Tests/EditMode/ClientData/`.

### 3.1 Fases

| Fase | Entrega | FRs |
|---|---|---|
| **0. Tarefa base (ONDA-1 §0)**, primeira e na `main` antes de 0021 e 0023 seguirem em paralelo | assembly, `ClientMessageTable`, camadas do `UiRoot` | FR-9, FR-13, FR-14 |
| 1. Dados de item e títulos | `ItemDatabase`, ícones, `ItemIconCache`, títulos | FR-7, FR-9, FR-13 |
| 2. Alvo e clique | `TargetRules`, `UnitPicker`, `OwnInput`, `NpcPressed` | FR-3 a FR-6, FR-15, FR-16 |
| 3. Cursor | ações, clique, rotação, portal, virar para o item | FR-1, FR-2, FR-12 |
| 4. Nomes | pacotes, `UnitNames`, vista | FR-7 a FR-11 |
| 5. Avisos | `ItemAdded`, `PickupRefused`, vista | FR-13, FR-14 |
| 6. Ligação | cena, docs, conferência no jogo | todos |

## 4. Contratos

### 4.1 Tarefa base (FR-9, FR-13, FR-14)

```csharp
namespace Uninarok.ClientData {
    public sealed class ClientMessageTable : ScriptableObject {
        public bool TryGet(int id, out string text);              // id = id do servidor
        public bool TryGetByKey(string key, out string text);     // "MSI_EA2"
        public static AsyncOperationHandle<ClientMessageTable> LoadAsync();
    }
    public static class ClientText {                              // %s e %d, na ordem
        public static string Format(string template, params object[] args);
    }
}
// Uninarok.UI.UiRoot
public VisualElement WorldLayer { get; }   // abaixo da HudLayer: nomes, balões, placas
public VisualElement ModalLayer { get; }   // acima das janelas, abaixo do Overlay
```

- Asset: `string[] Keys, Texts`, indexados pelo id. O dicionário de chaves é montado na primeira busca.
- `RoMsgStringTable.TryReadAll(path, log, out rows)`: **toda** linha física ocupa um índice, inclusive vazia ou indecodificável (entrada vazia). O leitor atual pula linhas vazias e filtra por chave; ele não muda de comportamento.
- Texto: coluna 7 (pt); vazio cai na 2 (en). `TryGet` devolve falso para id fora da faixa ou texto vazio.
- Importador: menu `Uninarok/RO Import/Client messages`, grava `Data/Client/ClientMessages.asset`; grupo Addressables `client-data` com a pasta `Data/Client`. Idempotente. Lê o CSV com `System.IO` (mesma exceção do PLAN-0014 D8).
- `WorldLayer` e `ModalLayer` usam `Stretch` como as outras camadas. Ordem final: `WorldLayer`, `HudLayer`, janelas, `ModalLayer`, `Overlay`.

### 4.2 Dados de item e títulos (FR-7, FR-9, FR-13)

```csharp
public sealed class ItemDatabase {
    public static AsyncOperationHandle<ItemDatabase> LoadAsync();
    public void Release();
    public string Name(uint id, bool identified);
    public string FullName(uint id, bool identified, int refine);   // "+7 Faca [3]"
    public AssetReferenceSprite Icon(uint id, bool identified);     // null: sem ícone
}
public sealed class ClientTitleTable : ScriptableObject { public bool TryGet(int titleId, out string title); }
// World.UI
public sealed class ItemIconCache : IDisposable {                   // molde do SkillIconCache
    public ItemIconCache(ItemDatabase items);
    public int Version { get; }
    public bool TryGet(uint itemId, bool identified, out Sprite icon);
}
```

- `ItemTableAsset`: registros ordenados por id (`Name`, `UnidentifiedName`, `Slots`, `Icon`, `UnidentifiedIcon` como índices) e `AssetReferenceSprite[] Icons` sem repetição.
- `FullName`: identificado = `+{refine} ` (se > 0) + nome + ` [{slots}]` (se > 0); não identificado = só o nome de não identificado. Cartas ficam fora.
- Item desconhecido: `#<id>` e um `LogWarning` por id.
- `RoItemTable` passa a manter `identifiedDisplayName`, `unidentifiedDisplayName` e `slotCount`; os parâmetros novos de `RoItemInfo` são opcionais, para os usos atuais não mudarem. A 0026 acrescenta descrição e ilustração.
- Ícones: `texture/유저인터페이스/item/<resourceName>.bmp` por `RoImportContext.Texture` (sprite de UI), em lote. A pasta de saída é uma entrada de pasta do grupo `client-item-icons`. Ícone ausente: referência nula e um resumo no relatório. Arquivos RO só por GRF.
- Títulos: `datainfo/titletable_ptbr.lub` pelo leitor Lua do RoImport (**Lead:** nome da tabela global e forma das entradas).
- Menus: `Client titles` e `Item data`, em `Uninarok/RO Import/`, listados em `docs/editor-tools.md`.

### 4.3 Escolha do alvo (FR-3, FR-4, FR-5, FR-6, FR-15)

```csharp
namespace Uninarok.World {
    public enum TargetKind : byte { None, Monster, Item, Npc, Portal, Player, Own, Companion, Pet }
    public enum TargetHit : byte { None, Cell, Drawing }      // Drawing inclui a área mínima
    public enum AimMode : byte { Walk, Offensive, Support, GroundSkill }
    public readonly struct TargetCandidate { public readonly uint Id; public readonly TargetKind Kind; public readonly TargetHit Hit; public readonly float Depth; }
    public static class TargetRules {
        public static TargetKind KindOf(in Entity e, uint ownId, bool invisible);
        public static int Rank(TargetKind kind, AimMode mode);                 // menor ganha; -1 não é alvo
        public static bool Better(in TargetCandidate a, in TargetCandidate b, AimMode mode);
        public static bool TakesPress(TargetKind kind);                        // Monster, Item, Npc
    }
}
// Uninarok.World.View
public bool UnitPicker.TryPick(WorldPresenter p, WorldModel model, Camera camera, Vector2 pointer,
    int cellX, int cellY, AimMode mode, float unitMinPx, float itemMinPx, out TargetCandidate best);
```

- `KindOf`: monstro ou pet/companheiro morto = `None`; jogador morto continua; invisível (`EntityLookMapping.IsInvisible`) = `None`; NPC com job 45 = `Portal`; job 139 = `None`; homúnculo, mercenário e elemental = `Companion`.
- `Rank` (menor ganha):

| Tipo | Walk | Offensive | Support |
|---|---:|---:|---:|
| Monster | 0 | 0 | 2 |
| Item | 1 | - | - |
| Npc | 2 | - | - |
| Portal | 3 | - | - |
| Player, Companion | 4 | 1 | 0 |
| Pet | 4 | 1 | 3 |
| Own | 5 | 2 | 1 |

  `GroundSkill`: nenhum alvo (o clique é de célula; FR-4 manda mostrar só o alvo que o clique pegaria). `Support` vale quando `Skills.TryGet(ArmedSkill).IsSupport`.
- `Better`: rank; empate: `Drawing` vence `Cell`; empate: menor profundidade (mais perto da câmera).
- Desenho: `PickRect` da vista projetado para pixels de tela (`WorldToScreenPoint` dos cantos no plano da câmera), expandido em volta do centro até `unitMinPx` ou `itemMinPx`. Sem desenho (portal sem sprite, ainda carregando): retângulo mínimo centrado na posição da unidade projetada.
- Acerto por célula: só monstro e item. Monstro usa a célula mostrada (`RoundToInt(PosX/PosY)`), item usa `CellX/CellY`.
- `WorldSettings` ganha `UnitClickAreaPx = 90` e `ItemClickAreaPx = 50` (pixels de tela, sem zoom). `CombatSettings.PickMinPx` sai.
- Sem alocação por frame.

### 4.4 Clique (FR-5, FR-12, FR-16)

`OwnInput` continua o único leitor do botão. Novos membros:

```csharp
public event Action<uint> NpcPressed;            // consumido pela 0028
public uint HoverTarget { get; private set; }    // 0: nenhum
public RoCameraInput CameraInput;                // cena
```

`Step(now, over, x, y, uint unit)` mantém a assinatura; o tipo vem do modelo via `KindOf`. No aperto, sem skill armada, nesta ordem:

1. Shift: `TurnTowards` se há célula; nunca age no alvo.
2. `Monster`: `combat.Attack` (mantém `_onMonster`, `_pressedTarget` e o `HoldAttackMs` atuais).
3. `Item`: `combat.PickUp`; toca a animação de pegar do cursor.
4. `Npc`: `NpcPressed?.Invoke(id)`. Sem assinante, não faz nada.
5. Demais (`Player`, `Own`, `Companion`, `Pet`, `Portal`, nada): chão, como hoje.

Nos casos 2 a 4, `_holding` fica falso: segurar e mover o mouse não anda nem troca o alvo. Com skill armada, `RouteArmed` recebe o id escolhido no modo da skill. Morto ou sentado: as regras atuais de `OwnCharacter`/`OwnCombat` valem; o hover (cursor e nome) continua mesmo morto.

### 4.5 Cursor (FR-1, FR-2, FR-12)

```csharp
public enum MouseCursorKind : byte { Default = 0, Talk = 1, Click = 2, Rotate = 4, Attack = 5, Door = 7, Pick = 9, NoWalk = 13 }  // Lead
internal void MouseCursor.PlayOnce(MouseCursorKind kind);   // toca uma vez e volta
public bool MouseCursor.OverUi { get; set; }
public bool RoCameraInput.Rotating { get; }                 // arrasto direito em curso, não iniciado sobre a UI
```

Só o `OwnInput` escreve `Kind`, `OverUi` e `PlayOnce`; a skill segue em `ShowAction`. Precedência:

| # | Condição | Cursor |
|---|---|---|
| 1 | `Rotating` | `Rotate` |
| 2 | ponteiro sobre a UI ou fora da janela | `Default` (inclusive com skill armada) |
| 3 | skill armada | `ShowAction` (SPEC-0015) |
| 4 | `PlayOnce` em curso | `Pick` animado |
| 5 | alvo | `Attack`, `Talk`, `Pick` (parado no quadro 0), `Door` |
| 6 | célula não andável | `NoWalk` |
| 7 | resto, com ou sem o botão apertado, inclusive jogador, próprio, pet e companheiro | `Default` |

Todo cursor é de hardware (`CursorMode.Auto`): o desenhado pelo jogo fica atrás do mouse. O limite é 32 px, então todos os frames são compostos num quadro comum, do lado do maior cursor de `cursors.act` (43, o `NoWalk`), e reduzidos a 32 x 32 pela média da área, com o hotspot na mesma proporção.

`CellCursor`: aparece em célula andável quando o alvo não é `Monster`, `Item` nem `Npc`.

**Virar para o item (FR-12):** `OwnCharacter.Face(int x, int y)` (novo): corpo na direção da célula, cabeça reta; só parado e vivo, envia `CHANGE_DIRECTION` se a direção muda. `OwnCombat.SendPickUp` o chama antes do `PICKUP_ITEM`, o que cobre o pedido imediato e o feito no fim da caminhada.

### 4.6 Pacotes e `UnitNames` (FR-7, FR-8, FR-10)

| Struct | ID | Tamanho | Campos |
|---|---|---:|---|
| `REQUEST_UNIT_NAME` (out) | `0x0368` | 6 | `UnitId` |
| `UNIT_NAME_ACK` (in) | `0x0A30` | 106 | `UnitId`, `Name`, `Party`, `Guild`, `Position` (24 bytes cada, `WireText`), `TitleId` |
| `UNIT_NAME_ACK_NPC` (in) | `0x0ADF` | 58 | `UnitId`, `GroupId` (ignorado), `Name`, `Title` (ignorado) |

Cada um: arquivo próprio, constante em `PacketIds` e linha em `INDEX.md` na posição do ID. Doc novo `In/MapServer/UNIT_NAME_ACK_NPC.md`; o `UNIT_NAME_ACK.md` corrige a frase que cita `0x0095` para não jogadores. `UnitId` negativo (disfarce próprio) vira positivo.

```csharp
public sealed class UnitName { public string Name, Party, Guild, Position; public int TitleId; public int Version { get; } }
public sealed class UnitNames {                              // WorldSession.Names
    internal void Register(Subscriptions subscriptions);
    public void Reset();
    public void Request(uint id);                            // no máximo 1 por segundo por id
    public bool TryGet(uint id, out UnitName name);          // só se o slot ainda é da mesma geração
}
```

- `WorldSession` ganha só: criar, `Register` em `Subscribe()`, `Reset()` dentro de `EndMap` (cobre troca de mapa e saída).
- Pede o nome toda vez que o alvo passa a ser a unidade (hover ou alvo de ataque) e mantém o dado em cache visível enquanto espera. Respostas não pedidas (envio do servidor) atualizam o cache. Sem resposta: sem nome, sem repetir por frame.
- Entrada guarda o **slot** e a `Generation` dele (D13): unidade que saiu e voltou nunca mostra dado antigo. Resposta de id que não está no modelo é descartada; `Request` de id fora do modelo ou fora de `InGame` não envia.
- `Version` vem de um contador da instância, que `Reset()` não zera, e só muda quando o dado ou o par (slot, geração) muda. O limite de 1 s usa o relógio local (`ServerClock.LocalNowMs`), não o tick do servidor.
- Ao chegar a 2 × a capacidade do modelo, o cache descarta as entradas de unidades que já saíram (memória limitada).

### 4.7 Nomes na tela (FR-7 a FR-11)

`TargetNameFormat` (puro, em `World`):

| Alvo | Texto |
|---|---|
| Player, Own | `[Título] Nome (Grupo)` e, com guild, segunda linha `Guild [Cargo]` |
| Npc, Monster | `Nome` cortado no `#`; segunda linha com `Party` (nível/HP) ou, no guardião, `Guild [Castelo]` |
| Item | mensagem 183 com `ItemDatabase.Name` e a quantidade: `Nome : N un` |
| Portal, Pet, Companion, nome vazio | nada |

```csharp
[CreateAssetMenu] public sealed class TargetUiSettings : ScriptableObject {
    public Color Player, Monster, Npc, Item, Gm;   // branco, #ffc6c6, #94bdf7, branco, amarelo
    public int[] GmAccountIds;
    public Vector2 UnitNameOffset, ItemNameOffset; // abaixo dos pés; unidades 36 px (medido no cliente original), itens 6 px (Lead)
    public float NoticeSeconds = 5f;
}
```

- `TargetNamesView`: dois `Label`s fixos na `WorldLayer` (hover e alvo atacado), `pickingMode = Ignore`. Contorno: oito cópias pretas do texto deslocadas 1 px atrás do rótulo colorido (o `-unity-text-outline` do UI Toolkit cobre o preenchimento a 12 px). Os nove rótulos ficam numa âncora posicionada; a largura vem de `MeasureTextSize` no mesmo frame em que o texto muda, para o nome não aparecer descentrado. `LateUpdate` com ordem 960, como o `SkillLabelsView`.
- FR-11: o segundo é `Combat.MarkedTarget(now)`; some com o alvo morto e não duplica o hover.
- Some quando o alvo deixa de ser o hover, a vista some, o ponto fica atrás da câmera ou fora de `pixelRect`.
- O texto é composto só quando mudam (id, versão do nome ou quantidade, chegada dos dados) e guardado por id; `style.translate` só quando a posição muda. Sem lixo por frame.
- Falha ao carregar `ItemDatabase`, mensagens ou títulos: um `LogError`; o resto funciona, o texto dependente não aparece.

### 4.8 Avisos de coleta (FR-13, FR-14)

```csharp
public readonly struct ItemGain { public readonly uint ItemId; public readonly int Amount; public readonly bool Identified; public readonly byte Refine; }
public event Action<ItemGain> WorldSession.ItemAdded;     // 0x0B41 com result 0
public event Action<byte> OwnCombat.PickupRefused;        // recusa final do pedido próprio
```

- `ITEM_PICKUP_ACK` passa a ler `Refine` (hoje pulado).
- `PickupRefused` sai no ponto em que `OnPickupAnswer` desiste hoje, depois da única repetição. `PickupAnswered` não muda (chega também antes da repetição e por falhas que não são coleta).
- Mapeamento em `PickupMessages.MessageId(byte result)` (puro, em `World`; a 0022 também o usa) (**Lead**): `1`→53, `2`→52 (peso), `4`→220 (inventário cheio), `5`→221, `6`→53 (item de outro), `7`→279 (limite); outro código→53.
- `PickupNoticeView`: um bloco no alto e centro da `HudLayer`, sem pegar o ponteiro. Ganho: ícone + `FullName` + mensagem 696. Recusa: só o texto. O aviso novo substitui o atual e reinicia o tempo. O ícone entra quando o `ItemIconCache` muda de versão.
- O item recusado continua no chão: nada a fazer no modelo.

### 4.9 Ligação (FR-7 a FR-14)

`TargetBinder` (binder próprio; `WorldBootstrap` não muda): carrega mensagens, títulos e itens, cria `ItemIconCache` e as duas vistas, assina `ItemAdded` e `PickupRefused` quando `World.Session` existe, chama `Names.Request` quando o alvo muda. `MapChanged` esconde os nomes; `WorldLeft` esconde nomes e aviso. `OnDestroy` cancela as assinaturas e libera os handles.

## 5. Threading e ciclo de vida

- Tudo na thread principal; tratadores de pacote já chegam nela.
- Cargas Addressables assíncronas; vistas funcionam (vazias) antes de chegarem. Cada `LoadAsync` tem seu `Release`.
- `UnitNames` é dado do mapa (zerado em `EndMap`); vistas zeram em `MapChanged`/`WorldLeft`.
- `ItemAdded` é da sessão e dispara mesmo sem modelo de mapa.
- Importadores: editor, síncronos.

## 6. Plano de testes

Rodar só os testes da tarefa. **TF** = test-first. **Dados** = precisa dos arquivos do cliente (`Editor/GRF Resources~`).

| Teste | Tipo | TF | Dados |
|---|---|---|---|
| `MsgStringTable_ReadAll_IndexIsLine_KeepsEmptyRows` | EditMode | sim | não |
| `ClientMessageTable_TryGet_ByIdAndKey`, `ClientText_Format_PercentSD` | EditMode | sim | não |
| `ClientMessageImport_KnownIds_183_696` | EditMode | não | sim |
| `UiRoot_Layers_Order` | PlayMode | não | não |
| `RoItemTable_ReadsNamesAndSlots`, `ItemDatabase_FullName_RefineSlotsUnidentified` | EditMode | sim | não |
| `ItemDataImport_RedPotion_NameAndIcon`, `TitleImport_ReadsTable` | EditMode | não | sim |
| `TargetRules_Order_MonsterItemNpc`, `_DrawingBeatsCell_ThenDepth`, `_DeadMonsterInvisible_NotTarget`, `_DeadPlayer_Target`, `_Support_PlayersFirst`, `_Offensive_NoItemsNpcs`, `_GroundSkill_None` | EditMode | sim | não |
| `UnitPicker_MinArea_90Unit_50Item`, `_CellHit_Monster`, `_PlayerDoesNotHideItem`, `_Portal_NoSprite`, `_300Units_AllocatesNothing` (substituem `NearestUnit_PlayerHidesMonster`) | PlayMode | sim | não |
| `OwnInput_PressNpc_RaisesNpcPressed_NoWalk`, `_PressItem_HoldDrag_NoWalk`, `_PressMonster_Hold_SameTarget`, `_ShiftOverTarget_Turns`, `_PressPlayerOrPortal_Walks` | EditMode | sim | não |
| `OwnInput_CursorPerTarget`, `_Cursor_RotateOverUiSkillPrecedence` | EditMode | não | não |
| `OwnCombat_SendPickUp_FacesItem`, `OwnCombat_PickupRefused_OnlyAfterRetry`, `WorldSession_ItemAdded_OnSuccessOnly` | EditMode | sim | não |
| `REQUEST_UNIT_NAME_Serialize`, `UNIT_NAME_ACK_Parse`, `UNIT_NAME_ACK_NPC_Parse` (bytes montados do layout) | EditMode | sim | não |
| `UnitNames_Throttle_Push_Generation_Reset` | EditMode | sim | não |
| `TargetNameFormat_PlayerGuildPartyTitle`, `_HashSuffix`, `_MobHp`, `_Item` | EditMode | sim | não |
| `TargetNamesView_KnownTargets_NoGcAlloc`, `_HidesOffScreen`, `_AttackTargetStays` | PlayMode | não | não |
| `PickupNotice_Replaces_AndExpires` | PlayMode | não | não |

Atualizar `OwnInputTests` (cursor sobre jogador) e `WorldPresenterPlayTests`. Nenhum teste usa servidor.

**Conferência manual (dono, Hercules local, build de release):** cursores e numeração das ações; cores e posição dos nomes; portal, Familiar e mini poring; `Nome : N un`; aviso e os motivos de recusa (peso, cheio, item de outro); `show_mob_info` ligado e desligado.

## 7. Migração e compatibilidade

- Substitui a regra do PLAN-0011 §4.10 (jogador/NPC escondem monstro; área de 24 px) e a parte do PLAN-0010 em que clicar em NPC anda, conforme a premissa da spec §6.
- `CombatSettings.PickMinPx` removido; o valor salvo no asset é ignorado.
- `MouseCursor` deixa de mostrar o cursor de skill sobre a interface (FR-2), mudança em relação à SPEC-0015.
- `PickupAnswered` e `CombatDebugView` não mudam. `DevInventory` não muda (sai na 0026).

## 8. Decisões

| # | Decisão | Rejeitado e motivo |
|---|---|---|
| D1 | Regras de alvo puras (`TargetRules`) e o picker só mede a tela | Regras dentro do `UnitPicker`: só testáveis em PlayMode |
| D2 | Acerto pelo retângulo do desenho, como hoje | Acerto por pixel opaco: leitura de textura, não pedido pela spec; colliders: o projeto não usa física no clique |
| D3 | Área mínima em `WorldSettings` | Asset novo para o `OwnInput`: exigiria mudar `WorldBootstrap`, da 0023 (ONDA-1 §9) |
| D4 | Nomes em UI Toolkit na `WorldLayer` | Malha própria como o `CombatOverlay`: exigiria fonte e contorno próprios, o UITK já dá |
| D5 | Cursor do sistema (`MouseCursor`, `Cursor.SetCursor`) com `PlayOnce`, sempre de hardware (D15) | Cursor desenhado na UI: um frame atrás (PLAN-0010 D29) |
| D6 | Pedir o nome a cada vez que o alvo muda, com cache | Pedir uma vez só: dado velho se um envio do servidor se perder; pedir por frame: tráfego inútil |
| D7 | `PickupRefused` no `OwnCombat` | Usar `PickupAnswered`: aviso duplicado na repetição e disparado por falhas que não são coleta |
| D8 | Ícones como entrada de pasta Addressables | Atlas ou referência direta no asset: carregaria milhares de ícones de uma vez |
| D9 | Clique em portal é clique no chão | Andar até a célula do portal: a spec (FR-16) só muda o clique para monstro, item e NPC |
| D10 | GM por lista de ids de conta configurada | Deduzir do servidor: nenhum pacote de entrada ou de nome informa GM |
| D11 | `0x0369` (`REQUEST_UNIT_NAME_BY_ID`) não é criado | Criar sem uso: nenhum FR precisa; continua sendo da 0021 se surgir consumidor |
| D12 | Inventário cheio mostra o texto do cliente (mensagem 220), mesmo citando excesso de peso | Texto próprio: o dono decidiu manter o do cliente original |
| D13 | A entrada do `UnitNames` guarda slot **e** `Generation`: a geração conta por slot, então uma unidade que volta em outro slot pode ter o mesmo número (sai do slot 1, outra o ocupa, volta num slot novo) e mostraria o nome antigo | Só a `Generation`, como o §4.6 dizia: falha no caso acima |
| D14 | (2026-12-13) Contorno dos nomes por cópias do texto | `-unity-text-outline`: medido em jogo, o texto sai preto mesmo com 0,25 px; `text-shadow`: só um lado; fonte bitmap própria: asset e licença a mais |
| D15 | (2026-12-13) Todo cursor de hardware, reduzido na mesma proporção (quadro comum de 43 para 32 px) | Todo cursor de software: o ponteiro fica atrás do mouse (testado pelo responsável); só o `NoWalk` de software: salto e escala diferente; reduzir só o anel: o responsável preferiu a mesma proporção em tudo |

Registrado no ONDA-1: a 0022 deriva a linha de recusa de `OwnCombat.PickupRefused` e de `PickupMessages` (D7); `Uninarok.ClientData` tem também `ClientText` (e `ClientTitleTable`, só desta spec); `0x0ADF` é desta spec e `0x0369` não é criado (D11).

## 9. Riscos

| Risco | Mitigação |
|---|---|
| Importar milhares de ícones é lento e pode travar o editor ou o Unity-MCP | Importação em lote, idempotente, rodada pelo menu; testes usam um item |
| Ações de `cursors.act` diferentes do Lead | Conferir na fase 3 antes de fixar o enum |
| O cliente não rastreia esconderijo (`option`): unidade escondida por status ainda pode ser alvo | Fora desta spec; só o look invisível é filtrado |
| `Uninarok.ClientData` e `UiRoot` são usados por outros planos | Fase 0 isolada e integrada à `main` antes |
| Conflitos em `WorldSession`, `PacketIds`, `INDEX.md`, asmdefs e cena | Linhas mínimas; cena só na fase 6, com `main` integrada |

## 10. Rastreabilidade

| FR | Plan sections |
|---|---|
| FR-1 | 4.3, 4.5 |
| FR-2 | 4.5 |
| FR-3 | 4.3 |
| FR-4 | 4.3 |
| FR-5 | 4.3, 4.4 |
| FR-6 | 4.3, 4.4 |
| FR-7 | 4.2, 4.6, 4.7 |
| FR-8 | 4.6, 4.7 |
| FR-9 | 4.1, 4.2, 4.7 |
| FR-10 | 4.6, 4.7 |
| FR-11 | 4.7 |
| FR-12 | 4.4, 4.5 |
| FR-13 | 4.1, 4.2, 4.8, 4.9 |
| FR-14 | 4.1, 4.8 |
| FR-15 | 4.3 |
| FR-16 | 4.4 |
