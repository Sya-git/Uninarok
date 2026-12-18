# PLAN-0024: Menu do jogo e opções

| Implements | [spec.md](spec.md) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: [PLAN-0011](../0011-combat/plan.md) (aviso de morte), [PLAN-0018](../0018-ui-windows/plan.md) (janelas e pilha do `Esc`), [PLAN-0022](../0022-chat/plan.md) (comandos `/`, opções do chat), [PLAN-0023](../0023-game-entry/plan.md) (seleção de personagem), [PLAN-0025](../0025-basic-info-window/plan.md) (botões Opções e Atalhos do menu da tela), [PLAN-0013](../0013-audio/plan.md) e [PLAN-0016](../0016-music/plan.md) (volumes). Pacotes: [INDEX.md](../0001-networking-core/Packets/INDEX.md). Caminhos relativos a `Uninarok-client/Assets/`, salvo indicação.

## 1. Restrições e premissas

Base para FR-1 a FR-18.

- **Fatos do Hercules** (`Hercules-2026.09/src/map/clif.cpp`, lido para este plano; rAthena igual nestes pacotes, ver [RATHENA.md](../RATHENA.md)):

| # | Fato | Onde | Efeito aqui |
|---|---|---|---|
| H1 | `CZ_RESTART` (`0x00B2`) tipo 1 vai à seleção. Aceito: o servidor manda `ZC_RESTART_ACK` (`0x00B3`, 3 bytes, tipo 1) quando o char-server autoriza | `clif_parse_Restart`, `clif_charselectok` | §4.2: o cliente só deixa o mapa ao receber o `0x00B3` |
| H2 | `CZ_REQ_DISCONNECT` (`0x018A`, `type.W` = 0) aceito: `ZC_ACK_REQ_DISCONNECT` (`0x018B`, 4 bytes) com resultado 0 | `clif_parse_QuitGame`, `clif_disconnect_ack` | §4.2 |
| H3 | Recusa dos dois pedidos (`prevent_logout`, 10 s depois de lutar; esconder também recusa): `0x018B` com resultado 1. Nunca vem `0x00B3` de recusa | idem | FR-5: um só caminho de recusa |
| H4 | `CZ_STANDING_RESURRECTION` (`0x0292`, 2 bytes, sem campos) levanta o personagem morto no lugar e consome um item da cadeia `ITMCHAIN_SIEGFRIED`: ids `7621`, `6293`, `6316` | `clif_parse_AutoRevive`, `db/*/item_chain.conf` | FR-7 |
| H5 | `CZ_RESTART` 0 já é tratado (SPEC-0011 H12) | | FR-6 sem pacote novo |

- **Nenhuma biblioteca nova.** Input System, UI Toolkit, Cinemachine e Addressables já estão no projeto. O `Uninarok.World` passa a referenciar `Unity.InputSystem` (só o enum `Key`). O `Uninarok.World.UI` não precisa de `Uninarok.Effects`: o tremor é aplicado pelo `WorldBootstrap` (§4.9).
- **Ecossistema Unity primeiro.** Avaliado para o remapeamento: o *rebinding* do Input System (`ApplyBindingOverride`, `PerformInteractiveRebinding`, JSON de overrides). Não serve porque (a) `HotbarBinder.MapKeys` usa o índice do binding como índice do slot, e trocar uma tecla simples por uma combinação exige trocar o binding por um composto, o que desloca os índices; (b) um override não muda a forma do binding (tecla ↔ `OneModifier`); (c) o que se mostra nos tooltips precisa vir da mesma fonte. Ver D3. Resolução, tela cheia, cursor e câmera usam `Screen`, `Cursor` e o `RoCamera` já existentes.
- **UXML + USS** para as quatro janelas e o menu; o C# liga eventos e dados. Montagem em código só das **linhas** da lista de atalhos (item dinâmico: 36+ ações por aba), a partir de um template `KeyRow.uxml`; a moldura, as abas e os botões ficam em UXML.
- **Dev-only:** nada. Não há comando, tecla ou HUD de dev novo. Os comandos de jogador do FR-14 existem em toda build e entram em `docs/devtools-commands.md` (já lista os de SPEC-0022). Os comandos de dev `/effect` e `/sound` já foram renomeados (`/fx`, `/playsound`).
- **Padrões deste texto** (spec §6, "não confirmados"): teclas reservadas (D4), sem confirmação ao sair do jogo, prazo de 15 s no vídeo, `Alt+O`. Valem até o responsável conferir com as imagens de referência (que o plano não consegue baixar).
- Unity API só na thread principal. Segredos: nenhum.

## 2. Arquitetura

Satisfaz FR-1 a FR-18.

```mermaid
flowchart LR
    Esc["Esc (UiWorldBinder)"] --> Stack["UiEscapeStack"]
    Stack --> View["RestartPromptView (menu)"]
    View -- "estado" --> Prompt["RestartPrompt (morte + menu)"]
    View -- "abre" --> Win["GameOptionsBinder: 4 UiWindow"]
    View -- "sair / seleção" --> Leave["OwnLeave"]
    Leave --> Flow["NetworkFlow / ZoneManager"]
    Flow -- "0x00B3 / 0x018B" --> Leave
    Win --> Opt["GameOptions"]
    Win --> Vid["VideoModel"]
    Win --> Keys["KeyBindings"]
    Opt --> Pref["PlayerPrefs*"]
    Vid --> Pref
    Keys --> Pref
    Opt -- "Changed" --> Apply["aplicadores: sessão, Audio, câmera, efeitos, cursor"]
    Keys --> Cons["binders de janelas, barra, chat, OwnInput, tooltips"]
    Cmd["/nc /bgm /bv ... (GameCommands)"] --> Opt
```

Três peças novas, todas de C# puro e testáveis sem cena:

1. **`GameOptions`**: o estado das opções de jogo e de áudio, no `WorldBootstrap` (existe desde o login, vale para qualquer sessão). Os comandos do chat e as janelas escrevem nele; quem aplica ouve `Changed`.
2. **`VideoModel`**: resolução e tela cheia com o prazo de confirmação.
3. **`KeyBindings`**: a tabela de ações e a tecla de cada uma; todo consumidor de tecla do jogo lê dela.

O menu reaproveita o `RestartPrompt` e a `RestartPromptView` (SPEC-0011): o mesmo aviso, com mais botões, aberto à mão quando o personagem está vivo.

## 3. Assemblies e arquivos

Satisfaz FR-1 a FR-18.

