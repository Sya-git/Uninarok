# TASKS-0022: Chat e comunicação entre jogadores

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Como usar este arquivo**
- Pré-requisito: 0021, 0023, 0028 e 0026 implementadas (ONDA-1 §10). Esta spec é a última da onda 1; não recria o que elas entregam (base da ONDA-1 §0, `ItemDatabase`, `UiDialogs`, `WireText`, `OwnInventory`, `NpcDialogBinder`, `OwnCharacter.SetLock`).
- Ordem de fases = plan §7 (P01 a P07). Cada tarefa compila sozinha; a janela (T3.3) vem antes da remoção da linha de dev (T3.7), como o plan pede.
- A cena `Bootstrap` é editada em T3.3 e na Fase 8 (referências de UXML e USS no `ChatBinder`). A troca de `characterSlot` do `DevAutoLogin` é do responsável e fica fora de todo commit, assim como `CLAUDE.md` e `AddressableAssetSettings.asset`.
- A Fase 8 vem antes de T5.2, T5.5 e T5.6; a lista de emotes (T5.6) já nasce em UXML. Toda tarefa visual envia ao responsável a comparação com a captura do cliente original.
- Documentos de pacote, `INDEX.md`, `docs/devtools-commands.md` e `docs/editor-tools.md` entram no commit da tarefa que muda o código; não há tarefa de documentação separada.
- Tarefas `[critical]`: T1.6 (pacotes de sala, leitura de tamanho variável) e T6.2 (estado de `OwnChatRooms`, dono e trava).
- Owner-dependent checks estão na seção final, não nas fases.

---

## Fase 0: Base (ONDA-1 §0)

- [x] **T0.1** [core] Garantir que `ClientMessageTable` conta toda linha de `msgstringtable_ml.csv` (linha vazia no meio não some o id seguinte) e que `ClientText.Format` existe; se a 0021 já contar, só o teste prova. Contrato em plan §1 (ids base 0). (FR-13)
  *Done when:* `ClientMessageTableTests` passa com linha vazia no meio e com o id `0x627` (1575) resolvido para a linha de índice 1575 do arquivo; `ClientText.Format` tem teste de `%s` e `%d`.

## Fase 1: Pacotes (P01)

- [x] **T1.1** [core] Escrever os testes de pacotes de chat, já com `[Ignore("pending T1.2..T1.7")]`, cobrindo `PacketSizeTests`, `PacketDecodeTests.Chat` e `OutgoingTests` (acentos, corte e NUL). Os testes compilam contra os nomes reais das fases 0 e de 0021/0023/0028/0026 (plan §1 e §4.1). (FR-3, FR-8, FR-10, FR-12, FR-13, FR-14, FR-18, FR-20, FR-23 a FR-27)
  *Done when:* a solução compila com os testes ignorados e `PacketSizeTests` roda sem falha nos pacotes existentes.

- [x] **T1.2** [core] Passar `OWN_MESSAGE` (`0x008E`) a Windows-1252 e `GLOBAL_CHAT` (`0x00F3`) a `WireText.WriteString`. Remove o `Ignore` dos casos de texto. Plan §4.1. (FR-3, FR-8)
  *Done when:* `OutgoingTests` com `GLOBAL_CHAT` de "ação" escreve `0xE7` no lugar do `ç`; `PacketDecodeTests.Chat` decodifica `0x008E` com acento.

- [x] **T1.3** [core] Implementar os recebidos de fala e aviso: `0x008D` `UNIT_MESSAGE`, `0x009A` `BROADCAST` (retira o prefixo `blue`, `ssss` ou `micc` como cor), `0x01C3` `BROADCAST_COLOR`, `0x02C1` `COLOR_MESSAGE` e `0x0ADB` `SERVICE_MESSAGE`; cores `0x02C1`, `0x09CD`, `0x0A6F` e `0x0ADB` lidas em BGR (H6). Doc por pacote e linha no `INDEX.md`. Plan §4.1 e §1 (H6). (FR-8, FR-9, FR-13, FR-14)
  *Done when:* `PacketDecodeTests.Chat` dos cinco pacotes passa, incluindo o prefixo de `0x009A` retirado e a cor BGR convertida.

- [x] **T1.4** [core] Implementar `0x00C0` `EMOTION`, `0x00C2` `USER_COUNT` e os enviados `0x00BF` `EMOTION_REQUEST` e `0x00C1` `USER_COUNT_REQUEST`. Plan §4.1. (FR-18, FR-20)
  *Done when:* `PacketSizeTests` e `OutgoingTests` dos quatro passam (tamanhos 7, 6, 3, 2).

- [x] **T1.5** [core] Implementar sussurro e ignorados: recebidos `0x09DE` `WHISPER` (charId, nome 24, admin, texto), `0x09DF` `WHISPER_ACK`, `0x00D1`, `0x00D2`, `0x00D4` `WHISPER_IGNORE_LIST`; enviados `0x0096` `WHISPER_SEND`, `0x00CF`, `0x00D0`, `0x00D3`. Plan §4.1. (FR-10, FR-12)
  *Done when:* `PacketDecodeTests.Chat` e `OutgoingTests` dos oito pacotes passam (`WHISPER_SEND` com nome de 24 bytes e texto em 1252).

