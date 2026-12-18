# TASKS-0028: Conversa com NPCs

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing (emenda FR-13 aprovada pelo dono em 2026-12-18: fase 8 em execução; fases 1 a 7 seguem implementadas) |

**How to use this file**
- Pré-requisitos já entregues, não recriar: tarefa base, 0021 (`OwnInput.NpcPressed`, cursor, `ItemDatabase`) e 0023 (`UiRoot.Keyboard`, `UiDialogs`).
- Fases numeradas como as fases P1 a P6 do plano (§6). A fase 7 é a emenda de UXML (sem fase própria no plano); a fase 8 é o plano P7 (FR-13), com ids `T8.x`.
- Tarefas `(owner)` dependem de GRF ou de servidor. Não bloqueiam as fases seguintes.
- Fase 6 só roda com a `main` integrada (cena `Bootstrap`).
- Pacote, texto, modelo e trava são test-first: a tarefa de testes entra com `[Ignore("pending Tn.m")]`, e a de implementação remove o `Ignore`.
- Esta spec não muda `docs/devtools-commands.md` (sem comando nem tecla de dev).
- Verificação manual no Hercules, no rAthena (FR-13) e build de release ficam em "Acceptance by the owner", não em tarefas.

---

## Fase 1: Pacotes e texto de tamanho variável (plano P1)

- [x] **T1.1** [core] Escrever os testes de `WireText.ReadString` e `WriteString` (`WireTextTests`), com `[Ignore("pending T1.2")]`. Cobrir: leitura para no primeiro NUL; escrita com NUL e zeros no resto; corte do excesso; caractere fora do Windows-1252 vira `?`; acentos. (FR-3, FR-6)
  *Done when:* `WireTextTests` existe com esses casos, todos ignorados, e o projeto compila.

- [x] **T1.2** [core] Implementar `WireText.ReadString` e `WriteString` em `Scripts/Networking/Runtime/Text/WireText.cs`; remover o `Ignore` de `WireTextTests`. (FR-3, FR-6)
  *Done when:* `WireTextTests` passa por completo.

- [x] **T1.3** [core] Escrever os testes de pacotes NPC em `PacketDecodeTests.Npc`, um caso por pacote, com `[Ignore("pending T1.x")]` conforme a fase que o implementa: decodificação dos 12 de entrada e bytes dos 8 de saída, com acentos em `0x00B4` e `0x00B7`. Campos conforme plano §4.1. (FR-1 a FR-7, FR-11, FR-12)
  *Done when:* `PacketDecodeTests.Npc` existe com um caso para cada pacote da §4.1, todos ignorados, e o projeto compila.

- [x] **T1.4** [core] Implementar os pacotes de diálogo `NPC_DIALOG_TEXT` (0x00B4), `NPC_DIALOG_NEXT` (0x00B5), `NPC_DIALOG_CLOSE` (0x00B6), `NPC_DIALOG_MENU` (0x00B7) e `NPC_DIALOG_CLEAR` (0x08D6): constantes em `PacketIds` na posição ordenada, classes em `Packets/In/Map/`, docs em `docs/specs/0001-networking-core/Packets/In/MapServer/` e linhas em `INDEX.md`. Remover os `Ignore` desses casos. (FR-3, FR-4, FR-5)
  *Done when:* os casos desses cinco pacotes passam; docs e `INDEX.md` estão no mesmo commit.

- [x] **T1.5** [core] Implementar `NPC_INPUT_NUMBER` (0x0142), `NPC_INPUT_TEXT` (0x01D4), `NPC_SHOP_SELECT` (0x00C4) e `NPC_ILLUSTRATION` (0x01B3, `char image[64]` e `u8 position`), com constantes, docs e `INDEX.md`. Remover os `Ignore` desses casos. (FR-6, FR-7, FR-11)
  *Done when:* os casos desses quatro pacotes passam, inclusive `position` 255; docs existem.

- [x] **T1.6** [core] Implementar `STORAGE_COUNT` (0x00F2), `PROGRESS_BAR` (0x02F0) e `PROGRESS_CANCEL` (0x02F2), com constantes, docs e `INDEX.md`. Remover os `Ignore` desses casos. (FR-11, FR-12)
  *Done when:* os casos desses três pacotes passam; docs existem.

