# TASKS-0024: Menu do jogo e opções

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**How to use this file**
- Tarefas de teste vêm antes da implementação (test-first) e ficam com `[Ignore("pending Tn.m")]` até a tarefa de implementação retirar o `Ignore`.
- Nenhuma tarefa depende do responsável: as conferências dele estão na seção `Acceptance by the owner (not tasks)`, no fim, e não bloqueiam as fases seguintes.
- `[critical]` só em T1.5 (máquina de estados do fluxo de saída e reconexão ao char-server, plan §4.2).
- Ordem das fases: pacotes e fluxo (1), opções e áudio (2), vídeo, câmera e efeitos (3), menu e janelas (4), teclas (5), fechamento (6).

---

## Fase 0: Preparar

- [x] **T0.1** [quick] Adicionar `Unity.InputSystem` às referências de `Uninarok.World.asmdef` e `Uninarok.World.Tests.asmdef` (plan §3, §7). (FR-15, FR-16)
  *Done when:* os dois asmdef listam `Unity.InputSystem` e o projeto compila sem erro novo (Unity-MCP).

## Fase 1: Pacotes, fluxo de saída e menu de sair

- [ ] **T1.1** [quick] Escrever os testes de bytes dos quatro pacotes (`QuitGamePacketTests`, `StandingResurrectionPacketTests`, `RestartAckPacketTests`, `DisconnectAckPacketTests`) com `[Ignore("pending T1.2")]` (plan §4.1, §6). (FR-3, FR-4, FR-5, FR-7)
  *Done when:* os quatro arquivos existem em `Tests/EditMode/Networking/` e aparecem como ignorados, com o motivo.

- [ ] **T1.2** [quick] Criar `QUIT_GAME` (0x018A), `STANDING_RESURRECTION` (0x0292), `RESTART_ACK` (0x00B3), `DISCONNECT_ACK` (0x018B), as constantes em `PacketIds` e `RESTART.CharacterSelect = 1`; retirar o `Ignore` de T1.1. Na mesma tarefa, as quatro páginas em `Packets/`, a linha de cada pacote em `INDEX.md` e `RESTART.md` sem o "não enviado" do tipo 1 (plan §3, §4.1, §7). Conferir 0x0292 e 0x018B contra `packets_shuffle_main.h` antes de marcar `Verificado`. (FR-3, FR-4, FR-5, FR-7)
  *Done when:* os quatro testes de T1.1 passam; `INDEX.md` lista os quatro pacotes; as páginas trazem `Verificado` só depois da conferência.

- [ ] **T1.3** [core] Escrever `NetworkFlowLeaveTests` com `[Ignore("pending T1.5")]` (plan §6), com os casos de volta à seleção, recusa e saída. (FR-3, FR-4, FR-5)
  *Done when:* o arquivo existe, compila e os casos aparecem como ignorados.

- [ ] **T1.4** [core] Em `ZoneManager`, criar os eventos `CharacterSelectGranted`, `LeaveRefused` (0x018B resultado 1 e 0x00B3 com tipo diferente de 1) e `QuitGranted` (0x018B resultado 0), e os métodos `RequestCharacterSelect`, `RequestQuit` e `RequestStandingResurrection`. Em `SessionContext`, criar `CharacterServer`, gravado em `SelectServer` e zerado em `Reset` (plan §4.2). (FR-3, FR-4, FR-5, FR-7)
  *Done when:* `ZoneManagerLeaveTests` (criado aqui) passa: cada pacote `In` dispara o evento certo e `CharacterServer` é zerado no `Reset`.

- [ ] **T1.5** [critical] Em `NetworkFlow`, implementar `RequestCharacterSelect`, `RequestQuit` e `RequestStandingResurrection` (só em `InGame`, senão `Reject` com log de aviso); a volta à seleção (`Disconnect`, `DeactivateManager`, `Activate`, `ReturningToCharacters = true`, `ConnectingToChar`, `Connect` no `CharacterServer`); `LeaveRefused`, `QuitAccepted` depois de `Disconnect`; descarte do fechamento do mapa vindo do servidor depois do `Disconnect` nosso (plan §4.2). Retirar o `Ignore` de T1.3. (FR-3, FR-4, FR-5)
  *Done when:* `NetworkFlowLeaveTests` passa inteiro: volta à seleção chega a `CharSelection` com `ReturningToCharacters`; `0x018B` 1 deixa `InGame`; `0x018B` 0 dispara `QuitAccepted`; pedido fora de `InGame` é recusado.

