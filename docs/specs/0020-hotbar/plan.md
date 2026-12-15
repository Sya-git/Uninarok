# PLAN-0020: Barra de atalhos

| Implements | [spec.md](spec.md) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: janelas, skin, input, `Esc`, arrasto de ícone, `UiDragMover` e as camadas `HudLayer` e `Overlay` do [PLAN-0018](../0018-ui-windows/plan.md) (§4.1, §4.6); janela de skills, `SkillIconCache`, `SeparateLevels`, `SpCost`, `ListReceived` e a janela de descrição (§4.10) do [PLAN-0019](../0019-skill-ui/plan.md); `OwnSkills` e `OwnSkillUse` do [PLAN-0015](../0015-skills/plan.md) §4.2, §4.3. Normativos: [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md) e os docs de pacote do §4.1. Caminhos relativos a `Uninarok-client/Assets/`.

## 1. Restrições e premissas

Base para FR-1 a FR-13.

- UI Toolkit no painel do `UiRoot` (PLAN-0018). Nenhuma biblioteca nova. Unity API só na thread principal.
- A interface não envia nem recebe pacotes (spec §6): o conteúdo das barras é do jogo (`OwnHotkeys`, em `Uninarok.World`); a interface o mostra e repassa os pedidos.
- As tarefas começam depois das da SPEC-0018 e da SPEC-0019 implementadas.
- **Fatos do Hercules** (`Hercules-2026.09`):

| # | Fato | Onde |
|---|---|---|
| H1 | `0x0B20` `ZC_SHORTCUT_KEY_LIST`, 271 bytes: `rotate` i8, `tab` i16, 38 × `{isSkill i8, id u32, count i16}` | `packets_struct.h` 1599-1611, `packets2022_len_main.h` 4419 |
| H2 | `0x0B21` `CZ_SHORTCUT_KEY_CHANGE2`, 13 bytes: `tab` u16, `index` u16, entrada. O servidor grava em `index + tab × 38` sem validar o conteúdo | `packets_struct.h` 1656-1662, `clif.cpp` 11745-11757 |
| H3 | Só no `connect_new`: primeiro `0x010F` (lista de skills), depois `0x0B20` aba 0 e, se a aba 1 tem algo diferente de zero, aba 1 | `clif.cpp` 11408-11409, 11658-11671 |
| H4 | `isSkill` 0 é item, 1 é skill; `count` é a quantidade ou o nível | `packets_struct.h` 1599-1603 |
| H5 | O char server grava os atalhos com o personagem | `char.cpp` 693-697 |

- **O que já existe** (conferido em 2026-12-09):

| Necessidade | Existe? | Onde |
|---|---|---|
| Pacotes `0x0B20`, `0x0B21` | só o tamanho | `HerculesPacketTable.g.cs`; sem struct nem doc; `0x0B21` no `CATALOG.md`, `0x0B20` ausente dele |
| Usar uma skill num nível | sim | `OwnSkillUse.Choose(id, level)` |
| Delay e cooldown próprios | sim | `OwnSkills.DelayUntil`, `TryGetCooldown` |
| SP atual | sim | `OwnStatus.Sp` |
| SP por nível, escolha de nível, lista recebida | PLAN-0019 | `SkillDatabase.SpCost`, `SkillRecord.SeparateLevels`, `OwnSkills.ListReceived` |
| Ícones de skill | PLAN-0019 | `SkillIconCache` (carrega na primeira abertura da janela) |
| Arrasto de ícone, `ui-blocks-world`, `HotkeysAllowed` | PLAN-0018 | `UiIconDrag`, `IUiDropTarget`, `UiWorldBinder` |
| `UiRoot.Drag`, `HudLayer`, `Overlay`, `Positions`, `UiDragMover`, `begin` nulo, clique cancelado após arrasto | PLAN-0018 | §4.1, §4.6 (editado no lugar a pedido desta spec) |
| Janela de descrição de skill | PLAN-0019 | `SkillWindowBinder.ShowDescription` (§4.10) |
| Célula da janela de skills como origem de arrasto | **não** | PLAN-0019 não arrasta; §4.5 |
| Imagens da barra | sim | `texture/유저인터페이스/` (§4.6) |

## 2. Arquitetura

Satisfaz FR-1 a FR-13.

```mermaid
flowchart LR
    In["0x0B20"] --> Sess["WorldSession"] --> Hk["OwnHotkeys<br/>2 abas × 38 entradas"]
    Hk -- "0x0B21" --> Out["servidor"]
    Hk --> Model["HotbarModel<br/>(Uninarok.World, puro)"]
    Skills["OwnSkills, OwnStatus, catálogo"] --> Model
    Prefs["IHotbarPrefs (PlayerPrefs)"] <--> Model
    Model -- "Choose" --> Use["OwnSkillUse"]
    Binder["HotbarBinder<br/>teclas, F12, sync"] --> Model
    Binder --> View["HotbarView<br/>bloco das barras + bloco extra"]
    View -- "clique, arrasto, botões" --> Model
    Win["SkillWindowView (0019)<br/>origem de arrasto"] -- "SkillDragPayload" --> View
    Binder --> Base["UiRoot: Drag, HudLayer, Overlay;<br/>UiDragMover; HotkeysAllowed"]
    View -- "botão direito" --> Desc["SkillWindowBinder.ShowDescription (0019)"]
```