- [x] **T1.7** [core] Implementar os pacotes de saída `NPC_CLICK` (0x0090; o doc já existe, conferir se bate com a §4.1), `NPC_MENU_CHOICE` (0x00B8, `choice` de 1 a 254, 255 cancela) e `NPC_NEXT_REQUEST` (0x00B9). Remover os `Ignore`. (FR-1, FR-4, FR-5)
  *Done when:* os casos de bytes desses três passam; docs de saída e `INDEX.md` atualizados no mesmo commit.

- [x] **T1.8** [core] Implementar `NPC_NUMBER_ANSWER` (0x0143), `NPC_CLOSE_REQUEST` (0x0146) e `NPC_TEXT_ANSWER` (0x01D5: `u16 len`, `u32 npc`, string com NUL de até 70 bytes mais o NUL). Remover os `Ignore`. (FR-4, FR-6)
  *Done when:* os casos de bytes desses três passam, inclusive o de acento e o de corte em 70 bytes.

- [x] **T1.9** [quick] Implementar `STORAGE_CLOSE_REQUEST` (0x0193, 2 bytes, sem campos; plano D17) e `PROGRESS_DONE` (0x02F1, 2 bytes). Remover os `Ignore`. (FR-11, FR-12)
  *Done when:* os casos de bytes desses dois passam; docs e `INDEX.md` atualizados.

## Fase 2: Texto (plano P2)

- [x] **T2.1** [core] Escrever os testes `RoColorTextTests` (cores, `^` incompleto fica literal, `<` escapado com `<noparse>`) e `NpcTextMarkupTests` (cada tag, `<ITEML>` em base62 com nome por `Func`, tag malformada fica como texto), com `Ignore` pendente de T2.2 e T2.3. (FR-3)
  *Done when:* os dois arquivos existem com esses casos, ignorados, e o projeto compila.

- [x] **T2.2** [core] Implementar `RoColorText.ToRichText` em `Scripts/UI/RoColorText.cs` (`Uninarok.UI`), com `^000000` como preto literal; remover o `Ignore` de `RoColorTextTests`. (FR-3)
  *Done when:* `RoColorTextTests` passa por completo.

- [x] **T2.3** [core] Implementar `NpcTextMarkup.StripLinks` em `Scripts/World/Npc/NpcTextMarkup.cs` (`Uninarok.World`): `<ITEML>` usa o `Func` de nome; a ordem é `StripLinks` antes de `ToRichText`. Remover o `Ignore` de `NpcTextMarkupTests`. (FR-3)
  *Done when:* `NpcTextMarkupTests` passa por completo.

## Fase 3: Trava e modelo da conversa (plano P3)

- [x] **T3.1** [core] Escrever `ActionLockTests`: andar, atacar, pegar e usar skill recusados sem envio; `STOP_ATTACK` ao travar; destravar volta a permitir. Casos com `[Ignore("pending T3.2")]`, `T3.3` ou `T3.4`, conforme o ponto. (FR-8)
  *Done when:* o arquivo existe com esses casos, ignorados, e o projeto compila.

- [x] **T3.2** [core] Criar `ActionLock` (`[Flags] byte`, `None`, `NpcDialog`, `ChatRoom`) em `Scripts/World/Npc/ActionLock.cs`; em `OwnCharacter`, `Locked` e `SetLock(ActionLock, bool)`; `CheckWalk` devolve `WalkRequestResult.Locked` (novo, no fim). Conferir os `switch` existentes. Remover os `Ignore` de andar. (FR-8)
  *Done when:* os casos de andar passam; `WalkRequestResult` tem `Locked` no fim.

- [x] **T3.3** [core] `OwnCombat.Attack` devolve `AttackResult.Locked` (novo, no fim) e `OwnCombat.PickUp` devolve `false` com a trava. Conferir os `switch` existentes. Remover os `Ignore` de atacar e pegar. (FR-8)
  *Done when:* os casos de atacar e pegar passam.

