# PLAN-0018: Base de janelas

| | |
|---|---|
| **Implements** | [spec.md](spec.md) |
| **Status** | Implemented |
| **Audience** | Architects, senior devs, AI |

## 1. Restrições e premissas

- UI Toolkit em runtime, com um só `PanelSettings` (`Assets/UI/GamePanelSettings.asset`), já usado por `RestartPromptView` e `SkillLabelsView`.
- Unity API só na main thread. Nenhuma biblioteca nova.
- Imagens convertidas pelo `RoTextureConverter`, que já trata `texture/유저인터페이스/` como Sprite com filtro Point.
- As imagens estão extraídas nos dados do cliente do responsável (conferido em 2026-12-08).

## 2. Arquitetura

Satisfaz FR-1 a FR-8.

```mermaid
flowchart LR
    Settings[UiSettings] --> Root[UiRoot]
    Skin[UiSkin] --> Window[UiWindow]
    Root --> Manager[UiWindowManager]
    Manager --> Window
    Manager --> Store[IWindowPositionStore]
    Root --> Drag[UiIconDrag]
    Binder[UiWorldBinder] --> Root
    Binder --> Input[OwnInput e RoCameraInput]
    Binder --> Prompt[RestartPromptView]
```

`Uninarok.UI` não conhece o mundo. Só o `UiWorldBinder` liga a base ao jogo.

**Moldura em código (decisão T5.1/T5.2):** `UiWindow` continua montando a barra de título, o conteúdo e o rodapé em código. Ela é um `VisualElement` criado com `new UiWindow(id, título, skin)` em mais de dez janelas e em dezenas de testes, que só têm a `UiSkin` (nem sempre um `UiRoot`). Migrar exigiria passar um `VisualTreeAsset` a todos esses pontos e à `UiWindowManager`, ou um estático global, com risco para as janelas já migradas e sem ganho de ajuste no UI Builder (a moldura só aparece dentro de cada janela). `UiIconDrag` (fantasma de arrasto) e os itens do menu de contexto e os botões do diálogo também ficam em código: são dinâmicos.

## 3. Assemblies e arquivos

| Caminho (sob `Assets/`) | Conteúdo |
|---|---|
| `Scripts/UI/Uninarok.UI.asmdef` (novo, refs `Unity.InputSystem`) | `UiRoot`, `UiSettings`, `UiScale`, `UiWindow`, `UiWindowManager`, `UiDragMover`, `WindowPositionStore`, `UiEscapeStack`, `UiIconDrag`, `UiSkin` |
| `UI/Window.uss` | estilo simples (fallback) e layout da janela |
| `UI/Window/Dialog.uxml` | moldura de um diálogo modal (emenda T5.1: campo `dialogTree` do `UiRoot`, ligado na cena e passado ao `UiDialogs`; os botões e o campo de entrada nascem em código, são dinâmicos) |
| `UI/Window/ContextMenu.uxml` | fundo de tela inteira e menu de contexto (emenda T5.2: campo `contextMenuTree` do `UiRoot`, ligado na cena e passado ao `UiContextMenu.Attach`; as opções são botões criados em código, dinâmicos) |
| `Data/UI/UiSettings.asset`, `Data/UI/UiSkin.asset` | configuração e skin gerada |
| `Scripts/World/UI/UiWorldBinder.cs` | ligação com o jogo; o asmdef ganha `Uninarok.UI` e `Uninarok.CameraRig` |
| `Scripts/World/Dev/UiSampleDevTools.cs` | janela de exemplo; o asmdef ganha `Uninarok.UI` |
| `Editor/RoImport/Editor/Ui/RoUiSkinImporter.cs` | gera `UiSkin.asset`; o asmdef ganha `Uninarok.UI` |
| `Tests/EditMode/UI/`, `Tests/PlayMode/UI/` | testes |

## 4. Contratos

### 4.1 Janelas (FR-1)