- [x] **T1.6** [critical] Implementar os pacotes de sala: recebidos `0x00D6`, `0x00DA`, `0x00D7` `ROOM_ENTRY` (var), `0x00D8`, `0x00DF` `ROOM_CHANGE` (var), `0x00DB` `ROOM_JOINED` (var, lista de membros), `0x00DC`, `0x00DD`, `0x00E1`; enviados `0x00D5` `ROOM_CREATE`, `0x00DE` `ROOM_CHANGE_REQUEST`, `0x00D9` `ROOM_JOIN`, `0x00E0` `ROOM_OWNER_REQUEST`, `0x00E2` `ROOM_KICK`, `0x00E3` `ROOM_LEAVE`. Campos de senha de 8 bytes e título de 36 caracteres no fio; contagens dos blocos de membros validadas contra o tamanho. Plan §4.1 e §4.3. (FR-23 a FR-27)
  *Done when:* `PacketSizeTests` e `PacketDecodeTests.Chat` (salas) passam, incluindo um `0x00DB` com dois membros e um com tamanho inconsistente rejeitado sem exceção.

- [x] **T1.7** [core] Implementar as mensagens de tabela: `0x0291` `TABLE_MESSAGE` (id base 0) e variantes `0x07E2` `_VALUE`, `0x07E6` `_SKILL`, `0x02C2` `_TEXT`, `0x0A6F` `_TEXT_COLOR` e `0x09CD` `_COLOR`. Id fora da tabela vira `[msg N]` com `Log`, não `LogError`. Plan §1 e §4.1. (FR-13)
  *Done when:* `PacketDecodeTests.Chat` das variantes passa; `0x0291` com id 0x34 resolve o texto de excesso de peso; id 99999 gera `[msg 99999]`.

## Fase 2: Núcleo do chat (P02)

- [x] **T2.1** [core] Escrever os testes de núcleo, com `[Ignore("pending T2.2..T2.10")]`: `ChatLogTests`, `ChatCommandsTests`, `OwnChatTests` e `OwnChatGainTests`. Plan §6. (FR-4, FR-6 a FR-10, FR-12 a FR-19, FR-29)
  *Done when:* a solução compila com os testes ignorados.

- [x] **T2.2** [core] Implementar `ChatCategory`, `ChatKind`, `ChatLine`, `ChatTab` e `ChatLog` (400 linhas por aba com anel, até 6 abas, a última não sai, `None` entra em todas, `Added(aba, linha, descartou)`, `ClearLines`). Plan §4.2. (FR-4, FR-6, FR-7)
  *Done when:* `ChatLogTests` passa (400 por aba, filtros, 6 abas, última não sai, linha `None`).

- [x] **T2.3** [core] Implementar `ChatCommands` (`Add` com aliases, `TryRun`, `All`) e a interface `IChatCommandSource` sem implementação. Plan §4.4. (FR-18)
  *Done when:* `ChatCommandsTests` de registro, apelido e comando desconhecido passa.

- [x] **T2.4** [core] Implementar `OwnChat` com `Submit` (vazio não faz nada; `@` e `#` por `Own.Command`; `/` a `ChatCommands`; resto como fala `nome : texto`; 13 ou mais espaços reduzidos a 12, H1) e a fala recebida (`0x008D` vira `Talk` e `Spoke`; `0x008E` com o próprio nome vira `OwnTalk`; o resto `Notice`; `0x02C1` com id dá balão). `Register`, `Reset` e a linha em `WorldSession` (só criar, registrar e zerar). Plan §4.2 e §6 da ONDA-1. (FR-8, FR-9, FR-13, FR-16)
  *Done when:* `OwnChatTests` de roteamento, fala própria x aviso e tabela passa; `WorldSession` ganhou só as três linhas.

- [x] **T2.5** [core] Implementar sussurro em `OwnChat`: fila de destinos enviados (descarte após 5 s), tratamento do `WHISPER_ACK` (0 mostra `( Para Nome ) : texto`; 1, 2, 3 mostram offline, ignora você e bloqueia todos), `RecentTargets` com 10, `Whispered`; destinos `#canal` e `NPC:` não entram. Plan §4.2. (FR-10)
  *Done when:* `OwnChatTests` de sussurro e ack passa, incluindo fila vencida e id ausente.

- [x] **T2.6** [core] Implementar `/ex nome`, `/in nome`, `/exall`, `/inall` e `/ex` sozinho (pede `0x00D3` e lista a resposta), com a resposta do servidor no chat; nada é guardado no computador. Doc de `/ex` e `/in` em `docs/devtools-commands.md` (seção 1.2). Plan §4.4. (FR-12)
  *Done when:* `ChatCommandsTests` de `/ex`, `/in`, `/exall`, `/inall` envia `0x00CF`, `0x00D0` ou `0x00D3` conforme o caso; `/ex` lista a resposta do `0x00D4`.

- [x] **T2.7** [core] Implementar comandos de informação `/where` (mapa do `SessionContext` e célula própria, sem pacote), `/who` e `/w` (`0x00C1`; resposta `0x00C2` vira linha), `/help` e `/h` (lista de `ChatCommands.All`). Plan §4.4. (FR-18)
  *Done when:* `ChatCommandsTests` de `/where` e `/help` passa; `/who` envia `0x00C1` e `/xyz` gera aviso sem envio.