- [ ] **T1.6** [core] Em `FrontScreens.For(state, mapReady, returning)`, `ConnectingToChar` com `returning` mostra `Loading`, não a lista de servidores; `FrontController` passa `_flow.ReturningToCharacters` (plan §3, §4.2, D5). (FR-3)
  *Done when:* `FrontScreensTests` (criado aqui) passa: `ConnectingToChar` com `returning = true` dá `Loading`; com `false` mantém o comportamento atual.

- [ ] **T1.7** [core] Escrever `OwnLeaveTests` com `[Ignore("pending T1.8")]` (plan §6): `CanResurrect` com cada id da cadeia (7621, 6293, 6316), sem item e vivo; `ResurrectInPlace` envia 0x0292. (FR-7)
  *Done when:* o arquivo existe, compila e os casos aparecem como ignorados.

- [ ] **T1.8** [core] Criar `OwnLeave` (World, plan §4.2) e `WorldSession.Leave`, com `RequestCharacterSelect`, `RequestQuit`, `CanResurrect`, `ResurrectInPlace`, eventos `Refused` e `QuitAccepted` repassados do fluxo. Retirar o `Ignore` de T1.7. (FR-3, FR-4, FR-5, FR-7)
  *Done when:* `OwnLeaveTests` passa com cliente falso.

## Fase 2: Opções de jogo, áudio e comandos

- [ ] **T2.1** [core] Escrever `GameOptionsTests`, `GameCommandsOptionsTests` e `OwnSkillUseNoShiftTests` com `[Ignore]` (plan §6). (FR-8, FR-9, FR-10, FR-12, FR-13, FR-14)
  *Done when:* os três arquivos existem, compilam e os casos aparecem como ignorados.

- [ ] **T2.2** [quick] Criar os enums `SoundChannel` (em `Audio/Data/`), `GameOption` e a interface `IGameOptionsPrefs`, com os valores do plan §4.3 e §4.4. (FR-8, FR-12)
  *Done when:* os enums têm exatamente os membros do plan, na ordem dele, e o projeto compila.

- [ ] **T2.3** [core] Criar `GameOptions` (padrões, `Toggle`, `Set`, faixa 0-127 presa, `Changed`, `ResetGame`, `ResetAudio`), `PlayerPrefsGameOptionsPrefs` (prefixo `Uninarok.Options.`, migração de `Uninarok.chat.*`, valor ilegível volta ao padrão com `LogWarning`), o campo `WorldBootstrap.Options` e `WorldSession.UseOptions` (plan §4.3, D10). Retirar o `Ignore` de `GameOptionsTests`. (FR-8, FR-9, FR-10, FR-12, FR-13)
  *Done when:* `GameOptionsTests` passa, incluindo migração e leitura de chave ilegível.

- [ ] **T2.4** [core] Criar `SoundSystem.SetChannel(channel, on, volume01)` para os seis canais (plan §4.4), mantendo `SetSfx` até T2.5. Criar `AudioChannelsTests` em `Uninarok.Audio.PlayTests`, com `FakeSoundCentre`. (FR-12)
  *Done when:* `AudioChannelsTests` passa: cada canal escala só a sua categoria; música desligada não muda efeitos; categoria ausente no asset gera `LogWarning` no primeiro uso.

- [ ] **T2.5** [core] Em `ChatOptions`, sair `NoCtrl`, `Bgm`, `Sound`, `Effect`, `Miss`, `BgmVolume` e `SfxVolume`. Em `GameCommands`, os comandos do plan §4.7 escrevem em `session.Options` com os avisos da tabela, sem `#if` de dev: `/effect`, `/quake`, `/miss`, `/monsterhp`, `/nc` e `/noctrl`, `/ns` e `/noshift`, `/bgm`, `/bv 0-127`, `/sound` e `/v 0-127` (estes dois agindo só em Efeitos). `/bv 128` é recusado. Remover `SetSfx` e a aplicação de áudio do `ChatBinder.Awake`. Ajustar `ChatCommandsTests` e `OwnChat` para `GameOptions`. Atualizar `docs/devtools-commands.md` no mesmo commit. Retirar o `Ignore` de `GameCommandsOptionsTests` (plan §4.7, §7, D8). (FR-14, FR-12)
  *Done when:* `GameCommandsOptionsTests` passa; `ChatCommandsTests` segue verde; `SetSfx` não existe mais no código (busca vazia); `devtools-commands.md` lista os comandos novos.

