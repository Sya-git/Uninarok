# Onda 1: fronteiras entre os planos 0021, 0022, 0023, 0026 e 0028

Só decisões técnicas de divisão; nenhum requisito novo. Nomes e assinaturas são propostos: o plano dono pode ajustá-los, registrando a mudança aqui. Cada plano **declara** o que é dele e apenas **consome** o resto.

## 0. Tarefa base (primeira do TASKS-0021, antes de qualquer outra)

O mínimo que 0021 e 0023 usam em paralelo:

- Assembly `Uninarok.ClientData` (runtime, dados gerados + Addressables, no molde de `Uninarok.SkillData`).
- `ClientMessageTable : ScriptableObject { bool TryGet(int id, out string text); bool TryGetByKey(string key, out string text); static LoadAsync(); }`, gerada de `msgstringtable_ml.csv` (pt) reaproveitando o `RoMsgStringTable`. O id do servidor é o índice (base 0) da linha; toda linha física conta.
- `ClientText.Format(template, args)` (`%s`, `%d`), no mesmo assembly: quem substitui parâmetros em texto do cliente usa este.
- `Uninarok.World` e `Uninarok.World.UI` referenciam `Uninarok.ClientData` (o `Uninarok.Front` também).
- `UiRoot.WorldLayer` (abaixo da `HudLayer`: nomes, balões, placas) e `UiRoot.ModalLayer` (acima das janelas, abaixo do `Overlay`).

## 1. Teclado e mouse

| Peça | Dona | Contrato | Consomem |
|---|---|---|---|
| Teclado capturado e `Enter` | 0023 | `Uninarok.UI`, `UiRoot.Keyboard`: `IDisposable Capture()`; `bool Captured` (há captura, liberada neste frame, ou campo de texto focado); `UiEscapeStack Submit` (pilha do `Enter`). A 0022 acrescenta `bool Held` (só captura). `HotkeysAllowed` é falso com `Captured` (0023) | 0022, 0026, 0028 |
| Pilha do `Esc` fora do `UiWorldBinder` | 0028 | `public UiEscapeStack UiWorldBinder.Escape` (a 0023 registra o diálogo dentro do próprio binder) | 0022 |
| Atalhos com chat focado, `/bm` | 0022 | `UiWorldBinder.ShortcutsAllowed` (`Alt`, `Ctrl`, F, `Insert`, `Esc`; vale com o campo do chat focado) e `HotkeysAllowed` (letras e números; não vale). Todo campo de chat tem a classe `ui-chat-field`; os de 1:1 e sala têm também `ui-chat-field--aux` | migra hotbar, `Alt+S`, `Alt+E`, `Esc` |
| Clique no mundo e alvo | 0021 | Só a 0021 altera `OwnInput`, `UnitPicker` e `CellPicker`, salvo o acréscimo da 0022: `event Action<uint, Vector2> OwnInput.PlayerContextRequested` (botão direito sem arrasto em outro jogador, sobre o `HoverTarget`). `event Action<uint> OwnInput.NpcPressed` | 0022, 0028 |
| Personagem travado | 0028 | `Uninarok.World`: `[Flags] enum ActionLock : byte { None, NpcDialog, ChatRoom }`; `OwnCharacter.SetLock(ActionLock, bool)`, `bool Locked`. Checado em `OwnCharacter`, `OwnCombat` e `OwnSkillUse.CheckOwn` (andar, atacar, pegar e usar skill: 0028 FR-8), não em `OwnInput` | 0022 (sala), 0026 (via `CheckOwn`) |
| Conversa aberta | 0028 | `WorldSession.NpcDialog` (`OwnNpcDialog`): `bool IsOpen`, `NpcPrompt Prompt` | 0022 |
| Telas antes do mapa | 0023 | Leem o próprio teclado, só fora de `LoadingMap`/`InGame`. A linha de dev não abre fora do jogo nem com `Keyboard.Captured` | |

- Antes da 0022, todas usam o `HotkeysAllowed` atual.
- `Esc` (`UiEscapeStack`, menor primeiro): skill armada 0 (existe); menu de contexto 1 (0022); diálogo modal 5 (0023); conversa de NPC 8 (0028); sair do campo do chat 9 (0022); janela da frente 10 (existe); aviso de morte 20 (existe). A sala de chat sai pelo `Closed` da janela dela (0022). Com diálogo aberto o `Esc` é despachado mesmo com `HotkeysAllowed` falso.
- A janela de identificação (0026) não captura o teclado nem registra `Enter`; o `Esc` é o de "janela da frente".
- `Enter`: o `UiRoot` (0023) lê o teclado e despacha `Submit`, também com campo de texto focado. Diálogo modal 0; NPC 10; campo do chat 20; linha de dev 30 (até a 0022). Quem não está ativo devolve `false`.
- Com campo `ui-chat-field--aux` focado, a conversa de NPC não consome `Enter`, `Espaço` nem setas (0022 FR-33); a 0022 faz essa mudança no `NpcDialogBinder`.
- Ponteiro: tudo que é clicável usa a classe `ui-blocks-world` (já roteado por `UiWorldBinder`).
- `WorldInputActions.inputactions`: cada spec acrescenta suas ações no mapa `World`, sem renomear as existentes.

