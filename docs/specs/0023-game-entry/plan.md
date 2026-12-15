# PLAN-0023: Entrada no jogo

| Implements | spec.md | Status | Implemented | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

Normativos: [ONDA-1](../ONDA-1.md) (donos e contratos compartilhados), [RATHENA](../RATHENA.md), [índice de pacotes](../0001-networking-core/Packets/INDEX.md) e [regras de pacote](../0001-networking-core/Packets/Packet-Implementation.md).

## 1. Constraints and assumptions

Vale para todos os FRs.

- A tarefa base do ONDA-1 (primeira da 0021) já entregou `Uninarok.ClientData` (`ClientMessageTable.TryGet(int id, out string text)`), `UiRoot.WorldLayer` e `UiRoot.ModalLayer`.
- Plataforma desktop. `StreamingAssets` é lido com `File.ReadAllText`.
- `PACKETVER 20220406`. Os fatos de servidor abaixo vêm de `Hercules-2026.09/src`. O rAthena não foi compilado nem testado (§9).
- Todos os IDs de pacote usados já estão na tabela de tamanhos. Router e tabela não são editados.
- Imagens, textos e música vêm dos dados do cliente, por importadores. Nenhum arquivo do RO é lido byte a byte fora do GRF.
- Sem bibliotecas novas. Telas em UI Toolkit, sobre o `UiRoot` e o `GamePanelSettings` existentes. Pela regra "UI Toolkit em UXML" do `CLAUDE.md`, as telas migram para UXML uma a uma: login (T5.10), lista de servidores (T5.11), seleção de personagem (T5.12), criação (T5.13), PIN (T5.14) e carregamento (T5.16).
- Senha, PIN e data de nascimento nunca vão para log, `PlayerPrefs` ou arquivo (FR-3).

## 2. Architecture

Satisfies FR-1 a FR-20.

```mermaid
flowchart LR
    subgraph Front["Uninarok.Front (novo)"]
        FC[FrontController]
        V[Login / Servidores / Seleção / PIN / Criação / Loading]
    end
    FC --> V
    V -- comandos --> NF[NetworkFlow]
    NF --> LM[LoginManager]
    NF --> CM[CharacterManager + PinGate]
    NF --> ZM[ZoneManager]
    NF -- "State, Failure, eventos" --> FC
    FC --> WB[WorldBootstrap: MapReady, MapLoadProgress]
    FC --> MUS[SoundSystem.Music]
    V --> DLG["UiRoot.Dialogs / UiRoot.Keyboard"]
    V --> CP[CharacterPortraits: UnitView + RenderTexture]
```

A tela visível é uma função pura do estado do fluxo; só as subtelas da seleção (grade, PIN, criação) são estado local do Front.

| `FlowState` | Tela |
|---|---|
| `Idle`, `LoggingIn` | Login (com aviso de espera em `LoggingIn`) |
| `Failed`, `Disconnected` | Login e aviso modal com o motivo |
| `ServerSelection`, `ConnectingToChar` | Lista de servidores |
| `CharSelection`, `CreatingCharacter`, `SelectingCharacter` | Seleção, PIN ou criação |
| `ConnectingToMap`, `LoadingMap`, `InGame` sem `MapReady` | Loading |
| `InGame` com `MapReady` | Nenhuma |

## 3. Assemblies and file layout

Caminhos relativos a `Uninarok-client/Assets/`.

| Assembly | Arquivos | FRs |
|---|---|---|
| `Uninarok.Front` (novo, runtime) | `Scripts/Front/`: `FrontController`, `FrontScreens`, `FrontSkin`, `FrontMessages`, `FrontPrefs`, `LoginView`, `ServerListView`, `CharacterSelectView`, `CharacterGridModel`, `PinView`, `CreationView`, `CreationModel`, `CharacterPortraits`, `LoadingView`; `UI/Front/Front.uss` | 1, 2, 4, 6 a 19 |
| `Uninarok.Networking` | `Scripts/Networking/Runtime/`: pacotes novos, `Flow/{NetworkFlow,ServerReason,LoginServerConfig}.cs`, `Managers/{Login,Character,Zone}Manager.cs`, `Managers/PinScramble.cs`, `Data/CharInfo.cs`, `NetworkClient.cs`, `Dev/DevAutoLoginDriver.cs` | 3 a 9, 12, 15, 16, 18, 20 |
| `Uninarok.UI` | `Scripts/UI/{UiRoot,UiKeyboard,UiDialogs}.cs` | 4, 11, 16, 18 |
| `Uninarok.World.View` | `Scripts/World/View/{WorldBootstrap,MapSceneLoader}.cs` (progresso) | 17 |
| `Uninarok.World.UI` | `Scripts/World/UI/UiWorldBinder.cs` (Esc do diálogo, `HotkeysAllowed`) | 18 |
| `Uninarok.World.Dev` | `Scripts/World/Dev/DevCommandLine.cs` (abertura pela pilha de Enter) | 1 |
| `Uninarok.RoImport.Editor` | `Editor/RoImport/Editor/Ui/RoFrontSkinImporter.cs` | 1, 7, 9, 13, 17 |
| Dados | `Data/UI/FrontSkin.asset`, `StreamingAssets/server.json` | 5 |
| Testes | `Tests/EditMode/Front/`, `Tests/PlayMode/Front/` e suítes de Networking e UI existentes | todos |