| Assembly | Arquivo (em `Scripts/`, salvo indicação) | Mudança |
|---|---|---|
| `Uninarok.Networking` | `Networking/Runtime/Packets/Out/Map/QUIT_GAME.cs`, `STANDING_RESURRECTION.cs`, `In/Map/RESTART_ACK.cs`, `DISCONNECT_ACK.cs`, `PacketIds.cs` | §4.1 (novos) |
| | `Networking/Runtime/Packets/Out/Map/RESTART.cs` | constante `CharacterSelect = 1` |
| | `Managers/ZoneManager.cs`, `Flow/NetworkFlow.cs`, `Flow/SessionContext.cs` | §4.2 |
| `Uninarok.Front` | `Front/FrontScreens.cs`, `FrontController.cs` | volta à seleção mostra o carregamento, não a lista de servidores (§4.2) |
| `Uninarok.Audio` | `Audio/Data/SoundChannel.cs` (novo), `Audio/Centre/SoundSystem.cs` | §4.4 |
| `Uninarok.World` | `World/Options/GameOptions.cs`, `IGameOptionsPrefs.cs`, `VideoModel.cs`, `IScreenDriver.cs` (novos) | §4.3, §4.5 |
| | `World/Keys/KeyChord.cs`, `KeyActions.cs`, `KeyBindings.cs`, `IKeyBindingsPrefs.cs`, `IKeyboardState.cs` (novos) | §4.8 |
| | `World/Combat/RestartPrompt.cs`, `World/OwnLeave.cs` (novo), `World/WorldSession.cs` | §4.2, §4.6 |
| | `World/Chat/ChatOptions.cs`, `GameCommands.cs`, `OwnChat.cs`; `World/Skills/OwnSkillUse.cs`, `SkillRules.cs` | §4.7 |
| | `Uninarok.World.asmdef` | + `Unity.InputSystem` |
| `Uninarok.World.View` | `World/View/WorldBootstrap.cs`, `OwnInput.cs`, `Combat/CombatOverlay.cs`; `Uninarok.CameraRig`: `CameraRig/RoCamera.cs`, `RoCameraSettings.cs` | §4.3, §4.9 |
| `Uninarok.Effects` | `Effects/Playback/EffectSystem.cs`, `ShakePart.cs` | `ShakeEnabled` (§4.9) |
| `Uninarok.World.UI` | `World/UI/RestartPromptView.cs`, `UiWorldBinder.cs` | §4.6 |
| | `World/UI/Options/GameOptionsBinder.cs`, `OptionsWindowGame.cs`, `OptionsWindowVideo.cs`, `OptionsWindowAudio.cs`, `OptionsWindowKeys.cs`, `PlayerPrefsGameOptionsPrefs.cs`, `PlayerPrefsKeyBindingsPrefs.cs`, `ScreenDriver.cs`, `OptionsSkin.cs` (novos) | §4.5, §4.8, §4.10 |
| | `HotbarBinder.cs`, `HotbarTooltip.cs`, `HotbarSlotView.cs`; `StatusBinder.cs`, `EquipmentBinder.cs`, `InventoryBinder.cs`, `SkillWindowBinder.cs`, `BasicInfoBinder.cs`, `Social/PartyBinder.cs`; `Chat/ChatBinder.cs` | §4.8: leem `KeyBindings` |
| Assets | `UI/RestartPrompt.uxml` e `.uss` (alterados); `UI/Options/OptionsGame.uxml`, `OptionsVideo.uxml`, `OptionsAudio.uxml`, `OptionsKeys.uxml`, `KeyRow.uxml`, `Options.uss` (novos); `Prefabs/Entry/Entry.prefab` | referências na cena |
| Docs | `docs/devtools-commands.md`; `docs/specs/0001-networking-core/Packets/` (quatro páginas, `INDEX.md`, `RESTART.md`) | mesmo commit do código |

## 4. Contratos

### 4.1 Pacotes (FR-3, FR-4, FR-5, FR-7)

Quatro pacotes, na forma de `ATTACK_RANGE` e `RESTART` (struct `readonly`, `[InPacket]`/`[OutPacket]`, `PacketIds`). Cada um com a página em `Packets/` e a linha no `INDEX.md`, no mesmo commit.

```csharp
// Out/Map (Uninarok.Networking.Packets.Out.Map)
[OutPacket(PacketIds.QUIT_GAME, 4)]  public readonly struct QUIT_GAME { }            // 0x018A, Type.W = 0
[OutPacket(PacketIds.STANDING_RESURRECTION, 2)] public readonly struct STANDING_RESURRECTION { } // 0x0292
// In/Map (Uninarok.Networking.Packets.In.Map)
[InPacket(PacketIds.RESTART_ACK, 3)]     public readonly struct RESTART_ACK     { public readonly byte Type; }   // 0x00B3
[InPacket(PacketIds.DISCONNECT_ACK, 4)]  public readonly struct DISCONNECT_ACK  { public readonly ushort Result; } // 0x018B
// RESTART: public const byte CharacterSelect = 1;
```

Os tamanhos e ids conferem com `HerculesPacketTable.g.cs`; a task T1 confere o `0x0292` e o `0x018B` contra o `packets_shuffle_main.h` antes de gravar o `Verificado` das páginas.

### 4.2 Sair, selecionar personagem, recusa (FR-3, FR-4, FR-5)

**`ZoneManager`** (assina os dois `In` em `Enter`, como os demais):

```csharp
public event Action CharacterSelectGranted;   // 0x00B3 com Type == 1
public event Action LeaveRefused;             // 0x018B Result 1 (ou 0x00B3 com Type != 1, por segurança)
public event Action QuitGranted;              // 0x018B Result 0
internal bool RequestCharacterSelect();       // Send(new RESTART(RESTART.CharacterSelect))
internal bool RequestQuit();                  // Send(new QUIT_GAME())
internal bool RequestStandingResurrection();  // Send(new STANDING_RESURRECTION())
```

**`SessionContext`** ganha `public ServerEndpoint CharacterServer;`, gravado em `SelectServer` e zerado no `Reset`. É a única informação que faltava para reconectar ao char-server (conta, `AuthCode` e sexo já ficam).

**`NetworkFlow`:**

```csharp
public bool RequestCharacterSelect();   // só em InGame; false = nada enviado
public bool RequestQuit();              // só em InGame
public bool RequestStandingResurrection();
public event Action LeaveRefused;       // repassa o do ZoneManager
public event Action QuitAccepted;       // depois de _client.Disconnect(); quem fecha o app é a interface
public bool ReturningToCharacters { get; }   // verdadeiro de CharacterSelectGranted até CharSelection/falha
```