## 2. Cursores

Dona única: **0021**. `MouseCursorKind` ganha os novos valores; só o `OwnInput` escreve `Kind`; skill continua em `ShowAction`; `RoCameraInput.Rotating` (novo, só leitura) dá o cursor de rotação. 0022, 0023, 0026 e 0028 não mexem em cursor (o de conversa do NPC é entregue pela 0021).

## 3. Mensagens para o jogador

O chat (0022) é dono do registro. Ele **deriva** as linhas dos eventos da sessão; as outras specs não chamam o chat. Assim 0021 e 0026 não dependem dele.

| Evento em `WorldSession` | Quem cria | Consomem |
|---|---|---|
| `event Action<ItemGain> ItemAdded` (`ItemId`, `Amount`, `Identified`, `Refine`), do `0x0B41` com sucesso | 0021 | 0021 (aviso), 0022 |
| `ExpGained`, `SkillEvent` (recusa) | existem | 0022 |
| `event Action<byte> OwnCombat.PickupRefused` (recusa final do pedido próprio). `PickupAnswered` chega também antes da repetição e não serve para mensagem | 0021 | 0021 (aviso), 0022 |
| `PickupMessages.MessageId(byte result)` (`Uninarok.World`, resultado para id de mensagem) | 0021 | 0021, 0022 |
| zeny (`OwnStatus.Zeny`) | 0022 | 0022 |

O aviso do topo e o motivo da coleta recusada (0021 FR-13, FR-14) são uma vista da própria 0021, que continua depois do chat. Textos vêm da `ClientMessageTable`.

## 4. Dados de item do cliente

Dona: **0021** (importador e asset em `Uninarok.ClientData`; lê `iteminfo_new.lub` estendendo o `RoItemTable`).

```csharp
public sealed class ItemDatabase {               // static LoadAsync() por Addressables; Release()
    string Name(uint id, bool identified);
    string FullName(uint id, bool identified, int refine);   // "+7 Faca [3]"
    AssetReferenceSprite Icon(uint id, bool identified);
}
```

- `ItemIconCache` (`World.UI`, no molde do `SkillIconCache`): 0021. `new ItemIconCache(ItemDatabase)`, `int Version`, `TryGet(itemId, identified, out Sprite)`.
- Não há instância compartilhada: cada binder (0021, 0022, 0026, 0028) faz o seu `LoadAsync`, cria o seu cache se precisar de ícones e libera os dois no `OnDestroy`.
- A 0026 acrescenta ao mesmo importador e asset: `Description(id, identified)`, `Illustration(id, identified)` e `SlotCount(id)`.
- A 0022 só usa `Name`. O `ItemSpriteTable` (0008) não muda.

## 5. Inventário como estado

Dona: **0026**. `OwnInventory` em `Uninarok.World`, exposto por `WorldSession.Inventory`, mantido entre mapas: `int Version`; `bool TryGet(ushort index, out InventoryItem item)`; `int CountOf(uint itemId)`; `int Limit`; pedidos `Use`, `Equip`, `Drop`, `SetFavorite`, `Identify`. É o único que envia esses pacotes. A identificação pela lupa e pela skill (0026 FR-16) também é dele: `IdentifyList`, `IdentifyChanged`, `ChooseIdentify`, `CancelIdentify`; o `0x0147` de `MC_IDENTIFY` vira `OwnSkillUse.UseFromItem(skillId, level)` (extensão da SPEC-0015, feita pela 0026). A SPEC-0038 não trata identificação. A barra lê `CountOf`; `OwnHotkeys.SetItem` é da 0026. A 0026 remove o `DevInventory` (o `/drop` passa a ler o `OwnInventory`). 0021 e 0022 não leem inventário. Peso e peso máximo entram no `OwnStatus` (0026).

## 6. Pacotes