- [x] **T2.8** [core] Implementar os comandos de ação `/sit`, `/doridori`, `/bangbang` e `/bingbing`, e `OwnCharacter.Bingbing()` (corpo um passo anti-horário, cabeça reta). `/sit` segue SPEC-0010. Não existe `/stand`. Plan §4.4. (FR-17)
  *Done when:* `ChatCommandsTests` das quatro ações passa e `OwnCharacter.Bingbing` tem teste de sentido contrário ao `/bangbang`.

- [x] **T2.9** [core] Implementar `OwnStatus.Zeny` (`CharInfo.Zeny`, `0x00B0` e `0x0ACB`, variável 20) e `ZenyChanged(antes, depois)`. Só o ganho por pacote gera evento; a carga inicial não. Arquivo compartilhado com a 0026 (peso); não remover o peso dela. Plan §4.2 e ONDA-1 §9. (FR-15)
  *Done when:* teste de `OwnStatus` mostra `ZenyChanged` só no aumento por pacote e nenhum evento na carga inicial.

- [x] **T2.10** [core] Gerar linhas de ganho e falha em `OwnChat`: `ItemAdded` (nome e quantidade, categoria `Item`), `ZenyChanged` (aumento, `Item`), `ExpGained` positivo (`Exp`), `PickupRefused` (mesmo texto do aviso, `Item`), `SkillEvent` `Refused` (texto de `SkillDatabase`; skill 1 com mensagem `159 + BType`, `SkillFail`). `SkillEvent` ganha `BType`, e `SkillTimeline.OnRefused` não cancela o cast nem põe rótulo para a skill 1. Plan §4.2. (FR-15)
  *Done when:* `OwnChatGainTests` de item, zeny, EXP, coleta recusada e skill 1 passa; pegar 3 itens iguais gera uma linha com o nome e `3`.

## Fase 3: Janela mínima, teclado e fim da linha de dev (P03)

- [x] **T3.1** [core] Escrever os testes de teclado e preferências com `[Ignore("pending T3.2..T3.6")]`: `ChatKeyboardPlayTests` (dois modos; `q`, `1`, `F1`, `Alt+1`, `Alt+S`, AltGr, `Esc`, `Enter`, NPC aberto, janela escondida) e `ChatPrefsTests` (modos, altura). Plan §6. (FR-2, FR-3, FR-31 a FR-34)
  *Done when:* a solução compila com os testes ignorados.

- [x] **T3.2** [core] Implementar `UiKeyboard.Held` (há `Capture()` ativo; `Captured` segue com campo focado); `UiWorldBinder.ShortcutsAllowed`, `HotkeysAllowed` e `LettersReserved` (D4); migrar `Alt+S`, `Alt+E`/`Ctrl+E` e `F12` a `ShortcutsAllowed`; regra do AltGr (`Alt` com `Ctrl` é ignorado). Plan §4.5 e ONDA-1 §1. (FR-2, FR-33)
  *Done when:* `ChatKeyboardPlayTests` de `Alt+S` e AltGr passa e `UiWorldBinderPlayTests` continua verde.

- [x] **T3.3** [core] Implementar a janela mínima `ChatWindowView` (`VisualElement` na `HudLayer`, `UiDragMover`, classe `ui-blocks-world`, sem X, `Esc` não a fecha), o `TextField` de mensagem (100 caracteres, quebras de linha coladas viram espaço), o `Enter` com um tratador só (prioridade 20, tabela do plan §4.5), `Esc` prioridade 9, `ChatFieldKeys` e o histórico que sobrevive ao warp (`Reset` só em `state != ConnectingToMap`). Liga o `ChatBinder` na cena `Bootstrap`: tarefa de ligação desta spec. Plan §4.5, §4.6 e §5. (FR-1, FR-2, FR-3, FR-33)
  *Done when:* `ChatKeyboardPlayTests` do modo `Enter` passa (`Enter` envia e sai, campo vazio sai); a cena `Bootstrap` abre com o `ChatBinder` e a janela aparece no canto inferior esquerdo.

- [x] **T3.4** [core] Implementar as setas para cima e para baixo no campo de mensagem, com as 50 últimas enviadas da sessão (`OwnChat`). Plan §4.5. (FR-3)
  *Done when:* `ChatKeyboardPlayTests` de seta para cima mostra a última mensagem enviada.

- [x] **T3.5** [core] Implementar o modo do campo sempre focado: `IChatPrefs` e `PlayerPrefsChatPrefs` com `alwaysFocus`, `/bm` e `/battlemode` (inverte e responde o modo), `LettersReserved` ligado no modo sempre focado, devolução de foco no `LateUpdate` (regras do plan §4.5), `Esc` que não tira o foco, `Enter` com janela escondida sem efeito. Plan §4.5 e §4.4. Doc de `/bm` em `docs/devtools-commands.md`. (FR-2, FR-32, FR-33)
  *Done when:* `ChatPrefsTests` de modos passa; `ChatKeyboardPlayTests` mostra que após `/bm` `q` escreve no campo e que repetido `/bm` `q` usa a barra.

- [x] **T3.6** [core] Implementar a ação `World/HotbarFunction` (nove bindings `PassThrough`, índice = slot 0 a 8 da barra 0) e fazer o `HotbarBinder` lê-la com `ShortcutsAllowed` e sem `Alt`/`Ctrl`; no modo sempre focado, teclas de texto não usam slot. Plan §4.5. (FR-34)
  *Done when:* `ChatKeyboardPlayTests` de `F1` passa (usa o slot 1 da primeira barra; `1` e `Q` só escrevem) e `HotbarPlayTests` continua verde.

