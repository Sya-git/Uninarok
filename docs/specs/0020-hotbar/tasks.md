# TASKS-0020: Barra de atalhos

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**How to use this file**
- Ramo: `feature/0020-hotbar`, a partir de `main` depois do merge de `feature/0019-skill-ui`.
- Pré-requisito: todas as tarefas da [SPEC-0018](../0018-ui-windows/tasks.md) (com `UiDragMover`, `HudLayer`, `Overlay`, `InGame` e as regras de arrasto) e da [SPEC-0019](../0019-skill-ui/tasks.md) (com a janela de descrição) feitas antes da Fase 1.
- Assets, cena e `.inputactions` são criados ou editados pelo Unity (Unity-MCP), não à mão.
- Rodar só os testes da tarefa. Nenhum código dev; o importador da skin é de editor (pasta `Editor/`).

---

## Phase 1: Pacotes

- [x] **T1.1** [quick] Escrever os casos de `PacketSizeTests`, `PacketDecodeTests.Hotkeys` e `OutgoingTests` do plano §6, com `[Ignore("pending T1.2")]`. (FR-6)
  *Done when:* o projeto compila e os casos aparecem como ignorados.

- [x] **T1.2** [critical] Criar `HotkeyEntry`, `HOTKEY_LIST` (`0x0B20`) e `HOTKEY_CHANGE` (`0x0B21`) com os ids em `PacketIds`; no mesmo commit, `HOTKEY_LIST.md`, `HOTKEY_CHANGE.md`, `docs/data/HotkeyEntry.md`, `INDEX.md` e `CATALOG.md`. Plan §4.1, §7. (FR-6)
  *Done when:* os casos da T1.1 passam sem `[Ignore]` e os três docs existem com status `implemented`.

## Phase 2: Atalhos do jogo

- [x] **T2.1** [core] Criar `OwnHotkeys` com corpo vazio e escrever `OwnHotkeysTests` com `[Ignore("pending T2.2")]`. Plan §4.2, §6. (FR-4, FR-6, FR-11)
  *Done when:* o projeto compila e os testes aparecem como ignorados.

- [x] **T2.2** [core] Implementar `OwnHotkeys` e ligá-lo à `WorldSession` (assinatura de `HOTKEY_LIST`, `Reset` junto com `Skills.Reset`, propriedade `Hotkeys`). Plan §4.2. (FR-4, FR-6, FR-11)
  *Done when:* `OwnHotkeysTests` e `WorldSessionTests` passam sem `[Ignore]`.

## Phase 3: Modelo da barra (Uninarok.World, puro)

- [x] **T3.1** [core] Criar `HotbarSlotLook`, `HotbarSlot`, `HotbarHidden`, `IHotbarPrefs` e `HotbarModel` com corpo vazio, e escrever `HotbarModelTests` com `[Ignore]` por tarefa. Plan §4.3, §4.4, §6. (FR-1, FR-3, FR-4, FR-5, FR-7 a FR-12)
  *Done when:* o projeto compila e os testes aparecem como ignorados.

- [x] **T3.2** [core] Implementar versão, ciclo do F12, setas, X e gravação em `IHotbarPrefs`. Plan §4.3. (FR-7, FR-8, FR-9, FR-10)
  *Done when:* os casos de visibilidade de `HotbarModelTests` passam sem `[Ignore]`.

- [x] **T3.3** [core] Implementar slots: índice por tecla, `KeyLabel`, nível do slot, `Use`, `Accepts`, `Assign`, `Swap`, `Clear`, e no `Sync` os estados do §4.4 (`NotLearned`, `GlobalDelay`, `Cooldown`) e o SP do slot. Plan §4.3, §4.4, D3, D9, D10. (FR-1, FR-3, FR-4, FR-5, FR-11, FR-12)
  *Done when:* os casos de slots e de estado de `HotbarModelTests` passam sem `[Ignore]`.

## Phase 4: Vista e ligação

- [x] **T4.1** [core] Criar `HotbarSkin` e `RoHotbarSkinImporter` (menu `Uninarok/RO Import/Hotbar skin`, tabela de peças do §4.6, regra de peça nula da base) e listar o menu em `docs/editor-tools.md` no mesmo commit. Plan §4.6, D8. (FR-3, FR-8, FR-9)
  *Done when:* `RoHotbarSkinImporterTests` passa e o menu está em `docs/editor-tools.md`.