Referências de `Uninarok.Front`: `Uninarok.Networking`, `Uninarok.UI`, `Uninarok.ClientData`, `Uninarok.Units`, `Uninarok.SpriteCatalog`, `Uninarok.Sprites`, `Uninarok.World`, `Uninarok.World.View`, `Uninarok.Audio`, `Unity.InputSystem`, `Unity.Addressables`, `Unity.ResourceManager`, `Unity.Collections`. Ninguém referencia o Front.

## 4. Component contracts

### 4.1 Endereço do servidor

Satisfies FR-5.

```csharp
public static class LoginServerConfig   // {"host":"127.0.0.1","port":6900}
{
    public static bool TryParse(string json, out string host, out ushort port);
}
```

`NetworkClient.EnsureInitialized` lê `Application.streamingAssetsPath/server.json` uma vez, antes de criar o `NetworkFlow`. Arquivo ausente: usa `loginHost`/`loginPort` serializados. Arquivo inválido: `LogWarning` e o mesmo fallback. `LoginHost`/`LoginPort` devolvem o valor em vigor. Mudança vale no próximo início do jogo.

### 4.2 Pacotes

Satisfies FR-4, FR-7, FR-8, FR-12, FR-15, FR-16. Um struct e um doc por pacote; constante em `PacketIds` e linha no `INDEX.md` ordenadas por ID.

| ID | Struct | Dir | Bytes | Conteúdo |
|---|---|---|---|---|
| `0x083E` | `REFUSE_LOGIN_R2` | in | 26 | mesmo layout do `0x0B02` (rAthena) |
| `0x08BB` | `PINCODE_MAKESTATE` | in | 8 | state.W seed.L |
| `0x08BF` | `PINCODE_EDITSTATE` | in | 8 | state.W seed.L |
| `0x0AE9` | `PINCODE_LOGINSTATE3` | in | 13 | seed.L aid.L state.W flag.B |
| `0x0828` | `CHARACTER_DELETE_RESERVED` | in | 14 | charId.L result.L segundos.L |
| `0x082A` | `CHARACTER_DELETE_ACCEPTED` | in | 10 | charId.L result.L |
| `0x082C` | `CHARACTER_DELETE_CANCELLED` | in | 10 | charId.L result.L |
| `0x0B70` | `CHARACTER_SLOT_MOVED` | in | var (8) | len.W result.W unused.W |
| `0x0B72` | `CHARACTER_PAGE_DATA` | in | var | len.W e registros de personagem |
| `0x08B8` | `PINCODE_CHECK` | out | 10 | aid.L pin[4] |
| `0x08BA` | `PINCODE_SETNEW` | out | 10 | aid.L pin[4] |
| `0x08BE` | `PINCODE_CHANGE` | out | 14 | aid.L antigo[4] novo[4] |
| `0x08C5` | `PINCODE_WINDOW_REQUEST` | out | 6 | aid.L |
| `0x0827` | `CHARACTER_DELETE_RESERVE` | out | 6 | charId.L |
| `0x0829` | `CHARACTER_DELETE_ACCEPT` | out | 12 | charId.L nascimento[6] (AAMMDD) |
| `0x082B` | `CHARACTER_DELETE_CANCEL` | out | 6 | charId.L |
| `0x08D4` | `CHARACTER_SLOT_MOVE` | out | 8 | de.W para.W unused.W |

`0x0081` reusa o struct existente nos handlers de char e de mapa. `0x08B9` e `0x006C` já existem.

`CharInfo`: o slot passa a ser lido como 1 byte mais 1 byte ignorado (funciona nos dois servidores; tamanho de 175 bytes inalterado). Atualizar `docs/data/CharInfo.md` no mesmo commit.

### 4.3 Motivos de falha e desconexão

Satisfies FR-4, FR-18.

```csharp
public enum ReasonSource : byte { None, LoginRefusal, ServerNotice, CharacterRefusal }
public readonly struct ServerReason
{
    public readonly ReasonSource Source;
    public readonly int Code;
    public readonly FixedString64Bytes Date;   // só em bloqueio até data
}
// FlowFailure ganha: public ServerReason Reason { get; }
```