Ao `CharacterSelectGranted` em `InGame`: `_client.Disconnect()`, `DeactivateManager()`, `Activate(Character, ConnectionRole.Character)`, `ReturningToCharacters = true`, `BeginConnecting(FlowState.ConnectingToChar)` e `_client.Connect(Context.CharacterServer.Host, .Port, Character)`. O resto (lista, PIN, `CharSelection`) é o fluxo existente de SPEC-0023. O `WorldSession.OnStateChanged` já limpa tudo o que não é troca de mapa em qualquer estado fora de `LoadingMap`/`InGame`/`ConnectingToMap`, e o `WorldBootstrap` dispara `WorldLeft`: FR-3 "sem nada da sessão do mapa" sai de graça. Um fechamento do mapa pelo servidor depois do `Disconnect()` nosso é descartado (papel diferente do ativo).

**`FrontScreens.For(state, mapReady, returning)`**: `ConnectingToChar` com `returning` mostra `Loading`, não a lista de servidores (que piscaria). O `FrontController` passa `_flow.ReturningToCharacters`.

**`OwnLeave`** (`Uninarok.World`, em `WorldSession.Leave`): fachada do jogo para a interface, testável com cliente falso.

```csharp
public sealed class OwnLeave
{
    public bool RequestCharacterSelect();     // flow.RequestCharacterSelect
    public bool RequestQuit();
    public bool CanResurrect { get; }         // algum de 7621/6293/6316 em Inventory.CountOf, e morto
    public bool ResurrectInPlace();           // flow.RequestStandingResurrection
    public event Action Refused;              // FR-5
    public event Action QuitAccepted;
}
```

**`UiWorldBinder`** (World.UI) liga `Refused` a `Root.Dialogs.Message("Espere alguns segundos depois de lutar para sair.")` (o jogo segue; o diálogo só prende a interface) e `QuitAccepted` a `GameQuit.Run()`: `Application.Quit()` e, sob `#if UNITY_EDITOR`, `EditorApplication.isPlaying = false`. Sem confirmação ao sair (padrão do §1).

Erros: pedido fora de `InGame` é recusado com `Reject` (log de aviso, como os demais comandos do fluxo). Sem resposta do servidor, nada acontece e o jogador pode clicar de novo; não há prazo novo.

### 4.3 Opções de jogo e áudio: `GameOptions` (FR-8, FR-9, FR-10, FR-12, FR-13, FR-14)

```csharp
// Uninarok.World, World/Options/
public enum GameOption : byte { Effects, Shake, Miss, MonsterHp, NoCtrl, NoShift, ConfineMouse, FarZoom, MuteUnfocused }

public interface IGameOptionsPrefs { int Get(string name, int fallback); void Set(string name, int value); }

public sealed class GameOptions
{
    public const int MaxVolume = 127;
    public event Action Changed;                       // qualquer mudança, ou a leitura das prefs
    public void Load(IGameOptionsPrefs prefs);         // lê, prende a faixa, avisa; sem prefs vale só em memória
    public bool Get(GameOption option);
    public bool Toggle(GameOption option);             // devolve o novo estado
    public void Set(GameOption option, bool on);
    public bool IsOn(SoundChannel channel);   public void SetOn(SoundChannel channel, bool on);
    public int Volume(SoundChannel channel);  public void SetVolume(SoundChannel channel, int volume);  // 0..127, preso
    public void ResetGame();                           // Effects, Shake, Miss, MonsterHp ligados; NoCtrl, NoShift, ConfineMouse, FarZoom desligados
    public void ResetAudio();                          // canais ligados, volume 127, MuteUnfocused no padrão do SoundSettings (desligado)
}
```

- Padrões: FR-8 todos ligados, FR-9 e FR-10 desligados. Áudio: todos os canais ligados, 127 (a barra escala o volume de projeto de cada categoria, como o `SetSfx` de hoje).
- **Gravação na hora** a cada `Set*`, como as prefs de janela. `PlayerPrefsGameOptionsPrefs` (World.UI) usa o prefixo `Uninarok.Options.`; valor ilegível volta ao padrão com um `LogWarning`.
- **Migração:** ao ler uma chave nova ausente, `PlayerPrefsGameOptionsPrefs` lê a antiga de `Uninarok.chat.*` (`noctrl`, `effect`, `miss`, `bgm`, `sound`, `bgmVolume`, `sfxVolume`), para o jogador não perder o que já escolheu. `bgm`/`bgmVolume` viram o canal Música; `sound`/`sfxVolume`, o canal Efeitos.
- Dono: `WorldBootstrap.Options` (campo inicializado na declaração; existe antes de qualquer `Awake`). `WorldSession` recebe a mesma instância (`UseOptions`, chamado em `Connect`), de modo que `OwnChat.ApplyOptions` e a sessão sempre a leem.
- **Aplicadores** (cada um ouve `Changed` e relê só o que lhe cabe; nada aloca em regime):

| Opção | Quem aplica | Como |
|---|---|---|
| Effects | `WorldSession.ApplyOptions` | `SkillTimeline.Moments.EffectsEnabled` (já existe) |
| Miss | idem | `Timeline.ShowMiss` (já existe) |
| NoCtrl | idem | `Combat.NoCtrl` (já existe) |
| NoShift | idem | `SkillUse.NoShift` (novo, §4.7) |
| Shake | `WorldBootstrap` | `EffectSystem.ShakeEnabled` (§4.9) |
| MonsterHp | `WorldBootstrap` | `CombatOverlay.ShowMonsterHp` (§4.9) |
| FarZoom | `GameOptionsBinder` | `RoCamera.FarZoom` (§4.9) |
| ConfineMouse | `GameOptionsBinder` | `Cursor.lockState = Confined` com o app em foco |
| Áudio | `GameOptionsBinder` | `SoundSystem.SetChannel` e `Music.MuteWhenUnfocused` (§4.4) |

O `GameOptionsBinder.Awake` carrega as prefs e aplica o áudio e o cursor já na tela de login (FR-13). As opções que dependem de sessão (primeira linha da tabela) são reaplicadas por `WorldSession.UseOptions` e pelo `Changed`.

### 4.4 Áudio por categoria (FR-12)