- `OwnHotkeys` guarda o que o servidor tem (76 entradas cruas, itens incluídos) e é o único a enviar `0x0B21`.
- `HotbarModel` guarda o estado de interface (versão, barras visíveis, fechado) e calcula o que cada slot mostra. Testável sem cena.
- A vista só desenha e repassa eventos. `Uninarok.UI` continua sem conhecer o mundo (PLAN-0018 D4).

## 3. Assemblies e arquivos

Satisfaz FR-1 a FR-13. Nenhum assembly novo.

| Assembly | Arquivo | Mudança |
|---|---|---|
| `Uninarok.Networking` | `Scripts/Networking/Runtime/Data/HotkeyEntry.cs` (novo) | entrada de atalho (§4.1) |
| | `Scripts/Networking/Runtime/Packets/In/Map/HOTKEY_LIST.cs`, `Out/Map/HOTKEY_CHANGE.cs` (novos), `PacketIds.cs` | §4.1 |
| `Uninarok.World` | `Scripts/World/Hotkeys/OwnHotkeys.cs` (novo); `Scripts/World/WorldSession.cs` | §4.2 |
| | `Scripts/World/Hotkeys/HotbarModel.cs`, `HotbarSlot.cs`, `IHotbarPrefs.cs` (novos) | §4.3, §4.4 |
| `Uninarok.World.UI` | `Scripts/World/UI/HotbarView.cs`, `HotbarSlotView.cs`, `HotbarTooltip.cs`, `HotbarBinder.cs`, `HotbarSkin.cs`, `HotbarButton.cs`, `PlayerPrefsHotbarPrefs.cs`, `SkillDragPayload.cs` (novos) | §4.5, §4.6, §4.7, §4.8 |
| | `SkillCellView.cs`, `SkillRowView.cs`, `SkillWindowView.cs`, `SkillWindowBinder.cs` (código da SPEC-0019) | origem de arrasto (§4.5) |
| `Uninarok.World.View` | `Scripts/World/View/WorldInputActions.inputactions` | ações `World/HotbarSlot`, `World/HotbarCycle`, editadas pelo Unity |
| `Uninarok.RoImport.Editor` (+ `Uninarok.World.UI`) | `Editor/RoImport/Editor/Ui/RoHotbarSkinImporter.cs` (novo) | gera `HotbarSkin.asset` |
| Assets | `UI/Hotbar/` (`Hotbar.uss`, `Hotbar.uxml`, `HotbarSlot.uxml`, `HotbarTooltip.uxml`); `Data/UI/HotbarSkin.asset` (gerado) | |
| Cena | `Bootstrap`: `HotbarBinder` no objeto do `UiWorldBinder` | |
| Documentos | docs de pacote, `docs/data/HotkeyEntry.md`, `INDEX.md`, `CATALOG.md`, `docs/editor-tools.md`, `docs/devtools-commands.md` | §7 |
| Testes | `Tests/EditMode/Networking/`, `Tests/EditMode/World/Hotkeys/`, `Tests/EditMode/RoImport/`, `Tests/PlayMode/World/UI/` | §6 |

Nenhum código dev: nada entra em `docs/devtools-commands.md` além da nota de F12 (§7).

## 4. Contratos

### 4.1 Pacotes (FR-6)

```csharp
// Uninarok.Networking.Data
public readonly struct HotkeyEntry
{
    public const byte TypeItem = 0, TypeSkill = 1;   // H4
    public readonly byte Type; public readonly uint Id; public readonly short Count;
    public HotkeyEntry(byte type, uint id, short count);
    public bool IsEmpty { get; }    // tudo zero
    public bool IsSkill { get; }    // Type == TypeSkill
}

// 0x0B20, 271 bytes, cold: aloca o array de 38
[InPacket(PacketIds.HOTKEY_LIST, Size)]
public readonly struct HOTKEY_LIST
{
    public const int Size = 271, Entries = 38;
    public readonly byte Rotate;           // lido e ignorado (rotação fora de escopo)
    public readonly ushort Tab;
    public readonly HotkeyEntry[] Hotkeys;
}

// 0x0B21, 13 bytes
[OutPacket(PacketIds.HOTKEY_CHANGE, Size)]
public readonly struct HOTKEY_CHANGE : IOutgoingPacket
{
    public const int Size = 13;
    public HOTKEY_CHANGE(ushort tab, ushort index, in HotkeyEntry entry);
}
```

- Nomes próprios, como `SKILL_LIST`; o nome do Hercules vai no doc. `HotkeyEntry` é usado pelos dois pacotes, por isso fica em `Networking.Data` com doc em `docs/data/` (Packet-Implementation.md).
- `Type` e `Count` são `int8`/`int16` no Hercules; lidos como `byte` e `short`. `Type` fora de 0 e 1 é guardado como veio e tratado como "não skill".
- O `0x0B22` (rotação) não é implementado.