- [x] **T3.4** [core] `OwnSkillUse.CheckOwn` devolve `SkillUseResult.Locked` (novo, no fim), cobrindo `Choose`, `UseOnUnit`, `UseOnCell` e `UseFromItem`. Na transição de livre para travado: envia `STOP_ATTACK` se há ataque pedido, `Combat.Cancel()` e `SkillUse.Cancel()` (plano §4.3). Remover os `Ignore` restantes. (FR-8)
  *Done when:* `ActionLockTests` passa por completo.

- [x] **T3.5** [core] Escrever `OwnNpcDialogTests` (plano §6): acumular e avançar; fechar; menu com opções vazias; cancelar fecha; número e texto; `0x00B6` sem caixa, imediato e adiado; `0x00C4`; `0x00F2` envia `0x0193`; barra de progresso; troca de mapa e morte; `Talk` com conversa aberta. Cada caso com `Ignore` pendente de T3.6 a T3.9. (FR-1 a FR-9, FR-11, FR-12)
  *Done when:* o arquivo existe com esses casos, ignorados, e o projeto compila.

- [x] **T3.6** [critical] Implementar `OwnNpcDialog` (`Scripts/World/Npc/OwnNpcDialog.cs`) com `NpcPrompt`, estado, `Changed`, `Register`, `Talk`, `Next`, `PressClose`, `Choose`, `CancelMenu`, `Close` e os tratadores `0x00B4`, `0x00B5`, `0x08D6`, `0x00B6` e `0x00B7`, conforme plano §4.2 e os fatos H3 a H6. Pontos de atenção: `Talk` não envia se `IsOpen`, `!CanAct` ou `Locked`; `0x00B6` sem caixa responde `0x0146` ou fica para `FlushPendingClose` fora de `InGame`; `Choose` envia índice mais 1; cada ação exige o `Prompt` e só volta a `None` depois do envio; `Send` falso mantém o pedido; a primeira abertura liga `ActionLock.NpcDialog` e `Close` desliga. Remover os `Ignore` correspondentes. (FR-1 a FR-5, FR-8)
  *Done when:* os casos de texto, menu, avanço, fechamento, `Talk` e `0x00B6` imediato e adiado de `OwnNpcDialogTests` passam.

- [x] **T3.7** [core] Em `OwnNpcDialog`: `0x0142` e `0x01D4` (`AnswerNumber` e `AnswerText`; vazio não envia), `0x01B3` (255 ou nome vazio apaga a ilustração), `0x00C4` (`Close()` sem envio) e `0x00F2` (envia `0x0193` na hora, ignora as listas `invType` 2 e o `0x00F8`). Remover os `Ignore`. (FR-6, FR-7, FR-11)
  *Done when:* os casos de número, texto, ilustração, loja e armazém de `OwnNpcDialogTests` passam.

- [x] **T3.8** [core] Em `OwnNpcDialog`: barra de progresso. `0x02F0` guarda a duração; o primeiro `Tick` fixa o prazo (`now + seconds`); vencido o prazo, envia `0x02F1` uma vez, só em `InGame` e com o personagem vivo; `0x02F2` descarta; `Close` não apaga a pendência e `Reset()` apaga. Remover os `Ignore`. (FR-12)
  *Done when:* os casos de barra de `OwnNpcDialogTests` passam: não responde antes do prazo, responde uma vez, `0x02F2` cancela, troca de mapa mantém, `Reset` descarta.

- [x] **T3.9** [core] Ligações no `WorldSession`, só linhas curtas: criar `NpcDialog` no construtor; `Register` em `Subscribe()`; `FlushPendingClose()` quando `OnStateChanged` recebe `InGame`; `Reset()` em todo estado fora do servidor de mapa, inclusive `ConnectingToMap`; `Close()` em `EndMap()` e em `OnVanish` quando o próprio personagem morre. Remover os `Ignore` restantes de troca de mapa e morte. (FR-9)
  *Done when:* `OwnNpcDialogTests` passa por completo, e o `WorldSession` ganhou só essas linhas, sem tratadores.

## Fase 4: Importadores e ilustrações (plano P4)

