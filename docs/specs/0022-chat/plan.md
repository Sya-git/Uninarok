# PLAN-0022: Chat e comunicação entre jogadores

| Implements | [spec.md](spec.md) | Status | Implementing | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: [ONDA-1](../ONDA-1.md) (normativo para as peças compartilhadas), [PLAN-0018](../0018-ui-windows/plan.md), [PLAN-0020](../0020-hotbar/plan.md) §4.8. Pacotes: [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md). Caminhos relativos a `Uninarok-client/Assets/`.

## 1. Restrições e premissas

Base para todos os FRs.

- A base do ONDA-1 §0 e os PLANs 0021, 0023, 0026 e 0028 estão implementados antes deste. A primeira tarefa confere os nomes reais; diferença é anotada no §8 antes do código.
- UI Toolkit no `UiRoot`. Unity API só na thread principal. Nenhuma biblioteca nova. Texto no fio: Windows-1252 (`WireText`).
- **Ids de mensagem (conferido no `Hercules-2026.09`):** o id enviado pelo servidor é o **índice da linha, base 0**, do `msgstringtable_ml.csv`.
  - `clif.cpp` 10620-10633: `0x0291` leva o índice base 0; ids em `messages_main.h`.
  - Amostras (linha do arquivo = id + 1): `0x34` excesso de peso, `0x297` sentado, `0x627` `MSI_SKILL_FAIL`, `0xD92` presença; 159 a 165 são as recusas de habilidade básica.
  - A `ClientMessageTable` precisa contar **toda** linha do arquivo. O `RoMsgStringTable` de hoje pula linhas vazias e células ilegíveis (o arquivo atual não tem linha vazia).
  - Id fora da tabela: `[msg N]` e um `Log`.
- Os nomes dos comandos de emote vêm do mesmo arquivo (linhas `MSI_EMOTION_*`, por exemplo `/!`, `/?`, `/ho`).
- **Fatos do Hercules usados:**

| # | Fato | Onde |
|---|---|---|
| H1 | A fala precisa começar com `nome : `, byte a byte; texto com 13 espaços seguidos é descartado em silêncio | `clif.cpp` 10768-10850 |
| H2 | Em sala, a fala pública vai só aos membros (`0x008D`) e volta a quem falou (`0x008E`) | `clif.cpp` 12042-12064 |
| H3 | Quem cria a sala não recebe o `0x00D7` dela | `chat.cpp` 122-133 |
| H4 | Recusa de emote, sentar e sala chega como recusa da skill 1 com `BType` 1, 2, 3; o intervalo de emote usa o mesmo `BType` 1 | `clif.cpp` 12132-12158, 13009-13019 |
| H5 | Em sala o servidor também barra pegar item e usar skill (`pc_cant_act` inclui `chat_id`) | `pc.h` 734 |
| H6 | Cores dos `0x02C1`, `0x09CD`, `0x0A6F` e `0x0ADB` vêm em BGR; a do `0x01C3` vem como o comando escreveu (a conferir ao vivo com `@kamic`) | `clif.cpp` 6557-6572, 9632-9654 |

- **Regras que cruzam com os outros planos:**
  - Com um diálogo de NPC aberto, `Enter`, `Espaço` e setas vão ao diálogo, mesmo com o campo principal do chat focado; campos de 1:1 e sala ficam com as teclas (FR-33).
  - A trava de conversa (0028 FR-8) impede andar, atacar, pegar item e usar skill. A trava de sala vale pela mesma checagem, como o servidor (H5).

## 2. Arquitetura

Satisfaz FR-1 a FR-37.

```mermaid
flowchart LR
    Srv["servidor"] --> Chat["OwnChat<br/>(pacotes, sussurro, emote)"]
    Srv --> Rooms["OwnChatRooms"]
    Ev["WorldSession: ItemAdded, PickupRefused,<br/>ExpGained, SkillEvent, OwnStatus"] --> Chat
    Chat --> Log["ChatLog<br/>abas × 400 linhas"]
    Field["campo de mensagem, macros"] --> Submit["OwnChat.Submit"]
    Submit --> Cmd["ChatCommands"]
    Submit -- "fala, @, #, sussurro" --> Srv
    Cmd -- "desconhecido" --> Dev["IChatCommandSource<br/>(só dev)"]
    Binder["ChatBinder"] --> Log
    Binder --> Views["janela, 1:1, sala, placas,<br/>balões, emotes, anúncio"]
    Rooms -- "SetLock(ChatRoom)" --> Own["OwnCharacter"]
    Input["OwnInput (0021):<br/>clique direito em jogador"] --> Menu["PlayerMenu"]
    Menu -- "Conversa 1:1" --> Views
    Menu -- "Bloquear" --> Submit
```

- Regras em `Uninarok.World` (testáveis sem cena); vistas e teclado em `Uninarok.World.UI`.
- As outras specs não chamam o chat: ele deriva as linhas dos eventos (ONDA-1 §3).
- `WorldSession` só cria, registra e zera `OwnChat` e `OwnChatRooms` (ONDA-1 §6).

## 3. Assemblies e arquivos

Satisfaz FR-1 a FR-37. Nenhum assembly novo.

| Assembly | Arquivo (sob `Scripts/`) | Conteúdo |
|---|---|---|
| `Uninarok.Networking` | `Networking/Runtime/Packets/{In,Out}/Map/`, `PacketIds.cs` (`WireText` de texto variável já vem da 0028) | §4.1 |
| `Uninarok.World` | `World/Chat/` (novo): `OwnChat`, `OwnChatRooms`, `ChatLog`, `ChatLine`, `ChatCommands`, `GameCommands`, `ChatOptions`, `IChatPrefs`, `IChatCommandSource`, `ChatMessageIds` | §4.2 a §4.4, §4.9 |
| | `WorldSession.cs`, `OwnCharacter.cs` (`Bingbing`), `Combat/OwnStatus.cs` (zeny), `Combat/CombatTimeline.cs`, `Skills/{SkillTimeline,SkillMoments,SkillEvent}.cs` | §4.2, §4.9 |
| `Uninarok.UI` | `UI/UiContextMenu.cs` (novo), `UiKeyboard` (da 0023: `Held`) | §4.5 |
| `Uninarok.World.UI` | `World/UI/Chat/` (novo): `ChatBinder`, `ChatWindowView`, `ChatFieldKeys`, `WhisperWindows`, `AnnouncementView`, `BalloonsView`, `EmoteView`, `EmoteListWindow`, `MacroWindow`, `RoomCreateWindow`, `RoomWindow`, `RoomPlatesView`, `PlayerMenu`, `ChatSkin`, `ChatEmotes`, `ChatSettings`, `PlayerPrefsChatPrefs`; o asmdef passa a referenciar `Uninarok.Audio` | §4.6 a §4.8, §4.11 |
| | `UiWorldBinder.cs`, `HotbarBinder.cs`, `SkillWindowBinder.cs`, binder do inventário (0026), `Npc/NpcDialogBinder.cs` (0028) | §4.5 |
| `Uninarok.World.View` | `World/View/WorldInputActions.inputactions`, `World/View/OwnInput.cs` (clique direito em jogador) | §4.5, §4.11 |
| `Uninarok.Audio` | `IMusicPlayer`, `MusicPlayer`, `SoundSystem`, `Testing/FakeMusicPlayer` | §4.9 |
| `Uninarok.World.Dev` | remove `DevMessages`; `DevCommandLine` sem interface; teclas dos HUDs (`WorldDebugView` e demais) | §4.10 |
| `Uninarok.RoImport.Editor` | `Editor/RoImport/Editor/Ui/RoChatSkinImporter.cs` (novo); `RoEmoteTable` (pares ET → mensagem) | §4.6, §4.8 |
| Assets | `UI/Chat.uss`; `Data/UI/{ChatSkin,ChatEmotes,ChatSettings}.asset`; cena `Bootstrap` (`ChatBinder`) | |