- Um arquivo por pacote e um doc; constante em `PacketIds` e linha em `Packets/INDEX.md` **na posição ordenada por ID** (nunca no fim). Router e tabela de tamanhos não se editam.
- Subsistema novo (`OwnInventory`, `OwnChat`, `OwnNpcDialog`, `UnitNames`) tem os próprios tratadores: `Register(Subscriptions)` e `Reset()`. O `WorldSession` ganha só as linhas de criar, registrar (em `Subscribe()`) e zerar. Não crescer o `WorldSession` com tratadores.
- Exceções: `UnitNames` é dado do mapa e zera em `EndMap`; `OwnNpcDialog` zera (`Reset`) em todo estado fora do servidor de mapa, inclusive `ConnectingToMap`, fecha (`Close`) em `EndMap` e na morte, e recebe `FlushPendingClose` ao entrar em `InGame`. A barra de progresso do `OwnNpcDialog` é respondida pelo `Tick`, que o `NpcDialogBinder` chama.

| ID compartilhado ou de fronteira | Dona | Observação |
|---|---|---|
| `0x0B41` `ITEM_PICKUP_ACK` | existe | 0021 acrescenta `Refine` e expõe `ItemAdded`; 0026 acrescenta os demais campos e assina no `OwnInventory` |
| `WireText.ReadString(ReadOnlySpan<byte>)`, `WriteString(ref PacketWriter, int wireBytes, string)` | 0028 | `wireBytes` inclui o NUL; fora do 1252 vira `?`. A 0022 só consome |
| `0x0090` `NPC_CLICK`, `0x00C4` (loja) | 0028 | a 0021 só levanta `NpcPressed`. `0x00C5` fica para a 0029: nada o envia antes |
| `0x00F2`, `0x00F7` (armazém: fechar na hora) | 0028 | a 0030 substitui o fechamento automático |
| `0x0147`, `0x0177`, `0x0178`, `0x0179` (identificação) | 0026 | a 0038 não os trata |
| `0x0368`, `0x0A30`, `0x0ADF` (nomes) | 0021 | `0x0369` não é criado: não há consumidor |
| `0x0081` `LOGIN_SERVER_NOTICE` | 0023 | mesmo struct nos servidores de char e mapa |
| `0x02F0`, `0x02F1`, `0x02F2` (barra de progresso) | 0028 | sem desenho |
| `0x00B0`, `0x0ACB` (parâmetros) | existem | peso: 0026; zeny: 0022 |
| `0x00AF` `DROP_ITEM_ACK`, `0x0B09`, `0x0B39` | existem | estado passa ao `OwnInventory` (0026) |
| `0x008E` `OWN_MESSAGE`, `0x0291` e demais mensagens | 0022 | remove o `DevMessages` |

## 7. Janelas (extensões da SPEC-0018)

| Extensão | Dona | Contrato | Consomem |
|---|---|---|---|
| Caixas de diálogo modais (na `ModalLayer`, capturam o teclado) | 0023 | `UiRoot.Dialogs` (`UiDialogs`): `Message(text, ok)`, `Confirm(text, ok, cancel)`, `Input(prompt, password, maxLength, ok, cancel)`, `IsOpen`, `BlocksInput`, `TryEscape()`, `CloseAll()` | 0022 (senha), 0026 (quantidade, via `Input` numérico: a 0026 acrescenta `Amount(max, ok, cancel)`) |
| Redimensionar em passos; minimizar para o título | 0026 | `UiResizer : PointerManipulator`; `UiWindow.Collapsed` | |
| Menu de contexto | 0022 | `UiContextMenu.Show(position, items)` | |
| Blocos sem título nem X (chat, conversa de NPC) | cada uma | `VisualElement` na `HudLayer` + `UiDragMover`; **não** são `UiWindow` | |
| Cores `^RRGGBB` em runtime | 0028 | `Uninarok.UI`, `RoColorText.ToRichText(string)` | 0022 |

Cada spec cria o **próprio** asset de skin e importador (`FrontSkin`, `InventorySkin`, `NpcSkin`, `ChatSkin`, como o `HotbarSkin`); ninguém altera `UiSkin` nem `RoUiSkinImporter`.

## 8. Sessão e cenas

- Continua uma cena só, `Bootstrap`. As telas de antes do mapa são da 0023, em assembly novo `Uninarok.Front`, dirigidas por `NetworkFlow.State`; só a 0023 altera `NetworkFlow`, `FlowState`, os managers, `SessionContext`, `MapSceneLoader` (progresso) e a música de login (conferir o `WorldSoundBinding.OnWorldLeft`).
- Auto-login de dev: 0023. Sem credenciais, para na tela de login; configurado, as telas ficam escondidas. Depois de queda, volta ao login sem relogar sozinho.
- Zerar **dados** da sessão: no bloco de `WorldSession.OnStateChanged` (`state != ConnectingToMap`), via `Reset()`.
- Zerar **vistas**: `WorldBootstrap.WorldLeft` (janelas já fecham; chat apaga histórico; avisos; diálogos modais) e `MapChanged` (nomes, balões, conversa de NPC). O histórico do chat sobrevive à troca de mapa.
- `WorldLeft` dispara em **todo** estado fora do servidor de mapa, também entre as telas de antes do mapa. Os diálogos modais só o `UiWorldBinder` fecha, e só quando estava em jogo.
- O Front mantém a raiz dele como filha da `ModalLayer`: "há modal aberto?" é `UiRoot.Dialogs.IsOpen`, nunca `ModalLayer.childCount`.
- Preferências em `PlayerPrefs` (`Uninarok.<área>.<nome>`) não são zeradas.
- `Bootstrap.unity`: cada spec edita a cena só na tarefa de ligação, com a `main` já integrada; uma spec por vez.