- [x] **T4.1** [core] Criar `NpcSkin : ScriptableObject` (`Uninarok.World.UI`) e `RoNpcSkinImporter` (`Editor/RoImport/Editor/Ui/`) no molde do `RoHotbarSkinImporter`, com menu `Uninarok/RO Import/NPC dialog skin`. O skin tem só botões: `btn_next`, `btn_close`, `btn_ok` e `btn_cancel` de `texture/유저인터페이스/`, cada um com `_a` (hover) e `_b` (pressionado), 12 peças `.bmp` (plano §4.7). Não há peça de fundo (D15). Peça ausente vira nula, com um aviso. Atualizar `docs/editor-tools.md` no mesmo commit. (FR-4, FR-5)
  *Done when:* o menu aparece, o projeto compila, a tabela do importador tem as 12 peças e `docs/editor-tools.md` lista o menu.

- [x] **T4.2** [quick] (owner) Gerar `Data/UI/NpcSkin.asset` pelo menu, a partir do GRF. (FR-4)
  *Done when:* o asset existe; cada peça ausente gera um aviso, e nenhum erro aparece no console.

- [x] **T4.3** [core] Criar `RoNpcIllustrationImporter` (menu `Uninarok/RO Import/NPC illustrations`): converte os `.bmp` e `.png` de `texture/유저인터페이스/illust/` (ignora o resto, como `thumbs.db`) pelo `Context.Texture` (chave de cor) e registra no grupo Addressables `NpcIllustrations` com endereço `npc-illust/<nome em minúsculas, sem extensão>`; nome nas duas extensões gera só a entrada do `.bmp` (plano §4.7, D16). Atualizar `docs/editor-tools.md`. (FR-7)
  *Done when:* o menu aparece, o projeto compila e `docs/editor-tools.md` lista o menu.

- [x] **T4.4** [quick] (owner) Rodar o importador de ilustrações. (FR-7)
  *Done when:* o grupo `NpcIllustrations` tem entradas com endereço `npc-illust/...`, sem erro no console.

- [x] **T4.5** [core] Criar `NpcIllustrationCache` (`Uninarok.World.UI`): carrega sob demanda pelo endereço (tira `.bmp` ou `.png` do nome recebido e passa a minúsculas), mantém um único handle, libera na troca de ilustração, em `Release()` (chamado em `WorldLeft` e no `OnDestroy` pelo binder). Resposta atrasada de nome que já não vale é liberada. Falha: um `LogWarning` por nome, sem imagem. (FR-7)
  *Done when:* o projeto compila; o comportamento de troca e liberação é coberto em `NpcDialogViewTests` (T5.9).

- [x] **T4.6** [core] (owner) Criar `RoNpcImporterTests` (`RoImport`): peças do skin e uma ilustração (`kafra_01`), lidas do GRF. (FR-4, FR-7)
  *Done when:* `RoNpcImporterTests` passa com o GRF disponível.

## Fase 5: Vistas, binder e teclado (plano P5)

- [x] **T5.1** [quick] Expor `public UiEscapeStack Escape => _escape;` em `Scripts/World/UI/UiWorldBinder.cs`. (FR-4)
  *Done when:* a propriedade existe, o projeto compila e o comportamento do `Esc` atual não muda.

- [x] **T5.2** [quick] Acrescentar ao mapa `World` de `Scripts/World/View/WorldInputActions.inputactions` as ações `DialogSpace` (Espaço), `DialogUp` (seta para cima) e `DialogDown` (seta para baixo), sem renomear as existentes. (FR-4, FR-5)
  *Done when:* as três ações estão no mapa `World` com esses bindings, e as ações existentes continuam.

- [x] **T5.3** [core] Criar `NpcTextBoxView` e `NpcDialog.uss` (fundo claro e borda das três caixas em USS, sem imagem, D15): bloco na `HudLayer` com `UiDragMover` (sem título nem X), classe `ui-blocks-world`, posição por `UiRoot.Positions` com id `NpcDialog.Text`. Dentro, `ScrollView` com `Label` em rich text, que rola ao fim quando chega fala; botão Avançar ou Fechar conforme `Prompt`. Botões e rolagens com `focusable = false`; rótulos com `PickingMode.Ignore`. (FR-3, FR-4, FR-10)
  *Done when:* o projeto compila; rolagem e botão conforme `Prompt` são cobertos por `NpcDialogViewTests` (T5.9).