```csharp
public sealed class UiWindow : VisualElement
{
    public UiWindow(string id, string title, UiSkin skin);
    public string Id { get; }
    public VisualElement Content { get; }
    public bool IsOpen { get; }
    public bool ShowMinimize { get; set; }   // padrão false
    public event Action MinimizeClicked;     // a base não minimiza nada
    public bool Draggable { get; set; }      // arrasto pelo título; padrão true
}

public sealed class UiDragMover : PointerManipulator   // move um elemento e lembra a posição
{
    public UiDragMover(VisualElement moved, string positionId, IWindowPositionStore store, Vector2 defaultPosition);
    public bool Enabled { get; set; }        // padrão true
}

public sealed class UiWindowManager
{
    public void Add(UiWindow window, Vector2 defaultPosition);
    public void Open(UiWindow window);   // traz para a frente
    public void Close(UiWindow window);
    public bool CloseFront();            // false: nenhuma aberta
    public void CloseAll();
    public event Action<UiWindow> Closed;    // X, Esc, Close e CloseAll
    internal static Vector2 Clamp(Vector2 position, Vector2 size, Vector2 area);
}

public sealed class UiRoot : MonoBehaviour
{
    public UiWindowManager Windows { get; }  // criado no Awake
    public UiSkin Skin { get; }
    public UiIconDrag Drag { get; }          // o único arrasto de ícone
    public VisualElement HudLayer { get; }   // abaixo das janelas, acima dos rótulos de skill
    public VisualElement Overlay { get; }    // acima das janelas: fantasma do arrasto e tooltips; PickingMode.Ignore
    public IWindowPositionStore Positions { get; }
    public bool IsOverUi(Vector2 screen);
}
```

- Camadas no painel, de baixo para cima: `HudLayer` (blocos sem título, como barras, que não entram no `Esc`), janelas, `Overlay`.
- A ordem na tela é a ordem dos filhos (`VisualElement.BringToFront`).
- Um `PointerDownEvent` em qualquer ponto da janela (fase de trickle down) a traz para a frente.
- O arrasto pelo título é um `UiDragMover` com captura do ponteiro. `Draggable = false` desliga o arrasto (`Enabled = false`); a janela continua presa na tela.
- `UiDragMover` serve a qualquer elemento posicionado em `HudLayer` ou nas janelas: captura o ponteiro, aplica `Clamp` ao arrastar, quando a área muda e quando o elemento muda de tamanho, e salva em `IWindowPositionStore` ao soltar. Começa com a posição guardada ou, sem ela, com `defaultPosition`. Só começa por um `PointerDown` no próprio elemento alvo do manipulador (filhos que tratam o evento, como botões e slots, não movem o bloco).
- `Clamp` mantém a janela inteira na área; se ela for maior que a área, alinha no canto superior esquerdo. É aplicado ao abrir, ao arrastar, quando a área muda e quando o tamanho da própria janela muda (`GeometryChangedEvent` da área e da janela), só se o resultado diferir da posição atual. Não salva a posição.
- Um `Id` repetido lança `ArgumentException`.
- O botão de minimizar fica à esquerda do X, oculto por padrão. O clique dispara `MinimizeClicked`, não inicia o arrasto e não muda a janela. O modo minimizado é da janela (a de skills troca de conteúdo; a de atributos deixa só o título); um ajudante comum entra com a spec da primeira janela que precisar dele.
- `Windows`, `Skin`, `Drag`, `HudLayer`, `Overlay` e `Positions` do `UiRoot` valem depois do `Awake`: quem os usa não os lê no próprio `Awake`.

### 4.2 Posição (FR-2)

```csharp
public interface IWindowPositionStore
{
    bool TryLoad(string id, out Vector2 position);
    void Save(string id, Vector2 position);
}
```

A implementação usa `PlayerPrefs` (chave `Uninarok.UI.Window.<id>`), em unidades de painel. Salva ao soltar o arrasto, não durante.

### 4.3 Escala (FR-5)

```csharp
public static class UiScale
{
    // max(1, alturaDaTela / referência) * multiplicador
    public static float For(int screenHeight, int referenceHeight, float multiplier);
}
```

- `UiSettings`: `ReferenceHeight = 1080`, `Multiplier = 1`.
- O `PanelSettings` fica em `ConstantPixelSize`; o `UiRoot` grava `PanelSettings.scale` quando a altura da tela ou o multiplicador muda. Grava numa cópia em runtime, atribuída aos `UIDocument`s, para não alterar o asset no editor.
- `SkillLabelsView` já usa `RuntimePanelUtils.ScreenToPanel` e não muda.