```csharp
// Uninarok.Audio
public enum SoundChannel : byte { General, Music, Ambient, Effects, Units, Interface }

// SoundSystem
public static void SetChannel(SoundChannel channel, bool on, float volume01);   // substitui SetSfx
```

- `General` → `SoundCentre.SetMasterVolume(on ? volume : 0)`.
- `Music` → `IMusicPlayer.Enabled` e `Volume` (mantém o *fade* e o pedido atual da SPEC-0016).
- `Ambient` → `IAmbientPlayer.Volume` (0 quando desligado).
- `Effects`, `Units`, `Interface` → a categoria de `SoundSettings.Categories` cujo `SoundCategory.Id` é `effects`, `units`, `ui` (os assets de `Settings/Audio/Categories/` existem), a `entry.Volume * (on ? volume : 0)`. Categoria que falta no asset: o canal não faz nada e um `LogWarning` no primeiro uso.
- Mudança se ouve na hora: o `SetCategoryVolume` já escreve o mixer e avisa. Música desligada não toca nos efeitos (cada canal é independente).
- `/v` e `/sound` passam a agir só em **Efeitos** (spec FR-14); antes o `SetSfx` incluía ambiente e interface.
- `MuteUnfocused` → `SoundSystem.Music.MuteWhenUnfocused` (SPEC-0016 FR-6; já existe).

### 4.5 Vídeo: `VideoModel` (FR-11, FR-13)

```csharp
// Uninarok.World
public interface IScreenDriver
{
    IReadOnlyList<Vector2Int> Resolutions { get; }   // sem repetição, da menor à maior
    Vector2Int Current { get; }
    bool Fullscreen { get; }
    void Apply(Vector2Int size, bool fullscreen);
}

public interface IVideoPrefs { Vector2Int Size { get; set; } bool Fullscreen { get; set; } bool HasValue { get; } }

public sealed class VideoModel
{
    public VideoModel(IScreenDriver screen, IVideoPrefs prefs, float confirmSeconds = 15f);
    public IReadOnlyList<Vector2Int> Resolutions { get; }
    public int Selected { get; }  public bool Fullscreen { get; }     // o que a janela mostra
    public void Select(int index); public void SetFullscreen(bool on);
    public bool Dirty { get; }                  // escolha diferente da aplicada
    public bool Waiting { get; }                // aplicada e à espera da confirmação
    public float Remaining { get; }
    public void Apply();                        // guarda a anterior, aplica, começa o prazo
    public void Keep();                         // grava nas prefs, encerra o prazo
    public void Revert();                       // reaplica a anterior
    public bool Tick(float unscaledDeltaTime);  // true quando o prazo acabou e reverteu
    public void RestoreDefaults();              // a resolução do monitor, em janela? (D6): resolução atual do sistema, tela cheia
    public void ApplySaved();                   // no arranque: aplica as prefs, sem prazo
}
```

- `ScreenDriver` (World.UI): `Screen.resolutions` (distintas por largura e altura), `Screen.SetResolution(w, h, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed)`. No editor a chamada não muda a janela do Game view: vale o log e o modelo; a verificação de verdade é num *player*.
- Confirmação: a janela abre `Root.Dialogs.Confirm("Manter esta configuração de vídeo?")` ao `Apply`; **Esc** ou o prazo (o binder chama `Tick` por frame em tempo não escalado e `Dialogs.TryEscape()` quando acaba) revertem; OK mantém. Sem contagem regressiva na tela (a spec pede só o prazo).
- `ApplySaved` roda no `GameOptionsBinder.Awake`, ou seja, na tela de login.

### 4.6 O menu: `RestartPrompt`, `OwnLeave` e a view (FR-1, FR-2, FR-3, FR-4, FR-5, FR-6, FR-7)

O aviso de morte (SPEC-0011) vira o menu. A regra de morte (`IsOpen`, `Close`, `ReturnToSavePoint`, `ToggleByEscape` morto) **não muda**; entra o caso "vivo".

```csharp
// RestartPrompt (Uninarok.World), acréscimos
public bool IsDead { get; }                  // morto e sem fingir (o _dead de hoje)
public bool MenuOpen { get; }                // menu aberto à mão, só vivo e em jogo
public bool Visible { get; }                 // IsOpen || MenuOpen
public bool CanResurrect { get; }            // IsDead e um item de ressurreição (FR-7)
public bool ResurrectInPlace();              // OwnLeave
public void CloseMenu();                     // Continuar vivo
// ToggleByEscape(): morto, igual a hoje; vivo e em jogo, abre ou fecha MenuOpen.
// Update(now): fora de InGame ou morto, MenuOpen = false (a morte põe o aviso, que tem prioridade).
```

- `Changed` passa a disparar também com `MenuOpen`. `Update` marca `IsDead` mesmo com o aviso fechado.
- **Esc (FR-1).** Pilha atual (`UiWorldBinder` e binders): 0 cancelar mira, 1 menu de contexto, 5 diálogo, 8 conversa de NPC, 9 campo do chat, 10 janela da frente, 20 aviso. A ordem pedida põe o campo de texto antes da mira: o chat passa de **9 para -1** (`EscapePriority`). O resto fica, e o menu ocupa o 20 (o aviso de hoje). Um `Esc` consome só o primeiro que age. Teste fixa a ordem.
- **`RestartPromptView`** (nome mantido: a cena, os testes e a SPEC-0011 o referenciam) ganha os botões do UXML `RestartPrompt.uxml`:

| Botão (name) | Vivo | Morto | Ação |
|---|---|---|---|
| `open-game` Configurações do jogo | sim | sim | abre a janela de jogo |
| `open-video` Configurações de vídeo | sim | sim | idem, vídeo |
| `open-audio` Configurações de áudio | sim | sim | idem, áudio |
| `open-keys` Teclas de atalho | sim | sim | idem, atalhos |
| `save-point` Voltar ao ponto de retorno | não | sim | `ReturnToSavePoint` (existe) |
| `resurrect` Ressuscitar | não | só com `CanResurrect` | `ResurrectInPlace` |
| `char-select` Selecionar personagem | sim | sim | `Leave.RequestCharacterSelect` |
| `quit` Sair do jogo | sim | sim | `Leave.RequestQuit` |
| `close` Continuar | sim | sim | `CloseMenu` / `Close` |

  A visibilidade dos botões é decidida por classe USS (`restart-button--dead`, `restart-button--alive`) trocada no `Update` só quando muda; sem string por frame. O título muda (`Configurações do jogo` vivo; aviso de morte morto) com `Label.text` só na troca. Os botões de janela chamam `GameOptionsBinder.Open(OptionsWindow)`.