- [x] **T5.4** [core] Criar `NpcMenuView` (id `NpcDialog.Menu`): linhas em `ScrollView`, a primeira selecionada; clique seleciona; duplo clique ou OK escolhe; Cancelar; a seleção fica visível ao mover com as setas. (FR-5, FR-10)
  *Done when:* o projeto compila; duplo clique e setas são cobertos por `NpcDialogViewTests`.

- [x] **T5.5** [core] Criar `NpcInputView` (id `NpcDialog.Input`): `TextField` focado ao abrir, mais OK; número só com dígitos, até 10, limitado a `int.MaxValue`, vazio não envia; texto com `maxLength` 70. Segura `UiRoot.Keyboard.Capture()` enquanto aberta e solta no fim da conversa. (FR-6, FR-10)
  *Done when:* o projeto compila; dígitos e captura são cobertos por `NpcDialogViewTests`.

- [x] **T5.6** [core] Criar `NpcIllustrationView`: elemento no fundo da `HudLayer` (`SendToBack`), `PickingMode.Ignore`, sem arrasto. Posições: 0 inferior esquerdo, 1 inferior centro, 2 inferior direito, 3 e 4 centro; 255 esconde. (FR-7)
  *Done when:* o projeto compila; as cinco posições são mapeadas e 255 esconde a imagem.

- [x] **T5.7** [core] Criar `NpcDialogBinder` (`Scripts/World/UI/Npc/`) com os campos da plano §4.6. `Input.NpcPressed` chama `NpcDialog.Talk`; assina `Changed` e atualiza as vistas, com o texto formatado por `NpcTextMarkup` e `RoColorText` só quando muda; `Update` chama `Tick(Time.realtimeSinceStartupAsDouble)`; carrega o `ItemDatabase` e o libera no `OnDestroy`; libera a ilustração em `WorldLeft`. Não edita `WorldBootstrap`. (FR-1, FR-2, FR-3, FR-12)
  *Done when:* o projeto compila; clique em NPC abre a caixa, coberto por `NpcDialogViewTests`.

- [x] **T5.8** [core] Teclado do `NpcDialogBinder`: `Enter` por `UiRoot.Keyboard.Submit` com prioridade 10 (Avançar, Fechar, OK do menu ou da entrada; consome enquanto a conversa está aberta); `DialogSpace` só faz Avançar ou Fechar; `DialogUp` e `DialogDown` movem a seleção sem dar a volta; `Esc` pela `UiWorldBinder.Escape` com prioridade 8 (Fechar se há o botão, senão Cancelar o menu, senão não consome). "Aceita teclas" = `IsOpen`, `!Root.Dialogs.BlocksInput` e `Input.InputEnabled`. Registro na pilha uma vez. (FR-4, FR-5, FR-6)
  *Done when:* o projeto compila; os casos de teclas de `NpcDialogViewTests` passam.

- [x] **T5.9** [core] Criar `NpcDialogViewTests` (PlayMode): `Enter`, `Espaço`, `Esc` e setas; duplo clique; só dígitos; captura do teclado solta ao fim; posição lembrada em `PlayerPrefs`; rich text com `<noparse>`; cache de ilustração libera o handle na troca. (FR-3 a FR-6, FR-10)
  *Done when:* `NpcDialogViewTests` passa por completo.

## Fase 6: Ligação e verificação (plano P6)

- [x] **T6.1** [quick] Ligar `NpcDialogBinder` em `Scenes/Bootstrap.unity` com `World`, `Input`, `Root`, `Ui`, `Skin` e `Styles` preenchidos. Pré-requisito: `main` integrada. (FR-1, FR-2)
  *Done when:* nenhum campo do binder está vazio no inspector, e `Logs/Editor.log` não tem erro de referência ausente ao abrir a cena.

- [x] **T6.2** [quick] Rodar só os testes da 0028 (`PacketDecodeTests.Npc`, `WireTextTests`, `RoColorTextTests`, `NpcTextMarkupTests`, `OwnNpcDialogTests`, `ActionLockTests`, `NpcDialogViewTests`) e conferir `Logs/Editor.log`. (FR-1 a FR-12)
  *Done when:* todos passam, e não há warning novo em `Logs/Editor.log`.