- [ ] **T2.6** [core] Criar `WorldSession.ApplyOptions` (substitui `OwnChat.ApplyOptions`): `Effects` → `EffectsEnabled`, `Miss` → `ShowMiss`, `NoCtrl` → `Combat.NoCtrl`, `NoShift` → `OwnSkillUse.NoShift` (novo; `UseOnUnit` passa `shift || NoShift` para `SkillRules.Allows`, só em suporte a monstro). Chamado em `Changed`, `UseCombat` e `BeginMap`. Retirar o `Ignore` de `OwnSkillUseNoShiftTests` (plan §4.7). (FR-8, FR-9)
  *Done when:* `OwnSkillUseNoShiftTests` passa; teste de `WorldSession` mostra que com `Effects` desligado o efeito de skill não é pedido e o dano segue.

## Fase 3: Vídeo, câmera, tremor e barra de HP

- [ ] **T3.1** [core] Escrever `VideoModelTests` e `RoCameraFarZoomTests` com `[Ignore]` (plan §6). (FR-10, FR-11, FR-13)
  *Done when:* os dois arquivos existem, compilam e os casos aparecem como ignorados.

- [ ] **T3.2** [core] Criar `IScreenDriver`, `IVideoPrefs` e `VideoModel` (plan §4.5), com prazo de confirmação injetável (padrão 15 s, tempo não escalado). Retirar o `Ignore` de `VideoModelTests`. (FR-11, FR-13)
  *Done when:* `VideoModelTests` passa: aplicar guarda a anterior; `Keep` grava; `Revert` e o prazo revertem; `Tick` sem aplicar não faz nada; `ApplySaved` aplica sem prazo.

- [ ] **T3.3** [core] Criar `RoCameraSettings.FarMaxDistance` (padrão 60, campo serializado novo sem mudar os valores existentes), `RoCamera.FarZoom` e `ClampDistance` usando `FarZoom ? FarMaxDistance : MaxDistance` (plan §4.9, §7). Retirar o `Ignore` de `RoCameraFarZoomTests`. (FR-10)
  *Done when:* `RoCameraFarZoomTests` passa: ligado amplia o limite; desligado volta ao normal com a distância indo ao máximo normal.

- [ ] **T3.4** [core] Criar `EffectSystem.ShakeEnabled` (estático, padrão verdadeiro, no `[AutoStaticsCleanup]`), `ShakePart` respeitando o flag, `CombatOverlay.ShowMonsterHp` (padrão verdadeiro, `DrawBars` pula monstros). `WorldBootstrap` aplica os dois no `Start` e no `Changed` (plan §4.9). (FR-8)
  *Done when:* `ShakeGateTests` e `MonsterHpGateTests` (criados aqui) passam: `ShakeEnabled` falso não emite impulso; `ShowMonsterHp` falso não desenha barra de monstro.

## Fase 4: Menu do jogo, Esc e janelas de opções

- [ ] **T4.1** [core] Escrever `RestartPromptMenuTests` com `[Ignore("pending T4.2")]` (plan §6): `Esc` vivo abre e fecha; `Esc` morto como antes; morrer com o menu aberto o troca pelo aviso; levantar fecha; fora de `InGame` fecha. (FR-1, FR-2, FR-6)
  *Done when:* o arquivo existe, compila e os casos aparecem como ignorados.

- [ ] **T4.2** [core] Em `RestartPrompt`, criar `IsDead`, `MenuOpen`, `Visible`, `CanResurrect`, `ResurrectInPlace`, `CloseMenu`; `ToggleByEscape` vivo e em jogo abre ou fecha `MenuOpen`; `Update` fecha `MenuOpen` fora de `InGame` ou morto; `TryEscape` compara `Visible` (plan §4.6). Retirar o `Ignore`. (FR-1, FR-2, FR-6, FR-7)
  *Done when:* `RestartPromptMenuTests` passa e os testes do aviso de morte da SPEC-0011 seguem verdes.

