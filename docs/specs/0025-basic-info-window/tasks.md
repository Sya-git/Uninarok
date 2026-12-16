# TASKS-0025: Janela de informações básicas e menu

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**Como usar este arquivo**
- Fases seguem plan §7 (F1 a F6, aqui "Fase 1" a "Fase 6"). Executar na ordem.
- **Fora de todo commit:** `Uninarok-client/Assets/AddressableAssetsData/ProfileDataSourceSettings.asset` (alteração não relacionada, já modificada no working tree).
- **Pré-requisito da Fase 4:** a branch `feature/0027-equipment-status-window` ([SPEC-0027](../0027-equipment-status-window/spec.md), Janela de equipamento e atributos) precisa estar na `main` antes da T4.1.
- **Tarefas de teste-primeiro** (T1.1, T1.3, T1.6, T1.8, T1.10): criam o esqueleto mínimo da API (plan §4) só para compilar, com corpo que lança `NotImplementedException`, e os casos marcados com `[Ignore("pending Tn.m")]`. A tarefa de implementação seguinte remove o `Ignore`.
- T2.2 e T2.3 usam os dados do cliente (GRF); o importador roda pelo Unity MCP (plan §4.3). Se os dados faltarem, **não bloqueiam as Fases 3 a 6**: a vista usa o estilo do uss quando não há skin.
- Cada tarefa roda só os testes da própria tarefa.
- Verificações do responsável (visual, servidor local) estão em `## Acceptance by the owner (not tasks)`, no fim.

---

## Fase 1 (F1): Modelo, formatos, botões, prefs, JobNames, WorldSession

- [x] **T1.1** [core] Escrever `BasicInfoFormatTests` (percentual e limites, 25% exato não é baixo, separador de milhar, peso em décimos) com `[Ignore("pending T1.2")]`. (FR-4, FR-6)
  *Done when:* arquivo de teste compila e os casos aparecem como ignorados.

- [ ] **T1.2** [core] Implementar `BasicInfoFormat` (plan §4.1) e remover o `Ignore`. (FR-4, FR-6)
  *Done when:* `BasicInfoFormatTests` passam.

- [ ] **T1.3** [core] Escrever `BasicInfoModelTests` (padrões, alternar grava, marca de item só com inventário fechado, `Reset`) com `[Ignore("pending T1.4")]`. (FR-2, FR-7, FR-9)
  *Done when:* arquivo de teste compila e os casos aparecem como ignorados.

- [ ] **T1.4** [core] Implementar `IBasicInfoPrefs` e `BasicInfoModel` (plan §4.1) e remover o `Ignore`. (FR-2, FR-7, FR-9)
  *Done when:* `BasicInfoModelTests` passam.

- [ ] **T1.5** [core] Implementar `PlayerPrefsBasicInfoPrefs` em `World/UI` com as chaves `Uninarok.BasicInfo.Compact` e `Uninarok.BasicInfo.MenuOpen`, padrão `false` e `true`, valor ilegível volta ao padrão com `LogWarning` (plan §4.1). (FR-2, FR-7)
  *Done when:* o arquivo existe, compila, e as duas chaves e os padrões aparecem no código (grep).

- [ ] **T1.6** [core] Escrever `GameMenuButtonsTests` (21 botões na ordem da FR-7, nomes, regras de aviso) com `[Ignore("pending T1.7")]`. (FR-7, FR-8, FR-9)
  *Done when:* arquivo de teste compila e os casos aparecem como ignorados.

- [ ] **T1.7** [core] Implementar `GameMenuButton`, `GameMenuButtons.Count`, `Title` e `HasAlert` (plan §4.1) e remover o `Ignore`. Os nomes em pt-BR seguem a referência. (FR-7, FR-8, FR-9)
  *Done when:* `GameMenuButtonsTests` passam.

- [ ] **T1.8** [core] Escrever `JobNamesTests` (tabela, variações montadas, sexo, id sem nome) com `[Ignore("pending T1.9")]`. (FR-3, FR-4)
  *Done when:* arquivo de teste compila e os casos aparecem como ignorados.

- [ ] **T1.9** [core] Mover a lógica de `CharacterSelectView.JobName` para `World/JobNames.cs` sem mudar o comportamento, e fazer `CharacterSelectView` usar `JobNames`; remover o `Ignore` (plan §4.2, D5). (FR-3, FR-4)
  *Done when:* `JobNamesTests` passam e a seleção de personagem compila sem `JobName` próprio.