- **Mundo em marcha:** o menu é uma camada de UI (`ui-blocks-world`), sem pausar nada.
- `TryEscape` passa a comparar `Visible`, não `IsOpen`.
- Ressurreição fecha o aviso: já ocorre, pois `Update` põe `_open` falso ao levantar (SPEC-0011).

### 4.7 Opções no chat, atalho de controle e comandos (FR-9, FR-14)

- **`ChatOptions`** fica só com o que é do chat: `SkillFail` e `PublicTalk`. As demais (`NoCtrl`, `Bgm`, `Sound`, `Effect`, `Miss`, `BgmVolume`, `SfxVolume`) saem; o `ChatBinder.Awake` deixa de ler e aplicar áudio (isso é do `GameOptionsBinder`).
- **`GameCommands`** escreve em `session.Options` (`GameOptions`):

| Comando | Efeito | Aviso |
|---|---|---|
| `/effect` | `Effects` | "Efeitos de skill ligados/desligados" (como hoje) |
| `/quake` | `Shake` | "Tremor de tela ligado/desligado" |
| `/miss` | `Miss` | como hoje |
| `/monsterhp` | `MonsterHp` | "Barra de HP dos monstros ligada/desligada" |
| `/nc` e `/noctrl` | `NoCtrl` | como hoje |
| `/ns` e `/noshift` | `NoShift` | "Curar monstros sem Shift ligado/desligado" |
| `/bgm`, `/bv 0-127` | `Music` (liga/desliga, volume) | como hoje |
| `/sound`, `/v 0-127` | `Effects` (canal de áudio) | como hoje |

  Ficam em toda build. `/skillfail` e `/nm` seguem em `ChatOptions`. O `/nc` mudar a opção "na janela" decorre de a janela e o comando lerem o mesmo `GameOptions`; a janela aberta relê no `Changed`.
- **`OwnSkillUse.NoShift`** (novo): `UseOnUnit(id, shift)` passa `shift || NoShift` para `SkillRules.Allows`. Só afeta alvo monstro de skill de suporte.
- `OwnChat.ApplyOptions` (hoje lê `ChatOptions`) vira `WorldSession.ApplyOptions` e lê `GameOptions` para `NoCtrl`, `NoShift`, `Miss`, `Effects`, mais `ChatOptions.SkillFail`. É chamado no `Changed` e em `UseCombat`/`BeginMap`, como hoje.

### 4.8 Teclas de atalho: `KeyBindings` (FR-15, FR-16, FR-17, FR-18)

```csharp
// Uninarok.World, World/Keys/
public readonly struct KeyChord : IEquatable<KeyChord> { public readonly Key Key; public readonly bool Alt, Ctrl; /* Shift nunca */ }
public enum KeyTab : byte { Bars, Interface, Emotes }
public enum KeyAssign : byte { Assigned, Reserved, NeedsConfirmation }

public interface IKeyboardState                      // Keyboard.current por trás; falso nos testes
{
    bool WasPressedThisFrame(Key key);
    bool IsDown(Key key);
    bool Alt { get; }  bool Ctrl { get; }  bool Shift { get; }
    bool TryReadPressed(out Key key);                // a primeira tecla de ação (não modificadora) apertada neste frame
}

public interface IKeyBindingsPrefs { string Overrides { get; set; } }   // JSON só do que difere do padrão

public static class KeyActions                       // ids inteiros, ordem estável (a tabela é a fonte dos padrões e dos nomes)
{
    public const int Count = ...;
    public static int BarSlot(int i);                // 0..35: as quatro fileiras do teclado (SPEC-0020 FR-1)
    public static int BarFunction(int i);            // 0..8: F1..F9
    public const int BarCycle = ..., Status = ..., Equipment = ..., Inventory = ..., InventoryAlt = ...,
                     Skills = ..., Party = ..., Friends = ..., PartyConfig = ..., BasicInfo = ..., Options = ...,
                     EmoteList = ..., Macros = ..., RoomCreate = ..., ChatHeight = ..., ChatHide = ...,
                     ChatPageUp = ..., ChatPageDown = ..., Sit = ...;
    public static int Macro(int i);                  // 0..9: Alt+1 a Alt+0, aba Emotes
    public static KeyTab Tab(int action);
    public static string Title(int action);          // pt-BR, "Slot 1", "Janela de status"
    public static KeyChord Default(int action);
}

public sealed class KeyBindings
{
    public KeyBindings(IKeyBindingsPrefs prefs, IKeyboardState keyboard);
    public int Version { get; }                      // sobe a cada mudança; as vistas comparam
    public event Action Changed;
    public KeyChord Chord(int action);
    public string Label(int action);                 // "Alt+A", "F12", "1"; texto em cache, sem alocar por chamada
    public bool WasPressed(int action);              // tecla apertada neste frame e Alt/Ctrl exatamente como a combinação
    public static bool IsReserved(in KeyChord chord);
    public bool TryFindOwner(in KeyChord chord, int except, out int other);
    public KeyAssign Assign(int action, in KeyChord chord, bool takeFromOther = false);
    public void Reset(KeyTab tab);                   // FR-13: padrões da aba (a janela confirma antes)
    public bool TryCapture(out KeyChord chord);      // lê o teclado: Esc devolve false e cancela quem chama
}
```

- **Regras do `Assign`:** `IsReserved` → `Reserved`, nada muda. Combinação já usada por outra ação: sem `takeFromOther`, `NeedsConfirmation` (a janela pergunta com `Dialogs.Confirm`); com ele, a outra ação fica **sem tecla** ("—") e a nova assume. Gravação na hora (JSON em `Uninarok.Keys.Overrides`, só o que difere do padrão; `Key` guardado pelo nome).
- **Casamento (`WasPressed`):** a tecla `WasPressedThisFrame` e `Alt`/`Ctrl` iguais aos da combinação (casamento exato). Isso já descarta o AltGr (Ctrl+Alt) em atalhos de Alt, regra que cada binder repetia (`!AltAndCtrlPressed`). `Shift` é ignorado no casamento e **recusado** como parte da combinação (D4).
- **Captura (FR-16):** a janela marca a linha, chama `TryCapture` por frame; a primeira tecla de ação com os modificadores do momento vira a combinação; `Esc` cancela. Teclas só de modificador não contam.
- **Consumidores** (um por task, ver `tasks.md`): cada um troca `InputAction.WasPressedThisFrame()` por `Keys.WasPressed(id)` e mantém as demais travas (`ShortcutsAllowed`, `HotkeysAllowed`):

