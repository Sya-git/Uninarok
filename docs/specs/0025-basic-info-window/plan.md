# PLAN-0025: Janela de informações básicas e menu

| Implements | [spec.md](spec.md) | Status | Implementing | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: `UiRoot`, `UiDragMover` e `UiSkin` do [PLAN-0018](../0018-ui-windows/plan.md); binders das janelas de [SPEC-0019](../0019-skill-ui/plan.md), [SPEC-0026](../0026-inventory-window/plan.md) e [SPEC-0027](../0027-equipment-status-window/plan.md). Pacotes: [INDEX.md](../0001-networking-core/Packets/INDEX.md). Caminhos relativos a `Uninarok-client/Assets/`.

## 1. Restrições e premissas

Base para FR-1 a FR-9.

- **Nenhum pacote novo.** Tudo o que a janela mostra já chega e é tratado:

| Dado | Pacote | Onde fica hoje |
|---|---|---|
| HP, SP, níveis, peso, zeny, pontos de atributo e de skill | `0x00B0`, `0x00BD` | `OwnStatus` |
| EXP, próximo nível, zeny | `0x0ACB` | `OwnStatus` |
| Limite de "pesado" | `0x0ADE` | `OwnInventory.OverweightPercent` |
| Item recebido | resposta de sucesso ao pegar | `OwnInventory.Added` |
| Troca de classe | `0x01D7` (`LookType.Base`) | `WorldModel`, `Look.Job` |
| Nome | lista de personagens | `SessionContext.Characters` |

- **Servidor:** todos os valores vêm dele, inclusive o limite de peso (Hercules e rAthena diferem só na configuração, ver [RATHENA.md](../RATHENA.md)). Sem o `0x0ADE`, o peso só fica vermelho (90%), nunca laranja.
- UXML + USS; o C# liga eventos, dados e estado. Os 21 botões são fixos, então também ficam no UXML.
- Imagens só pela biblioteca GRF, no importador. Nenhuma biblioteca nova. Unity API só na thread principal.
- **Dev only:** nenhum comando, tecla ou HUD de dev. `docs/devtools-commands.md` não muda; o menu do importador entra em `docs/editor-tools.md`.
- **Padrões** (spec FR-2 a FR-4 e FR-7): o `Exp. %` compacto é o EXP base; sem próximo nível o percentual é 0; a primeira execução abre completa e com o menu aberto.

## 2. Arquitetura

Satisfaz FR-1 a FR-9.

A janela **não é uma `UiWindow`**: é um bloco na `UiRoot.HudLayer`, como a barra de atalhos. Assim ela já não tem X, o `Esc` e o `CloseAll` não a alcançam e as outras janelas passam por cima dela.

```mermaid
flowchart LR
    Srv["servidor"] --> Status["OwnStatus"]
    Srv --> Inv["OwnInventory"]
    Srv --> World["WorldModel (classe)"]
    Status --> Binder["BasicInfoBinder"]
    Inv --> Binder
    World --> Binder
    Msg["ClientMessageTable (nome da classe)"] --> Binder
    Model["BasicInfoModel"] <--> Prefs["IBasicInfoPrefs"]
    Binder <--> Model
    Binder --> View["BasicInfoView (HudLayer)"]
    View -- "título, seta, botão" --> Binder
    Binder -- "Register(botão)" --> Wins["Atributos, Equipamentos, Inventário, Skills"]
```

Fluxo: o binder lê o estado no `LateUpdate` e a vista só regrava o que mudou. Os cliques do menu chamam o mesmo método que o atalho da janela.

## 3. Assemblies e arquivos

Satisfaz FR-1 a FR-9. Nenhum assembly nem referência nova.