- [ ] **T1.10** [core] Escrever `WorldSessionOwnIdentityTests` (nome; classe após `0x01D7` e entre mapas) com `[Ignore("pending T1.11")]`. (FR-3, FR-4)
  *Done when:* arquivo de teste compila e os casos aparecem como ignorados.

- [ ] **T1.11** [core] Implementar `WorldSession.OwnName` (lido só quando `CharacterId` muda) e `TryGetOwnLook` (plan §4.2) e remover o `Ignore`. (FR-3, FR-4)
  *Done when:* `WorldSessionOwnIdentityTests` passam.

## Fase 2 (F2): Skin, importador e fundos

- [ ] **T2.1** [core] Criar o `BasicInfoSkin` (`ScriptableObject`) e o `RoBasicInfoSkinImporter` no menu `Uninarok/RO Import/Basic info skin`, com a tabela de peças da plan §4.3 (peça que não converte fica nula com `LogWarning`); listar o menu em `docs/editor-tools.md` no mesmo commit. (FR-4, FR-6, FR-7, FR-9)
  *Done when:* o projeto compila, o menu aparece no Unity e `docs/editor-tools.md` tem a linha do menu.

- [ ] **T2.2** [core] Escrever `RoBasicInfoSkinImporterTests` (peças convertem; peça ausente fica nula; segunda execução idêntica) (plan §6, D). (FR-4, FR-7, FR-9)
  *Done when:* os testes passam com os dados do cliente (GRF) presentes.

- [ ] **T2.3** [quick] Rodar o importador pelo Unity MCP e gerar `Data/UI/BasicInfoSkin.asset`; rodar de novo e conferir que nada muda. (FR-4, FR-7, FR-9)
  *Done when:* o asset existe, o `LogWarning` lista só as peças ausentes, e a segunda execução não altera o arquivo.

## Fase 3 (F3): Vista, binder, Alt+V e posição

- [ ] **T3.1** [core] Criar `UI/BasicInfo/BasicInfo.uxml` e `.uss` com a estrutura da plan §4.4 (raiz `basic-info`, título, painéis compacto e completo, seta, 21 `Button` com nome fixo em `flex-wrap` de 5 colunas), sem lógica. (FR-1, FR-3, FR-4, FR-7)
  *Done when:* o Unity importa o UXML sem erro e a árvore tem 21 botões com nomes fixos.

- [ ] **T3.2** [core] Implementar `BasicInfoView` (plan §4.4): textos da forma compacta e completa, barras de HP, SP e EXP, cores de baixo e de peso, `Bind`, `SetIdentity`, `SetVisible`, `Refresh` que só regrava o que mudou, e os três eventos. (FR-3 a FR-6)
  *Done when:* o projeto compila sem erro no Unity.

- [ ] **T3.3** [quick] Adicionar a ação `World/BasicInfo` com `Alt+V` em `WorldInputActions.inputactions`. (FR-2)
  *Done when:* o asset tem a ação `World/BasicInfo` ligada a `Alt+V`.

- [ ] **T3.4** [core] Implementar `BasicInfoBinder` (plan §4.5): nasce no `Start`, `LateUpdate` que compara valores, arrastar pelo título com `UiDragMover` e posição em `Root.Positions` (id `basic-info`), `ToggleCompact` pelo `Alt+V` (com `Ui.ShortcutsAllowed` e sem `Alt`+`Ctrl`), botão do título e duplo clique, prefs, carga e liberação da `ClientMessageTable`, `Reset` ao mudar o `CharacterId` e liberação no `OnDestroy`. (FR-1, FR-2, FR-5)
  *Done when:* o projeto compila sem erro no Unity.

- [ ] **T3.5** [core] Escrever `BasicInfoViewPlayTests` (canto superior esquerdo; `Esc` não fecha; posição lembrada; `Alt+V`, botão e duplo clique; forma lembrada; textos das duas formas; dano muda a barra; HP em 20% fica vermelho; peso laranja e vermelho) e fazê-los passar. O binder é instanciado pelo próprio teste, sem depender do prefab `Entry` (Fase 6). (FR-1 a FR-6)
  *Done when:* `BasicInfoViewPlayTests` passam.