- [x] **T3.7** [core] Tirar a interface da linha de dev: remover `DevMessages`; `DevCommandLine` sem `OnGUI`, `Open`, `Close` e registro em `Keyboard.Submit`, mantendo `Add` e `AddWithArguments` e implementando `IChatCommandSource`; remover dela `/sit`, `/doridori`, `/bangbang` e `/noctrl`; a fonte de dev é achada por `GetComponents` no objeto do `WorldBootstrap`. Atualizar `docs/devtools-commands.md`. Plan §4.4 e §4.10 (D5). (FR-31)
  *Done when:* `ChatCommandsTests` de fonte de dev ausente passa; a busca no código não encontra `DevMessages` nem `DevCommandLine.Open`; o teste de `DevCommandLine` existente foi ajustado e passa.

- [x] **T3.8** [quick] Renomear os comandos de dev `/effect` para `/fx` e `/sound` para `/playsound`; mover as teclas dos HUDs de `F7` a `F10` para `Ctrl+Shift+F7` a `Ctrl+Shift+F10` (`F11` fica). Atualizar `docs/devtools-commands.md`. Plan §4.10. (FR-31)
  *Done when:* no build de desenvolvimento `/fx` e `/playsound` são reconhecidos e `Ctrl+Shift+F7` abre o HUD; `WorldDebugView` não usa mais `F7` a `F10`.

## Fase 4: Janela completa, sussurro, anúncio e menus (P04)

- [x] **T4.1** [core] Escrever os testes desta fase com `[Ignore("pending T4.2..T4.15")]`: `ChatWindowPlayTests` (rolagem, abas, altura, sem X, histórico após warp, 1:1, anúncio, menu de destino, menu do jogador), `ChatSoundTests` (sussurro), `PlayerMenuTests`, `OwnInputTests` (ampliado) e `RoChatSkinImporterTests`. Plan §6. (FR-1, FR-4 a FR-7, FR-10, FR-11, FR-14, FR-35, FR-36)
  *Done when:* a solução compila com os testes ignorados.

- [x] **T4.2** [core] Implementar `RoChatSkinImporter` (menu `Tools/Ragnarok/UI/Import Chat Skin`) gerando `Data/UI/ChatSkin.asset` com as peças de `basic_interface/` (`chatwin1_*`, `chatwin0_bg`, `chat_tab_0/1`, `dialog_*`, `chatmode_on/off`); peça ausente usa `Chat.uss` e `LogWarning`. Plan §4.6 e §3. (FR-1)
  *Done when:* `RoChatSkinImporterTests` passa e `Data/UI/ChatSkin.asset` existe com a peça `chatwin0_bg` referenciada.

- [x] **T4.3** [core] Aplicar o `ChatSkin` e o `Chat.uss` à janela; cores por `ChatKind` (própria verde, outros brancos, sussurro amarelo, aviso, ganho e erro em cores próprias); linhas de jogador com `enableRichText = false`; linhas `Markup` passam por `RoColorText.ToRichText`. Plan §4.6. (FR-7)
  *Done when:* `ChatWindowPlayTests` de cor mostra a própria fala verde e um sussurro amarelo.

- [x] **T4.4** [core] Implementar `ChatSettings` (asset `Data/UI/ChatSettings.asset`: `Heights`, `AnnouncementSeconds` 5, `BalloonSeconds` 5, `ButtonSound`); altura em 3 passos com `F10` e botão, borda superior arrastável (`PointerManipulator` próprio), `Alt+F10` esconde e mostra; altura e visibilidade em `PlayerPrefs`. Plan §4.6 e §4.5. (FR-5)
  *Done when:* `ChatPrefsTests` de altura e ida e volta passa; `ChatWindowPlayTests` de altura passa.

- [x] **T4.5** [core] Implementar `UiContextMenu` em `Uninarok.UI` (`Show`, `Hide`, `UiMenuItem`), com o fundo de tela inteira, `ui-blocks-world`, fecha ao escolher, ao clicar fora (sem chegar ao mundo) e no `Esc` (prioridade 1, registrada pelo `ChatBinder`). Plan §4.6. (FR-6, FR-35, FR-36)
  *Done when:* `ChatWindowPlayTests` de menu fecha com `Esc` e com clique fora, e o clique fora não move o personagem.

- [x] **T4.6** [core] Implementar as abas: botões, menu de contexto (criar, renomear com `UiDialogs.Input`, apagar, marcar filtros), até 6, padrão conversa (`Talk`, `Whisper`, `Notice`, `Item`) e batalha (`Item`, `Exp`, `SkillFail`), filtros e abas lembrados. Plan §4.6. (FR-6)
  *Done when:* `ChatWindowPlayTests` de abas passa (aba sem EXP não mostra ganho, aba com EXP mostra) e `ChatPrefsTests` de abas ida e volta passa.

- [x] **T4.7** [core] Implementar a lista do histórico como `ScrollView` com rótulos reusados em anel (até 400); segue só se já estava no fim; ao descartar a linha mais antiga com o usuário lendo, o `scrollOffset` recua a altura dela; roda do mouse, `PageUp` e `PageDown` (`ChatScroll`). Plan §4.6 e D2. (FR-4)
  *Done when:* `ChatWindowPlayTests` de rolagem parada passa: com uma linha antiga aberta, uma fala nova não move a lista.