## Fase 7: Migração para UXML

- [x] **T7.1** [core] Migrar a caixa de texto e a ilustração para UXML (emenda de FR-3 e FR-7, plano §4.5): `UI/Npc/NpcTextBox.uxml` e `NpcIllustration.uxml`, `NpcDialog.uss` movido para a mesma pasta, `NpcButton` como `[UxmlElement]`, `TextBoxTree` e `IllustrationTree` no `NpcDialogBinder`; sem mudança de visual nem de comportamento. O menu e a entrada ficam para as tarefas seguintes. (FR-3, FR-7)
  *Done when:* `NpcDialogViewTests` passa e os `.uxml` abrem no UI Builder.

- [x] **T7.2** [core] Migrar o menu para UXML (emenda de FR-5, plano §4.5): `UI/Npc/NpcMenu.uxml` (moldura, lista e botões) e `NpcMenuRow.uxml` (template de cada opção, clonado pelo `NpcMenuView`), `MenuTree` e `MenuRowTree` no `NpcDialogBinder`; sem mudança de visual nem de comportamento. (FR-5)
  *Done when:* `NpcDialogViewTests` passa e os `.uxml` abrem no UI Builder.

- [x] **T7.3** [core] Migrar a entrada para UXML (emenda de FR-6, plano §4.5): `UI/Npc/NpcInput.uxml` (moldura, campo e botão), `InputTree` no `NpcDialogBinder`; sai o construtor transitório do `NpcButton`; sem mudança de visual nem de comportamento. (FR-6)
  *Done when:* `NpcDialogViewTests` passa e o `.uxml` abre no UI Builder.

- [x] **T7.4** [core] Corrigir a rolagem da caixa de texto (emenda de FR-3, plano §4.5): texto que cabe na área começa no topo (o `ScrollToEnd` usava `highValue` negativo e empurrava o texto para o rodapé); o texto longo continua rolando até o fim. (FR-3)
  *Done when:* `NpcDialogViewTests` passa, com texto curto no topo e texto longo no fim.

## Fase 8: NPC camuflado (FR-13, plano P7)

- [x] **T8.1** [quick] Escrever os casos de `UNIT_STATE_CHANGE` em `PacketDecodeTests.World`, com `[Ignore("pending T8.2")]`: `UnitId`, `EffectState` (bit `0x4` ligado e desligado), `BodyState`, `HealthState` e `Karma` no payload de 13 bytes (`Size` 15 com o id de 2 bytes, como `UNIT_MOVE`: `Size` 16 e payload de teste de 14) conforme plano §4.8; payload curto (12 bytes) gera `PacketFormatException`. Como na T1.3, um stub sem atributo nem lógica de `UNIT_STATE_CHANGE` (assinatura do plano §4.8) entra junto para o projeto compilar; a T8.2 o completa. (FR-13)
  *Done when:* os casos existem, todos ignorados, e o projeto compila.

- [x] **T8.2** [core] Implementar o pacote `UNIT_STATE_CHANGE` (0x0229, 15 bytes) em `Scripts/Networking/Runtime/Packets/In/Map/UNIT_STATE_CHANGE.cs`, com `UNIT_STATE_CHANGE = 0x0229` em `PacketIds` na posição ordenada. No mesmo commit: `docs/specs/0001-networking-core/Packets/In/MapServer/UNIT_STATE_CHANGE.md` (doc novo), `CATALOG.md` e `INDEX.md`. Remover o `Ignore`. (FR-13)
  *Done when:* o caso do pacote passa; o doc novo e as linhas de `CATALOG.md` e `INDEX.md` existem no mesmo commit.

- [x] **T8.3** [core] Escrever `WorldModelOptionsTests` (EditMode) e o caso de `TargetRulesTests` para NPC camuflado: entrada com bit `0x4` é `Cloaked` em NPC e não em jogador; `SetOptions` muda e sobe `Version`, valor repetido não sobe, id desconhecido não falha; `WorldSession` aplica na entrada (`OnNew`, `OnStand`, `OnMoveEntry`) e no `0x0229`, com bit ligado e desligado; NPC camuflado dá `TargetKind.None`. Cada caso com `[Ignore("pending T8.4")]`, `T8.5` ou `T8.7`, conforme o ponto. (FR-13)
  *Done when:* os arquivos existem com esses casos, ignorados, e o projeto compila.