- `NetworkFlow.Failure` passa a ser preenchido também em `Disconnected`.
- `LOGIN_REFUSAL`, `REFUSE_LOGIN_3` e `REFUSE_LOGIN_R2` geram `ReasonSource.LoginRefusal`; o motivo estruturado deixa de ser perdido em `ToString()`.
- `0x0081` em qualquer servidor gera `ServerNotice` e encerra o fluxo na hora, sem esperar o fechamento.
- `0x006C` durante `ConnectingToChar` hoje é ignorado; passa a falhar o fluxo com `CharacterRefusal`. Na seleção continua devolvendo à `CharSelection`.
- Timeout e queda usam o `FailureCode` existente. Nenhuma repetição automática.
- Não há `FailureCode` novo: `0x0081` usa `RemoteClosed` e `0x006C` em `ConnectingToChar` usa `LoginRefused`; o que distingue o motivo é `Reason.Source`.

### 4.4 Portão de PIN

Satisfies FR-7, FR-8, FR-3.

```csharp
public enum PinGate : byte { Waiting, Enter, Create, Change, Passed }
public enum PinError : byte { None, Wrong, Weak, Duplicated, PersonalNumber, Failed }

// CharacterManager
public PinGate PinGate { get; }
public uint PinSeed { get; }
public event Action<PinGate, PinError> PinGateChanged;

// NetworkFlow (só em CharSelection; false se fora de hora)
public bool SubmitPin(ReadOnlySpan<char> positions);
public bool CreatePin(ReadOnlySpan<char> positions);
public bool ChangePin(ReadOnlySpan<char> oldPositions, ReadOnlySpan<char> newPositions);

public static class PinScramble
{
    // table[j] = dígito mostrado no botão j (mesmo algoritmo de pincode.cpp).
    public static void Permutation(uint seed, Span<byte> table);
}
```

- O teclado mostra `table[j]` no botão `j`; o clique acrescenta o caractere `j` ao que será enviado. O cliente nunca guarda os dígitos do PIN. O buffer é zerado após o envio.
- Toda `0x08B9`, `0x0AE9` e `0x08BF` atualiza o `PinSeed`; a ordem dos botões muda junto.
- Estados de `0x08B9`/`0x0AE9`: `0`, `7` para `Passed`; `1` para `Enter`; `2` e `4` (rAthena, `PINCODE_NEW`) para `Create`; `3` para `Change`; `8` mantém `Enter` com `Wrong`; `5` mantém o passo atual com `Weak`.
- Depois que um estado do servidor fixou o passo, um `2` ou `4` posterior não o troca: só atualiza o seed. É o caso da `0x08B9` do Hercules com mais de 1 s de atraso, seguida da resposta "criar PIN" ao `0x08C5`. Uma nova sessão no servidor de personagens libera o passo; o `Passed` por falta de resposta não o fixa.
- `0x08BB`/`0x08BF` com sucesso: o servidor manda `ASK` em seguida. Falha mostra o motivo e mantém o passo (na troca, o servidor volta a `ASK`).
- Criação pede o PIN duas vezes e compara as posições antes de enviar. Troca pede antigo e novo.
- Obtenção do estado: ao receber a lista, o cliente espera `PinPushGraceSeconds` (1 s) pela `0x08B9` espontânea (Hercules). Sem ela, envia `0x08C5` (rAthena). Sem resposta em `PinReplySeconds` (3 s), `Passed`. Os dois prazos ficam em `NetworkSettings`. Não se envia `0x08C5` quando o estado já chegou, porque o Hercules responde sempre "criar PIN".
- Enquanto `PinGate != Passed`, `SelectCharacter`, `CreateCharacter`, exclusão e troca de slot devolvem `false`.
- Três erros: o servidor manda `0x0081` e desconecta (4.3). O cliente não conta tentativas.

### 4.5 Comandos da seleção

Satisfies FR-6, FR-9, FR-11, FR-12, FR-14, FR-15, FR-16.

```csharp
// NetworkFlow
public bool ReturnToLogin();   // ServerSelection ou CharSelection -> Idle, sem Failure
public bool DeleteCharacter(int charId);
public bool CancelDelete(int charId);
public bool ConfirmDelete(int charId, ReadOnlySpan<char> birthDate);
public bool MoveCharacter(byte fromSlot, byte toSlot);

// CharacterManager
public enum CharacterRequest : byte { None, Delete, CancelDelete, ConfirmDelete, Move }
public CharacterRequest Pending { get; }
public event Action<CharacterRequest, int> RequestFinished;   // (pedido, result do servidor)
public event Action CharactersChanged;
```