- [x] **T4.2** [quick] Gerar `Data/UI/HotbarSkin.asset` pelo menu da T4.1, rodado pelo Unity-MCP, e commitar o asset gerado. Plan §7. (FR-3, FR-8, FR-9)
  *Done when:* o asset existe com todas as peças da tabela do §4.6 preenchidas.

- [x] **T4.3** [core] Criar `PlayerPrefsHotbarPrefs` (chaves `Uninarok.UI.Hotbar.*`). Plan §4.3. (FR-7, FR-8, FR-9)
  *Done when:* `PlayerPrefsHotbarPrefsTests` passa.

- [x] **T4.4** [core] Criar `HotbarView`, `HotbarSlotView`, `HotbarTooltip` e `Hotbar.uss`: dois blocos na `HudLayer`, layout do §4.6, nível, véus de delay e cooldown, botão de versão, setas, X, `UiDragMover` por bloco, tooltip no `Overlay` e `SkillIconCache` próprio. Plan §4.6, §4.7, D4, D7, D11. (FR-2, FR-3, FR-8 a FR-12)
  *Done when:* os casos de vista de `HotbarPlayTests` passam (setas, versão, X, blocos movidos em separado, clamp, posição lembrada, `Esc` não fecha, véus somados, tooltip com atalho, nome e `Use Lv N (Sp.: X)`, só o atalho no vazio, nada no extra vazio); os de teclas ficam `[Ignore("pending T4.5")]`.

- [x] **T4.5** [core] Criar `HotbarBinder` na cena `Bootstrap`: ações `World/HotbarSlot` (36 bindings) e `World/HotbarCycle` (F12), `Alt`/`Ctrl` barrados, `HotkeysAllowed`, blocos escondidos fora do jogo (`InGame`), posições iniciais configuráveis, `Sync` e `Refresh`; nota de F12 em `docs/devtools-commands.md` §2 no mesmo commit. Plan §4.8, §7, D5, D6. (FR-1, FR-2, FR-7, FR-10, FR-11)
  *Done when:* `HotbarPlayTests` passa sem `[Ignore]` (`1` e `Q` usam, segurar não repete, `Alt+S` e `Ctrl+1` não, digitando não, F12 e X, escondidos fora do jogo, posição inicial pelos campos do binder).

- [x] **T4.6** [core] Arrasto e botão direito: slots como destino e origem (troca, também com item, para fora, sobre outra janela nada, item preservado), células e linhas da janela de skills como origem com `SkillDragPayload`, e botão direito no slot abrindo a descrição por `SkillWindowBinder.ShowDescription`. Plan §4.5, §7, D12. (FR-4, FR-5, FR-6, FR-13)
  *Done when:* `HotbarDragPlayTests` passa e `SkillWindowPlayTests` e `SkillWindowListPlayTests` da SPEC-0019 continuam passando.

- [x] **T4.7** [core] Escrever e passar `HotbarAllocationPlayTests`. Plan §5, §6. (FR-1, FR-3, FR-8)
  *Done when:* o teste passa com 0 B por frame com 4 barras cheias e visíveis, nas duas versões.

## Phase 5: Verificação

- [x] **T5.1** [quick] Rodar os grupos desta spec (`Tests/EditMode/Networking` filtrado por `Hotkey`, `World/Hotkeys`, `RoImport` filtrado por `Hotbar`, `PlayMode/World/UI` filtrado por `Hotbar`) e conferir no `Logs/Editor.log` que não há warning novo. Plan §6. (FR-1 a FR-13)
  *Done when:* todos passam sem `[Ignore]` pendente desta spec e o log não tem warning novo.

- [x] **T5.2** [core] Migrar a barra de atalhos para UXML (emenda de FR-2, plano §4.6 e §4.7): `UI/Hotbar/Hotbar.uxml`, `HotbarSlot.uxml` e `HotbarTooltip.uxml`, assets no `HotbarBinder`; sem mudança de visual nem de comportamento. (FR-2, FR-3, FR-8, FR-9, FR-12)
  *Done when:* os testes PlayMode da barra e das janelas que usam o tooltip passam e os `.uxml` abrem no UI Builder.

## Acceptance by the owner (not tasks)

- Visual no jogo: molduras, botão de versão, setas na aba, bloco extra, nível no slot, véus de delay e cooldown, tooltip e posição inicial (plan P11).
- Draw calls com as 4 barras visíveis na Frame Debugger.
- Roteiro num Hercules local em build de release (spec §5): montar as barras, usar Bash com `1` e `Q`, as duas versões, F12, trocar de mapa, reentrar.