## 9. Arquivos que mais de um plano altera

| Arquivo | Specs |
|---|---|
| `Networking/Runtime/Packets/PacketIds.cs`, `Packets/INDEX.md` | todas |
| `Scenes/Bootstrap.unity` | todas |
| `docs/devtools-commands.md`, `docs/editor-tools.md` | conforme comando ou menu novo |
| `World/WorldSession.cs` | 0021, 0022, 0026, 0028 |
| `Networking/.../ITEM_PICKUP_ACK.cs` | 0021, 0026 |
| `Networking/Runtime/Text/WireText.cs` | 0028 (0022 só usa) |
| `World/Combat/OwnStatus.cs` | 0022, 0026 |
| `World/Skills/OwnSkillUse.cs` | 0026, 0028 |
| `World/OwnCharacter.cs` | 0021, 0022, 0028 |
| `World/View/OwnInput.cs` | 0021, 0022 |
| `World/Combat/OwnCombat.cs` | 0021, 0028 |
| `World/UI/UiWorldBinder.cs` | 0022, 0023, 0028 |
| `World/UI/SkillWindowBinder.cs`, binder do inventário | 0022 (atalhos) |
| `World/UI/Npc/NpcDialogBinder.cs` | 0028, 0022 |
| `UI/UiKeyboard.cs` | 0023, 0022 |
| `UI/UiDialogs.cs` | 0023, 0026 |
| `RoItemTable.cs`, `ItemDatabase`, importador de itens | 0021, 0026 |
| `World/UI/HotbarBinder.cs` e vistas da barra | 0022, 0026 |
| `World/View/WorldInputActions.inputactions` | 0022, 0026, 0028 |
| `World/Dev/DevCommandLine.cs` | 0022, 0023, 0026 |
| `World/Dev/WorldDebugView.cs` | 0022, 0026 |
| `UI/UiRoot.cs` | base, 0023 |
| `World/View/WorldBootstrap.cs` | 0023 (as outras ligam suas vistas por binder próprio, sem editar) |
| `RoImport.Editor.asmdef`, `World.UI.asmdef`, `World.asmdef` (referências) | 0021, 0022, 0023, 0026, 0028 |

## 10. Ordem

```mermaid
flowchart LR
    B[base] --> A[0021]
    B --> E[0023]
    A --> N[0028]
    E --> N
    A --> I[0026]
    E --> I
    N --> C[0022]
    I --> C
```

1. **0021**: dona do clique, do cursor, do item e do `ItemAdded`, que as outras usam.
2. **0023**: independente do mundo; entrega diálogos e captura de teclado.
3. **0028**: pequena; precisa do `NpcPressed`, do `Enter` e entrega a trava do personagem.
4. **0026**: precisa dos dados de item e dos diálogos (usa o envio de skill da SPEC-0015, já implementada).
5. **0022**: por último; consome nomes, eventos e trava, e revê o teclado inteiro (inclusive os campos das outras).

**Em paralelo:** nenhum par é totalmente disjunto. O melhor é **0021 ∥ 0023** (após a base): em comum só `PacketIds`, `INDEX.md`, docs, asmdefs e a cena. Depois, **0028 ∥ 0026** é viável, com conflitos pequenos em `WorldSession`, `OwnSkillUse` e no `.inputactions`. A 0022 roda sozinha.

## 11. Contradições e lacunas entre as specs

Nenhuma em aberto. As anteriores foram resolvidas nas specs:

- `Enter`, `Espaço` e setas com conversa de NPC aberta: 0028 FR-4 e 0022 FR-33.
- A conversa trava também pegar item e usar skill: 0028 FR-8.
- A aceitação da 0026 FR-1 não cita mais a linha de comando dev.
- A 0028 lista a 0021 e a 0023 em "Depends on". O cursor de conversa e o `NpcPressed` são entregues pela 0021.
- O chat sem X e imune ao `Esc` é exceção declarada na 0022 FR-1.