## 4. Contratos

### 4.1 Pacotes (FR-8, FR-10, FR-12, FR-13, FR-14, FR-18, FR-20, FR-23 a FR-27)

Um arquivo e um doc por pacote; `PacketIds` e `INDEX.md` na posição do id. Todos são cold (alocam texto).

| Recebidos | Nome | Tam. |
|---|---|---|
| `0x008D` | `UNIT_MESSAGE` (id, texto) | var |
| `0x008E` | `OWN_MESSAGE` (existe; passa a ler Windows-1252) | var |
| `0x009A`, `0x01C3` | `BROADCAST`, `BROADCAST_COLOR` | var |
| `0x00C0`, `0x00C2` | `EMOTION`, `USER_COUNT` | 7, 6 |
| `0x00D1`, `0x00D2`, `0x00D4` | `WHISPER_IGNORE_ACK`, `WHISPER_IGNORE_ALL_ACK`, `WHISPER_IGNORE_LIST` | 4, 4, var |
| `0x09DE`, `0x09DF` | `WHISPER` (charId, nome 24, admin, texto), `WHISPER_ACK` (resultado, id) | var, 7 |
| `0x00D6`, `0x00DA` | `ROOM_CREATE_ACK`, `ROOM_JOIN_REFUSED` | 3, 3 |
| `0x00D7`, `0x00D8`, `0x00DF` | `ROOM_ENTRY`, `ROOM_REMOVE`, `ROOM_CHANGE` | var, 6, var |
| `0x00DB`, `0x00DC`, `0x00DD`, `0x00E1` | `ROOM_JOINED`, `ROOM_MEMBER_ENTRY`, `ROOM_MEMBER_EXIT`, `ROOM_ROLE_CHANGE` | var, 28, 29, 30 |
| `0x0291`, `0x07E2`, `0x07E6`, `0x02C2`, `0x0A6F`, `0x09CD` | `TABLE_MESSAGE` e variantes `_VALUE`, `_SKILL`, `_TEXT`, `_TEXT_COLOR`, `_COLOR` | 4, 8, 8, var, var, 8 |
| `0x02C1`, `0x0ADB` | `COLOR_MESSAGE` (id, cor, texto), `SERVICE_MESSAGE` | var |

| Enviados | Nome | Tam. |
|---|---|---|
| `0x00F3` | `GLOBAL_CHAT` (existe; passa a escrever Windows-1252) | var |
| `0x0096` | `WHISPER_SEND` (nome 24, texto) | var |
| `0x00BF`, `0x00C1` | `EMOTION_REQUEST`, `USER_COUNT_REQUEST` | 3, 2 |
| `0x00CF`, `0x00D0`, `0x00D3` | `WHISPER_IGNORE`, `WHISPER_IGNORE_ALL`, `WHISPER_IGNORE_LIST_REQUEST` | 27, 3, 2 |
| `0x00D5`, `0x00DE` | `ROOM_CREATE`, `ROOM_CHANGE_REQUEST` (limite, tipo, senha 8, título) | var |
| `0x00D9`, `0x00E0`, `0x00E2`, `0x00E3` | `ROOM_JOIN`, `ROOM_OWNER_REQUEST`, `ROOM_KICK`, `ROOM_LEAVE` | 14, 30, 26, 2 |

- Texto variável usa `WireText.ReadString(ReadOnlySpan<byte>)` e `WireText.WriteString(ref PacketWriter, int wireBytes, string)`, da 0028 (`wireBytes` inclui o NUL; fora do 1252 vira `?`). `FixedString512Bytes` não comporta 254 caracteres acentuados.
- `0x009A`: o prefixo de 4 bytes `blue`, `ssss` ou `micc` é lido como cor e retirado do texto.

### 4.2 `OwnChat` e `ChatLog` (FR-4, FR-6 a FR-8, FR-10, FR-12 a FR-16, FR-18, FR-29, FR-30)

```csharp
// Uninarok.World.Chat
[Flags] public enum ChatCategory : byte { None = 0, Talk = 1, Whisper = 2, Notice = 4, Item = 8, Exp = 16, SkillFail = 32 }
public enum ChatKind : byte { OwnTalk, Talk, Whisper, Notice, Gain, Error }
public sealed class ChatLine
{
    public ChatKind Kind; public ChatCategory Category;   // None: entra em todas as abas
    public string Text; public uint? Color; public bool Markup;   // Markup só para texto do servidor
}
public sealed class ChatTab { public string Name; public ChatCategory Filter; /* anel de 400 linhas */ }
public sealed class ChatLog
{
    public const int MaxLines = 400, MaxTabs = 6;
    public IReadOnlyList<ChatTab> Tabs { get; }
    public void Add(ChatLine line);
    public bool AddTab(string name); public bool RemoveTab(int i);   // a última não sai
    public event Action<int, ChatLine, bool> Added;                 // aba, linha, descartou a mais antiga
    public void ClearLines();                                       // abas e filtros ficam
}

public sealed class OwnChat
{
    public ChatLog Log { get; }  public ChatCommands Commands { get; }  public ChatOptions Options { get; }
    public void Submit(string line, string whisperTo);
    public IReadOnlyList<string> RecentTargets { get; }             // 10, da sessão
    public void RequestEmote(int emotionType);
    public void UseTexts(Func<int, string> message, Func<uint, bool, string> itemName);
    public void UseJokeLines(IReadOnlyList<string> frost, IReadOnlyList<string> scream);   // FR-29; o ChatBinder passa as listas
    public event Action<uint, string> Spoke;                        // unidade, texto: balão
    public event Action<string, ChatLine, bool> Whispered;          // nome, linha, recebido
    public event Action<uint, int> Emoted;
    public event Action<string, uint> Announced;                    // texto, cor
    internal void Register(Subscriptions s); internal void Reset();
}
```