### 4.2 `OwnHotkeys` (FR-4, FR-6, FR-11)

```csharp
// Uninarok.World
public sealed class OwnHotkeys
{
    public const int Tabs = 2, PerTab = 38, Bars = 4, SlotsPerBar = 9, FirstExtra = 36, Extras = 2;
    internal OwnHotkeys(WorldSession session, INetworkClient client);
    public int Version { get; }               // muda a cada entrada alterada
    public bool Received { get; }             // aba 0 chegou nesta entrada no jogo
    public HotkeyEntry Get(int tab, int index);
    public bool SetSkill(int tab, int index, int skillId, int level);   // envia 0x0B21
    public bool Clear(int tab, int index);    // só se a entrada é skill
    public bool Swap(int tab, int a, int b);  // dois 0x0B21; troca de verdade, itens inclusive
    internal void Replace(in HOTKEY_LIST p);
    internal void Reset();
}
```

- `Replace`: aba 0 zera a aba 1 antes de copiar (H3: a aba 1 só vem com conteúdo e vem depois). Aba fora de 0..1: ignorada, um `LogWarning`.
- `WorldSession` assina `HOTKEY_LIST` (como `SKILL_LIST`, antes de `BeginMap`) e chama `Hotkeys.Reset()` junto com `Skills.Reset()` em `OnStateChanged` (outro personagem ou login; troca de servidor de mapa mantém, e o novo servidor reenvia, H3).
- **Envio:** só com `Received` e em jogo; senão `false` e nada muda. Muda a entrada local e envia; o servidor não responde (H2). Entrada igual à atual: nada é enviado.
- **Itens (FR-6):** `Clear` numa entrada que não é skill não faz nada. `SetSkill` substitui qualquer entrada. Uma entrada de item só sai do servidor quando uma skill é posta no lugar dela.
- **Nível gravado** (FR-5): o `level` que o modelo passa (§4.3, D3).

### 4.3 `HotbarModel`: visibilidade, versão e uso (FR-1, FR-5, FR-7 a FR-12)

```csharp
// Uninarok.World
public enum HotbarSlotLook : byte { Empty, Ready, NotLearned }
public struct HotbarSlot
{
    public int SkillId; public int Level; public HotbarSlotLook Look;
    public bool GlobalDelay;   // delay global corre (FR-3)
    public bool Cooldown;      // cooldown desta skill corre (FR-3)
    public int Sp;             // SP do nível do slot, para o tooltip (FR-12); -1 = desconhecido
}

public interface IHotbarPrefs
{
    int Tab { get; set; }          // versão: 0 ou 1; padrão 0
    int Rows { get; set; }         // 1..4; padrão 1
    HotbarHidden Hidden { get; set; }
}
public enum HotbarHidden : byte { Shown, CycledOff, ClosedByX }

public sealed class HotbarModel
{
    public HotbarModel(IHotbarPrefs prefs);
    public int Tab { get; }                    // versão atual (FR-8)
    public void SelectTab(int tab);
    public int Rows { get; }                   // barras visíveis quando mostradas
    public bool Shown { get; }                 // Hidden == Shown
    public void Cycle();                       // F12 (FR-7)
    public bool CanFewer { get; }              // Rows > 1
    public bool CanMore { get; }               // Rows < 4
    public void Fewer(); public void More();   // setas (FR-9)
    public void Close();                       // X (FR-10)
    public ref readonly HotbarSlot Slot(int index);   // 0..37 da versão atual
    public static string KeyLabel(int index);         // "1".."9", "Q".."O", "A".."L", "Z".."."; null nos extras
    public int Version { get; }                // muda com tudo que a vista mostra
    public bool Sync(WorldSession session, SkillDatabase db, uint now);   // por frame; true se mudou
    public SkillUseResult Use(int index);      // clique ou tecla
    public bool Accepts(int skillId);          // FR-4
    public void Assign(int index, int skillId, int level);
    public void Swap(int a, int b);
    public void Clear(int index);
}
```

- **Teclas → índice:** barra `b`, posição `p` (0..8) → `b × 9 + p`, sempre da versão atual e com as barras escondidas (FR-1). Os índices 36 e 37 não têm tecla (FR-11).
- **Ciclo (FR-7, FR-9, FR-10):**

```mermaid
stateDiagram-v2
    Shown --> Shown: F12 com Rows < 4 (Rows + 1)
    Shown --> CycledOff: F12 com Rows = 4
    CycledOff --> Shown: F12 (Rows = 1)
    Shown --> ClosedByX: X
    ClosedByX --> Shown: F12 (Rows igual)
    Shown --> Shown: setas (Rows ± 1, entre 1 e 4)
```

  - As setas só agem em `Shown`. O bloco extra aparece com `Shown` e não depende de `Rows`.
  - Cada mudança grava em `IHotbarPrefs`. Valor ilegível ou fora da faixa: padrão, com um `LogWarning`.