- [ ] **T4.3** [core] Alterar `EscapePriority` do chat de 9 para -1 (D9) e criar `EscapeOrderPlayTests` em `Tests/PlayMode/World/UI/`: campo do chat, mira, janela da frente, menu, nesta ordem, uma ação por `Esc`. (FR-1)
  *Done when:* `EscapeOrderPlayTests` passa; com campo de chat focado e mira armada, o primeiro `Esc` só sai do campo.

- [ ] **T4.4** [core] Criar `RestartPrompt.uxml` e `.uss` com os botões do plan §4.6 (`open-game`, `open-video`, `open-audio`, `open-keys`, `save-point`, `resurrect`, `char-select`, `quit`, `close`) e as classes `restart-button--dead` e `restart-button--alive`; `RestartPromptView` troca as classes só quando o estado muda e o título só na troca. Ligar `save-point`, `resurrect`, `char-select`, `quit` e `close` ao `RestartPrompt`/`OwnLeave`. Criar `GameMenuViewPlayTests` (estados vivo, morto e morto com token). (FR-2, FR-3, FR-4, FR-6, FR-7)
  *Done when:* `GameMenuViewPlayTests` passa para os três estados; `Continuar` e `Esc` fecham o menu; a cena `Entry.prefab` referencia o novo UXML.

- [ ] **T4.5** [core] Em `UiWorldBinder`, ligar `OwnLeave.Refused` a `Dialogs.Message("Espere alguns segundos depois de lutar para sair.")` e `QuitAccepted` a `GameQuit.Run()` (`Application.Quit()`; sob `#if UNITY_EDITOR`, `EditorApplication.isPlaying = false`), sem confirmação (plan §4.2). `GameQuit` tem ponto de injeção para teste. (FR-4, FR-5)
  *Done when:* em `GameMenuViewPlayTests`, a recusa mostra o aviso com o texto exato, e a aceitação chama `GameQuit.Run` (via injeção).

- [ ] **T4.6** [core] Criar `ScreenDriver` (`Screen.resolutions` sem repetição, `Screen.SetResolution`), as prefs de vídeo (`IVideoPrefs`, chaves `Uninarok.Video.*`) e `GameOptionsBinder` (campo `WorldBootstrap`, `UiRoot`, `UiWorldBinder`). No `Awake`, carregar `GameOptions`, aplicar áudio por `SoundSystem.SetChannel`, `Cursor.lockState` de `ConfineMouse` e `VideoModel.ApplySaved`. No `Changed`, aplicar `FarZoom` ao `RoCamera` (plan §4.3, §4.5, §4.10). (FR-8, FR-9, FR-10, FR-11, FR-12, FR-13)
  *Done when:* `GameOptionsBinderPlayTests` (criado aqui) passa: volume 40 gravado nas prefs chega ao `SoundSystem` no `Awake`, sem sessão de mapa.

- [ ] **T4.7** [core] Criar `OptionsWindowGame` com `OptionsGame.uxml` e `Options.uss`: `Toggle` de efeitos, tremor, miss, barra de HP dos monstros, atacar sem Ctrl, curar sem Shift, prender mouse e zoom afastado; botão **Padrão** com `Dialogs.Confirm` e `ResetGame`; relê no `Changed`. `GameOptionsBinder.Open` e `Toggle` com o enum `OptionsWindow` (plan §4.10). Criar `OptionsWindowsPlayTests` (parte jogo). (FR-8, FR-9, FR-10, FR-13, FR-14)
  *Done when:* `OptionsWindowsPlayTests` passa para o jogo: caixas refletem `GameOptions`; `/nc` atualiza a caixa aberta; **Padrão** só restaura depois de confirmar.

- [ ] **T4.8** [core] Criar `OptionsWindowAudio` com `OptionsAudio.uxml` (seis `AudioRow` com `row-<canal>`, `Toggle` e `Slider` 0-127, `Toggle` "Silenciar sem foco", botão **Padrão** com confirmação e `ResetAudio`) (plan §4.10). Acrescentar a parte áudio a `OptionsWindowsPlayTests`. (FR-12, FR-13)
  *Done when:* os testes de áudio de `OptionsWindowsPlayTests` passam: mudar a barra altera o canal certo e se ouve na hora.