### 4.4 Input e `Esc` (FR-3, FR-6)

```csharp
public sealed class UiEscapeStack
{
    public void Register(int priority, Func<bool> handler); // menor roda antes; true consome
    public bool Dispatch();
}
```

- Só o `UiWorldBinder` lê a ação `World/Menu`. Um `Esc` faz uma coisa só, nesta ordem:

| Prioridade | Ação |
|---|---|
| 0 | cancela a skill armada (`OwnInput.TryCancelArmedSkill`) |
| 10 | fecha a janela da frente |
| 20 | abre ou fecha o aviso de morte (`RestartPromptView.TryEscape`) |

- `OwnInput` e `RestartPromptView` deixam de ler `Menu`.
- O `Esc` é ignorado fora do jogo, com `OwnInput.InputEnabled == false` (linha de comando dev) ou com um campo de texto focado. Essa regra fica num só lugar (`UiWorldBinder.HotkeysAllowed`), público para outros atalhos. A parte "dentro do jogo" também é pública (`UiWorldBinder.InGame`), para telas que só aparecem em jogo (barra de atalhos).
- Ao sair do jogo, com o mesmo sinal de `HotkeysAllowed`, o `UiWorldBinder` chama `UiWindowManager.CloseAll()`. A base não conhece o mundo.
- **Ponteiro:** elementos que bloqueiam o mundo têm a classe `ui-blocks-world` (janelas e aviso de morte). `UiRoot.IsOverUi(Vector2 screen)` converte para coordenadas de painel, faz `panel.Pick` e procura a classe nos ancestrais.
- O `UiWorldBinder` atribui `OwnInput.Blocked` e `RoCameraInput.Blocked`.
- `OwnInput` passa a ignorar também o botão direito (cancelar skill) quando o ponteiro está bloqueado.
- Um arrasto que começa na interface não vira andar nem giro de câmera, mesmo saindo dela.

### 4.5 Aparência (FR-4)

- `UiSkin` (ScriptableObject): um `Sprite` por peça, sem 9-slice. Origens em `texture/유저인터페이스/basic_interface/` (`.bmp`):

| Peça | Origem | Uso |
|---|---|---|
| título | `skill_upbar_left` (12 × 20), `skill_upbar_mid` (5 × 20), `skill_upbar_right` (12 × 20) | o meio estica na largura; altura 20 |
| ícone do título | `sys_base_off`, `sys_base_on` (11 × 11), slot `TitleIcon` | à esquerda da barra de título; normal e ponteiro em cima |
| rodapé | `skill_botbar_left`, `skill_botbar_mid`, `skill_botbar_right` (12 × 32; meio 5 × 32) | o meio estica na largura; altura 32 |
| fechar | `sys_close_off`, `sys_close_on` | normal e ponteiro em cima |
| minimizar | `sys_mini_off`, `sys_mini_on` | normal e ponteiro em cima; a confirmar na `/uisample` |
| slot | `itemwin_mid` | fundo de um slot |
| botão | `btn_close`, `btn_close_a`, `btn_close_b` | normal, em cima, pressionado; o texto vem na imagem |

- **Draw calls:** cada peça é um Sprite separado (sem atlas no importador). Todas têm menos de 64 px de lado e não são comprimidas; por isso entram no atlas dinâmico do `PanelSettings`, que já está ativo (`GamePanelSettings.asset`: `m_MaxSubTextureSize` 64). Sem atlas próprio. Medição: §6.
- O corpo da janela é branco, por `Window.uss`.
- **Emenda 2026-12-11 (SPEC-0019, revisão visual):** as peças modernas `skill_upbar_*`, `skill_botbar_*` e `TitleIcon` (`sys_base_*`) substituem `titlebar_*` (12 × 17) e `btnbar_*` (21 × 21) na skin base; todas as janelas as recebem (decisão base-wide; o responsável pode restringi-la à janela de skills). `Window.uss` perde a borda azul de 1 px; título 20 px e rodapé 32 px. Magenta é a chave transparente. Ver PLAN-0019 D35.
- Menu `Tools/Ragnarok/UI/Import UI Skin`: uma tabela peça → caminho de origem, no importador, converte cada imagem pelo `RoImportContext.Texture` e grava `UiSkin.asset`. Listado em `docs/editor-tools.md`.
- Conversão `Failed` deixa a peça **nula** (nunca a textura magenta). A janela usa então o estilo de `Window.uss`, e o `UiRoot` registra um `LogWarning` por peça, uma vez.