- **Nível do slot (FR-5):** `learned` = nível em `OwnSkills` (0 se ausente). Com `SeparateLevels` e nível gravado entre 1 e `learned`: o gravado; senão `learned`. O gravado nunca é reescrito por isso.
- **Usar:** entrada que não é skill → nada (`NoData`). Senão `session.SkillUse.Choose(id, SeparateLevels ? nível : 0)`; o resultado não é mostrado (as recusas são da SPEC-0015).
- **Aceitar (FR-4):** skill na lista com nível > 0 e `Target != Passive`. `Assign` grava `SeparateLevels ? nível arrastado : learned` (D3).

### 4.4 Estado do slot (FR-3, FR-12)

`Sync` refaz os 38 slots da versão atual quando muda `OwnHotkeys.Version`, `OwnSkills.Version`, a versão atual ou um prazo de delay ou cooldown passa por `now`. Só compara inteiros; nada aloca.

| Estado | Quando | Visual |
|---|---|---|
| `Empty` | entrada vazia ou não skill | só o fundo do slot |
| `NotLearned` | `learned == 0` | ícone em cinza (o mesmo da janela de skills, PLAN-0019 D16), sem nível; sem véus |
| `Ready` | o resto | ícone e nível |
| `GlobalDelay` | `ServerClock.Diff(OwnSkills.DelayUntil, now) > 0` | véu cinza semitransparente sobre o ícone |
| `Cooldown` | `OwnSkills.TryGetCooldown(id)` com prazo depois de `now` | um segundo véu, mais escuro, sobre o primeiro |

- Os dois véus são elementos separados e se somam: com os dois, o ícone fica mais escuro que só com o delay (captura do responsável: o cooldown de Disparo de Esferas Espirituais termina um pouco depois do delay global). Sem contagem nem varredura.
- Não há estado de SP: o SP só aparece no tooltip.
- **SP do slot** (tooltip): `db.SpCost(id, nível)`; sem dado, `OwnSkill.Sp` se o nível é o aprendido; senão -1.

### 4.5 Arrasto e botão direito: janela → slot, slot → slot, para fora (FR-4, FR-13)

```csharp
// Uninarok.World.UI
public sealed class SkillDragPayload { public int SkillId; public int Level; }   // um por célula, reaproveitado
public sealed class HotbarSlotPayload { public int Index; }                     // um por slot
```

- **Janela de skills (código da 0019):** `SkillCellView` e `SkillRowView` viram origem por `UiRoot.Drag.MakeDraggable`. O `begin` devolve o ícone e o payload (`Level` = `Cell.Chosen` com `SeparateLevels`, senão `Cell.Learned`); célula sem skill ou sem ícone devolve payload nulo e não arrasta (PLAN-0018 §4.6). Vale na grade e na lista. O `SkillWindowView` recebe o `UiIconDrag` no construtor; o `SkillWindowBinder` passa `Root.Drag`.
- **Um arrasto não é clique** (PLAN-0018 §4.6): soltar depois de arrastar não chama `model.Click` da janela de skills (senão somaria um pendente, SPEC-0019 FR-3).
- **Slot como destino** (`IUiDropTarget` em `userData`): `Accepts` = `SkillDragPayload` com `model.Accepts`, ou `HotbarSlotPayload` de outro slot. `Drop` → `Assign` ou `Swap`.
- **Slot como origem:** só com skill (`begin` devolve nulo nos outros). Soltar fora de qualquer elemento bloqueante (`droppedOutside`) → `Clear`. Soltar sobre outra janela, que não é destino, não faz nada (PLAN-0018 §4.6).
- **Troca com item:** `Swap` troca as duas entradas cruas; o item vai para o outro slot, que aparece vazio, e continua no servidor.
- **Botão direito** (FR-13): `PointerDownEvent` com `button == 1` num slot com skill → `view.DescriptionRequested(id)` → o binder chama `Skills.ShowDescription(id, null)` (PLAN-0019 §4.10: a mesma janela, com o mesmo botão de conjuração; dono nulo: não fecha com a janela de skills). Slot vazio ou com item: nada. Não esvazia o slot.

### 4.6 Vista: `HotbarView`, `HotbarSlotView`, `HotbarSkin` (FR-2, FR-3, FR-8 a FR-13)

```csharp
// Uninarok.World.UI
public sealed class HotbarView
{
    public const string BarsId = "hotbar", ExtrasId = "hotbar.extra";   // posições na IWindowPositionStore
    public HotbarView(UiRoot root, HotbarSkin hotbarSkin, StyleSheet style, VisualTreeAsset windowTree,
        VisualTreeAsset slotTree, SkillIconCache icons, Func<int, string> names);
    public VisualElement Bars { get; }     // bloco das 4 barras
    public VisualElement Extras { get; }   // bloco extra
    public void Bind(HotbarModel model);
    public void Refresh();                 // Version do modelo ou dos ícones mudou
    public event Action<int> DescriptionRequested;   // botão direito num slot com skill: id da skill (FR-13)
}

public sealed class HotbarSkin : ScriptableObject   // gerado; nunca editado à mão
{
    public Sprite BarFrame, LastBarFrame, ExtraFrame;
    public Sprite TabOne, TabTwo;                          // versão 1 ou 2 destacada
    public Sprite FewerNormal, FewerOver, FewerPressed;    // seta para cima
    public Sprite MoreNormal, MoreOver, MorePressed, MoreDisabled;   // seta para baixo
}
```