- **Roteamento de `Submit`:** vazio não faz nada; `@` e `#` vão por `Own.Command` (FR-16); `/` vai a `ChatCommands`; com destinatário, `WHISPER_SEND`; o resto é fala (`Own.Command`, que já monta `nome : texto`). Sequências de 13 ou mais espaços são reduzidas a 12 (H1).
- **Fala recebida:** `0x008D` vira linha `Talk` e `Spoke(id)`. `0x008E` que começa com `NomePróprio : ` é `OwnTalk` com balão no próprio; o resto é `Notice` (FR-9, FR-13). `0x02C1` com id diferente de 0 também dá balão.
- **Em sala** (`Rooms.Current != null`): `0x008D` de membro e `0x008E` de fala própria vão para a janela da sala; o resto segue no chat (H2).
- **Sussurro:** o `WHISPER_ACK` não traz o nome; `OwnChat` guarda uma fila de destinos enviados e descarta os com mais de 5 s (autotrade responde sem ack). Destinos `#canal` e `NPC:` não entram. Resultado 0 mostra `( Para Nome ) : texto`; 1, 2 e 3 mostram offline, ignora você e bloqueia todos (FR-10).
- **Ignorados (FR-12):** nada é guardado no computador. `/ex` sozinho pede o `0x00D3` e lista a resposta.
- **Ganhos e falhas (FR-15):**

| Origem | Linha | Categoria |
|---|---|---|
| `ItemAdded` (0021) | nome (`ItemDatabase.Name`) e quantidade | `Item` (filtro "itens e zeny") |
| `OwnStatus.ZenyChanged` (só aumento) | zeny obtido | `Item` |
| `ExpGained` (só valor positivo) | EXP de base ou de classe | `Exp` |
| `Combat.PickupRefused` (0021) | mensagem `PickupMessages.MessageId(result)`, o mesmo texto do aviso | `Item` |
| `SkillEvent` `Refused` | texto de `SkillDatabase`; skill 1: mensagem `159 + BType` | `SkillFail` |

- **Zeny:** `OwnStatus` ganha `Zeny`, lido do `CharInfo.Zeny`, dos `0x00B0`/`0x0ACB` (variável 20) e o evento `ZenyChanged(long antes, long depois)`. Só o ganho por pacote gera linha, nunca a carga inicial.
- **Skill 1:** `SkillEvent` ganha `BType`; para a skill 1 o `SkillTimeline.OnRefused` não cancela o cast nem põe rótulo (hoje um emote recusado cancelaria o cast na tela).
- **Piada Congelante e Escândalo (FR-29):** `SkillEvent` `Used` do próprio com skill 318 ou 326 sorteia uma fala da lista recebida por `UseJokeLines` e a envia como fala. Lista nula ou vazia: nada. As listas são os campos `FrostJokeLines`/`ScreamLines` do `ChatSettings` (`Uninarok.World.UI`), preenchidos pelo responsável. `OwnChat` (`Uninarok.World`) não conhece o asset: o `ChatBinder` chama `UseJokeLines` junto com `UseTexts`, e o `Reset()` não apaga as listas.
- **`/savechat` (FR-30):** escreve a aba atual, sem marcação, em `Application.persistentDataPath/chat/chat-yyyyMMdd-HHmmss.txt` e mostra o caminho; falha de escrita vira linha `Error`.
- `Reset()` (no bloco de `OnStateChanged`, `state != ConnectingToMap`) limpa linhas, fila e destinatários: a troca de mapa mantém o histórico (FR-1).

### 4.3 `OwnChatRooms` (FR-23 a FR-28)

```csharp
public sealed class RoomInfo { public uint ChatId, OwnerId; public ushort Limit, Users; public byte Type; public string Title; }
public sealed class RoomSession { public RoomInfo Info; public IReadOnlyList<(string Name, bool Owner)> Members; public bool IsOwner; }
public sealed class OwnChatRooms
{
    public IReadOnlyDictionary<uint, RoomInfo> Plates { get; }   // por chatId
    public RoomSession Current { get; }
    public int Version { get; }
    public bool Create(string title, int limit, bool isPublic, string password);
    public bool Join(uint chatId, string password);
    public bool Change(string title, int limit, bool isPublic, string password);
    public bool PassOwner(string name); public bool Kick(string name); public bool Leave();
    public event Action MemberEntered;
    internal void Register(Subscriptions s); internal void ClearMap(); internal void Reset();
}
```

- `Create` valida título 1 a 36, limite 2 a 20 e senha até 8, e guarda o pedido: o `0x00D6` 0 monta `Current` com o próprio como dono (H3). 1 e 2 viram linha de erro.
- **Recusas de criar (FR-23):** habilidade básica e NPC perto chegam como recusa da skill 1 (§4.2); mapa e área proibidos chegam como `0x008E` e já aparecem.
- **Entrar (FR-25):** `0x00DB` monta `Current` com os dados da placa; `0x00DA` 0, 1, 2, 4 a 7 viram o motivo (cheia, senha, expulso, zeny, nível baixo, nível alto, classe).
- **Dentro (FR-26, FR-27):** `0x00DC`, `0x00DD`, `0x00DF` e `0x00E1` atualizam membros, título e dono, com aviso de entrada e saída. `0x00DD` com o próprio nome zera `Current` (avisa se expulso).
- **Trava (FR-28):** `Current` passa de nulo a não nulo: `Own.SetLock(ActionLock.ChatRoom, true)`; e o inverso. `ClearMap` e `Reset` soltam a trava.
- **Placas velhas (D15, D16):** `WorldSession.EndMap` chama `ClearMap`, logo depois de `NpcDialog.Close()`; assim vale também para o teleporte no mesmo servidor de mapa, que não passa por `World.MapChanged(null)`. `UnitGone(unitId)` apaga as placas daquele dono quando a unidade sai da vista (menos morte) e quando um jogador que não estava no modelo aparece. A limpeza na entrada vale só para jogadores: para NPC, o `0x00D7` chega antes do pacote de entrada.
- **Som de entrada (FR-37):** `MemberEntered` sai só no `0x00DC` de outra pessoa (nunca na lista recebida ao entrar, `0x00DB`). O `ChatBinder` o assina e toca `ChatSettings.ButtonSound` (§4.6); `OwnChatRooms` não toca som nem conhece o `ChatSettings`.

### 4.4 Comandos (FR-12, FR-16 a FR-19, FR-21, FR-30, FR-32)