### 4.6 Arrasto de ícone (FR-7)

```csharp
public interface IUiDropTarget
{
    bool Accepts(object payload);
    void Drop(object payload);
}

public sealed class UiIconDrag
{
    public void MakeDraggable(VisualElement source, Func<(Sprite icon, object payload)> begin,
                              Action<object> droppedOutside = null);
}
```

- Origem é opt-in: só arrasta o elemento passado a `MakeDraggable` (itens, equipamentos, skills). A base não torna nada arrastável sozinha.
- Um único elemento "fantasma", reaproveitado, no `Overlay`, com `PickingMode.Ignore`.
- Começa após 4 px de movimento, para não engolir cliques. Nesse momento chama `begin`; um payload nulo cancela o arrasto (célula vazia, por exemplo) e o gesto segue como clique comum.
- Ao soltar, procura o `IUiDropTarget` (em `userData`) subindo a partir do `panel.Pick`. Destino que recusa: nada acontece. Fora de qualquer elemento bloqueante: `droppedOutside`. Sobre outra janela que não é destino: nada.
- O `ClickEvent` do `PointerUp` que encerra um arrasto é cancelado na origem (`StopImmediatePropagation` na fase de trickle down do painel): soltar não clica.

### 4.7 Janela de exemplo (FR-8, dev only)

- `UiSampleDevTools` registra `/uisample` na `DevCommandLine`: abre ou fecha duas janelas de exemplo, uma com ícones (peças da skin) e outra com slots, um deles recusando. A primeira mostra o botão de minimizar (`ShowMinimize = true`), só para a conferência visual.
- Fica em `Uninarok.World.Dev`, que já tem `defineConstraints` `UNITY_EDITOR || DEVELOPMENT_BUILD`.
- Listado em `docs/devtools-commands.md` no mesmo commit.

## 5. Threading e ciclo de vida

- Tudo na main thread.
- O `UiRoot` é um objeto da cena `Bootstrap`, com seu `UIDocument`. Sua ordem de ordenação fica acima dos rótulos de skill.
- O `UiWorldBinder` também vive na cena `Bootstrap`, no mesmo objeto do `UiRoot`, ligado a ele, ao `OwnInput` e ao `RoCameraInput`.
- Sem trabalho por frame além de comparar a altura da tela e ler o `Esc`. Nada disso aloca.

## 6. Plano de testes

Nenhum precisa de servidor nem dos dados do cliente. Test-first: `UiScale`, `Clamp`, `UiEscapeStack`.

| Teste | Tipo | FR |
|---|---|---|
| `UiScaleTests` (720, 1080, 1440, 2160, multiplicador) | EditMode | 5 |
| `UiWindowManagerTests` (clamp, frente, `CloseFront`, `CloseAll`, `Closed`, id repetido) | EditMode | 1, 3 |
| `WindowPositionStoreTests` | EditMode | 2 |
| `UiEscapeStackTests` | EditMode | 3 |
| `RoUiSkinImporterTests` (imagens sintéticas; peça ausente fica nula) | EditMode | 4 |
| `UiWindowPlayTests` (arrastar, clicar, fechar; minimizar oculto por padrão, o clique dispara o evento sem arrastar nem mudar a janela; janela que cresce é reposicionada; `Draggable = false` não move) | PlayMode | 1 |
| `UiDragMoverPlayTests` (bloco na `HudLayer` movido, preso na tela, posição lembrada; clamp quando cresce; botão filho não move) | PlayMode | 1, 2 |
| `UiWorldBinderPlayTests` (ponteiro bloqueado; `Esc` por prioridade e ignorado ao digitar; sair do jogo fecha todas) | PlayMode | 1, 3, 6 |
| `UiIconDragPlayTests` (aceita, recusa, fora, sobre outra janela; `begin` nulo não arrasta; nenhum `ClickEvent` na origem ao soltar) | PlayMode | 7 |
| `UiZeroAllocationPlayTests` | PlayMode | critério de sucesso |