- Uma operação por vez, sem novo `FlowState`; o fluxo aplica `ReplySeconds` enquanto `Pending != None` (estouro vira `ReplyTimeout`).
- `0x0B72` atualiza por `CharId` e nunca remove (a página vazia final fica inofensiva). Remoção só por `0x082A` com sucesso.
- Data de exclusão: valor acima de 1.000.000.000 é timestamp absoluto (lista do Hercules); abaixo, segundos restantes (`0x0828` e rAthena). O prazo local fica em `SessionContext.DeleteDeadlines` (`Dictionary<int, long>`, chave `CharId`, em milissegundos do `IClock.NowMs`, limpo no `Reset()`), só para exibição; quem decide é o servidor. Para isso o `CharacterManager` passa a receber o `IClock` e um `Func<long> unixNowSeconds` opcional (padrão `DateTimeOffset.UtcNow`), usado para converter o timestamp absoluto; o `NetworkFlow` passa o relógio que já tem. Personagem agendado não é selecionável.
- Slots: utilizáveis são os de índice menor que `CharSlots3`; o total exibido é o maior entre `CharSlots3` e `CharSlots + AvailableCharSlots`, em páginas de 15. Os excedentes aparecem travados.

### 4.6 Teclado e diálogos (`Uninarok.UI`)

Satisfies FR-4, FR-11, FR-12, FR-15, FR-16, FR-18. Contratos do ONDA-1 §1 e §7.

```csharp
public sealed class UiKeyboard            // UiRoot.Keyboard
{
    public IDisposable Capture();
    public bool Captured { get; }         // captura ativa, liberada neste frame, ou campo de texto focado
    public UiEscapeStack Submit { get; }  // Enter: diálogo 0, NPC 10, chat 20, linha de dev 30
}

public sealed class UiDialogs             // UiRoot.Dialogs
{
    public bool IsOpen { get; }
    public bool BlocksInput { get; }      // aberto, ou fechado neste frame
    public void Message(string text, Action ok = null);
    public void Confirm(string text, Action ok, Action cancel = null);
    public void Input(string prompt, bool password, int maxLength, Action<string> ok, Action cancel = null);
    public bool TryEscape();
    public void CloseAll();               // sem chamar callbacks
}
```

- Diálogos empilham em `ModalLayer`; só o do topo responde. Cada um mantém uma `Capture()` e tem classe `ui-blocks-world`. O campo é zerado ao fechar.
- `UiRoot` lê Enter e Enter numérico e chama `Submit.Dispatch()`; o diálogo registra a prioridade 0.
- Manter `Captured`/`BlocksInput` até o fim do frame impede que a mesma tecla feche o diálogo e acione outra coisa.
- Em jogo, `UiWorldBinder` registra `_escape.Register(5, Dialogs.TryEscape)` e despacha Esc também quando há diálogo aberto. Fora do jogo, o `FrontController` lê Esc.
- `WorldLeft` dispara em todo estado fora do servidor de mapa, inclusive entre as telas do Front (`LoggingIn`, `CharSelection` etc.). Por isso `OnWorldLeft` só chama `Dialogs.CloseAll()` quando `InGame` era verdadeiro; senão fecharia os avisos do Front.
- `UiWorldBinder.HotkeysAllowed` passa a ser falso também com `Keyboard.Captured` (diálogo sem campo de texto; entrada de NPC sem foco).
- `DevCommandLine` deixa de abrir pelo `OnGUI`: registra `Submit` prioridade 30, não consome (devolve `false`) se já está aberta, se o fluxo não está em `InGame` ou com `Keyboard.Captured`, e ignora o Enter do `OnGUI` no frame em que abriu.

### 4.7 Recursos visuais (`FrontSkin`)

Satisfies FR-1, FR-7, FR-9, FR-13, FR-17.

Menu "Uninarok/RO Import/Front skin", no padrão do `RoHotbarSkinImporter` (peça que falha fica nula, com aviso), listado em `docs/editor-tools.md`. Origem em `texture/유저인터페이스/`:

- Login: `login_interface/` e fundo em mosaico `t_배경{1-3}-{1-4}` (confirmação visual).
- Seleção: `select_character_ver3/` (e `select_character/` para os botões de exclusão).
- Criação: `make_character_ver2/`.
- Loading: `loading??.jpg`, como `AssetReferenceT<Texture2D>[]` Addressables, carregada uma por vez e liberada ao esconder.
- PIN: imagens do teclado a localizar no importador; se não existirem, botões estilizados do UI Toolkit.

Com peça nula, a tela continua utilizável com o estilo padrão do `UiSkin`. `UiSkin` e `RoUiSkinImporter` não mudam.