```csharp
public sealed class ChatCommands
{
    public void Add(string name, string help, Func<string, string> run, params string[] aliases);  // resposta ou null
    public bool TryRun(string name, string arguments, out string reply);
    public IEnumerable<(string Name, string Help)> All { get; }                                    // /help
}
public interface IChatCommandSource   // implementado só por ferramentas de dev
{
    bool TryRun(string line, out string reply);
    event Action<string> Replied;
}
```

- `GameCommands.Register` (toda build): `/ex /in /exall /inall /sit /doridori /bangbang /bingbing /where /who /w /help /h /noctrl /nc /bgm /sound /effect /miss /skillfail /nm /bv /v /bm /battlemode /emotion /chat /savechat` e um por emote de `ChatEmotes`.
- `/bingbing`: `OwnCharacter.Bingbing()`, corpo um passo anti-horário, cabeça reta (FR-17).
- `/where`: mapa do `SessionContext` e célula da entidade própria, sem pacote. `/who`: `0x00C1`; a resposta `0x00C2` vira linha.
- **Desconhecido:** tenta os `IChatCommandSource` do objeto do `WorldBootstrap` (`GetComponents`, só quando chega um comando); sem resposta, aviso e nada é enviado (FR-18). No release não há nenhum.
- Todo liga e desliga responde com o novo estado; `/bv` e `/v` fora de 0 a 127 respondem o uso.

### 4.5 Teclado (FR-2, FR-3, FR-31 a FR-34)

```csharp
// UiWorldBinder
public bool ShortcutsAllowed { get; }   // Alt, Ctrl, F, Insert, Esc: vale com um campo ui-chat-field focado
public bool HotkeysAllowed { get; }     // letras e números: ShortcutsAllowed, sem campo focado e sem LettersReserved
public Func<bool> LettersReserved { get; set; }   // o ChatBinder liga no modo sempre focado
// UiRoot.Keyboard (0023), acréscimo
public bool Held { get; }               // há Capture() ativo; Captured continua incluindo campo focado
```

- `ShortcutsAllowed` = em jogo, `Input.InputEnabled`, sem `Held` e (nenhum campo focado ou o focado tem `ui-chat-field`). O `Esc` mantém a regra da 0023: com diálogo aberto é despachado mesmo com `Held`.
- Os campos de 1:1 e sala têm também a classe `ui-chat-field--aux`. Com um deles focado, o `NpcDialogBinder` (0028) não consome `Enter`, `Espaço` nem setas (FR-33): esta spec acrescenta a condição.
- **Migração:** `Alt+S`, `Alt+E`/`Ctrl+E` e `F12` passam a `ShortcutsAllowed`; letras e números da barra ficam em `HotkeysAllowed`.
- **AltGr:** atalho com `Alt` é ignorado se `Ctrl` também estiver apertado, e vice-versa (no ABNT2, `AltGr+Q` é `/`).
- **F1 a F9 (FR-34):** ação nova `World/HotbarFunction` (nove bindings, `PassThrough`, índice = slot 0..8 da barra 0); o `HotbarBinder` a lê com `ShortcutsAllowed` e sem `Alt`/`Ctrl`.
- **Ações novas no mapa `World`:** `ChatHeight` (F10), `ChatScroll` (PageUp, PageDown), `ChatPanels` (L, M, C), `Macro` (1 a 0), `HotbarFunction`. Modificadores lidos de `Keyboard.current` (D6 do PLAN-0020): `Alt+F10` esconde; `Alt+L`, `Alt+M`, `Alt+C`, `Alt+1` a `Alt+0`.
- **`Enter`** (pilha `UiRoot.Keyboard.Submit`, prioridade 20), um só tratador para os três campos de chat:

| Situação | Efeito |
|---|---|
| campo principal focado, com texto | envia, limpa, continua focado |
| campo principal focado, vazio | modo `Enter`: sai do campo; sempre focado: nada |
| campo de 1:1 ou de sala focado | envia por aquele campo |
| nada focado, janela visível | foca o campo |
| janela escondida ou outro campo focado | não consome |

- **`Esc`:** registrado em `UiWorldBinder.Escape` (0028), nova prioridade 9 (depois da conversa de NPC, antes da janela da frente): no modo `Enter`, com o campo principal focado, só sai do campo. No sempre focado não consome (FR-33).
- **`ChatFieldKeys`** (em cada campo de chat, fase trickle down): engole `Enter`, `Esc`, `Tab`, `PageUp`, `PageDown` e a navegação padrão do UI Toolkit; `Tab` alterna destinatário e mensagem; setas para cima e para baixo percorrem, no campo de mensagem, as enviadas (50, da sessão) e, no de destinatário, os últimos destinatários. A navegação por setas do UI Toolkit não pode mover o foco: o teste usa o teclado do Input System, não um `KeyDownEvent` sintético. Com diálogo de NPC aberto (FR-33), o campo principal também engole `Espaço` e setas, sem efeito nele; os campos de 1:1 e sala não. O aberto é lido de `WorldSession.NpcDialog.IsOpen` (0028).
- **Sempre focado:** no `LateUpdate`, o `ChatBinder` devolve o foco ao campo quando: modo ligado, janela visível, em jogo, sem `Held`, sem outro campo focado, sem botão do mouse apertado. Janela escondida: vale o modo `Enter` (`LettersReserved` falso).
- **`/bm` (FR-32):** inverte a preferência `alwaysFocus` e responde qual modo ficou. Padrão: modo `Enter`.

### 4.6 Janela de chat, sussurro 1:1, anúncio e menu (FR-1, FR-3 a FR-7, FR-10, FR-11, FR-14, FR-35)