- [ ] **T4.9** [core] Criar `OptionsWindowVideo` com `OptionsVideo.uxml`: `DropdownField` de resoluções (texto `1920 x 1080`), `Toggle` de tela cheia, **Aplicar** chamando `VideoModel.Apply` e `Dialogs.Confirm("Manter esta configuração de vídeo?")`. Esc ou o fim do prazo revertem; o prazo só chama `TryEscape` se o diálogo do vídeo ainda for o topo, senão reverte direto e fecha o diálogo (plan §9). **Padrão** usa `RestoreDefaults` (D6) com confirmação. Acrescentar a parte vídeo a `OptionsWindowsPlayTests`. (FR-11)
  *Done when:* com prazo injetado de 0,1 s, escolher uma resolução e não confirmar restaura a anterior; confirmar a mantém.

- [ ] **T4.10** [quick] Ligar os botões `open-game`, `open-video` e `open-audio` do menu a `GameOptionsBinder.Open` (plan §4.6). `open-keys` fica para T5.10. (FR-2)
  *Done when:* em `GameMenuViewPlayTests`, cada um dos três abre a janela certa.

## Fase 5: Teclas de atalho

- [ ] **T5.1** [core] Escrever `KeyBindingsTests` com `[Ignore]` (plan §6): tabela fixa de padrões (valores iguais aos de hoje, lidos dos bindings atuais), `WasPressed` exato em Alt, Ctrl e AltGr, `IsReserved`, conflito, `Reset(tab)`, JSON ilegível e `Label` sem alocar. (FR-15, FR-16, FR-17)
  *Done when:* o arquivo existe, compila e os casos aparecem como ignorados.

- [ ] **T5.2** [core] Criar `KeyChord`, `KeyTab`, `KeyAssign`, `KeyActions` (ids, `BarSlot`, `BarFunction`, `Macro`, `Tab`, `Title`, `Default`), `IKeyboardState` e `IKeyBindingsPrefs` (plan §4.8). Retirar o `Ignore` só do caso de padrões. (FR-15)
  *Done when:* o teste da tabela fixa de padrões passa e a lista de ações por aba é a da tabela.

- [ ] **T5.3** [core] Criar `KeyBindings` (`Chord`, `Label` em cache, `WasPressed`, `IsReserved`, `TryFindOwner`, `Assign` com `takeFromOther`, `Reset(tab)`, `TryCapture`, `Version`, `Changed`), `PlayerPrefsKeyBindingsPrefs` (JSON em `Uninarok.Keys.Overrides`, só o que difere do padrão) (D4, plan §4.8). Retirar o `Ignore` do restante de `KeyBindingsTests`. (FR-16, FR-17)
  *Done when:* `KeyBindingsTests` passa por inteiro.

- [ ] **T5.4** [core] Em `HotbarBinder`, trocar `MapKeys` e `WasPressedThisFrame` por `Keys.WasPressed` para `BarSlot(0..35)`, `BarFunction(0..8)` e `BarCycle`; `HotbarTooltip` e o rótulo do slot usam `Keys.Label` e redesenham com `Keys.Version` (plan §4.8). Criar `ConsumerKeyTests` para o `HotbarBinder`. (FR-16, FR-17)
  *Done when:* `ConsumerKeyTests` do slot passa: a tecla padrão usa a skill, a remapeada também, e a antiga deixa de usar.

- [ ] **T5.5** [core] Trocar as teclas por `Keys.WasPressed` em `StatusBinder`, `EquipmentBinder`, `InventoryBinder` (duas ações) e `SkillWindowBinder` (plan §4.8). Acrescentar os casos ao `ConsumerKeyTests`. (FR-16, FR-17)
  *Done when:* os casos padrão e remapeado de cada um desses binders abrem a janela certa; a antiga deixa de abrir.

- [ ] **T5.6** [core] Trocar as teclas por `Keys.WasPressed` em `PartyBinder` (três ações) e `BasicInfoBinder` (`BasicInfo`); `BasicInfoBinder` refaz `SetShortcut` com `Keys.Label` no `Changed` (plan §4.8). Acrescentar os casos ao `ConsumerKeyTests`. (FR-16, FR-17)
  *Done when:* os casos de `PartyBinder` e `BasicInfoBinder` passam; o rótulo do botão da tela mostra a tecla nova.