- [x] **T4.8** [core] Implementar a conversa 1:1: `WhisperWindows` reaproveitadas por vaga (`chat.whisper.1..N`), `ChatBinder.OpenWhisper(name)` (já aberta vem à frente), histórico próprio de 400, campo com `ui-chat-field--aux`; campo de destinatário (23 caracteres), `Tab` alterna, botão com os últimos destinatários (escolher preenche o campo, não abre a 1:1). Plan §4.6 e D12. (FR-10, FR-11)
  *Done when:* `ChatWindowPlayTests` de 1:1 passa (a resposta aparece na mesma janela) e de sussurro a nome offline mostra o aviso; o botão de destinatários não abre a 1:1.

- [x] **T4.9** [core] Ligar o som de botão: `ChatSettings.ButtonSound` (cue `Audio/버튼소리.wav.asset`), `SoundSystem.Centre` via `ISoundCentre.PlayUi`, `Uninarok.World.UI` referencia `Uninarok.Audio`; sem o cue, `LogWarning` e nenhum som. Plan §4.6 e D13. (FR-11)
  *Done when:* `ChatSoundTests` com `FakeSoundCentre` passa para o toque de botão e o cue ausente gera `LogWarning` sem som.

- [x] **T4.10** [core] Implementar a opção "Abrir janela ao receber sussurro" (desligada por padrão, lembrada, no menu do botão de destinatários) e o som para sussurro de nome sem janela aberta quando a opção está ligada. Plan §4.6 e §8 (local a confirmar). (FR-11)
  *Done when:* `ChatSoundTests` passa: sussurro novo com opção ligada toca; desligada ou com janela já aberta não toca.

- [x] **T4.11** [core] Implementar o anúncio: `AnnouncementView` (`Label` grande no topo do `Overlay`, `PickingMode.Ignore`, 5 s, o novo substitui o anterior, cor do servidor) e linha `Notice`; `OwnChat.Announced`. Plan §4.6. (FR-14)
  *Done when:* `ChatWindowPlayTests` de anúncio passa (`@kami teste` aparece no chat e na tela com a cor pedida).

- [x] **T4.12** [core] Implementar o botão de destino junto ao campo, com `UiContextMenu` de `Enviar p/ todos` (marcado), `Enviar p/ grupo` e `Enviar p/ Clã` (`enabled: false`); `todos` mantém a fala pública; imagem do botão de `basic_interface/` ou botão do `Chat.uss`. Plan §4.6. (FR-35)
  *Done when:* `ChatWindowPlayTests` de menu de destino passa: três itens, grupo e clã não selecionáveis, `todos` envia fala pública.

- [x] **T4.13** [core] Implementar `OwnInput.PlayerContextRequested(uint, Vector2)`: botão direito sem arrasto (`ClickSlopPx` 4 px, ação `SkillCancel`) sobre o `HoverTarget` de tipo `Player`; sobre a interface, skill armada no aperto ou `InputEnabled` falso não emitem; morto emite; sentado e em sala também (a detecção fica antes do `!own.CanAct`). Plan §4.11 e ONDA-1 §1. (FR-36)
  *Done when:* `OwnInputTests` passa: arrasto, ir e voltar, sobre a UI, skill armada, próprio, pet e NPC não emitem; morto emite.

- [x] **T4.14** [core] Implementar `PlayerMenu` (registro ordenado com `Add(order, item)` e `Build`) e o `ChatBinder` que assina o evento, monta o alvo e abre `UiContextMenu`; opções `Conversa 1:1` (ordem 100, `OpenWhisper`) e `Bloquear` (ordem 200, `Submit("/ex " + nome, null)`); nome de `WorldSession.Names`, com `Names.Request` se faltar. Plan §4.11 e D11. (FR-11, FR-12, FR-36)
  *Done when:* `PlayerMenuTests` passa (ordem, opção ausente, acréscimo por outro registro, `Bloquear` envia `0x00CF`, nome ainda não chegado) e `ChatWindowPlayTests` mostra que escolher `Conversa 1:1` abre a janela com o nome e que o clique fora só fecha.

## Fase 5: Balões, emotes, lista e macros (P05)

- [x] **T5.1** [core] Escrever os testes desta fase com `[Ignore("pending T5.2..T5.7")]`: `ChatWorldViewsPlayTests` (balão e emote), `RoEmoteTableTests` (ampliado), casos de emote de `ChatCommandsTests` e `ChatPrefsTests` de macros. Plan §6. (FR-9, FR-20 a FR-22)
  *Done when:* a solução compila com os testes ignorados.

- [x] **T5.2** [core] Gerar `ChatEmotes` (`{ Type, Command, Aliases }` na ordem de `EMOTION_ORDERLIST`) e estender `RoEmoteTable` para devolver o par tipo → id de mensagem declarado no `emotionlist`, com o texto de `MSI_EMOTION_*` (pt, senão en); os apelidos, `/eN` e `/dice` inclusive, são os que o `emotionlist` declara, e `/help` continua sendo a ajuda do chat. Se o Lua não declarar o par, casar pelo nome `ET_x`/`MSI_EMOTION_x` e registrar no plan §8 antes de seguir. Plan §4.8 e D8. (FR-21)
  *Done when:* `RoEmoteTableTests` passa para `/!`, `/?`, `/ho` e `/dice`, e `ChatEmotes.asset` existe.