**Peças** (só imagens do cliente onde existem, como o PLAN-0019 D4; vistas ampliadas em 2026-12-09):

| Peça | Origem | Tamanho | O que se viu |
|---|---|---|---|
| Barra que não é a última | `shortcut/shortcut_frame_item_2` | 290 × 34 | moldura azul clara com 9 quadros de slot |
| Última barra visível | `shortcut/shortcut_frame_item` | 290 × 43 | a mesma, com uma aba de 40 × 9 embaixo à direita: lugar das setas |
| Versão | `shortcut_1_bts`, `shortcut_2_bts` (raiz) | 10 × 26 | um botão vertical com "1" em cima e "2" embaixo; a versão atual destacada |
| Seta para cima (uma barra a menos) | `shortcut/btn_minus_normal`, `_over`, `_press` | 11 × 11 | triângulo para cima |
| Seta para baixo (uma a mais) | `shortcut/btn_plus_normal`, `_over`, `_press`, `_disable` | 11 × 11 | triângulo para baixo; `_disable` para 4 barras |
| Fechar | base, `sys_close_off`/`_on` (`UiSkin`) | 11 × 11 | |
| Bloco extra | `basic_interface/quickslot` | 77 × 34 | 2 quadros de slot, moldura cinza |
| Ícone | `SkillIconCache` (PLAN-0019) | 24 × 24 | |

- Não usados: `shortcut/shortcut_frame` (cinza, sem aba), `basic_interface/shortcut_bg`, `shortitem_bg`, `shortitem_btn`, `lock_dragwnd`, `unlock_dragwnd`.
- **Layout** (pixels de referência 1080p; a escala da SPEC-0018 multiplica; ±1 px):
  - Barras horizontais empilhadas, barra 0 em cima, passo vertical 34; a última visível usa `LastBarFrame`. Altura do bloco: `34 × (Rows − 1) + 43`.
  - Slots: quadro de 25 × 25, o primeiro em x = 15, y = 4 da barra, passo horizontal 29. Ícone centrado. Nível num `Label` pequeno no canto inferior direito do slot. Véus de delay e cooldown: dois `VisualElement`s do tamanho do ícone, `PickingMode.Ignore`, cores em `Hotbar.uss`.
  - Versão na margem esquerda da barra 0 (x ≈ 2, y ≈ 4). Fechar na margem direita da barra 0 (x ≈ 276, y ≈ 2). Setas lado a lado na aba da última barra (canto inferior direito, FR-9): com `Rows == 1` só a seta para baixo; com 4, a seta para baixo usa `MoreDisabled` e `SetEnabled(false)`.
  - Bloco extra: slots no `quickslot`, quadro em x ≈ 4 e x ≈ 33, y = 4.
- **Versão (FR-8):** um clique no botão alterna a versão; a imagem mostra a atual.
- Os dois blocos ficam na `UiRoot.HudLayer` (PLAN-0018 §4.1), abaixo das janelas, com a classe `ui-blocks-world`. Não entram no `UiWindowManager`: o `Esc` não os fecha (FR-2).
- **Mover (FR-2, FR-11):** cada bloco tem seu `UiDragMover` com id próprio e `root.Positions`. Área de pegar: o fundo da moldura fora dos slots e botões. O clamp roda também quando `Rows` muda a altura. Posição inicial: `HotbarBinder` (§4.8), configurável.
- Peça ausente: nula, um `LogWarning` por peça, uma vez, e o estilo de `Hotbar.uss` (quadro simples; setas e versão como texto). A mesma regra da base.
- Textos só no `Refresh`; níveis de uma tabela de strings 0..999 feita uma vez.
- O `HotbarView` tem seu próprio `SkillIconCache` (D4).
- **UXML** (emenda T5.2): `Hotbar.uxml` tem os blocos `hotbar` (4 barras, versão, fechar, setas) e `hotbar-extra`, com o estilo sem imagem; o código os leva para a `HudLayer`. `HotbarSlot.uxml` é o template do slot (`HotbarSlotView` e `HotbarButton` são `[UxmlElement]`). Os assets ficam em `WindowTree` e `SlotTree` do `HotbarBinder`. Em código ficam: as imagens das skins (dados), a posição dos 38 slots (calculada do índice), a altura do bloco e a moldura de cada barra visível (seguem o modelo).

### 4.7 Tooltip (FR-12)