- **Janela:** `VisualElement` na `HudLayer` com `UiDragMover` (id `chat`), classe `ui-blocks-world`, fora do `UiWindowManager` (sem X, imune ao `Esc`: exceção à SPEC-0018 declarada no FR-1). Posição padrão: canto inferior esquerdo. `TextField` de mensagem (`maxLength = 100`, quebras de linha coladas viram espaço) e de destinatário (`maxLength = 23`).
- **Lista:** `ScrollView` com um `Label` por linha da aba ativa, reusados em anel (até 400). Só segue se já estava no fim; ao descartar a linha mais antiga com o usuário lendo, o `scrollOffset` recua a altura dela, e o texto não se move (FR-4). Roda do mouse é a do `ScrollView`.
- **Texto:** linhas de jogador com `enableRichText = false`; só `Markup` (servidor) passa por `RoColorText.ToRichText` (0028; se `^000000` ficar ilegível no fundo escuro, esta spec acrescenta a sobrecarga com cor padrão). Cores por `ChatKind` em `Chat.uss`: própria verde, outros branco, sussurro amarelo, aviso, ganho e erro em cores próprias.
- **Altura (FR-5):** 3 passos em `ChatSettings.Heights`; `F10` e um botão da janela ciclam (o mesmo método); a borda superior arrasta livre entre o menor e o maior (`PointerManipulator` próprio da borda). Altura e visibilidade em `PlayerPrefs`.
- **Abas (FR-6):** botões; menu de contexto para criar, renomear (`UiDialogs.Input`), apagar e marcar filtros (falas, sussurros, avisos, itens e zeny, EXP, falhas de skill). Padrão: **Público** (`Talk`, `Whisper`, `Notice`, `Item`) e **Batalha** (`Item`, `Exp`, `SkillFail`).
- **Destinatários (FR-10, FR-11):** o botão ao lado do campo abre, acima do campo e na largura dele com o botão (`UiContextMenu.ShowAbove`), o menu com os últimos destinatários, o mais novo primeiro, e por último uma opção vazia (limpa o campo) (escolher um preenche o campo; **não** abre a 1:1). O atual, ou a vazia, sai destacado (`UiMenuItem.IsSelected`). `Tab` foca o outro campo e seleciona tudo. A preferência "abrir janela ao receber sussurro" (desligada por padrão, lembrada) não tem marca no chat: a SPEC-0031 a mostra.
- **Destino das falas (FR-35):** um botão junto ao campo de mensagem abre o `UiContextMenu` com `Enviar p/ todos` (marcado), `Enviar p/ grupo` e `Enviar p/ Clã` (`enabled: false`, desenhados apagados). Só há um destino escolhível, então nada novo é guardado e o `Submit` não muda (fala pública; o destinatário do FR-10 continua valendo). As SPEC-0031 e SPEC-0037 habilitam os itens e acrescentam o destino ao roteamento. Imagem do botão: peça de `basic_interface/` a localizar pelo importador; ausente, botão do `Chat.uss`.
- **1:1:** `UiWindow` com histórico próprio (400) e campo; reaproveitadas por vaga (`chat.whisper.1..N`), pois o gerente não remove janelas. Abre por `ChatBinder.OpenWhisper(string name)` (público: menu do jogador, §4.11, e, na SPEC-0031, as listas); já aberta para o nome, vem à frente. Com a opção ligada, sussurro de nome sem janela abre uma e toca o som de botão.
- **Som de botão (FR-11, FR-37):** `ChatSettings.ButtonSound` (`SoundCue`) aponta para `Audio/버튼소리.wav.asset` (`data/wav/버튼소리.wav`, pedido pela spec como o mesmo do login). Um só campo para os dois usos; toca por `ISoundCentre.PlayUi` (o `ChatBinder` usa `SoundSystem.Centre`, trocável por `FakeSoundCentre` nos testes). `/sound` e `/v` (§4.9) valem para ele. Sem o cue: um `LogWarning` e nenhum som.
- **Anúncio (FR-14):** `Label` grande no topo do `Overlay`, `PickingMode.Ignore`, por `ChatSettings.AnnouncementSeconds` (5); o novo substitui o anterior. Também vira linha `Notice`.
- **UXML, o que fica em código (T5.1/T5.2 da 0018):** as camadas vazias `chat-balloons` e `chat-room-plates`, o `chat-lines` do histórico, as abas, os botões e camadas dos emotes e os rótulos de membros são só hospedeiros ou itens dinâmicos, sem hierarquia estática para ajustar no editor; por isso não ganharam UXML.
- **UXML (FR-1):** toda tela desta spec (janela, 1:1, sala, criação de sala, macros, lista de emotes, anúncio e os itens de balão e placa) é UXML + USS em `Assets/UI/Chat/`, com `VisualTreeAsset` e `StyleSheet` referenciados no `ChatBinder` da cena. O código só liga eventos e dados (`Q<>` por nome). Só o que é dinâmico nasce em código ou de um item UXML repetido: linhas do histórico, abas, itens de menu, grades, balões e placas.
- **Visual atual (FR-1, FR-38):** histórico em preto translúcido com borda fina clara (sem `chatwin1_*`), texto com contorno preto; barra `dialog_left`, `dialog_btn0..2` (três pontos, destinatários), `dialog_right`, os dois botões redondos `dialbtn_his` e `dialbtn_opt` (o primeiro é o destino, o segundo cicla a altura como o `F10`; conferir qual peça é qual na captura); ícones `chatmode_on/off`, `battle_option2_a/b` (engrenagem) e `lock_dragwnd`/`unlock_dragwnd`. Magenta é transparente. No modo `Enter` a barra fica escondida fora da digitação (FR-2). O botão de altura estreito (que usava a peça dos três pontos) e o botão de texto `Todos` dão lugar a esses dois. Os macros abrem só por `Alt+M`.
- **Menu de contexto** (dono: esta spec):

```csharp
// Uninarok.UI
public readonly struct UiMenuItem { public UiMenuItem(string text, Action run, bool isChecked = false, bool enabled = true); }
public static class UiContextMenu { public static void Show(Vector2 panelPosition, IReadOnlyList<UiMenuItem> items); public static void Hide(); }
```

`Show` usa o `Overlay`, com o menu mantido dentro da tela. Atrás dele fica um fundo transparente de tela inteira; os dois têm `ui-blocks-world`. Fecha ao escolher, ao clicar fora (o clique só fecha, não chega ao mundo) e no `Esc` (prioridade 1, registrada pelo `ChatBinder` em `UiWorldBinder.Escape`).

- **`ChatSkin`:** gerado por `RoChatSkinImporter` (menu `Tools/Ragnarok/UI/Import Chat Skin`) com as peças de `texture/유저인터페이스/basic_interface/` (`chatwin1_*`, `chatwin0_bg`, `chat_tab_0/1`, `dialog_*`, `chatmode_on/off`). Peça ausente: estilo de `Chat.uss` e um `LogWarning`.

### 4.7 Balões e placas (FR-9, FR-24, FR-25)

- Ambos na `UiRoot.WorldLayer`, posicionados por `UnitHeads.Of` e `translate`, sem alocar por frame.
- **Balões:** um por unidade, pool de 64; a fala nova troca o texto e o prazo (`ChatSettings.BalloonSeconds`, 5). `PickingMode.Ignore`, `enableRichText = false`. Somem com a unidade e na troca de mapa. Aparecem com a janela escondida.
- **Altura do balão e da placa:** `UnitView.StandingTop` é só o topo do corpo. Em jogadores, o `UnitView.HeadProtrusion` (quanto a cabeça e os chapéus passam do corpo) é somado a ele por `UnitHeads.Over`. Emotes, barra de cast e rótulos de skill não mudam.
- **Placas:** uma por `Plates` e a da própria sala, sobre o dono: título, `usuários/limite`, cadeado se privada. Classe `ui-blocks-world`; clique entra, com `UiDialogs.Input(password: true, maxLength: 8)` se privada. Tipo 3 (zona PK) não é clicável. Dono fora da vista: placa escondida.
- **Janela da sala (FR-26 a FR-28):** `UiWindow` com título, ocupação, membros (dono destacado), mensagens e campo. A entrada de outra pessoa toca o som de botão (FR-37, §4.3 e §4.6). Botão direito num membro, sendo dono: passar liderança e expulsar. Botão de editar reabre o formulário (`Change`). X e `Esc` disparam `Closed`, que chama `Leave()`; `/q` também.
- **Criar (FR-23):** `RoomCreateWindow` (`Alt+C`, `/chat`): título, limite, pública ou privada, senha.