| Assembly | Arquivo (em `Scripts/`) | Mudança |
|---|---|---|
| `Uninarok.World` | `World/BasicInfo/BasicInfoModel.cs`, `IBasicInfoPrefs.cs`, `BasicInfoFormat.cs`, `GameMenuButton.cs` (novos) | §4.1 |
| | `World/JobNames.cs` (novo, movido do `Front`); `World/WorldSession.cs` | §4.2 |
| `Uninarok.Front` | `Front/CharacterSelectView.cs` | usa `JobNames` |
| `Uninarok.World.UI` | `World/UI/BasicInfoView.cs`, `BasicInfoBinder.cs`, `BasicInfoSkin.cs`, `PlayerPrefsBasicInfoPrefs.cs` (novos) | §4.4 a §4.6 |
| | `World/UI/InventoryBinder.cs` | `IsOpen` passa a `public` |
| `Uninarok.RoImport.*` | `Editor/RoImport/Editor/Ui/RoBasicInfoSkinImporter.cs` (novo) | §4.3 |
| `Uninarok.World.View` | `World/View/WorldInputActions.inputactions` | ação `World/BasicInfo` (`Alt+V`) |
| Assets | `UI/BasicInfo/BasicInfo.uxml` e `.uss`; `Data/UI/BasicInfoSkin.asset` (gerado); `Prefabs/Entry/Entry.prefab` | |
| Docs | `docs/editor-tools.md` | mesmo commit do importador |

## 4. Contratos

### 4.1 Modelo e formatos (FR-2 a FR-4, FR-6, FR-7, FR-9)

```csharp
// Uninarok.World
public interface IBasicInfoPrefs { bool Compact { get; set; } bool MenuOpen { get; set; } }

public sealed class BasicInfoModel
{
    public BasicInfoModel(IBasicInfoPrefs prefs);
    public bool Compact { get; }    public void ToggleCompact();   // grava na hora
    public bool MenuOpen { get; }   public void ToggleMenu();      // grava na hora
    public bool NewItem { get; }
    public void ItemArrived(bool inventoryOpen);   // marca só com o inventário fechado
    public void InventorySeen();
    public void Reset();                           // outro personagem: tira a marca
}

public enum GameMenuButton : byte              // a ordem é a da tela (FR-7), 5 colunas
{
    Status, Equipment, Inventory, Skills, Party,
    Guild, Quests, Map, Navigation, Options,
    Bank, Replay, Mail, Achievements, Tips,
    CashShop, Shortcuts, Attendance, AdventurerAgency, Reputation,
    Probabilities,
}

public static class GameMenuButtons
{
    public const int Count = 21;
    public static string Title(GameMenuButton button);   // nome do tooltip, em pt-BR
    public static bool HasAlert(GameMenuButton button, int statusPoints, int skillPoints, bool newItem);
}

public static class BasicInfoFormat
{
    public static int Percent(long value, long max);     // piso, 0 a 100; max <= 0: 0
    public static bool IsLow(long value, long max);      // max > 0 e value * 4 < max
    public static string Thousands(long value);          // 1.234.567, cultura fixa
    public static string Weight(long weight, long max);  // entrada em décimos (/10); "1.234 / 8.000"
}
```

- `HasAlert` (FR-9): `Status` com `statusPoints > 0`; `Skills` com `skillPoints > 0`; `Inventory` com `newItem`; os demais, nunca.
- A cor do peso (FR-6) usa o `OwnStatus.WeightColourFor(overweightPercent)` que já existe.
- `PlayerPrefsBasicInfoPrefs`: chaves `Uninarok.BasicInfo.Compact` e `MenuOpen`; padrão `false` e `true`; valor ilegível volta ao padrão com um `LogWarning`.

### 4.2 Identidade do personagem (FR-3, FR-4)

```csharp
// Uninarok.World, em WorldSession
public string OwnName { get; }                      // da lista de personagens; "" sem ela. Aloca: ler só quando CharacterId muda
public bool TryGetOwnLook(out EntityLook look);     // do WorldModel; sem mapa, o último visual guardado

// Uninarok.World
public static class JobNames
{
    public static string Of(short job, bool female, ClientMessageTable table);
}
```

`JobNames` é a lógica de `CharacterSelectView.JobName`, sem mudança de comportamento: nome pela `msgstringtable`; id sem mapeamento ou tabela ainda não carregada usa o identificador do `PlayerJob`. Vai para o `Uninarok.World` porque o `World.UI` não referencia o `Front`.

### 4.3 Skin (FR-4, FR-6, FR-7, FR-9)

`BasicInfoSkin` (`ScriptableObject`), gerado por `RoBasicInfoSkinImporter` (menu `Uninarok/RO Import/Basic info skin`), no molde do `RoStatusSkinImporter`: peça que não converte fica nula, com um `LogWarning`, e a tela usa o estilo do uss. Pasta-base `texture/유저인터페이스/`. A IA roda o importador pelo Unity MCP.