| Consumidor | Ações |
|---|---|
| `HotbarBinder` | `BarSlot(0..35)`, `BarFunction(0..8)`, `BarCycle`; deixa de usar `MapKeys` |
| `StatusBinder`, `EquipmentBinder`, `InventoryBinder` (duas), `SkillWindowBinder`, `PartyBinder` (três), `BasicInfoBinder` (`BasicInfo`) | janelas |
| `ChatBinder` | `EmoteList`, `Macros`, `RoomCreate`, `Macro(0..9)`, `ChatHeight`, `ChatHide`, `ChatPageUp`, `ChatPageDown` |
| `OwnInput` | `Sit` (recebe `Keys`) |
| `GameOptionsBinder` | `Options` (`Alt+O`, FR-18); a engrenagem da tela chama `RestartPromptView.TryEscape` (FR-2) |

- **Tooltips e rótulos (FR-17):** `HotbarTooltip` e o rótulo de tecla do slot usam `Keys.Label(BarSlot(i))`, e as vistas redesenham quando `Keys.Version` muda. `BasicInfoBinder` guarda a ação de cada botão do menu da tela e refaz `SetShortcut` com `Keys.Label` no `Changed`. A ajuda de `/chat` e `/emotion` usa `Label(RoomCreate)` e `Label(EmoteList)`.
- As ações `World/Menu` (`Esc`), `AttackModifier` (Ctrl), `TurnModifier` (Shift), `Walk`, `SkillCancel`, `Position`, `Dialog*` e `Enter` **não** são remapeáveis e ficam no `.inputactions`. As ações remapeadas saem do `.inputactions` na task de limpeza (depois do último consumidor).

### 4.9 Câmera, tremor, barra de HP (FR-8, FR-10)

- **`RoCamera.FarZoom`** (bool) e **`RoCameraSettings.FarMaxDistance`** (padrão 60; o normal é 40): `ClampDistance` usa `FarZoom ? FarMaxDistance : MaxDistance`. Desligar com a câmera além do normal faz a distância voltar suave ao máximo normal (o `Step` já amortece). O `RoCameraInput` não muda. `GameOptionsBinder` liga o `FarZoom` ao `GameOption.FarZoom`.
- **`EffectSystem.ShakeEnabled`** (estático, padrão verdadeiro, no `[AutoStaticsCleanup]` do sistema): `ShakePart.Tick` não emite o impulso quando falso, e cancela o ativo. O `WorldBootstrap` o aplica no `Changed` e no `Start`. Sem efeitos (`Effects` desligado) o tremor também some, pois o efeito de skill nem é pedido.
- **`CombatOverlay.ShowMonsterHp`** (bool, padrão verdadeiro): `DrawBars` pula as barras de monstros; a barra do próprio e as demais seguem.

### 4.10 Janelas de opções (FR-2, FR-11, FR-12, FR-13, FR-15, FR-16, FR-18)

Quatro `UiWindow` de `UiRoot.Windows` (SPEC-0018: arrastam, `Esc` fecha a da frente, `CloseAll` ao sair do jogo, posição lembrada), com ids `options.game`, `options.video`, `options.audio`, `options.keys`. Cada uma é um template UXML clonado no `Content`, como `MacroWindow`.

```csharp
// World.UI/Options/
public sealed class GameOptionsBinder : MonoBehaviour
{
    public WorldBootstrap World; public UiRoot Root; public UiWorldBinder Ui; public BasicInfoBinder BasicInfo;
    public VisualTreeAsset GameTree, VideoTree, AudioTree, KeysTree, KeyRowTree; public StyleSheet Style;
    public void Open(OptionsWindow window); public void Toggle(OptionsWindow window);
}
public enum OptionsWindow : byte { Game, Video, Audio, Keys }
```

- **Jogo:** `Toggle` (`Q<Toggle>`) por opção: efeitos, tremor, miss, barra de HP dos monstros, atacar sem Ctrl, curar sem Shift, prender mouse, zoom afastado. Botão **Padrão** → `Dialogs.Confirm` → `ResetGame`.
- **Vídeo:** `DropdownField` de resoluções (texto `1920 x 1080`), `Toggle` de tela cheia, botão **Aplicar** → `VideoModel.Apply` e o diálogo de §4.5; **Padrão** pede confirmação.
- **Áudio:** seis linhas (`Geral`, `Música`, `Ambiente`, `Efeitos`, `Unidades`, `Interface`), cada uma com `Toggle` e `Slider` 0-127 (`AudioRow` repetida no UXML, nomes `row-<canal>`), mais `Toggle` "Silenciar sem foco". Mudar um controle chama `SetOn`/`SetVolume` e se ouve na hora. **Padrão** pede confirmação.
- **Atalhos:** três abas (botões `tab-bars`, `tab-interface`, `tab-emotes`), uma `ScrollView` com as linhas da aba, e **Padrão** (da aba) com confirmação. Cada linha (`KeyRow.uxml`: ação, tecla, botão **Mudar**) é clonada da template; a lista é a de `KeyActions` da aba, **só com ações que o jogo tem** (o que existe na tabela). Linha em captura mostra "Pressione a tecla…". Resultado do `Assign`: `Reserved` → aviso de uma linha na janela; `NeedsConfirmation` → `Dialogs.Confirm("A tecla já é de <ação>. Trocar?")`.
- O menu da tela (SPEC-0025): `BasicInfo.Register(Options, () => Toggle(Game), ...)` e `Register(Shortcuts, () => Toggle(Keys), ...)`. O atalho do tooltip vem de `Keys.Label`.
- As janelas relêem o estado em `GameOptions.Changed` e `KeyBindings.Changed` (um `/nc` com a janela aberta atualiza a caixa). Sem alocação por frame com as janelas abertas: só trocam `value`/`text` quando o valor difere do já mostrado.
- Skin: `OptionsSkin` (ScriptableObject, como `ChatSkin`) só se a comparação com as imagens de referência pedir imagens do cliente; sem skin as janelas usam `Window.uss`. A primeira versão é só USS.

## 5. Threading e ciclo de vida

Satisfaz FR-1 a FR-18.