### 4.8 Emotes e macros (FR-20, FR-21, FR-22)

- **`ChatEmotes`:** asset gerado com `{ int Type; string Command; string[] Aliases }` na ordem de `EMOTION_ORDERLIST`. O `RoEmoteTable` passa a devolver o par tipo → id de mensagem que o `emotionlist` declara, pelo leitor Lua que já existe; o texto vem da linha `MSI_EMOTION_*` (coluna pt, senão en). Os apelidos, `/eN` e `/dice` inclusive, são os que o `emotionlist` declara; `/help` continua sendo a ajuda do chat (FR-18). Se o Lua não declarar o par, a tarefa casa pelo nome `ET_x`/`MSI_EMOTION_x` e registra no §8.
- `/dice` envia o primeiro dado; o servidor sorteia o resultado.
- **`EmoteView`:** um `SpriteActor` por unidade (pool), com `SpriteCatalog.TryGetEmote` e a animação carregada uma vez por Addressables. Toca um ciclo sobre a cabeça; o novo substitui (FR-20). Tipo sem ação: nada.
- **Recusa (FR-21):** mensagem `160` na aba (H4).
- **Lista:** `UiWindow` "Lista de Emoticons" com grade 5 × 6 de ícones e rodapé de página (`n / N`, Anterior, Próximo) no UXML. O ícone é o sexto quadro (ou o último, se houver menos) da ação do emote, composto em elementos de UI Toolkit (uma imagem por camada), carregado pelo mesmo `EmoteSprites` do `EmoteView` quando a página aparece. A ordem é a do `ChatEmotes` (`EMOTION_ORDERLIST`), a da janela do cliente original. A ação de cada tipo vem do catálogo (PLAN-0008 4.3.9). Clique faz o emote.
- **Macros:** dez campos de texto (`Alt+M`), guardados em `PlayerPrefs`; padrão `/!`, `/?`, `/ho`, `/lv`, `/swt`, `/ic`, `/an`, `/ag`, `/$`, `/...`. `Alt+1` a `Alt+0` chamam `Submit(macro, null)`.

### 4.9 Liga e desliga (FR-19)

| Comando | Preferência (`Uninarok.chat.*`) | Aplicação |
|---|---|---|
| `/noctrl`, `/nc` | `noctrl` | `OwnCombat.NoCtrl` |
| `/bgm` | `bgm` | `IMusicPlayer.Enabled` (novo): desligado, para e não toca em troca de mapa nem no login |
| `/sound` | `sound` | `SoundSystem.SetSfx(on, volume)` (novo): categorias de efeitos, unidades, interface e ambiente, sobre o volume padrão de cada uma |
| `/effect` | `effect` | `SkillMoments.EffectsEnabled` (novo): sem pedir o efeito; o tempo dos golpes responde `Failed` e usa o intervalo de sempre |
| `/miss` | `miss` | `CombatTimeline.ShowMiss` (novo) |
| `/skillfail` | `skillfail` | não cria a linha `SkillFail` e não põe o rótulo de recusa sobre o personagem |
| `/nm` | `nm` | não cria linhas `Talk` e `OwnTalk`; os balões ficam |
| `/bv`, `/v` | `bgmVolume`, `sfxVolume` | `IMusicPlayer.Volume`; `SetSfx` |

O `ChatBinder` reaplica ao criar a sessão e quando a preferência muda.

### 4.10 Ferramentas de dev (FR-31)

- Sai a interface do `DevCommandLine` (`OnGUI`, `Open`, `Close` e o registro em `Keyboard.Submit` prioridade 30, da 0023) e o `DevMessages`. A classe mantém `Add` e `AddWithArguments` e implementa `IChatCommandSource`, então os registros existentes não mudam de forma.
- Removidos dela os comandos de jogo (`/sit`, `/doridori`, `/bangbang`, `/noctrl`).
- `/effect` vira `/fx`; `/sound` vira `/playsound`.
- HUDs de `F7` a `F10` passam a `Ctrl+Shift+F7` a `Ctrl+Shift+F10`. `F11` não colide e fica.
- Tudo segue em `Uninarok.World.Dev` (`UNITY_EDITOR || DEVELOPMENT_BUILD`). `docs/devtools-commands.md` é atualizado no mesmo commit: os comandos de jogo passam à seção 1.2, com todos os do §4.4.

### 4.11 Menu do jogador no mapa (FR-36, FR-11, FR-12)

O `OwnInput` (0021) continua o único leitor do mouse no mundo; esta spec acrescenta a ele o clique direito (exceção registrada no ONDA-1 §1). A câmera (`RoCameraInput`) não muda: arrastar continua girando.

```csharp
// Uninarok.World.View.OwnInput (acréscimo)
public event Action<uint, Vector2> PlayerContextRequested;   // unidade, ponteiro em pixels de tela

// Uninarok.World.UI.Chat
public readonly struct PlayerMenuTarget { public readonly uint UnitId; public readonly string Name; }  // Name pode ser null
public sealed class PlayerMenu
{
    public void Add(int order, Func<PlayerMenuTarget, UiMenuItem?> item);   // null: opção ausente para este alvo
    public IReadOnlyList<UiMenuItem> Build(in PlayerMenuTarget target);     // em ordem crescente
}
// ChatBinder: public PlayerMenu PlayerMenu { get; }  public void OpenWhisper(string name);
```