```csharp
// Uninarok.World.UI
public sealed class HotbarTooltip   // um Label de três linhas no UiRoot.Overlay, reaproveitado
{
    public HotbarTooltip(Label label, VisualElement overlay);
    public void Show(int index, in HotbarSlot slot, string name, Vector2 panelPosition);
    public void Hide();
}
```

- `PointerEnterEvent` num slot → `Show`; `PointerLeaveEvent` e início de arrasto → `Hide`. Fica junto do cursor e dentro da tela.
- Conteúdo, uma linha cada: o atalho (`HotbarModel.KeyLabel`); com skill, o nome completo (`DisplayName(id, PtBr)`) e `Use Lv N (Sp.: X)`, com `N` = `Slot.Level` e `X` = `Slot.Sp`; com `Sp == -1`, só `Use Lv N`. Slot vazio ou com item: só o atalho. Slot extra vazio (sem atalho): nada.
- Textos montados só no `Show` (ação do jogador); números da tabela de strings da vista.
- O `Label` vem de `HotbarTooltip.uxml`, posto por `ui:Instance` no `.uxml` de cada tela que o usa (barra, inventário e descrição de item da SPEC-0026); o construtor o leva para a camada dada.
- Por que próprio: o tooltip da janela de skills (PLAN-0019 D17) é um `Label` dentro da janela; o da barra precisa ficar acima das janelas, no `Overlay`.

### 4.8 Ligação: `HotbarBinder` (FR-1, FR-2, FR-7, FR-10, FR-11, FR-13)

```csharp
// Uninarok.World.UI
[DefaultExecutionOrder(975)]
public sealed class HotbarBinder : MonoBehaviour
{
    public WorldBootstrap World;
    public UiWorldBinder Ui;      // HotkeysAllowed, InGame
    public UiRoot Root;           // Drag, HudLayer, Overlay, Positions, Skin (depois do Awake)
    public OwnInput Input;        // Actions: WorldInputActions
    public StyleSheet Style;      // Hotbar.uss
    public VisualTreeAsset WindowTree, SlotTree;   // Hotbar.uxml, HotbarSlot.uxml
    public HotbarSkin Skin;       // Data/UI/HotbarSkin.asset
    public SkillWindowBinder Skills;   // ShowDescription (FR-13)
    public Vector2 BarsDefaultRatio = new Vector2(0.5f, 0.88f);   // centro horizontal e base, em fração da tela
    public Vector2 ExtrasDefaultOffset = new Vector2(4f, 0f);     // à direita das barras, em pixels de referência
}
```

- **Teclas (FR-1):** ação `World/HotbarSlot`, `PassThrough`, 36 bindings na ordem dos índices: `<Keyboard>/1`..`/9`, `/q`..`/o`, `/a`..`/l`, `/z`, `/x`, `/c`, `/v`, `/b`, `/n`, `/m`, `/comma`, `/period` (posição física do teclado, D5). No `OnEnable`, os `KeyControl` resolvidos vão para um array de 36. No `Update`, com `Ui.HotkeysAllowed` e sem `Alt` nem `Ctrl` pressionados, cada `wasPressedThisFrame` chama `model.Use(i)`: um uso por toque, sem repetição ao segurar.
- **F12 (FR-7):** ação `World/HotbarCycle`, `Button`, `<Keyboard>/f12`, só com `HotkeysAllowed` → `model.Cycle()`.
- **Fora do jogo** (personagem não entrou, seleção de personagem, carregamento): os dois blocos ficam escondidos, por `Ui.InGame` (PLAN-0018 §4.4); as teclas já são barradas por `HotkeysAllowed`.
- **Por frame** (`LateUpdate`): `model.Sync(World.Session, World.SkillDb, Clock.Now)`; se mudou, ou se `icons.Version` mudou, `view.Refresh()`. Visibilidade: `Shown` e `Ui.InGame`.
- **Posições iniciais** (FR-2): `BarsDefaultRatio` e `ExtrasDefaultOffset`, campos do componente na cena (configuráveis); valem só sem posição lembrada. `OnDestroy`: `icons.Dispose()`.

## 5. Threading e ciclo de vida

Satisfaz FR-1 a FR-13 e o critério de alocação da spec §5.

- Tudo na thread principal. Pacotes chegam pelo dispatcher da sessão na thread principal.
- `OwnHotkeys` vive com a `WorldSession`; `HotbarModel`, vista e binder vivem com o `HotbarBinder` (cena `Bootstrap`). Novo personagem: `OwnHotkeys.Reset`, e o `0x0B20` do `connect_new` repõe.
- Parado, com 4 barras cheias e visíveis: `Sync` compara inteiros, o binder lê 36 bools; zero alocação. Alocações aceitas: construção da vista, primeiro ícone de cada skill, decodificação do `0x0B20` (cold), gravação de prefs ao mudar.

## 6. Plano de testes

Satisfaz FR-1 a FR-13. Nenhum precisa de servidor nem dos dados do cliente (cliente falso e `SkillTestKit` da SPEC-0015, prefs em memória, relógio manual).