- [x] **T5.3** [core] Implementar `BalloonsView` (pool de 64, uma por unidade, `Spoke` troca texto e prazo de 5 s, `PickingMode.Ignore`, `enableRichText = false`, some com a unidade e na troca de mapa, aparece com a janela escondida), na `UiRoot.WorldLayer` por `UnitHeads.Of`, sem alocar por frame. Plan §4.7. (FR-9)
  *Done when:* `ChatWorldViewsPlayTests` de balão passa: segue o personagem andando e some sozinho.

- [x] **T5.4** [core] Implementar `EmoteView` (um `SpriteActor` por unidade, pool, `SpriteCatalog.TryGetEmote`, animação carregada uma vez por Addressables) com `OwnChat.Emoted` e `RequestEmote`; novo emote substitui o anterior; tipo sem ação não faz nada. Plan §4.8 e D7. (FR-20)
  *Done when:* `ChatWorldViewsPlayTests` de emote passa: um emote de monstro aparece sobre ele e um segundo substitui o primeiro.

- [x] **T5.5** [core] Registrar os comandos de emote (`/!`, `/?`, `/ho`, `/lv`, `/swt`, `/gg`, `/dice` e apelidos `/eN`) a partir de `ChatEmotes`; `/dice` envia o primeiro dado; recusa do servidor (habilidade básica ou intervalo) vira a mensagem `160` na aba (H4). Doc em `docs/devtools-commands.md`. Plan §4.4, §4.8. (FR-21)
  *Done when:* `ChatCommandsTests` de emote passa e `/dice` envia um emote tipo do dado; recusa gera a linha `160`.

- [x] **T5.6** [core] Implementar a lista de emotes (`EmoteListWindow`, `UiWindow` com grade), aberta por `Alt+L` e `/emotion`; clique faz o emote. Plan §4.8 e §4.5 (`ChatPanels`). (FR-21)
  *Done when:* `ChatKeyboardPlayTests` de `Alt+L` abre a lista e um clique em um emote envia `EMOTION_REQUEST`.

- [x] **T5.7** [core] Implementar os macros: `MacroWindow` com dez campos (`Alt+M`), `Alt+1` a `Alt+0` chamam `Submit(macro, null)`, guardados em `PlayerPrefs` com o padrão `/!`, `/?`, `/ho`, `/lv`, `/swt`, `/ic`, `/an`, `/ag`, `/$`, `/...`. Plan §4.8 e §4.5. (FR-22)
  *Done when:* `ChatPrefsTests` de macros passa e `ChatKeyboardPlayTests` de `Alt+1` com texto faz o personagem dizê-lo.

## Fase 6: Salas (P06)

- [x] **T6.1** [core] Escrever os testes de salas com `[Ignore("pending T6.2..T6.8")]`: `OwnChatRoomsTests` (criar, entrar, recusas, membros, dono, expulsão, trava, `ClearMap`), placas e clique em `ChatWorldViewsPlayTests`, `ChatSoundTests` de entrada em sala. Plan §6. (FR-23 a FR-28, FR-37)
  *Done when:* a solução compila com os testes ignorados.

- [x] **T6.2** [critical] Implementar `OwnChatRooms` (`Plates` por `chatId`, `Current`, `Members`, `IsOwner`, `Version`, `Create`, `Join`, `Change`, `PassOwner`, `Kick`, `Leave`, `MemberEntered`, `ClearMap`, `Reset`): `Create` valida título 1 a 36, limite 2 a 20, senha até 8, e `0x00D6` 0 monta `Current` com o próprio como dono (H3, a quem cria não chega `0x00D7`); `0x00DB` monta `Current`; `0x00DA` 0, 1, 2, 4 a 7 viram motivo; `0x00DD` com o próprio nome zera `Current`; `Current` não nulo chama `Own.SetLock(ActionLock.ChatRoom, true)` e o inverso o solta, assim como `ClearMap` e `Reset`; `MemberEntered` só no `0x00DC` de outra pessoa. Plan §4.3. (FR-23 a FR-28, FR-37)
  *Done when:* `OwnChatRoomsTests` passa, incluindo o expulso que tenta voltar e é recusado, e a trava liga e solta com a sala.

- [x] **T6.3** [core] Implementar `RoomCreateWindow` (`Alt+C` e `/chat`): título, limite, pública ou privada, senha; recusa de habilidade básica, mapa, local ou NPC perto mostra o motivo no chat. Plan §4.7 e §4.4. (FR-23)
  *Done when:* `ChatKeyboardPlayTests` de `Alt+C` abre a janela e `OwnChatRoomsTests` de criar com senha passa; `/chat` abre a mesma janela.

- [x] **T6.4** [core] Implementar as placas `RoomPlatesView` sobre o dono (título, `usuários/limite`, cadeado se privada, classe `ui-blocks-world`, placa escondida se o dono está fora da vista, tipo 3 não clicável); clique pede senha com `UiDialogs.Input(password: true, maxLength: 8)` se privada; motivo da recusa no chat. Plan §4.7. (FR-24, FR-25)
  *Done when:* `ChatWorldViewsPlayTests` de placa passa (`1/20` vira `2/20` ao entrar alguém) e de clique com senha errada (a sala não abre).