- **Alvo:** o `HoverTarget` da 0021 no frame do aperto, o mesmo cujo nome está na tela. Só vale se `TargetRules.KindOf` der `Player` (o próprio, pet, companheiro, NPC e invisível ficam fora).
- **Clique sem arrasto:** usa a ação `SkillCancel` (botão direito) já existente. O menu sai na soltura se o ponteiro nunca se afastou mais que `ClickSlopPx` (4 px) do ponto do aperto enquanto apertado (ir e voltar conta como arrasto, pois a câmera girou) e nem o aperto nem a soltura foram sobre a interface.
- **Quando não abre:** skill armada no aperto (o botão direito só a desarma, como hoje) ou `InputEnabled` falso. Morto, sentado ou dentro de sala o menu abre: a detecção fica antes do retorno por `!own.CanAct`.
- **Menu:** o `ChatBinder` assina o evento, monta o alvo e chama `UiContextMenu.Show` com `PlayerMenu.Build`, convertendo o ponteiro para coordenadas do painel.
- **Opções desta spec:** `Conversa 1:1` (ordem 100) chama `OpenWhisper(name)`; `Bloquear` (ordem 200) chama `OwnChat.Submit("/ex " + name, null)`, e a confirmação do servidor aparece no chat (FR-12).
- **Extensão:** a SPEC-0031 acrescenta as suas opções com `Add`, sem editar o menu; `UnitId` atende convites por id.
- **Nome:** vem de `WorldSession.Names` (0021, pedido já no hover). Se não chegou ao abrir, a opção o lê de novo ao ser escolhida; ainda sem nome, nada é feito (um `Log` e `Names.Request`).

## 5. Threading e ciclo de vida

Satisfaz FR-1, FR-33 e o critério de alocação.

- Tudo na thread principal.
- `OwnChat` e `OwnChatRooms` vivem com a `WorldSession`; vistas com o `ChatBinder` (cena `Bootstrap`), sem editar o `WorldBootstrap`.
- `WorldLeft` (dispara também entre as telas de antes do mapa): linhas apagadas (pelo `Reset`), janelas já fecham pela base, menu fecha; os diálogos são fechados pelo `UiWorldBinder` (0023), o `ChatBinder` não os toca. `MapChanged(null)`: balões e emotes. Placas e sala: `WorldSession.EndMap` (D15).
- Parado: balões e placas só movem; a janela não redesenha; a checagem de foco compara referências. Alocam: pacotes de chat, linha nova, abrir janela, primeiro uso de um emote.

## 6. Plano de testes

Nenhum precisa de servidor nem dos dados do cliente (cliente falso, textos por delegate, prefs em memória). **Test-first:** pacotes, `ChatLog`, `ChatCommands`, `OwnChat`, `OwnChatRooms`. Rodar só os testes da tarefa.

| Teste | Tipo | FR |
|---|---|---|
| `PacketSizeTests`, `PacketDecodeTests.Chat`, `OutgoingTests` (ampliados; acentos, corte e NUL) | EditMode | 3, 8, 10, 12-14, 20, 23-27 |
| `ChatLogTests` (400 por aba, filtros, 6 abas, última não sai, linha `None`) | EditMode | 4, 6, 7 |
| `OwnChatTests` (roteamento, fala própria x aviso, sussurro e ack, fila vencida, ignorados, tabela, id ausente, anúncio e cores) | EditMode | 8-10, 12-14, 16 |
| `OwnChatGainTests` (item, zeny, EXP, coleta, recusas, skill 1, piada) | EditMode | 15, 29 |
| `ChatCommandsTests` (cada comando, apelidos, desconhecido não envia, fonte de dev ausente) | EditMode | 17-19, 21, 32 |
| `OwnChatRoomsTests` (criar, entrar, recusas, membros, dono, expulsão, trava, `ClearMap`) | EditMode | 23-28 |
| `ChatPrefsTests` (abas, macros, modos, altura, ida e volta) | EditMode | 5, 6, 19, 22, 32 |
| `AudioPreferenceTests` (`Enabled` sobrevive a `EnterMap`; `SetSfx` não toca na música) | EditMode | 19 |
| `RoChatSkinImporterTests`, `RoEmoteTableTests` (ampliado) | EditMode | 1, 21 |
| `OwnInputTests` (ampliado: clique direito em jogador; arrasto, ir e voltar, sobre a UI, skill armada, próprio, pet e NPC não emitem; morto emite) | EditMode | 36 |
| `PlayerMenuTests` (ordem, opção ausente, acréscimo por outro registro, `Bloquear` envia `0x00CF`, nome ainda não chegado) | EditMode | 12, 36 |
| `ChatSoundTests` (`FakeSoundCentre`: sussurro novo com a opção ligada toca; desligada ou janela já aberta não; `0x00DC` toca; lista de `0x00DB` não) | EditMode | 11, 37 |
| `ChatKeyboardPlayTests` (dois modos; `q`, `1`, `F1`, `Alt+1`, `Alt+S`, AltGr, `Esc`, `Enter`, NPC aberto, janela escondida) | PlayMode | 2, 3, 32-34 |
| `ChatWindowPlayTests` (rolagem parada, abas, altura, sem X, histórico após warp, 1:1, anúncio; menu de destino: três itens, grupo e clã não selecionáveis, `todos` envia fala pública; botão de destinatários não abre 1:1; menu do jogador abre a 1:1 com o nome e o clique fora só fecha) | PlayMode | 1, 4-7, 10, 11, 14, 35, 36 |
| `ChatWorldViewsPlayTests` (balão segue e some, emote substitui, placa e clique) | PlayMode | 9, 20, 24, 25 |
| `ChatAllocationPlayTests` (janela, balões e placas parados: 0 B) | PlayMode | critério |
| `SaveChatTests` | EditMode | 30 |

O roteiro com dois clientes, o visual e a ausência dos comandos de dev no release (FR-31) são do responsável.

## 7. Migração e compatibilidade

Satisfaz FR-31, FR-34.

| Fase | Conteúdo | FR |
|---|---|---|
| P01 | conferir contratos da onda; pacotes | 8, 10, 12-14 |
| P02 | `ChatLog`, `OwnChat`, comandos, ganhos e falhas | 12, 15-19 |
| P03 | janela mínima, teclado, migração dos atalhos, fim da linha de dev | 1-3, 31-34 |
| P04 | skin, abas, altura, cores, sussurro e 1:1 com som, anúncio, menu, botão de destino, menu do jogador | 4-7, 10, 11, 13, 14, 35, 36 |
| P05 | balões, emotes, lista, macros | 9, 20-22 |
| P06 | salas, com o som de entrada | 23-28, 37 |
| P07 | liga e desliga, piada, `/savechat`, cena, documentos | 19, 29, 30 |

- P03 entrega janela e fim da linha de dev juntos: nunca há um estado sem onde digitar comando.
- Documentos no commit do código: docs de pacote e `INDEX.md`, `CATALOG.md`, `docs/devtools-commands.md`, `docs/editor-tools.md`.
- Testes existentes afetados: `DevCommandLine` (abrir e fechar), `HotbarPlayTests`, `UiWorldBinderPlayTests`, `OutgoingTests` (`GLOBAL_CHAT`), testes dos HUDs de dev.