- [ ] **T5.7** [core] Trocar as teclas por `Keys.WasPressed` em `ChatBinder` (`EmoteList`, `Macros`, `RoomCreate`, `Macro(0..9)`, `ChatHeight`, `ChatHide`, `ChatPageUp`, `ChatPageDown`) e `OwnInput` (`Sit`); a ajuda de `/chat` e `/emotion` usa `Label(RoomCreate)` e `Label(EmoteList)` (plan §4.8). Acrescentar os casos ao `ConsumerKeyTests`. (FR-16, FR-17)
  *Done when:* os casos de chat e de sentar passam com tecla padrão e remapeada.

- [ ] **T5.8** [core] Criar `OptionsWindowKeys` com `OptionsKeys.uxml`, `KeyRow.uxml` (template clonado, ação, tecla, botão **Mudar**) e as abas `tab-bars`, `tab-interface`, `tab-emotes` com `ScrollView`. Captura com `TryCapture` por frame, linha mostra "Pressione a tecla…", `Esc` cancela, `Reserved` mostra aviso de uma linha, `NeedsConfirmation` chama `Dialogs.Confirm("A tecla já é de <ação>. Trocar?")`; **Padrão** da aba com confirmação; só ações que existem na tabela. Criar `KeysWindowPlayTests` (plan §6). (FR-15, FR-16, FR-17)
  *Done when:* `KeysWindowPlayTests` passa: captura, `Esc` cancela, reservada recusada, conflito confirma, slot 1 remapeado usa a skill e o tooltip mostra a tecla nova.

- [ ] **T5.9** [core] Acrescentar a `GameOptionsBinder` o atalho `Options` (`Alt+O`) para abrir e fechar a janela de jogo (FR-18), e ligar `open-keys` do menu. Em `BasicInfo`, `Register(Options, ...)` e `Register(Shortcuts, ...)` (plan §4.10). Criar `AltOptionsPlayTests`. Acrescentar o caso do `Options` a `ConsumerKeyTests`. (FR-18, FR-2)
  *Done when:* `AltOptionsPlayTests` passa: `Alt+O` abre e fecha; o botão da tela e o atalho abrem a mesma janela.

- [ ] **T5.10** [quick] Retirar do `.inputactions` as ações que já têm consumidor remapeado (plan §4.8, §7), depois que o último consumidor (T5.7) estiver pronto. `World/Menu`, `AttackModifier`, `TurnModifier`, `Walk`, `SkillCancel`, `Position`, `Dialog*` e `Enter` ficam. (FR-15)
  *Done when:* busca pelos nomes removidos no projeto não acha referência, o projeto compila e `KeyBindingsTests` segue verde.

## Fase 6: Fechamento

- [ ] **T6.1** [core] Criar `MenuIdleAllocationTests` (plan §6): menu e as quatro janelas abertos e parados por N frames, sem alocação, medida com `GC.GetAllocatedBytesForCurrentThread`; corrigir o que alocar (views só escrevem quando o valor muda, rótulos vêm de cache) (plan §5). (FR-2, FR-15)
  *Done when:* `MenuIdleAllocationTests` passa com 0 bytes por frame.

---

## Acceptance by the owner (not tasks)

- Comparar o menu `Esc`, as janelas de configurações e a de atalhos com as imagens de referência do browiki (plan §1, spec §6).
- Conferir os padrões que não foram confirmados: botões de cada estado do menu, saída sem confirmação, lista de teclas reservadas (D4), prazo de 15 s do vídeo, `Alt+O`.
- Num Hercules local, build de release: sair do jogo e selecionar personagem, inclusive logo depois de apanhar (para ver o aviso); morrer e voltar ao ponto de retorno; ressuscitar com o Token de Siegfried; mudar volume, resolução e uma tecla; reabrir o jogo e ver tudo guardado.
- Confirmar que a volta à seleção pede o PIN de novo, como o original (plan §9).
- Confirmar a resolução e a tela cheia num *player*, pois o Game view do editor não muda a janela (plan §9).