**Test-first:** testes de pacote, `OwnHotkeysTests`, `HotbarModelTests`.

| Teste | Tipo | Cobre |
|---|---|---|
| `PacketSizeTests` (ampliado): `HOTKEY_LIST` 271, `HOTKEY_CHANGE` 13 | EditMode | FR-6 |
| `PacketDecodeTests.Hotkeys`: `0x0B20` com aba 1, uma skill (tipo 1, id 5, nível 10), um item (tipo 0, id 501, 3), vazios; `Remaining == 0` | EditMode | FR-6 |
| `OutgoingTests` (ampliado): `HOTKEY_CHANGE(1, 37, skill 5 nível 3)` dá os 13 bytes de referência | EditMode | FR-6 |
| `OwnHotkeysTests`: aba 0 zera a aba 1; aba 1 chega depois; aba inválida ignorada; `Reset`; troca de mapa mantém; `SetSkill` envia um `0x0B21`; igual não envia; antes de `Received` não envia; `Clear` de item não envia; `Swap` envia dois | EditMode | FR-4, FR-6, FR-11 |
| `HotbarModelTests` (visibilidade): cinco F12 voltam ao início; X com 3 barras e F12 mostra 3; com 4 barras três setas para cima deixam 1 e F12 dá 2; `CanFewer`/`CanMore`; prefs restaurados; prefs ilegíveis viram padrão; versão inicial 1 | EditMode | FR-7 a FR-10 |
| `HotbarModelTests` (slots): `Q` (índice 9) usa Bash com as barras escondidas; versão 2 usa Heal no mesmo índice; vazio e item não usam; Fire Bolt 3 fica 3 após subir; Endure acompanha o aprendido; gravado acima do aprendido usa o aprendido; passiva recusada; `Assign` grava o nível pela regra D3; extras sem tecla; `KeyLabel` de cada índice (`Z`..`.`, extras nulos) | EditMode | FR-1, FR-4, FR-5, FR-8, FR-11, FR-12 |
| `HotbarModelTests` (estado): delay global liga `GlobalDelay` em todos os slots com skill e desliga quando passa; cooldown liga `Cooldown` só no slot da skill; cooldown maior que o delay deixa só `Cooldown` no fim; skill removida → `NotLearned`; SP do slot por `SpCost`, pelo `OwnSkill.Sp` no aprendido, ou -1 | EditMode | FR-3, FR-12 |
| `PlayerPrefsHotbarPrefsTests`: ida e volta; padrão sem valor; ilegível | EditMode | FR-7, FR-8, FR-9 |
| `RoHotbarSkinImporterTests` (imagens sintéticas): peças preenchidas; ausente fica nula com um aviso; nada magenta | EditMode | FR-3, FR-8, FR-9 |
| `HotbarPlayTests` (vista e teclas): `1` e `Q` usam; `Alt+S` não usa o slot de `S`; `Ctrl+1` não; `HotkeysAllowed` falso ignora; F12 e X mudam a visibilidade dos dois blocos; setas; botão de versão; `Esc` não fecha; blocos movem separados, não saem da tela, posição lembrada; posição inicial pelos campos do binder; escondidos fora do jogo; véus de delay e cooldown somados; tooltip com atalho, nome e `Use Lv N (Sp.: X)`, só o atalho no slot vazio, nada no extra vazio | PlayMode | FR-1, FR-2, FR-3, FR-7 a FR-12 |
| `HotbarDragPlayTests`: janela → slot envia `0x0B21`; passiva recusada; slot → slot troca; troca com slot de item move o item; para fora esvazia; sobre outra janela nada; slot vazio não arrasta; item não é apagado; arrastar da janela não soma pendente; botão direito abre a descrição e não esvazia | PlayMode | FR-4, FR-6, FR-13 |
| `HotbarAllocationPlayTests`: 4 barras cheias e visíveis, nas duas versões, 0 B por frame | PlayMode | spec §5 |

O visual e o roteiro no Hercules local (spec §5) são do responsável. Rodar só os testes da tarefa.

## 7. Migração e compatibilidade

Satisfaz FR-2, FR-4, FR-6.

- **Ordem:** depois das tarefas da SPEC-0018 (que já trazem `UiDragMover`, as camadas, `InGame` e as regras de arrasto) e da SPEC-0019 (janela de descrição).
- **Código da SPEC-0019:** célula e linha da janela de skills viram origem de arrasto (§4.5); o construtor do `SkillWindowView` ganha o `UiIconDrag`. Os testes da 0019 continuam valendo.
- **Documentos no mesmo commit do código:**
  - `Packets/In/MapServer/HOTKEY_LIST.md`, `Packets/Out/MapServer/HOTKEY_CHANGE.md`, `docs/data/HotkeyEntry.md`; linhas no `INDEX.md`; coluna Doc do `CATALOG.md` (`0x0B21`) e nota de que `0x0B20` falta no catálogo.
  - `docs/editor-tools.md`: menu `Uninarok/RO Import/Hotbar skin`.
  - `docs/devtools-commands.md` §2: nota de que F12 é do jogo (SPEC-0020 FR-7) e a próxima tecla de debug livre pula para outra.