- [x] **T8.4** [core] Em `Scripts/World/Entity.cs`: campo `Options` (`int`, 0 = nenhuma), `OptionCloak = 0x4` e `Cloaked` (só `EntityKind.Npc`). Em `WorldModel`: `SetOptions(uint id, int options)`; id desconhecido grava `NetLog.Trace` e nada mais; valor igual não muda nada; senão grava e sobe `Version`; sem alocação. Remover os `Ignore` do modelo em `WorldModelOptionsTests`. (FR-13)
  *Done when:* os casos de `Cloaked` e `SetOptions` de `WorldModelOptionsTests` passam.

- [x] **T8.5** [core] Em `Scripts/World/WorldSession.cs`: `SetOptions(p.UnitId, p.EffectState)` logo depois de `Upsert`/`UpsertWalking` em `OnStand`, `OnNew` e `OnMoveEntry`, sem mudar a assinatura do `Upsert`; `OnStateChange(in UNIT_STATE_CHANGE p)` chama `Model?.SetOptions(...)` e é registrado em `Subscribe()`. Remover os `Ignore` de `WorldSession` em `WorldModelOptionsTests`. (FR-13)
  *Done when:* `WorldModelOptionsTests` passa por completo.

- [x] **T8.6** [core] Em `Scripts/World/View/EntityLookMapping.cs`: `IsHidden(in Entity e) => e.Cloaked || IsInvisible(e.Look)`. Em `WorldPresenter`: `bool[] _hidden` (redimensionado em `Resize`, zerado em `Release`); `Show` desenha só se não `IsHidden`; `Update`, dentro do `if (_versions[slot] != e.Version)`, chama `view.Clear()` quando `IsHidden` e `SetLook` quando volta a ser visível ou muda o look; sem alocação por quadro. Criar `WorldPresenterPlayTests` (PlayMode) com: NPC camuflado sem sprite nem sombra; some ao ligar o bit e reaparece ao desligar. (FR-13)
  *Done when:* os casos do presenter em `WorldPresenterPlayTests` passam.

- [x] **T8.7** [core] Trocar `!e.IsItem && IsInvisible(e.Look)` por `!e.IsItem && IsHidden(e)` em `Scripts/World/View/Combat/UnitPicker.cs`, em `OwnInput.TargetKindOf` e em `Scripts/World/UI/TargetNamesView.cs`; `TargetRules` não muda. Acrescentar a `WorldPresenterPlayTests` o caso "picker não acha o NPC camuflado" e remover o `Ignore` do caso de `TargetRulesTests`. (FR-13)
  *Done when:* o caso do picker passa e `TargetRulesTests` passa por completo.

- [x] **T8.8** [quick] Rodar só os testes da FR-13 (casos de `UNIT_STATE_CHANGE` em `PacketDecodeTests.World`, `WorldModelOptionsTests`, `TargetRulesTests` e `WorldPresenterPlayTests`) e conferir `Logs/Editor.log`. (FR-13)
  *Done when:* todos passam, e não há warning novo em `Logs/Editor.log`.

---

## Acceptance by the owner (not tasks)

- Num Hercules local, em build de release: falar com a Kafra, navegar pelos menus, ser teleportado e concluir um diálogo com entrada de número.
- Num NPC de área e num vendedor: o personagem não fica preso (FR-8, FR-11).
- Num script com `progressbar`: a conversa continua depois do tempo (FR-12).
- Comparar o visual com o cliente original (critério §5).
- Conferir no jogo se o armazém da guild usa o mesmo `0x00F2`/`0x0193` (risco do plano §9).
- No rAthena local, em `iz_int` (56,32): o Wounded Swordsman aparece uma vez só (sprite deitado `4_TOWER_01`); depois do clique o segundo NPC aparece e o primeiro some (FR-13). Guardar capturas antes e depois do clique, lado a lado, como evidência.