- Tudo na thread principal: pacotes chegam pela fila do fluxo (como hoje), `Screen`/`Cursor`/`PlayerPrefs`/UI Toolkit na `Update`. Nada novo em outra thread.
- `GameOptions`, `VideoModel` e `KeyBindings` nascem no `WorldBootstrap` (campos) e no `GameOptionsBinder.Awake`; sobrevivem a trocas de personagem e de mapa. A volta à seleção não os toca.
- Menu e janelas: o `WorldLeft` já fecha as janelas (`CloseAll`) e o menu fecha em `RestartPrompt.Update` fora de `InGame`. Uma captura de tecla em andamento é cancelada quando a janela de atalhos fecha. O prazo do vídeo corre em tempo não escalado e só enquanto o diálogo existe.
- Zero lixo por frame com menu e janelas parados: `RestartPromptView.Update` e as vistas só escrevem em elemento quando o valor muda; `Label` e rótulos de tecla vêm de cache; `TryCapture` percorre as teclas por índice, sem enumerador.

## 6. Plano de testes

Sem servidor. EditMode em `Tests/EditMode/World/` (`Uninarok.World.Tests`) e `Tests/EditMode/Networking/`; PlayMode em `Tests/PlayMode/World/UI/`. Nenhum teste precisa de dados externos; a conferência com o cliente original (visual) é manual do responsável.

| Teste | Cobre | Primeiro? |
|---|---|---|
| `QuitGamePacketTests`, `StandingResurrectionPacketTests`, `RestartAckPacketTests`, `DisconnectAckPacketTests` (tamanho e bytes) | §4.1 | sim (T1) |
| `NetworkFlowLeaveTests`: `RequestCharacterSelect` fora de `InGame` é recusado; `0x00B3` tipo 1 leva a `ConnectingToChar` com `ReturningToCharacters`, reconecta no `CharacterServer` e chega a `CharSelection`; `0x018B` 1 dispara `LeaveRefused` e o fluxo fica `InGame`; `0x018B` 0 dispara `QuitAccepted` | FR-3 a FR-5 | sim |
| `OwnLeaveTests`: `CanResurrect` com cada id da cadeia, sem item, vivo; `ResurrectInPlace` envia `0x0292` | FR-7 | sim |
| `RestartPromptMenuTests`: `Esc` vivo abre e fecha; `Esc` morto como antes; morrer com o menu aberto o troca pelo aviso; levantar fecha; fora de `InGame` fecha | FR-1, FR-2, FR-6 | sim |
| `GameOptionsTests`: padrões, `Toggle`, faixa 0-127, persistência (prefs falsa), leitura de chave ilegível, migração das chaves `Uninarok.chat.*`, `ResetGame` e `ResetAudio` | FR-8 a FR-10, FR-12, FR-13 | sim |
| `GameCommandsOptionsTests`: cada comando do §4.7 muda a mesma opção e devolve o aviso; `/bv 128` recusa | FR-14 | sim |
| `OwnSkillUseNoShiftTests`: suporte em monstro só com Shift ou com a opção | FR-9 | sim |
| `VideoModelTests`: aplicar guarda a anterior; `Keep` grava; `Revert` e prazo de 15 s revertem; `Tick` sem aplicar não faz nada; `ApplySaved` | FR-11, FR-13 | sim |
| `KeyBindingsTests`: padrões iguais aos de hoje (tabela fixa); `WasPressed` exato em Alt/Ctrl e AltGr; `IsReserved`; conflito pede confirmação e a outra fica sem tecla; `Reset(tab)`; persistência e leitura de JSON ilegível; `Label` sem alocar | FR-15 a FR-17 | sim |
| `EscapeOrderPlayTests`: campo do chat, mira, janela, menu, na ordem do FR-1 (uma ação por `Esc`) | FR-1 | |
| `GameMenuViewPlayTests`: botões por estado (vivo, morto, morto com token); `Continuar` e `Esc` fecham; recusa mostra o aviso | FR-2, FR-5 a FR-7 | |
| `AudioChannelsTests` (em `Uninarok.Audio.PlayTests`, com `FakeSoundCentre`/mixer falso): cada canal escala só a sua categoria; música desligada não muda efeitos | FR-12 | |
| `OptionsWindowsPlayTests`: caixas refletem `GameOptions`; `/nc` atualiza a caixa; **Padrão** só depois de confirmar; volume muda o canal | FR-8, FR-12, FR-13, FR-14 | |
| `KeysWindowPlayTests`: captura, `Esc` cancela, reservada recusada, conflito confirma; slot 1 remapeado usa a skill (`HotbarBinder`); o tooltip mostra a tecla nova | FR-15 a FR-17 | |
| `AltOptionsPlayTests`: `Alt+O` abre e fecha; a opção do menu da tela e o atalho abrem a mesma janela | FR-18 | |
| `ConsumerKeyTests` (um por binder): a tecla padrão e a remapeada abrem a janela; a antiga deixa de abrir | FR-17 | |
| `RoCameraFarZoomTests` (EditMode, `Uninarok.CameraRig.Tests`): `FarZoom` amplia o limite; desligar volta ao limite normal | FR-10 | sim |
| `ShakeGateTests`, `MonsterHpGateTests`: `ShakeEnabled` falso não emite impulso; `ShowMonsterHp` falso não desenha barra de monstro | FR-8 | |
| `MenuIdleAllocationTests`: menu e as quatro janelas abertos e parados, N frames, 0 bytes (`GC.GetAllocatedBytesForCurrentThread`) | critério de sucesso | |

Primeiros (test-first): pacotes, fluxo, `OwnLeave`, `RestartPrompt`, `GameOptions`, comandos, `VideoModel`, `KeyBindings`, `NoShift` e `FarZoom`: lógica pura. As views e a captura de tecla são testadas depois do código.

Manual (responsável), num Hercules local em build de release: sair do jogo e selecionar personagem (inclusive logo depois de apanhar, para ver o aviso), morrer e voltar ao ponto de retorno, ressuscitar com o Token de Siegfried, mudar volume, resolução e uma tecla, reabrir e ver tudo guardado; comparar as janelas com as imagens de referência.

## 7. Migração e compatibilidade