## Fase 4 (F4): Menu, tooltip, Register e os quatro botões

Pré-requisito: branch da SPEC-0027 na `main` (ver cabeçalho).

- [ ] **T4.1** [core] No `BasicInfoBinder`, implementar a seta (`model.ToggleMenu()`), o estado lembrado, `Register(button, toggle, shortcut)` e o clique dos 21 botões: sem registro, o clique não faz nada (plan §4.6). (FR-7, FR-8)
  *Done when:* o projeto compila sem erro no Unity.

- [ ] **T4.2** [core] Mostrar o tooltip de cada botão com um `HotbarTooltip` no `Overlay`: nome e, se houver, o atalho (plan §4.4). (FR-8)
  *Done when:* o projeto compila sem erro no Unity.

- [ ] **T4.3** [quick] No `Start` do binder, registrar `Status` (`StatusBinder.ToggleWindow`, `Alt+A`), `Equipment` (`EquipmentBinder.ToggleWindow`, `Alt+Q`), `Inventory` (`InventoryBinder.Toggle`, `Alt+E`) e `Skills` (`SkillWindowBinder.Toggle`, `Alt+S`) (plan §4.6). (FR-7, FR-8)
  *Done when:* o projeto compila sem erro no Unity.

- [ ] **T4.4** [core] Escrever `GameMenuPlayTests` com os casos de seta, estado lembrado, 5 colunas, os quatro botões abrindo e fechando a janela, botão sem registro, tooltip com e sem atalho, e fazê-los passar. (FR-7, FR-8)
  *Done when:* os casos listados passam.

## Fase 5 (F5): Avisos

- [ ] **T5.1** [core] Tornar `InventoryBinder.IsOpen` público; assinar `session.Inventory.Added` → `model.ItemArrived(Inventory.IsOpen)`; com o inventário aberto, `model.InventorySeen()`; `model.Reset()` ao mudar o `CharacterId` (plan §4.5). (FR-9)
  *Done when:* `IsOpen` é público e o binder chama `ItemArrived`, `InventorySeen` e `Reset` no lugar indicado.

- [ ] **T5.2** [core] Mostrar o aviso no botão com `GameMenuButtons.HasAlert`: imagem `_new` quando a skin tem a peça, senão a classe `menu-button--alert` do uss (plan §4.4). (FR-9)
  *Done when:* o projeto compila sem erro e o uss tem a classe `menu-button--alert`.

- [ ] **T5.3** [core] Acrescentar à `GameMenuPlayTests` os casos de aviso: status até os pontos acabarem, skills, item que some ao abrir o inventário, e fazê-los passar. (FR-9)
  *Done when:* os casos de aviso passam.

## Fase 6 (F6): Prefab Entry e teste de alocação

- [ ] **T6.1** [quick] Adicionar o `BasicInfoBinder` ao `Prefabs/Entry/Entry.prefab` com as referências da plan §4.5 (`WorldBootstrap`, `UiWorldBinder`, `UiRoot`, `OwnInput`, estilo, skin, árvore, `StatusBinder`, `EquipmentBinder`, `InventoryBinder`, `SkillWindowBinder`). (FR-1 a FR-9)
  *Done when:* o prefab tem o binder com as referências preenchidas, exceto a skin se a T2.3 não gerou o asset, e a janela aparece nas cenas `Login` e `Bootstrap`.

- [ ] **T6.2** [core] Escrever `BasicInfoAllocationPlayTests` (compacta, completa e menu aberto, parados, 0 B por frame) e fazê-los passar. (spec §5, FR-5)
  *Done when:* `BasicInfoAllocationPlayTests` passam.

---

## Acceptance by the owner (not tasks)

- Conferir os fundos candidatos (`basewin_bg2`, `basewin_mini`) e a associação dos botões aos ícones (`adventureragency` ou `adventureguide`) contra o cliente original, antes de dar a aparência como final.
- Comparar o visual das formas compacta e completa e do menu com a referência.
- Roteiro em build de release com Hercules local: lutar, subir de nível, a janela acompanhar, abrir skills pelo menu.
- Conferir no servidor local o EXP do nível máximo e o sinal de `LOOK_BASE` na troca de classe.
- Decidir se classes de 4ª classe sem id na tabela herdada, que aparecem com o identificador (ex.: `DRAGON_KNIGHT`), são aceitas.