## 8. Decisões

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | Id de mensagem = índice da linha, base 0 (§1) | Tabela por chave `MSI_*`: o servidor manda número |
| D2 | `ScrollView` com rótulos em anel | `ListView` com altura dinâmica: não garante que o texto lido fique parado quando o anel descarta linhas |
| D3 | Um tratador de `Enter` para os três campos | Cada campo lendo `Enter`: disputaria com a pilha da 0023 |
| D4 | Preferência `LettersReserved` no `UiWorldBinder` | O binder conhecer o chat: inverte a dependência |
| D5 | Comandos de dev por `IChatCommandSource`, procurado no objeto do mundo | `World.UI` referenciar `World.Dev`: quebraria o release. Registro estático: ordem de criação frágil |
| D6 | `UiKeyboard.Held` além de `Captured` | Só `Captured`: é verdadeiro com o próprio campo do chat focado |
| D7 | Balões, placas e anúncio em UI Toolkit; emote em `SpriteActor` | Canvas no mundo: segundo sistema de interface; emote animado já é sprite |
| D8 | Comandos de emote lidos da tabela do cliente | Lista fixa no código: a spec pede textos dos dados do cliente |
| D9 | Histórico do chat zerado no `Reset` de dados | Zerar na vista: a mesma condição, repetida |
| D10 | Clique direito em jogador detectado no `OwnInput`, com o `HoverTarget` (spec: FR-36 novo) | Leitor de mouse próprio no chat: segundo dono do clique no mundo. Segunda escolha de alvo com prioridade para jogadores: agiria num alvo diferente do nome mostrado |
| D11 | `PlayerMenu` com registro ordenado de opções (FR-36: outras specs acrescentam) | Lista fixa no `ChatBinder`: a 0031 teria de editar o chat |
| D12 | A 1:1 abre pelo menu do jogador; o botão de destinatários só preenche o campo (spec: FR-11) | "Abrir conversa" no menu de destinatários: recusado pelo responsável |
| D13 | Um só `ChatSettings.ButtonSound` para sussurro novo e entrada em sala (spec: FR-11, FR-37) | Um campo por uso: a spec pede o mesmo som |
| D14 | `ChatSettings` fica em `Uninarok.World.UI`; o `OwnChat` recebe as falas do FR-29 por `UseJokeLines` e o `ChatBinder` toca o `ButtonSound` | `ChatSettings` em `Uninarok.World`: leva o som e a interface para o assembly de regras. Segundo asset em `World` só com as falas: mais um asset para o responsável preencher |
| D15 | `ClearMap` chamado pelo `WorldSession.EndMap` (aprovado pelo responsável na implementação) | `ChatBinder` em `MapChanged(null)`: não sai no teleporte dentro do mesmo servidor de mapa, e `World.UI` não vê o método |
| D16 | A placa sai quando o dono sai da vista (FR-24; aprovado pelo responsável na implementação) | Esperar o `0x00D8`: só chega a quem está perto, e a placa de uma sala fechada voltaria com o dono |
| D17 | Telas do chat em UXML + USS (`CLAUDE.md`; aprovado pelo responsável antes de fechar) | Manter a hierarquia em código: não se ajusta no UI Builder |
| D18 | Emotes pelos apelidos declarados no cliente | Numerar `/eN` pela ordem da lista: não bate com o cliente original |

**Decidido pelo responsável:** filtros iniciais do §4.6, com zeny e coleta recusada em `Item` ("itens e zeny"); `/skillfail` também esconde o rótulo sobre o personagem; `/eN` e `/dice` seguem o que o `emotionlist` do cliente declara, e `/help` continua sendo a ajuda; as listas de falas do FR-29 são preenchidas depois, por ele, no `ChatSettings`; `Enter` com a janela escondida não faz nada; cores, alturas e durações ficam em `ChatSettings`/`Chat.uss` e são ajustadas no jogo.

**Decidido pelo responsável (2026-12-15):** a marca "Abrir janela ao receber sussurro" (FR-11) não fica no chat; vai para a janela de grupo e amigos (SPEC-0031).

## 9. Riscos

| Risco | Mitigação |
|---|---|
| Implementação dos outros quatro planos diferente do contrato (ONDA-1) | P01 confere antes de codar; diferença entra no §8 |
| `Enter`, foco e eventos do `TextField` em ordem diferente entre editor e build, ou com IME | testes PlayMode e roteiro em build |
| `Alt` e AltGr no Windows; `Alt+E`/`Alt+S` abrem menu no editor | regra do `Alt`+`Ctrl` (§4.5); conferir em build |
| Cor do `0x01C3` e do `msgstringtable` diferentes do esperado | conferir ao vivo com `@kami`, `@kamic` |
| Recusa de emote por intervalo mostra a mensagem de habilidade básica (H4) | aceito, igual ao servidor |
| Monstro, item ou NPC por cima do jogador fica com o `HoverTarget` e o menu não abre | igual ao nome mostrado pela 0021; mover o mouse ou a câmera |
| Duplo clique direito (volta a câmera) sobre um jogador abre o menu no primeiro clique | o segundo cai no menu ou no fundo dele; aceito |

## 10. Rastreabilidade

| FR | Seções |
|---|---|
| FR-1 | 4.2, 4.6, 5 |
| FR-2 | 4.5 |
| FR-3 | 4.1, 4.5, 4.6 |
| FR-4 | 4.2, 4.6 |
| FR-5 | 4.5, 4.6 |
| FR-6 | 4.2, 4.6 |
| FR-7 | 4.2, 4.6 |
| FR-8 | 4.1, 4.2 |
| FR-9 | 4.2, 4.7 |
| FR-10 | 4.1, 4.2, 4.6 |
| FR-11 | 4.6, 4.11 |
| FR-12 | 4.1, 4.2, 4.4, 4.11 |
| FR-13 | 1, 4.1, 4.2 |
| FR-14 | 4.1, 4.6 |
| FR-15 | 4.2 |
| FR-16 | 4.2, 4.4 |
| FR-17 | 4.4 |
| FR-18 | 4.1, 4.4 |
| FR-19 | 4.4, 4.9 |
| FR-20 | 4.1, 4.8 |
| FR-21 | 4.4, 4.8 |
| FR-22 | 4.5, 4.8 |
| FR-23 | 4.3, 4.7 |
| FR-24 | 4.3, 4.7 |
| FR-25 | 4.3, 4.7 |
| FR-26 | 4.3, 4.7 |
| FR-27 | 4.3, 4.7 |
| FR-28 | 4.3, 4.7 |
| FR-29 | 4.2 |
| FR-30 | 4.2, 4.4 |
| FR-31 | 4.4, 4.10, 7 |
| FR-32 | 4.4, 4.5 |
| FR-33 | 4.5 |
| FR-34 | 4.5 |
| FR-35 | 4.6, 6, 7 |
| FR-36 | 3, 4.11, 6, 7 |
| FR-37 | 4.3, 4.6, 4.7, 6, 7 |
| FR-38 | 4.6 |