- **Prefs antigas:** as opções movidas do chat (`Uninarok.chat.noctrl` etc.) são lidas como padrão das novas chaves (§4.3). Nada é apagado.
- **`ChatOptions` perde membros públicos** (`NoCtrl`, `Bgm`, `Sound`, `Effect`, `Miss`, `BgmVolume`, `SfxVolume`); os testes de SPEC-0022 que os usam (`ChatCommandsTests`, `OwnChat` options) passam a usar `GameOptions` na mesma task.
- **`SoundSystem.SetSfx`** é removido, trocado por `SetChannel`; único chamador era o `ChatBinder`.
- **Teclas:** os padrões são exatamente os de hoje (teste fixa a tabela). As ações remapeáveis saem do `.inputactions` só na task final; até lá os dois caminhos convivem sem conflito, pois cada consumidor lê de um só.
- **Pacotes:** `RESTART.md` perde o "não enviado" do tipo 1; `INDEX.md` ganha os quatro pacotes.
- O aviso de morte da SPEC-0011 mantém o comportamento (testes de SPEC-0011 seguem verdes); o texto dos botões muda para pt-BR.
- **Dependências:** `Uninarok.World` → `Unity.InputSystem` (asmdef); `Uninarok.World.Tests` idem. `RoCameraSettings` ganha um campo serializado (`FarMaxDistance`, padrão 60) sem tocar os valores existentes.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | `GameOptions` único, no `WorldBootstrap`, lido por comandos, janelas e aplicadores. | Manter `ChatOptions` e espelhar nas janelas (duas fontes e a janela não veria o `/nc`); `static` global (testes sujam uns aos outros). |
| D2 | A tela de `Esc` reaproveita `RestartPrompt` e `RestartPromptView` (nomes mantidos). | Criar `GameMenu` à parte (a spec §6 veda um segundo aviso; haveria dois estados de morte); renomear a classe (churn na cena e nos testes sem ganho). |
| D3 | `KeyBindings` próprio, lendo o teclado por `IKeyboardState`; as ações remapeáveis saem do `.inputactions`. | *Rebinding* do Input System: não troca tecla simples por combinação sem mexer nos índices que o `HotbarBinder` usa, e o rótulo do tooltip viria de outra fonte. Ver §1. |
| D4 | Reservadas: `Esc`, `Enter`, `NumpadEnter`, `Space`, `Up`, `Down` (conversa de NPC), teclas só de modificador, `Shift` em qualquer combinação, `Tab`, `PrintScreen`, `F11`. Só `Alt` e `Ctrl` como modificadores. | Deixar `Shift` livre (colide com virar e com curar monstros); deixar `F11` livre (HUD de dev). Lista a conferir pelo responsável (spec §6). |
| D5 | Ao reconectar da seleção, o fluxo usa `ConnectingToChar` com a marca `ReturningToCharacters` (e a tela de carregamento). | Estado novo `FlowState.LeavingMap` (toca todo `switch` sobre o estado); fingir `ServerSelection` (apaga a lista de personagens que o servidor reenvia). |
| D6 | **Padrão** do vídeo: a resolução atual do monitor em tela cheia. O original não tem essa opção. | Janela 1280x720 fixa (some em monitor pequeno). |
| D7 | Confirmação de vídeo por `Dialogs.Confirm` e prazo no binder; o fim do prazo responde `TryEscape`. Sem contagem na tela. | Janela própria com contagem (mais UXML sem exigência da spec). |
| D8 | `/v` e `/sound` mexem só em Efeitos; antes mexiam em todas as categorias de som menos música. | Manter o "todas": contradiz o FR-14 e o FR-12 (cada canal independente). |
| D9 | Chat `EscapePriority` 9 → -1 para o campo de texto sair antes da mira (FR-1). | Deixar em 9: com mira armada e campo focado o `Esc` cancelaria a mira primeiro. |
| D10 | Migração por leitura das chaves antigas. | Perder as escolhas guardadas pelo SPEC-0022. |

## 9. Riscos

- **PIN de novo na volta à seleção:** o char-server pede o PIN a cada entrada (SPEC-0023). O jogador vê o portão de PIN ao trocar de personagem; é o que o fluxo faz hoje e o original também faz, mas a spec não diz.
- **Reautorização do char-server (H1):** a volta depende de o char-server aceitar o `CH_ENTER` com os mesmos códigos da sessão. Conferido na leitura do Hercules, não numa captura; a task de fluxo fecha com teste contra o servidor local (manual).
- **Resolução no editor:** o Game view ignora `Screen.SetResolution`; só um *player* mostra o efeito. Os testes cobrem o modelo e o driver falso.
- **Diálogo de vídeo e o prazo:** se outro diálogo abrir por cima e for o topo quando o prazo acabar, o `TryEscape` responde o errado. Mitigação: o prazo só chama `TryEscape` se o diálogo do vídeo ainda for o topo; senão reverte direto (`Revert`) e fecha o diálogo do vídeo.
- **Colisão de teclas:** um padrão que hoje convive por ser lido por consumidores distintos (por exemplo `Alt+H` e algum atalho de dev) passa a ser um conflito explícito. O teste fixa a tabela de padrões sem repetição.
- **Volume de ambiente e interface:** `/v` deixa de afetá-los; jogador que contava com o `/v` baixo para calar a interface precisa da janela de áudio.
- **Volume de projeto por categoria:** o canal escala o `entry.Volume` do `SoundSettings`; um asset sem a categoria deixa o canal mudo de efeito (aviso no log).
- Refatoração em vários binders no mesmo ciclo: uma task por consumidor, teste do consumidor primeiro, para cada commit deixar o jogo funcionando.

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | §2, §4.6 (pilha do `Esc`, D9), §6 (`EscapeOrderPlayTests`), §8 D9 |
| FR-2 | §2, §4.6, §4.10, §6 |
| FR-3 | §1 (H1), §4.1, §4.2, §5, §6, §9 |
| FR-4 | §1 (H2), §4.1, §4.2, §6 |
| FR-5 | §1 (H3), §4.2, §4.6, §6 |
| FR-6 | §4.6, §6 |
| FR-7 | §1 (H4), §4.1, §4.2, §4.6, §6 |
| FR-8 | §4.3, §4.7, §4.9, §4.10, §6 |
| FR-9 | §4.3, §4.7, §4.10, §6 |
| FR-10 | §4.3, §4.9, §4.10, §6 |
| FR-11 | §4.5, §4.10, §6, §8 D6 e D7, §9 |
| FR-12 | §4.3, §4.4, §4.10, §6, §8 D8 |
| FR-13 | §4.3, §4.5, §4.8, §4.10, §7, §8 D10 |
| FR-14 | §4.7, §6, §7 (docs) |
| FR-15 | §4.8, §4.10, §6 |
| FR-16 | §4.8, §4.10, §6, §8 D4 |
| FR-17 | §4.8, §6, §8 D3 |
| FR-18 | §4.8, §4.10, §6 |
