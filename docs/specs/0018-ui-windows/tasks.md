# TASKS-0018: Base de janelas

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**How to use this file**
- Branch: `feature/0018-ui-windows`.
- Assets e cena são criados pelo Unity (Unity-MCP), não editados à mão.
- Rodar só os testes de `Tests/*/UI` e os que a tarefa nomear.

---

## Phase 0: Prepare

- [x] **T0.1** [quick] Criar o assembly `Uninarok.UI` e os assemblies de teste EditMode e PlayMode de UI. Plan §3. (FR-1)
  *Done when:* os três `.asmdef` existem e o projeto compila sem novos warnings.

## Phase 1: Janelas

- [x] **T1.1** [quick] Escrever `UiScaleTests`, `UiEscapeStackTests` e os testes de `Clamp`, com stubs das assinaturas e `[Ignore]`. Plan §4.1, §4.3, §4.4, §6. (FR-1, FR-3, FR-5)
  *Done when:* o projeto compila e os testes aparecem como ignorados.

- [x] **T1.2** [core] Implementar `UiScale` e `UiEscapeStack`. Plan §4.3, §4.4. (FR-3, FR-5)
  *Done when:* `UiScaleTests` e `UiEscapeStackTests` passam sem `[Ignore]`.

- [x] **T1.3** [core] Implementar `UiWindow`, `UiWindowManager`, `UiDragMover` e `Window.uss`: arrastar pelo título com `UiDragMover` (desligável por `Draggable`), trazer para a frente, fechar, `CloseAll` e `Closed`, botão de minimizar opcional com evento, e clamp (inclusive quando a janela ou o bloco muda de tamanho). Plan §4.1. (FR-1, FR-3)
  *Done when:* `UiWindowManagerTests` e `UiWindowPlayTests` passam (com `Draggable = false` sem mover).

- [x] **T1.4** [core] Salvar e restaurar a posição das janelas e dos blocos movidos por `UiDragMover`. Plan §4.1, §4.2. (FR-2)
  *Done when:* `WindowPositionStoreTests` passa.

## Phase 2: Raiz, escala e aparência

- [x] **T2.1** [core] Criar `UiSettings`, `UiRoot` (escala em cópia do `PanelSettings`, camadas `HudLayer`, janelas e `Overlay`, `IsOverUi`, expõe `Windows`, `Skin`, `Drag`, `HudLayer`, `Overlay` e `Positions`) e colocá-lo na cena `Bootstrap`; escrever `UiDragMoverPlayTests` com um bloco na `HudLayer`. Plan §4.1, §4.3, §4.4, §5. (FR-1, FR-2, FR-5, FR-6)
  *Done when:* teste PlayMode mostra a escala de `UiScale` aplicada, `IsOverUi` verdadeiro só sobre uma janela ou um bloco `ui-blocks-world` e as camadas na ordem do plano; `UiDragMoverPlayTests` passa; `GamePanelSettings.asset` não muda ao sair do play.

- [x] **T2.2** [core] Criar `UiSkin` e aplicá-la à `UiWindow`, com o estilo simples e um aviso por peça ausente, inclusive o botão de minimizar. Plan §4.5. (FR-4)
  *Done when:* teste mostra que uma skin vazia gera uma janela utilizável e um `LogWarning` por peça, uma vez.

- [x] **T2.3** [core] Criar o menu `Tools/Ragnarok/UI/Import UI Skin`, gerar `UiSkin.asset`, ligá-lo ao `UiRoot` e listar o menu em `docs/editor-tools.md`. Plan §4.5. (FR-4)
  *Done when:* `RoUiSkinImporterTests` passa e `Data/UI/UiSkin.asset` tem todas as peças da tabela preenchidas.

## Phase 3: Input do jogo

- [x] **T3.1** [core] Criar `UiWorldBinder` com o bloqueio de ponteiro para `OwnInput` e `RoCameraInput`; `OwnInput` ignora o botão direito bloqueado; marcar o aviso de morte com `ui-blocks-world`; colocar o `UiWorldBinder` na cena `Bootstrap`, ligado às suas referências. Plan §4.4, §5. (FR-6)
  *Done when:* `UiWorldBinderPlayTests` do ponteiro e os testes existentes de `OwnInput` e `RoCameraInput` passam.

- [x] **T3.2** [core] Passar a leitura do `Esc` para o `UiWorldBinder`, com `TryCancelArmedSkill`, fechar janela e `TryEscape`; ajustar os testes antigos; ao sair do jogo, fechar todas as janelas (`CloseAll`); expor `HotkeysAllowed` e `InGame`. Plan §4.4, §7. (FR-1, FR-3, FR-6)
  *Done when:* testes mostram a ordem de prioridade, o `Esc` ignorado ao digitar e que voltar à seleção de personagem fecha todas; testes de `OwnInput` e `RestartPromptView` passam.

## Phase 4: Arrasto e exemplo

- [x] **T4.1** [core] Implementar `IUiDropTarget` e `UiIconDrag` (fantasma no `Overlay`, origem opt-in, `begin` nulo cancela, clique após arrasto cancelado). Plan §4.6. (FR-7)
  *Done when:* `UiIconDragPlayTests` passa (aceita, recusa, fora, sobre outra janela, clique sem arrasto, `begin` nulo sem arrasto, nenhum `ClickEvent` na origem ao soltar).

- [x] **T4.2** [core] Criar a janela de exemplo `/uisample` (uma das janelas com o botão de minimizar) e listá-la em `docs/devtools-commands.md`. Plan §4.7. (FR-8)
  *Done when:* teste mostra o comando abrindo e fechando as duas janelas, e o código está só em `Uninarok.World.Dev`.

- [x] **T4.3** [core] Escrever `UiZeroAllocationPlayTests`. Plan §5, §6. (FR-1, FR-5)
  *Done when:* o teste passa com 0 B por frame com janelas abertas e paradas.

## Phase 5: Moldura em UXML

- [x] **T5.1** [core] `UiDialogs` em UXML: moldura `UI/Window/Dialog.uxml` (raiz, caixa, texto e fileira de botões); campo `dialogTree` no `UiRoot`, ligado na cena Bootstrap. Botões e campo de entrada continuam em código (dinâmicos). Sem mudança de comportamento nem de visual. (FR-6)
  *Done when:* `UiDialogsTests`, `UiDialogsPlayTests` e os testes que abrem diálogos passam.

- [x] **T5.2** [core] `UiContextMenu` em UXML: `UI/Window/ContextMenu.uxml` (fundo e menu); campo `contextMenuTree` no `UiRoot`, ligado na cena Bootstrap. As opções continuam em código (dinâmicas). Sem mudança de comportamento nem de visual. (FR-6)
  *Done when:* `ChatWindowPlayTests` e `ChatWorldViewsPlayTests` (menus de aba, destinatário e jogador) passam.

## Acceptance by the owner (not tasks)

- `/uisample` no jogo: visual das imagens originais, arrasto, fechar, `Esc` e posição após reabrir.
- Escala em 720p, 1080p, 1440p e 4K, incluindo a nitidez em 1440p.
- Draw calls da `/uisample` aberta na Frame Debugger: sem chamada por peça de skin (plan §6, D9).
- Clique, rolagem e botão direito sobre a janela não andam nem giram a câmera.