### 4.8 `FrontController`, login e servidores

Satisfies FR-1, FR-2, FR-3, FR-4, FR-6, FR-18.

```csharp
public enum FrontScreen : byte { Login, ServerList, Characters, Loading, None }
public static class FrontScreens { public static FrontScreen For(FlowState state, bool mapReady); }

[DefaultExecutionOrder(20)]
public sealed class FrontController : MonoBehaviour
{
    // NetworkClient, UiRoot, WorldBootstrap, FrontSkin, Material das unidades
}

public static class FrontPrefs
{
    // Uninarok.Login.SaveId, Uninarok.Login.User, Uninarok.Front.LastCharacter.<accountId>
}

public static class FrontMessages
{
    public static string ForFailure(FlowFailure failure, ClientMessageTable table);
    public static string ForCreation(byte code, ClientMessageTable table);
    public static string ForDelete(CharacterRequest request, int result, ClientMessageTable table);
    public static string ForPin(PinError error, ClientMessageTable table);
}
```

- `StateChanged` só marca sujo; a troca de tela ocorre no `LateUpdate` (nunca dentro do callback).
- A raiz do Front entra como primeiro filho de `ModalLayer`, abaixo dos diálogos, opaca.
- O Front lê Tab, Enter e Esc só fora de `Loading`/`None` e ignora enquanto `Dialogs.BlocksInput`.
- Login em UXML (emenda T5.10, FR-1): `Assets/UI/Front/Login.uxml` tem a raiz `front-login`, o `background`, a `window` (rótulos, campos `user` e `password`, botões `save-id`, `connect`, `exit`) e o rótulo `waiting`; o layout é do `Front.uss`. O `FrontController` guarda o `VisualTreeAsset` num campo serializado (`loginAsset`, ligado na `Bootstrap.unity`), instancia-o e o `LoginView` busca os elementos com `Q<>` por nome; a raiz `front-login` sai do `TemplateContainer` e entra na raiz do Front. Ficam em código só os dados e o estado: imagens do `FrontSkin` (janela, botões com os 3 estados, caixa "Salvar ID", ladrilhos do fundo), valor salvo do usuário, `display` e foco. O UXML traz o visual simples (classes `--plain`); com a imagem, o código tira a classe e os rótulos. `LoginView.CreateBackground` e `CreateButton` continuam para as outras telas, ainda em código.
- Lista de servidores em UXML (emenda T5.11, FR-6): `ServerList.uxml` tem o fundo, a `window` (título, `ListView` `servers`, `ok`, `cancel`, `waiting`) e a linha é o `ServerRow.uxml`, `item-template` da `ListView`. O `FrontController` guarda o asset em `serverListAsset`; o `ServerListView` só liga `itemsSource`, `bindItem`, eventos e as imagens do `FrontSkin`.
- Seleção em UXML (emenda T5.12, FR-9): `CharacterSelect.uxml` tem o fundo, o véu, a grade (15 instâncias de `CharacterSlot.uxml`, `slot-0` a `slot-14`), o painel com as 12 linhas e os botões; o asset fica em `characterSelectAsset`. O código põe as imagens do `FrontSkin` e os dados; o tamanho do retrato e o centro da moldura continuam em código, porque seguem a célula do `CharacterPortraits` e o tamanho de cada imagem.
- Criação em UXML (emenda T5.13, FR-13): `Creation.uxml` tem a janela e todos os botões nomeados (`race-*`, `sex-*`, `style-1` a `style-23`, `colour-0` a `colour-8`, `rotate-*`, `make`, `close`), com as posições; o asset fica em `creationAsset`. O código põe as imagens, o estado marcado, as miniaturas e o retrato (cujo tamanho segue a célula do `CharacterPortraits`).
- PIN em UXML (emendas T5.14 e T5.15, FR-7, FR-8): `Pin.uxml` tem a janela inteira (`title`, `body` com `prompt`, `message`, `key-0` a `key-9`, `reset`, os campos `password`, `new`, `repeat`, `confirm`, `change`, `cancel`, e `footer`); o asset fica em `pinAsset`. As imagens (`basic_interface/2ndpassword_bg`, `btn_num*`, `btn_numr*`) entram no `FrontSkin` pelo `RoFrontSkinImporter`; título e rodapé vêm do `UiSkin`. O dígito de cada tecla vem do seed do servidor. `ChangePin` vale em `Change` e em `Enter` (troca voluntária, `0x08BE`).
- Carregamento em UXML (emenda T5.16, FR-17): `Loading.uxml` tem a raiz `front-loading`, `loading-image` e a barra `loading-progress`; o asset fica em `loadingAsset`. O sorteio e a carga da imagem seguem no código (§4.12).
- Login: usuário e senha com menos de 4 caracteres avisam sem enviar; máximo 23. Senha com `isPasswordField`, zerada logo após `StartLogin`. "Salvar ID" grava só o usuário ao conectar; desmarcado, apaga a chave. Botão sair chama `Application.Quit`.
- Falha ou queda: um único aviso com `FrontMessages.ForFailure`; ao confirmar, `Flow.Reset()` (limpa o `SessionContext`) e tela de login. Janelas, unidades, cena e sons saem pelo caminho já existente do `WorldBootstrap` e do `WorldSoundBinding`.
- Lista de servidores: nome, novidade (`State`), manutenção (`Property == 1`) e população. No `PACKETVER` alvo, `UserCount` é a classe 0..3 (4 = sem indicação), não uma contagem. Duplo clique ou Enter chama `SelectServer`; cancelar chama `ReturnToLogin`.