| Peça | Arquivo |
|---|---|
| Fundo completo e compacto | `basic_interface/basewin_bg2` e `basewin_mini` (candidatos; há `w_basewin_bg2` e `basewin_mini2`) |
| Barra normal, baixa e trilho | `basic_interface/gzeblue_*`, `gzered_*`, `gze_bg_*` (`left`, `mid`, `right`) |
| Fundo do menu | `menu_icon/bg_menu.tga` |
| Seta (mostrar e esconder) | `menu_icon/bt_menu_{normal,over,press}` e `bt_menu_close_{normal,over,press}` |
| 21 botões (`bt_x` e `bt_x_press`) | `menu_icon/bt_` + `status`, `equip`, `item`, `skill`, `party`, `guild`, `quest`, `map`, `navigation`, `option`, `bank`, `rec`, `mail`, `achievement`, `tip`, `shop`, `keyboard`, `attendance`, `adventureragency`, `repute`, `probability` |
| Botão com aviso | `bt_status_new`, `bt_item_new`, `bt_skill_new` e os `_new_press` |

O botão de minimizar e a barra de título vêm da `UiSkin` que já existe. A primeira tarefa visual confirma os fundos **antes** de montar o UXML, porque a posição dos textos depende da imagem.

### 4.4 Vista (FR-1 a FR-7, FR-9)

```csharp
// Uninarok.World.UI
public sealed class BasicInfoView
{
    public BasicInfoView(UiRoot root, BasicInfoSkin skin, StyleSheet style, VisualTreeAsset tree);
    public void Bind(BasicInfoModel model, OwnStatus status, OwnInventory inventory);
    public void SetIdentity(string name, string className);
    public void SetVisible(bool inGame);
    public void Refresh();                                  // só regrava o que mudou
    public event Action CompactToggleRequested;             // botão do título ou duplo clique
    public event Action MenuToggleRequested;                // seta
    public event Action<GameMenuButton> ButtonClicked;
}
```

- **UXML:** raiz `basic-info` (`PickingMode.Ignore`) com: título (nome do elemento `title`, texto e botão de minimizar), painel compacto, painel completo, seta e menu (21 `Button` com nome fixo, `flex-wrap` em 5 colunas). Título, painéis, seta e menu têm a classe `ui-blocks-world`.
- **Posição (FR-1):** `UiDragMover` no título, movendo a raiz, id `basic-info`, padrão `(0, 0)`, com `Root.Positions`. Os textos do título ignoram o ponteiro. A base já mantém o bloco dentro da tela quando ele cresce.
- **Alternar (FR-2):** botão de minimizar e `PointerDownEvent` com `clickCount == 2` e alvo igual ao título disparam `CompactToggleRequested`.
- **Compacta (FR-3):** título = nome; linha 1 `Nv. 25 / Noviça / Nv. 22 / Exp. 5 %`; linha 2 `HP. 100 / 200 | SP. 10 / 20`.
- **Completa (FR-4):** título `Informações básicas`; nome, classe, barras de HP e SP (valores e %), `Nv.` base e de classe com barras de EXP, peso e zeny.
- **Cores (FR-6):** `IsLow` troca a barra para as peças `gzered`; o peso recebe a classe laranja ou vermelha.
- **Tooltip (FR-8):** um `HotbarTooltip` no `Overlay`, como na janela `Equipamentos`.
- **Aviso (FR-9):** o botão com aviso usa as imagens `_new`; sem a imagem, a classe `menu-button--alert` do uss.

### 4.5 Binder e atalho (FR-1, FR-2, FR-5, FR-9)

```csharp
// Uninarok.World.UI
[DefaultExecutionOrder(976)]
public sealed class BasicInfoBinder : MonoBehaviour
{
    public WorldBootstrap World; public UiWorldBinder Ui; public UiRoot Root; public OwnInput Input;
    public StyleSheet Style; public BasicInfoSkin Skin; public VisualTreeAsset WindowTree;
    public StatusBinder Status; public EquipmentBinder Equipment;
    public InventoryBinder Inventory; public SkillWindowBinder Skills;
    public void ToggleCompact();                                        // Alt+V
    public void Register(GameMenuButton button, Action toggle, string shortcut);
}
```