- **Skin:** a tarefa roda o menu pelo Unity-MCP (dados do cliente no disco) e o `HotbarSkin.asset` vai num commit próprio.

## 8. Decisões

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | `OwnHotkeys` (jogo) separado de `HotbarModel` (interface) | Um só modelo: a interface enviaria pacotes, contra a spec §6 |
| D2 | Guardar as 76 entradas cruas, itens incluídos | Guardar só skills: o `Swap` e o `SetSkill` perderiam o item que o servidor tem (FR-6) |
| D3 | Gravar o nível arrastado só com `SeparateLevels`; nas outras, o aprendido | Gravar 0: o servidor e outros clientes veriam nível 0 |
| D4 | `SkillIconCache` próprio da barra | Compartilhar o da janela: ela só carrega na primeira abertura, e a barra precisa dos ícones ao entrar; o Addressables conta referências, então não há cópia em memória |
| D5 | Bindings por posição física (`<Keyboard>/q`), uma ação `PassThrough` com 36 bindings, lida por `wasPressedThisFrame` | Por caractere (`#(q)`): muda com o layout; 36 ações: lista longa sem ganho; ação `Button` com 36 bindings: a desambiguação perde toques simultâneos |
| D6 | `Alt` e `Ctrl` lidos do `Keyboard.current` | Compostos de "sem modificador": o Input System não tem; o consumo de atalhos (`shortcutKeysConsumeInput`) só cobre combinações ligadas a uma ação |
| D7 | Barras fora do `UiWindowManager`, na `HudLayer` | `UiWindow`: tem título e entra no `Esc`, e a spec diz que o `Esc` não as fecha |
| D8 | `HotbarSkin` próprio, com importador e menu próprios | Peças na `UiSkin` da base: a base conheceria peças de uma tela (PLAN-0019 D4) |
| D9 | Delay global e cooldown como dois véus independentes que se somam, calculados no `Sync`, sem contagem regressiva (responsável, 2026-12-09) | Um estado só com precedência: perde a diferença entre delay e cooldown que a captura mostra; texto de segundos: aloca |
| D10 | Sem estado de SP no slot; o SP vai no tooltip (responsável, 2026-12-09) | Véu de "sem SP": o cliente original não tem |
| D11 | Tooltip próprio no `Overlay` da base | O da janela de skills: fica dentro da janela, abaixo das outras |
| D12 | Botão direito abre a descrição pela janela da SPEC-0019, com dono nulo | Janela própria da barra: a spec pede a mesma janela |

**Pendentes do responsável:**

| # | Pergunta | Proposta |
|---|---|---|
| P11 | O que as imagens não fixam: fonte e posição do nível, posição exata das setas na aba de 9 px (as setas têm 11), cores e transparência dos véus, posição inicial | Conferir no jogo e ajustar só `Hotbar.uss` e os campos do binder |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| Nomes reais da 0018 e da 0019 diferentes do plano | As tarefas começam depois delas; diferença é anotada aqui antes |
| Clique depois do arrasto somar pendente na janela de skills | Teste em `HotbarDragPlayTests`; contrato do PLAN-0018 §4.6 |
| Teclas da barra 2 e 3 colidirem com atalhos futuros (`Alt+…` da 0019 já excluído) | `Alt` e `Ctrl` barrados; nova tecla de jogo confere esta lista |
| Catálogo sem `SpAmount` (não reimportado) | O tooltip mostra `Use Lv N` sem SP; o SP do aprendido ainda vale |
| Delay e cooldown só chegam com `display_status_timers` no servidor (PLAN-0015 S12) | Sem o pacote, o slot não mostra os véus; aceito |
| Atlas dinâmico não agrupar molduras de 290 px (acima de 64 px) | Medir na Frame Debugger; fallback `SpriteAtlas` v2 (PLAN-0018 D9) |

## 10. Rastreabilidade

| FR | Seções |
|---|---|
| FR-1 | 4.3, 4.8, 6, 8 (D5, D6) |
| FR-2 | 4.6, 4.8, 6, 8 (D7) |
| FR-3 | 4.4, 4.6, 6, 8 (D9, D10) |
| FR-4 | 4.2, 4.3, 4.5, 6, 7, 8 (D2) |
| FR-5 | 4.2, 4.3, 6, 8 (D3) |
| FR-6 | 1 (H1-H5), 4.1, 4.2, 5, 6, 7, 8 (D1, D2) |
| FR-7 | 4.3, 4.8, 6 |
| FR-8 | 4.3, 4.6, 6 |
| FR-9 | 4.3, 4.6, 6 |
| FR-10 | 4.3, 4.6, 6 |
| FR-11 | 4.2, 4.3, 4.6, 4.8, 6 |
| FR-12 | 4.3, 4.4, 4.7, 6, 8 (D11) |
| FR-13 | 4.5, 4.8, 6, 8 (D12) |