FR-8 e o visual são confirmados pelo responsável no jogo.

**Draw calls:** com a `/uisample` aberta, o responsável conta os draw calls na Frame Debugger e confere no UI Toolkit Debugger que as peças da skin entram no atlas dinâmico. Esperado: nenhuma chamada por peça de skin. Se falhar, o fallback é um `SpriteAtlas` v2 só com as peças da skin (D9).

## 7. Migração e compatibilidade

- Os testes de `OwnInput` e de `RestartPromptView` que usam `Esc` passam a chamar os novos métodos.
- A escala passa a valer também para o aviso de morte e os rótulos de skill: acima de 1080p eles ficam maiores que hoje.
- A janela dev de skills (uGUI) não muda.

## 8. Decisões

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | `PanelSettings.scale` calculado em código | `Scale With Screen Size`: não permite o mínimo de 100% |
| D2 | Janela própria sobre `VisualElement` | O UI Toolkit não tem janela de runtime (`EditorWindow` é só de editor) |
| D3 | Arrasto próprio com captura de ponteiro | `DragAndDrop` é de editor; o arrasto de `ListView` não cobre slots |
| D4 | Assembly `Uninarok.UI` sem dependência do mundo | Colocar em `World.UI`: janelas futuras herdariam o mundo inteiro |
| D5 | Skin gerada em ScriptableObject | Caminhos de imagem no USS: uma imagem ausente quebraria sem aviso útil |
| D6 | Um só leitor do `Esc`, com prioridades | Cada tela lendo a ação: um `Esc` faria várias coisas |
| D7 | Minimizar só como botão e evento na barra de título | Modo minimizado único na base: cada janela minimiza diferente (skills: lista menor; atributos: só o título) |
| D9 | Atlas dinâmico do UI Toolkit, já ativo no `GamePanelSettings` | Empacotador próprio no importador: código próprio onde o ecossistema atende. `SpriteAtlas` v2 fica de fallback: a documentação do Unity diz que o UI Toolkit aceita os dois, mas só a medição (§6) confirma o ganho neste projeto |
| D8 | Fechar ao sair do jogo pelo `UiWorldBinder`, com `CloseAll` | Cada janela assinar a sessão: regra repetida, e uma janela esquecida ficaria presa na seleção de personagem, com o `Esc` desligado |
| D10 | `UiDragMover` público, usado pelo título e por blocos sem título (barra de atalhos, SPEC-0020) | Cada tela com seu arrasto e seu clamp: regra repetida |
| D11 | `HudLayer` e `Overlay` no `UiRoot` | Cada tela criar sua camada: ordem entre telas indefinida |
| D12 | Arrasto de ícone opt-in por elemento, payload nulo cancela, clique após arrasto cancelado | Cancelar o clique em cada tela: toda origem teria de saber do arrasto |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| Dados do cliente sem alguma imagem | A peça fica nula e a janela usa o estilo simples |
| Pixels irregulares em escalas quebradas | Avaliar na janela de exemplo; arredondar a escala é uma mudança só em `UiScale`, com revisão do FR-5 |
| Atlas dinâmico não agrupa as peças (muitos draw calls) | Medir na `/uisample` (§6); fallback: `SpriteAtlas` v2 com as peças da skin (D9) |
| Ordem do `Esc` diferente do esperado | Tabela da 4.4, a confirmar na aprovação deste plano |

## 10. Rastreabilidade

| FR | Seções |
|---|---|
| FR-1 | 4.1, 4.4, 4.5 |
| FR-2 | 4.2 |
| FR-3 | 4.1, 4.4 |
| FR-4 | 4.5 |
| FR-5 | 4.3 |
| FR-6 | 4.4 |
| FR-7 | 4.6 |
| FR-8 | 4.7 |