- A vista nasce no `Start` (como o `HotbarBinder`) e fica visível enquanto `Ui.InGame` for verdadeiro, inclusive durante a troca de mapa.
- `Alt+V`: lido com `Ui.ShortcutsAllowed && !UiWorldBinder.AltAndCtrlPressed`. O `V` é tecla da hotbar, que já ignora teclas com `Alt`.
- **Tempo real (FR-5):** `LateUpdate` compara os valores (status, limite de peso, classe, sexo). Nome e classe só viram `string` quando mudam. A `ClientMessageTable` é carregada e liberada pelo binder, como no `TargetBinder`.
- **Aviso de item (FR-9):** assina `session.Inventory.Added` → `model.ItemArrived(Inventory.IsOpen)`; com o inventário aberto, `model.InventorySeen()`. Ao mudar o `CharacterId`, `model.Reset()`.
- Erros: sem sessão, a janela mostra o último estado; sem skin ou tabela de mensagens, segue com o estilo simples e o identificador da classe.

### 4.6 Menu (FR-7, FR-8)

- No `Start`, o binder registra o que já existe:

| Botão | Ação | Atalho no tooltip |
|---|---|---|
| `Status` | `StatusBinder.ToggleWindow` | `Alt+A` |
| `Equipment` | `EquipmentBinder.ToggleWindow` | `Alt+Q` |
| `Inventory` | `InventoryBinder.Toggle` | `Alt+E` |
| `Skills` | `SkillWindowBinder.Toggle` | `Alt+S` |

- Botão sem registro aparece normal e o clique não faz nada; o tooltip mostra só o nome.
- Cada spec que criar uma janela (opções, guild, quests, mapa, correio etc.) chama `Register` com a sua ação e o seu atalho, sem mudar a vista.
- A seta chama `model.ToggleMenu()`; o estado é lembrado.

## 5. Threading e ciclo de vida

Satisfaz FR-1, FR-5 e o critério de alocação da spec §5.

- Tudo na thread principal.
- Vista, modelo, assinatura do `Added` e carga da tabela vivem com o `BasicInfoBinder` e são liberados no `OnDestroy`.
- **Janela parada: 0 B por frame.** Só comparação de inteiros e booleanos; `string` só quando o valor muda.

## 6. Plano de testes

Satisfaz FR-1 a FR-9. Nenhum precisa de servidor; **(D)** precisa dos dados do cliente (GRF). Rodar só os testes da tarefa.

**Test-first:** `BasicInfoFormatTests`, `BasicInfoModelTests`, `GameMenuButtonsTests`, `JobNamesTests`, `WorldSessionOwnIdentityTests`.

| Teste | Tipo | Cobre |
|---|---|---|
| `BasicInfoFormatTests`: percentual e limites; 25% exato não é baixo; separador de milhar; peso em décimos | EditMode | FR-4, FR-6 |
| `BasicInfoModelTests`: padrões; alternar grava; marca de item só com inventário fechado; `Reset` | EditMode | FR-2, FR-7, FR-9 |
| `GameMenuButtonsTests`: 21 botões na ordem da FR-7; nomes; regras de aviso | EditMode | FR-7 a FR-9 |
| `JobNamesTests`: tabela, variações montadas, sexo, id sem nome | EditMode | FR-3, FR-4 |
| `WorldSessionOwnIdentityTests`: nome; classe após `0x01D7` e entre mapas | EditMode | FR-3, FR-4 |
| `BasicInfoViewPlayTests`: canto superior esquerdo; `Esc` não fecha; posição lembrada; `Alt+V`, botão e duplo clique; forma lembrada; textos das duas formas; dano muda a barra; HP em 20% fica vermelho; peso laranja e vermelho | PlayMode | FR-1 a FR-6 |
| `GameMenuPlayTests`: seta; estado lembrado; 5 colunas; os quatro botões abrem e fecham a janela; botão sem registro não faz nada; tooltip com e sem atalho; aviso de status até os pontos acabarem; aviso de skills; aviso de item some ao abrir o inventário | PlayMode | FR-7 a FR-9 |
| `BasicInfoAllocationPlayTests`: compacta, completa e menu aberto, parados, 0 B | PlayMode | spec §5 |
| `RoBasicInfoSkinImporterTests` (D): peças convertem; peça ausente fica nula; segunda execução idêntica | EditMode | FR-4, FR-7, FR-9 |