Códigos para mensagens (id de `msgstringtable`):

| Origem | Mapa |
|---|---|
| `0x0081` (verificado em `clif.cpp`) | 0:3, 1:4, 2:5, 3:241, 4:264, 5:305, 8:440, 9:529, 10:530, 15:579, outro:3 |
| Recusa de login (a conferir na tabela) | 0:6, 1:7, 2:8, 3:3, 4:266, 5:310, 6:449 (com a data), outro:9 |
| Exclusão | resultados do servidor para `0x718..0x71e` (a conferir) |
| Criação | `0x00`:10, `0xFF`:11; `0x01`, `0x02`, `0x03` a localizar |
| Falhas locais | conexão: 1/2; queda: 3 |

Id ausente na tabela usa um texto pt-BR fixo em `FrontMessages`.

### 4.9 Seleção e retratos

Satisfies FR-9, FR-10, FR-11, FR-12, FR-15, FR-16.

```csharp
public sealed class CharacterGridModel   // puro: página, slot selecionado, travado, ocupado, modo de troca
public sealed class CharacterPortraits : IDisposable
{
    public CharacterPortraits(UnitLoader loader, Material material, int layer, int cells);
    public Texture Texture { get; }
    public void Set(int cell, in UnitLook look, UninarokDirection facing);
    public void Clear(int cell);
    public void Tick(float deltaTime);
}
```

- Retratos seguem o `SkillWindowPortrait`: camada `UiPortrait`, câmera ortográfica para `RenderTexture`, `UnitSystem.Unregister` e `StepOne`. Uma câmera para as 15 células, longe (Y -20000) para não ver o retrato da janela de habilidades.
- Aparência via `EntityLookMapping.ToUnitLook`. O `UnitLoader` usa um `AddressablesUnitAssetSource` próprio do Front, liberado junto com os retratos ao sair da seleção.
- Painel: mapa, classe, nível, EXP, HP, SP e os 6 atributos do selecionado.
- Setas e clique selecionam (setas atravessam páginas); duplo clique, Enter ou iniciar chamam `SelectCharacter`. Recusa de entrada mostra o motivo e fica na seleção. Último personagem salvo ao entrar e reselecionado. Esc pede confirmação e chama `ReturnToLogin`.
- Excluir: confirmação, depois tempo restante no slot (texto atualizado uma vez por segundo) e botão cancelar. Vencido o prazo: `Dialogs.Input` de 6 dígitos (`AAMMDD`), validado antes de enviar e não retido.
- Trocar slot: botão visível só com `SlotChangeEnabled != 0`; clicar no destino e confirmar. Falha avisa.
- Grade ociosa: sem alocação por frame.

### 4.10 PIN

Satisfies FR-7, FR-8.

`PinView` sobre a seleção, aberta para `Enter`, `Create` e `Change`. Quatro cliques preenchem o campo em curso, que mostra asteriscos; "Confirmar" passa ao campo seguinte e, no último, envia. Há "Resetar" (apaga tudo), "Trocar" (só no passo de digitar) e "Sair" (`ReturnToLogin`, FR-7). `Waiting` mostra a seleção com as ações desabilitadas.

### 4.11 Criação

Satisfies FR-13, FR-14.

```csharp
public sealed class CreationModel   // puro: raça, sexo, cabelo, cor, nome, slot; monta CharacterDraft
```

- Humano (`JOB_NOVICE`) ou Doram (`JOB_SUMMONER`); estilos: 23 humanos e 6 Doram por sexo, id = número da imagem; 9 cores (faixa 0..8 a conferir contra os sprites).
- Cada escolha atualiza o `CharacterPortraits` de 1 célula; setas de giro mudam o `UninarokDirection`.
- Nome validado (4 a 23 bytes) antes de enviar; sem atributos. `0x006E` mostra o motivo e mantém as escolhas. Sucesso volta à grade com o novo slot selecionado. Cancelar volta à seleção.