- [x] **T6.5** [core] Implementar a `RoomWindow` (`UiWindow` com título, ocupação, membros com dono destacado, mensagens e campo); a fala dentro da sala vai só aos membros (`0x008D` de membro e `0x008E` de fala própria vão para a janela da sala, H2); entradas e saídas avisadas. Plan §4.2 e §4.7. (FR-26)
  *Done when:* `ChatWindowPlayTests` de sala passa: quem está fora não vê as falas da sala.

- [x] **T6.6** [core] Implementar as ações do dono na `RoomWindow`: botão direito num membro passa liderança e expulsa; botão de editar reabre o formulário (`Change`: título, limite, tipo, senha). Plan §4.7. (FR-27)
  *Done when:* `OwnChatRoomsTests` de liderança, expulsão e alteração passa; `ChatWindowPlayTests` mostra o expulso tentando voltar e sendo recusado.

- [x] **T6.7** [core] Implementar a saída da sala: `/q`, o X e `Esc` disparam `Closed`, que chama `Leave()`; dentro da sala o personagem não anda nem ataca (`ActionLock.ChatRoom`, checado em `OwnCharacter`, `OwnCombat` e `OwnSkillUse.CheckOwn`). Plan §4.3 e §4.7 e ONDA-1 §1. (FR-28)
  *Done when:* `ChatWindowPlayTests` mostra que clicar no chão dentro da sala não move o personagem e que `/q` sai da sala.

- [x] **T6.8** [core] Ligar o som de entrada: o `ChatBinder` (`Uninarok.World.UI`) assina `OwnChatRooms.MemberEntered` e toca `ChatSettings.ButtonSound` por `ISoundCentre.PlayUi`; a lista do `0x00DB` não toca. Plan §4.3 e D13. (FR-37)
  *Done when:* `ChatSoundTests` passa: `0x00DC` toca o som e `0x00DB` não toca.

## Fase 7: Liga e desliga, piada, `/savechat` e fechamento (P07)

- [x] **T7.1** [core] Escrever os testes desta fase com `[Ignore("pending T7.2..T7.7")]`: `AudioPreferenceTests`, casos de liga e desliga em `ChatCommandsTests`, `OwnChatGainTests` da piada e `SaveChatTests`. Plan §6. (FR-19, FR-29, FR-30)
  *Done when:* a solução compila com os testes ignorados.

- [x] **T7.2** [core] Implementar no `Uninarok.Audio` `IMusicPlayer.Enabled` (desligado para e não toca em troca de mapa nem no login; sobrevive a `EnterMap`), `IMusicPlayer.Volume` e `SoundSystem.SetSfx(on, volume)` (categorias de efeitos, unidades, interface e ambiente; não toca na música). Plan §4.9. (FR-19)
  *Done when:* `AudioPreferenceTests` passa (`Enabled` sobrevive a `EnterMap`; `SetSfx` não toca na música).

- [x] **T7.3** [core] Registrar os comandos `/bgm`, `/sound`, `/bv` e `/v` (volume 0 a 127; fora disso responde o uso) e `/noctrl` e `/nc` (`OwnCombat.NoCtrl`), `/effect`, `/miss`, `/skillfail` e `/nm`, cada um com preferência `Uninarok.chat.*`, resposta com o novo estado e reaplicação ao criar a sessão e quando a preferência muda. Doc em `docs/devtools-commands.md`. Plan §4.9. (FR-19)
  *Done when:* `ChatCommandsTests` de liga e desliga passa; `/bgm` para a música e continua parada após reabrir o jogo.

- [x] **T7.4** [core] Aplicar os desligados de efeito e texto: `SkillMoments.EffectsEnabled` (sem pedir o efeito; o tempo dos golpes responde `Failed` e usa o intervalo de sempre), `CombatTimeline.ShowMiss`, `/skillfail` (sem linha `SkillFail` e sem rótulo sobre o personagem) e `/nm` (sem `Talk` e `OwnTalk`; os balões ficam). Plan §4.9 e §8 (decidido). (FR-19)
  *Done when:* `ChatCommandsTests` mostra `/nm` sem linha de fala e os balões continuam; teste de `SkillMoments` mostra `Failed` com `/effect` desligado.

- [x] **T7.5** [core] Implementar a piada: `SkillEvent` `Used` do próprio com skill 318 (Piada Congelante) ou 326 (Escândalo) sorteia uma fala e envia como fala; lista nula ou vazia não faz nada. `OwnChat` (`Uninarok.World`) recebe as listas por `UseJokeLines(frost, scream)` e não referencia o `ChatSettings`. Os campos `FrostJokeLines` e `ScreamLines` entram no `ChatSettings` (`Uninarok.World.UI`), preenchidos depois pelo responsável, e o `ChatBinder` os passa ao `OwnChat` junto com `UseTexts`. Plan §4.2 e D14. (FR-29)
  *Done when:* `OwnChatGainTests` da piada passa: com lista de teste, sai uma fala no chat e no balão; com lista vazia, nada é enviado.