A comparação visual com o cliente original e o roteiro em build de release no servidor local (spec §5) são do responsável. Sem tarefas de replay ou fixtures.

## 7. Migração e compatibilidade

Satisfaz FR-1 a FR-9.

| Fase | Conteúdo | Depende |
|---|---|---|
| F1 | Modelo, formatos, botões, prefs, `JobNames`, `WorldSession` | nada |
| F2 | Skin, importador, `editor-tools.md`; confirmar os fundos | nada |
| F3 | Vista (compacta e completa), binder, `Alt+V`, posição | F1, F2 |
| F4 | Menu, tooltip, `Register` e os quatro botões | F3 |
| F5 | Avisos | F4 |
| F6 | Binder no prefab `Entry` (usado por `Login` e `Bootstrap`), com as referências; teste de alocação | F4, F5 |

- **SPEC-0027:** os quatro binders chamados já estão no prefab `Entry`; a branch dela precisa estar na `main` antes da F4.
- Arquivos compartilhados: `WorldSession.cs`, `.inputactions`, `InventoryBinder.cs`, `CharacterSelectView.cs`, `Entry.prefab`.

## 8. Decisões

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | Bloco na `HudLayer` com `UiDragMover` (PLAN-0018 D10) | `UiWindow`: exigiria esconder o X e criar exceções no `Esc` e no `CloseAll` |
| D2 | Um UXML e uma vista para informações e menu | Menu separado: ele fica sob a janela e anda junto |
| D3 | `Register` no binder; cada spec futura liga o próprio botão | Uma lista fixa de binders na vista: toda spec nova mudaria esta tela |
| D4 | 21 botões fixos no UXML | Montar em código: a lista não muda em execução |
| D5 | `JobNames` movido para o `Uninarok.World` | Copiar a tabela (duas fontes); `World.UI` referenciar o `Front` (dependência invertida) |
| D6 | Marca de item novo própria, limpa ao abrir o inventário | Usar a marca da janela de inventário: ela só existe para o que chega com a janela aberta (SPEC-0026 FR-7) |
| D7 | Formatos próprios para peso com separador | Mudar `OwnStatus.WeightText()`: mudaria o rodapé do inventário (SPEC-0026) |
| D8 | Separador `.` (pt-BR), cultura fixa | Cultura do sistema: o texto mudaria de máquina para máquina |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| **R1** Os fundos candidatos (`basewin_*`) podem não ser os do original ou ter rótulos desenhados | Conferir na F2, antes do UXML |
| **R2** A associação botão → imagem sai dos nomes dos arquivos (`adventureragency` ou `adventureguide`) | Conferência visual; é só a tabela do importador |
| **R3** Classes de 4ª classe não têm id na tabela herdada e aparecem como identificador (ex.: `DRAGON_KNIGHT`) | O responsável decide se isso é aceito; a seleção de personagem faz igual hoje |
| **R4** Próximo EXP no nível máximo e o sinal de `LOOK_BASE` na troca de classe não foram conferidos no fonte dos servidores | Conferir no servidor local |

## 10. Rastreabilidade

| FR | Seções |
|---|---|
| FR-1 | 2, 4.4, 4.5, 6, 8 (D1) |
| FR-2 | 4.1, 4.4, 4.5, 6 |
| FR-3 | 4.1, 4.2, 4.4, 6, 8 (D5) |
| FR-4 | 1, 4.1 a 4.4, 6, 8 (D5, D7, D8), 9 (R1, R3) |
| FR-5 | 1, 2, 4.5, 5, 6 |
| FR-6 | 1, 4.1, 4.3, 4.4, 6 |
| FR-7 | 4.1, 4.3, 4.4, 4.6, 6, 8 (D2, D4), 9 (R2) |
| FR-8 | 4.4, 4.6, 6, 8 (D3) |
| FR-9 | 4.1, 4.3, 4.4, 4.5, 6, 8 (D6) |