### 4.12 Loading

Satisfies FR-17.

```csharp
public float Progress { get; }          // MapSceneLoader: PercentComplete da cena em carga
public float MapLoadProgress { get; }   // WorldBootstrap
```

Imagem sorteada quando a tela passa de outra para `Loading` (não troca durante a mesma carga). Barra: `ConnectingToMap` 0, `LoadingMap` até 90% por `MapLoadProgress`, 100% em `MapReady`, quando some. Falha de carga da imagem deixa fundo preto com a barra.

### 4.13 Música

Satisfies FR-19.

Ao mostrar `Login`, `ServerList` ou `Characters`, `FrontController` chama `SoundSystem.Music.PlayTrack("01")`. A mesma faixa não reinicia. A chamada no `LateUpdate` acontece depois do `CloseSession` do `WorldSoundBinding`, que por isso não muda. Ao entrar no mapa, o `EnterMap` existente faz a transição.

### 4.14 Login automático de dev

Satisfies FR-20. Tudo sob `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.

`DevAutoLoginDriver.Driving`: `true` com credenciais configuradas até chegar a `InGame`, falhar, ou o PIN exigir digitação. Enquanto `true`, o `FrontController` não mostra telas. O driver passa a esperar `PinGate.Passed` (hoje espera o `PinState`, que nunca chega no rAthena sem PIN). Depois de uma queda não há novo login automático. Sem credenciais, a tela de login aparece. `docs/devtools-commands.md` atualizado no mesmo commit.

## 5. Threading and lifecycle

Satisfies FR-18, FR-19 (e vale para todos).

- Tudo na thread principal; a thread de rede não muda. `server.json` é lido uma vez na inicialização.
- `FrontController` assina `NetworkFlow` e `CharacterManager` em `Start` e solta em `OnDestroy`. Cada view libera seus handles Addressables e `RenderTexture` ao ser escondida.
- `ReturnToLogin` fecha a conexão sem produzir `Failure`.
- Dados de sessão somem em `Context.Reset()`; preferências em `PlayerPrefs` permanecem.

## 6. Test plan

Só `PinGate`, fluxo e telas reais dependem de servidor para a conferência final; todos os testes automatizados rodam sem servidor. Sem fixtures novas: layouts vêm do fonte do Hercules.

| Suíte | Testes | Test-first |
|---|---|---|
| `Networking.Tests` | `PacketSizeTests`, `PacketDecodeTests` (bytes dourados dos 17 pacotes e do slot de 1 byte) | sim |
| `Networking.Tests` | `PinScrambleTests` (vetores derivados de `pincode.cpp`) | sim |
| `Networking.Tests` | `PinGateTests` (estados, graça, `0x08C5`, sem resposta, bloqueio de comandos) | sim |
| `Networking.Tests` | `FlowTransitionTests` (`ReturnToLogin`, motivos, `0x0081`, `0x006C`), `CharacterRequestTests` (timeout, upsert, data) | sim |
| `Networking.Tests` | `LoginServerConfigTests`, `SecretLoggingTests` (senha, PIN e nascimento não aparecem em log) | sim |
| `UI.Tests` | `UiKeyboardTests`, `UiDialogsTests` (pilha, captura, frame de liberação) | sim |
| `Front.Tests` | `FrontScreensTests`, `FrontMessagesTests`, `CharacterGridModelTests`, `CreationModelTests`, `FrontPrefsTests`, `LoginValidationTests` | sim |
| `Front.PlayTests` | `FrontFlowPlayTests` com `FakeNetworkClient`: telas por estado, aviso de queda, loading | não |

Conferência manual do dono (dados do cliente e Hercules local): ciclo login, criar, excluir, PIN, entrar, cair e voltar em build release; fidelidade visual e música; geração de lixo com as telas paradas (Profiler).

Fases para as tarefas: (1) rede: config, pacotes, motivos, PIN, comandos; (2) teclado, diálogos e linha de dev; (3) assembly Front, importador, login, servidores, avisos, música; (4) seleção, retratos, PIN, criação, exclusão, troca; (5) loading, login automático, montagem na `Bootstrap.unity` (com a main integrada) e conferência.

## 7. Migration and compatibility

Satisfies FR-3, FR-7, FR-20.

- O portão de PIN passa a bloquear `SelectCharacter`/`CreateCharacter`: testes existentes de fluxo e `CharacterManager` precisam injetar `0x08B9` OK.
- `FlowFailure` ganha `Reason`; ajustar construções existentes.
- `PinState` atual continua exposto; o driver de dev migra para `PinGate`.
- `DevCommandLine` muda só a forma de abrir.
- Nenhum dado persistido anterior a migrar.

**Som de botão (FR-21).** Os botões do `Uninarok.Front` e do `UiDialogs` aberto antes do mapa tocam `data/wav/버튼소리.wav` pelo sistema de som da SPEC-0013 (o mesmo arquivo que a 0022 usa no sussurro e na sala). Entra na fase das telas; verificação manual.

## 8. Decisions

| Escolhido | Rejeitado, e por quê |
|---|---|
| `StreamingAssets/server.json` (FR-5) | Argumento de linha de comando (exige editar atalho); `PlayerPrefs` (sem como editar); ScriptableObject (exige rebuild); `clientinfo.xml` do RO (não vai no build) |
| Tela derivada do `FlowState` no `FrontController` | Cena por tela (ONDA-1: cena única); pilha própria de telas (duplica o estado do fluxo) |
| Esperar a `0x08B9` e só então perguntar com `0x08C5` | Perguntar sempre: o Hercules responde "criar PIN" mesmo com PIN existente |
| `2`/`4` só definem o passo se nenhum estado o fixou antes (correção T5.8, FR-7, FR-8); `4` vale como `Create` (no Hercules o valor não é enviado) | Ignorar a resposta ao `0x08C5`: no rAthena ela é o estado verdadeiro. Aumentar a graça: só reduz a chance |
| `0x0081` código 8 usa o id 440 da `msgstringtable` (correção T5.9, FR-18), conferido na tabela importada | 441, do plano original: nela é "Soltar Ave" |
| Cancelar no PIN volta ao login (FR-7) | Janela sem saída: o jogador ficaria preso |
| Operações da seleção com `Pending` no manager | Um `FlowState` por operação: afeta todos os consumidores do estado |
| Prazo de exclusão em `SessionContext.DeleteDeadlines`, em tempo do `IClock` | Guardar o valor cru do servidor: a tela teria de saber qual dos dois formatos veio e quando chegou |
| `FailureCode` existente para `0x0081` e `0x006C` | Código novo por motivo: `ReasonSource` já distingue |
| Upsert por `CharId` no `0x0B72` | Substituir a lista: a página vazia final apagaria tudo |
| Esc do diálogo na pilha do `UiWorldBinder` em jogo | Diálogo ler Esc sozinho: a mesma tecla fecharia também a janela da frente |
| Retratos com `UnitView` e `RenderTexture` (padrão existente) | Compor sprites em `VisualElement`: reimplementaria camadas e âncoras; câmera por slot: 15 câmeras |
| Teclado, abas e diálogos em UI Toolkit | O ecossistema cobre; não há código próprio de foco além da regra de captura |

## 9. Risks

- rAthena não testado: resposta ao `0x08C5`; se a lista vem só paginada (`0x09A0`/`0x09A1`/`0x099D`), o que pediria pacotes extras; campos do `0x082D` e códigos de exclusão. Conferir no primeiro teste contra rAthena.
- Mapa de códigos de recusa de login e ids de várias mensagens ainda não conferidos (4.8).
- Imagens do teclado de PIN e conjunto do fundo de login não confirmados.
- Estilos de cabelo 13 a 23 usam o número do arquivo como id; validar contra os sprites do catálogo e o limite do servidor.
- A faixa de login `01` é suposição da spec; depende de confirmação no cliente original.
- A graça de 1 s pode ser curta em rede lenta com Hercules; a `0x08B9` tardia ainda é aplicada e reabre o PIN, e a resposta ao `0x08C5` que vem depois não troca o passo.

## 10. Traceability

| FR | Plan sections |
|---|---|
| FR-1 | 4.7, 4.8 |
| FR-2 | 4.8 |
| FR-3 | 4.4, 4.8, 4.9, 6 |
| FR-4 | 4.2, 4.3, 4.8 |
| FR-5 | 4.1 |
| FR-6 | 4.5, 4.8 |
| FR-7 | 4.2, 4.4, 4.10 |
| FR-8 | 4.2, 4.4, 4.10 |
| FR-9 | 4.2, 4.5, 4.7, 4.9 |
| FR-10 | 4.9 |
| FR-11 | 4.5, 4.6, 4.9 |
| FR-12 | 4.2, 4.5, 4.9 |
| FR-13 | 4.7, 4.11 |
| FR-14 | 4.5, 4.8, 4.11 |
| FR-15 | 4.2, 4.5, 4.9 |
| FR-16 | 4.2, 4.5, 4.6, 4.9 |
| FR-17 | 4.7, 4.12 |
| FR-18 | 4.3, 4.6, 4.8, 5 |
| FR-19 | 4.13 |
| FR-20 | 4.14, 7 |