- [x] **T7.6** [core] Implementar `/savechat`: escreve a aba atual, sem marcação, em `Application.persistentDataPath/chat/chat-yyyyMMdd-HHmmss.txt`, mostra o caminho no chat; falha de escrita vira linha `Error`. Doc em `docs/devtools-commands.md`. Plan §4.2 e §4.4. (FR-30)
  *Done when:* `SaveChatTests` passa: o arquivo tem as linhas da aba e falha de escrita gera linha `Error`.

- [x] **T7.7** [core] Garantir que janela, balões e placas parados não alocam: `ChatAllocationPlayTests` mede 0 B por frame nos três (balões e placas só movem; a janela não redesenha; checagem de foco compara referências). Plan §5 e critério de sucesso. (critério de sucesso da spec, §5)
  *Done when:* `ChatAllocationPlayTests` passa com 0 B por frame nos três casos parados.

- [x] **T7.8** [quick] Conferir o build de release: compila sem o `DevCommandLine` e sem os comandos de dev, sem warning novo. Usar o Unity-MCP e `Logs/Editor.log`. Plan §7 e §4.10. (FR-31)
  *Done when:* o build de release compila sem erro e sem warning novo, e no build de release `/fx` é reconhecido como comando desconhecido.

---

## Fase 8: Visual atual, UXML e setas (revisão de 2026-12-14)

- [x] **T8.1** [core] Corrigir as setas: no campo de mensagem, a primeira seta para cima mostra a última enviada sem mover o foco; no de destinatário, as setas percorrem os últimos destinatários. Reproduzir antes com o teclado do Input System. Plan §4.5. (FR-3, FR-10)
  *Done when:* um teste PlayMode com teclado do Input System prova os dois campos e falha sem a correção.

- [x] **T8.2** [core] `RoChatSkinImporter` passa a gerar as peças do visual atual e o `ChatSkin.asset` é atualizado. Plan §4.6. (FR-1, FR-38)
  *Done when:* `RoChatSkinImporterTests` passa e o asset tem as peças novas, sem aviso de peça ausente.

- [x] **T8.3** [core] Janela do chat em UXML + USS com o visual atual: histórico, abas (a primeira passa a se chamar `Público`), barra com o botão de altura redondo, ícones, cadeado, barra escondida no modo `Enter`. Plan §4.6. (FR-1, FR-2, FR-5, FR-6, FR-10, FR-35, FR-38)
  *Done when:* os testes PlayMode do chat passam, inclusive os novos de barra escondida e cadeado, e a comparação visual foi enviada.

- [x] **T8.4** [core] Janela 1:1, sala e criação de sala em UXML + USS. Plan §4.6 e §4.7. (FR-11, FR-23, FR-26, FR-27)
  *Done when:* os testes PlayMode dessas janelas passam e nenhuma delas monta a moldura em código.

- [x] **T8.5** [core] Macros, anúncio, balões e placas em UXML + USS. Plan §4.6 e §4.7. (FR-9, FR-14, FR-22, FR-24)
  *Done when:* os testes PlayMode correspondentes e `ChatAllocationPlayTests` passam.

---
- [x] **T8.6** [core] A lista de emotes mostra os ícones (5 × 6 por página, rodapé de página), na ordem do cliente original. Plan §4.8. (FR-21)
  *Done when:* `ChatKeyboardPlayTests` da lista passa: 30 ícones na primeira página, Próximo troca de página e o clique envia `EMOTION_REQUEST`.
- [x] **T8.7** [core] Menu de destinatários com opção vazia e atual destacado, sem a marca de abrir janela; `Tab` seleciona tudo. Plan §4.6. (FR-10, FR-11)
  *Done when:* `ChatWindowPlayTests` do menu e do `Tab` e `ChatSoundTests` passam.
- [x] **T8.8** [core] Balão e placa acima da cabeça inteira. Plan §4.7. (FR-9, FR-24)
  *Done when:* o teste de `HeadProtrusion` passa e a captura do balão sobre um jogador é comparada com a do cliente original.
- [x] **T8.9** [quick] A lista de destinatários abre acima do campo, com a opção vazia por último. Plan §4.6. (FR-10)
  *Done when:* `ChatWindowPlayTests` do menu passa e a captura é comparada com a do cliente original.

## Acceptance by the owner (not tasks)

- Roteiro com dois clientes em Hercules local, em build de release: falar, sussurrar, bloquear, emote por `Alt+1`, criar sala privada, entrar, expulsar e sair; `/bm` e a barra nos dois modos (§5 da spec).
- Visual de janela, balões, placas e anúncio comparado com o cliente original (critério da spec §5).
- Cores ao vivo com `@kami` e `@kamic`: `0x01C3` vem como o comando escreveu (plan H6).
- Valores incertos a conferir no cliente original e no jogo: 100 caracteres, 6 abas, 400 linhas, cores, duração do balão e do anúncio (5 s), macros iniciais e abertura da janela 1:1 (spec §6).
- Listas de falas de Piada Congelante e Escândalo, a serem preenchidas em `ChatSettings` (FR-29).
- Marca "Abrir janela ao receber sussurro": decidida, vai para a SPEC-0031.
- Ausência dos comandos de dev no build de release, conferida no jogo (FR-31).
- No jogo: a seta para cima no campo de mensagem não troca de campo (o teste da T8.1 não reproduziu o teclado real), e no campo do destinatário percorre os contatos (FR-3, FR-10).
- Lista de emotes (`Alt+L`) e janelas 1:1, sala, macros, balões e placas em UXML comparadas com o cliente original.
