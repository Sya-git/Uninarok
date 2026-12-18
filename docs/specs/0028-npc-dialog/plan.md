# PLAN-0028: Conversa com NPCs

| Implements | [spec.md](spec.md) | Status | Implemented (emenda FR-13 aprovada pelo dono em 2026-12-18; código pendente) | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

Fronteiras com os outros planos: [ONDA-1](../ONDA-1.md) (normativo). Pacotes: [INDEX](../0001-networking-core/Packets/INDEX.md). Caminhos relativos a `Uninarok-client/Assets/`, salvo indicação.

## 1. Constraints and assumptions

**Pré-requisitos (já implementados quando este plano começa):**

| De | O que se consome |
|---|---|
| Tarefa base | `UiRoot.ModalLayer` |
| 0021 | `event Action<uint> OwnInput.NpcPressed`, cursor de conversa, `ItemDatabase` (`Uninarok.ClientData`) |
| 0023 | `UiRoot.Keyboard` (`Capture()`, `Captured`, `Submit`), `UiDialogs` |

**Regras da spec que cruzam com os outros planos:**

- `Enter`, `Espaço` e setas vão ao diálogo de NPC aberto, mesmo com o campo principal do chat focado (FR-4).
- A trava da conversa impede andar, atacar, pegar item e usar skill (FR-8). O Hercules local também recusa coleta (`clif_parse_TakeItem`, com `0x0B41` de falha) e skill (`skill_enabled_npc: 0`) durante um script, e recusa consumir e largar item (`item_enabled_npc: 0x1` só deixa equipar), o que é assunto da 0026. Sentar e virar são aceitos e não são travados.

**Suposições deste plano:**

- **[S-3]** Uma caminhada já pedida quando a conversa abre (NPC de área) termina no destino. Não há pacote para pará-la, e o cliente não pede outra (FR-8).
- **[S-4]** `msgstringtable` não é usada: os botões são as imagens do cliente.
- **[S-5] (fechada)** Listagem dos dados extraídos (`Editor/GRF Resources~/data`): os botões são `texture/유저인터페이스/{btn_next,btn_close,btn_ok,btn_cancel}.bmp`, cada um com `_a` e `_b`. Não há imagem identificável como fundo das caixas do NPC. As ilustrações estão em `texture/유저인터페이스/illust/`, sem subpastas, em `.bmp` e `.png` (mais um `thumbs.db`); há nomes repetidos nas duas extensões, por exemplo `bat_crua1`. Detalhes no §4.7.

**Fatos do Hercules (`Hercules-2026.09`, lidos em `clif.cpp`, `script.cpp`, `npc.cpp`, `pc.cpp`) que decidem o desenho:**

| # | Fato | Consequência |
|---|---|---|
| H1 | Em `PACKETVER` 20220406, `mes2`/`next2` usam `0x00B4`/`0x00B5`; `0x0972`, `0x0973` e `0x0BA2` não são enviados | Não implementados |
| H2 | `close` manda `0x00B6` e o script espera o `0x0146` se já houve `mes`, mesmo com a caixa vazia | O botão Fechar aparece em uma caixa aberta, com ou sem texto |
| H3 | Cancelar um `menu`/`select` (255) encerra o script **sem enviar nada** | O cliente fecha a caixa ao cancelar |
| H4 | `warp; close;` manda `0x0091` e depois `0x00B6`; o servidor ignora pacotes até o `MAP_LOADED` | `0x00B6` sem caixa aberta é respondido com `0x0146`, adiado até `InGame` |
| H5 | O número da opção conta só as opções **não vazias**; um índice fora da faixa desconecta o jogador | O cliente descarta as vazias e envia o índice (base 1) da lista mostrada |
| H6 | Clicar em NPC com script aberto responde "ocupado" | Com a conversa aberta, `0x0090` não é enviado |
| H7 | Na morte, o servidor limpa o script sozinho | O cliente só fecha, sem enviar |
| H8 | NPC de loja (`0x00C4`) não prende o personagem no servidor; `0x00C5` só serve para abrir a loja | Na loja, o FR-11 é só não mostrar nada e não travar |
| H9 | Abrir o armazém envia as listas (`invType` 2) e sempre o `0x00F2`; com ele aberto o servidor recusa andar, até um `0x0193` (`storage.cpp` 181-214, `clif.cpp` 4865, 14422, `packets.h` 367) | Todo `0x00F2` é respondido com `0x0193` (FR-11) |
| H10 | `progressbar` para o script, envia `0x02F0` (cor, segundos) e espera o `0x02F1`; resposta antes do prazo encerra o script; `0x02F2` cancela a barra (`script.cpp` 24896, `clif.cpp` 11817) | O cliente responde só depois do tempo (FR-12) |
| H11 | `cloakonnpc`/`cloakoffnpc` mudam `OPTION_CLOAK` (`0x4`, `status.hpp` 3028) e o servidor avisa com `0x0229` (`clif_changeoption`, `clif.cpp` 4380 no rAthena, 4310 e 4339 no Hercules): `<id>.L <body>.W <health>.W <option>.L <karma>.B`, 15 bytes em 20220406. Na entrada, o rAthena inverte o bit por jogador (`cloaked_npc`, `clif.cpp` 1120); `npc.cpp` 1059 manda o `0x0229` só ao jogador alvo. `0x0984` não é isso: é `ZC_EFST_SET_ENTER2` (ícone de status). O `0x028A` (`clif_changeoption2`) também leva opções, mas só de status em NPC/monstro, não de camuflagem | O cliente só lê o bit recebido (FR-13); `0x0984` e `0x028A` ficam fora |

## 2. Architecture

Satisfies FR-1 a FR-13.

```mermaid
flowchart LR
    I[OwnInput<br/>0021] -- NpcPressed --> B[NpcDialogBinder]
    S[Servidor] -- 0x00B4..0x01D4 --> M[OwnNpcDialog<br/>Uninarok.World]
    B -- Talk / Next / Choose --> M
    M -- 0x0090, 0x00B8, 0x0146... --> S
    M -- SetLock --> C[OwnCharacter]
    C -. Locked .-> K[OwnCombat / OwnSkillUse]
    M -- Changed --> B
    B --> V[Vistas UI Toolkit<br/>caixa, menu, entrada, ilustração]
    K2[UiRoot.Keyboard.Submit<br/>0023] -- Enter 10 --> B
```

- O modelo (`OwnNpcDialog`) guarda o texto cru e o estado; é regra pura, testável sem cena.
- A vista reage a `Changed` e formata o texto (links e cores) só quando ele muda.
- A conversa iniciada pelo servidor (FR-2) usa o mesmo caminho: os pacotes abrem a caixa, com ou sem `Talk` antes. O `NpcID` do pacote é ecoado; o cliente não exige que a unidade exista (NPC falso de item).

Estados (a caixa de texto e o pedido pendente são independentes):

```mermaid
stateDiagram-v2
    [*] --> Fechado
    Fechado --> Lendo: 0x00B4
    Fechado --> Pedido: 0x00B7 / 0x0142 / 0x01D4
    Lendo --> Pedido: 0x00B5 / 0x00B6 / 0x00B7 / 0x0142 / 0x01D4
    Pedido --> Lendo: jogador responde
    Pedido --> Fechado: Fechar / Cancelar
    Lendo --> Fechado: troca de mapa / morte / 0x00C4
    Pedido --> Fechado: troca de mapa / morte / 0x00C4
```

## 3. Assemblies and file layout

Nenhum assembly novo.

| Arquivo | Ação | Assembly |
|---|---|---|
| `Scripts/Networking/Runtime/Packets/In/Map/NPC_*.cs` (9) e `Out/Map/NPC_*.cs` (6) | novos | `Uninarok.Networking` |
| `Packets/In/Map/{STORAGE_COUNT,PROGRESS_BAR,PROGRESS_CANCEL}.cs`, `Out/Map/{STORAGE_CLOSE_REQUEST,PROGRESS_DONE}.cs` | novos | idem |
| `Scripts/Networking/Runtime/Packets/PacketIds.cs` | constantes, na posição ordenada | idem |
| `Scripts/Networking/Runtime/Text/WireText.cs` | `ReadString`, `WriteString` | idem |
| `docs/specs/0001-networking-core/Packets/{In,Out}/MapServer/*.md`, `INDEX.md` | docs, no mesmo commit do código | |
| `Scripts/World/Npc/OwnNpcDialog.cs`, `ActionLock.cs`, `NpcTextMarkup.cs` | novos | `Uninarok.World` |
| `Scripts/World/OwnCharacter.cs`, `Combat/OwnCombat.cs`, `Skills/OwnSkillUse.cs`, `WorldSession.cs` | alterados | idem |
| `Scripts/UI/RoColorText.cs` | novo | `Uninarok.UI` |
| `Scripts/World/UI/Npc/NpcDialogBinder.cs`, `NpcTextBoxView.cs`, `NpcMenuView.cs`, `NpcInputView.cs`, `NpcIllustrationView.cs`, `NpcIllustrationCache.cs`, `NpcSkin.cs` | novos | `Uninarok.World.UI` (+ referência a `Uninarok.ClientData`) |
| `UI/Npc/NpcDialog.uss`, `NpcTextBox.uxml`, `NpcIllustration.uxml`, `NpcMenu.uxml`, `NpcMenuRow.uxml`, `NpcInput.uxml` | novos (emenda T7.1 a T7.3: o `.uss` saiu de `Scripts/World/UI/Npc/`) | |
| `Scripts/Networking/Runtime/Packets/In/Map/UNIT_STATE_CHANGE.cs` (FR-13) | novo | `Uninarok.Networking` |
| `PacketIds.cs` | `UNIT_STATE_CHANGE = 0x0229` | idem |
| `docs/specs/0001-networking-core/Packets/In/MapServer/UNIT_STATE_CHANGE.md`, `CATALOG.md`, `INDEX.md` (FR-13) | doc novo e linhas, no mesmo commit do código | |
| `Scripts/World/Entity.cs`, `WorldModel.cs`, `WorldSession.cs` (FR-13) | alterados: `Entity.Options`, `Cloaked`, `SetOptions`; tratadores de entrada e do `0x0229` | `Uninarok.World` |
| `Scripts/World/View/EntityLookMapping.cs`, `WorldPresenter.cs`, `Combat/UnitPicker.cs`, `OwnInput.cs`, `Scripts/World/UI/TargetNamesView.cs` (FR-13) | alterados: `IsHidden` no lugar de `IsInvisible` | `Uninarok.World.View`, `Uninarok.World.UI` |
| `Scripts/World/UI/UiWorldBinder.cs` | `public UiEscapeStack Escape` (também usado pela 0022) | idem |
| `Scripts/World/View/WorldInputActions.inputactions` | ações `DialogSpace`, `DialogUp`, `DialogDown` no mapa `World` | |
| `Editor/RoImport/Editor/Ui/RoNpcSkinImporter.cs`, `RoNpcIllustrationImporter.cs` | novos | `Uninarok.RoImport.Editor` |
| `Data/UI/NpcSkin.asset` | gerado | |
| `Scenes/Bootstrap.unity` | `NpcDialogBinder` ligado (só na tarefa de ligação) | |
| `docs/editor-tools.md` (raiz do repo) | dois menus novos | |

Sem comando nem tecla de dev nesta spec (nem no FR-13): `docs/devtools-commands.md` não muda.

## 4. Component contracts

### 4.1 Pacotes

Satisfies FR-1 a FR-7, FR-9, FR-11, FR-12.

| ID | Nome | Tam. | Campos após o cabeçalho |
|---|---|---:|---|
| `0x0090` (saída) | `NPC_CLICK` (doc existe) | 7 | `u32 npc`, `u8 type = 1` |
| `0x00B4` | `NPC_DIALOG_TEXT` | var | `u32 npc`, `string` |
| `0x00B5` | `NPC_DIALOG_NEXT` | 6 | `u32 npc` |
| `0x00B6` | `NPC_DIALOG_CLOSE` | 6 | `u32 npc` |
| `0x00B7` | `NPC_DIALOG_MENU` | var | `u32 npc`, `string` (opções separadas por `:`) |
| `0x00B8` (saída) | `NPC_MENU_CHOICE` | 7 | `u32 npc`, `u8 choice` (1 a 254; 255 cancela) |
| `0x00B9` (saída) | `NPC_NEXT_REQUEST` | 6 | `u32 npc` |
| `0x00C4` | `NPC_SHOP_SELECT` | 6 | `u32 npc` |
| `0x0142` | `NPC_INPUT_NUMBER` | 6 | `u32 npc` |
| `0x0143` (saída) | `NPC_NUMBER_ANSWER` | 10 | `u32 npc`, `i32 value` |
| `0x0146` (saída) | `NPC_CLOSE_REQUEST` | 6 | `u32 npc` |
| `0x01B3` | `NPC_ILLUSTRATION` | 67 | `char image[64]`, `u8 position` (255 esconde) |
| `0x01D4` | `NPC_INPUT_TEXT` | 6 | `u32 npc` |
| `0x01D5` (saída) | `NPC_TEXT_ANSWER` | var | `u16 len`, `u32 npc`, `string` com NUL (até 70 bytes mais o NUL, `CHATBOX_SIZE`) |
| `0x08D6` | `NPC_DIALOG_CLEAR` | 6 | `u32 npc` |
| `0x00F2` | `STORAGE_COUNT` | 6 | `u16 amount`, `u16 max` (nenhum usado aqui) |
| `0x0193` (saída) | `STORAGE_CLOSE_REQUEST` | 2 | nenhum |
| `0x02F0` | `PROGRESS_BAR` | 10 | `u32 color` (ignorada), `u32 seconds` |
| `0x02F1` (saída) | `PROGRESS_DONE` | 2 | nenhum |
| `0x02F2` | `PROGRESS_CANCEL` | 2 | nenhum |

Pacotes frios: os de texto alocam `string`. Payload curto ou sobrando: `PacketFormatException` (padrão da 0001).

```csharp
// WireText: texto de tamanho variável, mesma tabela Windows-1252; a leitura para no primeiro NUL.
// Escrita: wireBytes inclui o NUL; corta o excesso; fora do 1252 vira '?'. A 0022 consome os dois.
public static string ReadString(ReadOnlySpan<byte> bytes);
public static void WriteString(ref PacketWriter w, int wireBytes, string value); // NUL e zeros no resto
```

### 4.2 `OwnNpcDialog` (`Uninarok.World`)

Satisfies FR-1 a FR-9, FR-11, FR-12. Exposto como `WorldSession.NpcDialog`; tem os próprios tratadores.

```csharp
public enum NpcPrompt : byte { None, Next, Close, Menu, Number, Text }

public sealed class OwnNpcDialog
{
    public bool BoxOpen { get; }                  // caixa de texto na tela (pode estar vazia)
    public string Text { get; }                   // cru, com ^RRGGBB e tags
    public NpcPrompt Prompt { get; }
    public IReadOnlyList<string> Options { get; } // só as não vazias
    public string Illustration { get; }           // null: nenhuma
    public byte IllustrationPosition { get; }
    public bool IsOpen { get; }                   // BoxOpen || Prompt != None
    public event Action Changed;

    public bool Talk(uint npcId);                 // 0x0090
    public bool Next();                           // 0x00B9, limpa o texto
    public bool PressClose();                     // 0x0146, fecha
    public bool Choose(int index);                // base 0; envia index + 1
    public bool CancelMenu();                     // 255, fecha (H3)
    public bool AnswerNumber(int value);
    public bool AnswerText(string value);         // vazio: false, nada enviado
    public void Tick(double now);                 // segundos, relógio do chamador; responde a barra de progresso

    internal void Register(Subscriptions subscriptions);
    internal void Close();                        // fim da conversa; não envia
    internal void Reset();                        // Close + descarta o fechamento adiado e a barra pendente
    internal void FlushPendingClose();            // ao entrar em InGame
}
```

Regras:

- **`Talk`:** nada se `IsOpen`, se `!Own.CanAct` ou se `Own.Locked`. Não trava antes da resposta (loja e NPC sem fala não respondem com diálogo).
- **`0x00B4`:** `BoxOpen = true`; acrescenta a fala em uma linha nova (`\r\n` e `\r` viram quebra ou espaço).
- **`0x00B5`:** `Prompt = Next`. **`0x08D6`:** esvazia o texto.
- **`0x00B6`:** se `BoxOpen`, `Prompt = Close`. Senão, `Close()` e responde `0x0146` (se o fluxo não está em `InGame`, guarda o `NpcID` para `FlushPendingClose`) (H4).
- **`0x00B7`:** divide por `:`, descarta vazias (H5), `Prompt = Menu`. Sem nenhuma opção: `CancelMenu()`.
- **`0x0142`/`0x01D4`:** `Prompt = Number`/`Text`.
- **`0x01B3`:** `position == 255` ou nome vazio apaga a ilustração. Ela não abre nem trava nada sozinha.
- **`0x00C4`:** `Close()`; nada é enviado (H8).
- **`0x00F2`:** envia `0x0193` na hora, sem olhar o conteúdo (FR-11, H9). As listas do armazém (`invType` 2) são ignoradas, e o `0x00F8` de resposta não é tratado. A 0030 remove este tratador.
- **Barra de progresso (FR-12, H10):** `0x02F0` guarda a duração pendente; o primeiro `Tick` depois dele fixa o prazo (`now + seconds`, assim nunca responde antes); vencido o prazo, envia `0x02F1` uma vez, em `InGame` e com o próprio vivo (senão espera). `0x02F2` descarta. A pendência não é parte da conversa: não abre caixa, não liga a trava e sobrevive à troca de mapa (`Close` não a apaga, só `Reset`).
- Cada ação do jogador exige o `Prompt` correspondente, envia e só então volta a `None`; assim um duplo `Enter` não envia duas vezes. `Send` falso: o pedido continua na tela.
- A primeira transição para `IsOpen` liga `ActionLock.NpcDialog`; `Close()` desliga.
- Se, depois de uma resposta, não houver caixa nem pedido (menu ou entrada sem fala antes), o modelo chama `Close()` e solta a trava; o próximo pacote de diálogo reabre a conversa (D18).

Ligações no `WorldSession` (só linhas curtas): criar no construtor; `Register` no `Subscribe()`; `FlushPendingClose()` quando `OnStateChanged` recebe `InGame`; `Reset()` no ramo que sai do servidor de mapa; `Close()` em `EndMap()` (troca de mapa, FR-9) e em `OnVanish` quando o próprio personagem morre (FR-9, H7).

### 4.3 Personagem travado

Satisfies FR-8. Contrato do ONDA-1 §1.

```csharp
[Flags] public enum ActionLock : byte { None = 0, NpcDialog = 1, ChatRoom = 2 }

// OwnCharacter
public bool Locked { get; }
public void SetLock(ActionLock value, bool on);
```

- Ao passar de livre para travado: envia `STOP_ATTACK` se há ataque pedido, `Combat.Cancel()` e `SkillUse.Cancel()`.
- Com `Locked`, nada é enviado:

| Ponto | Resultado |
|---|---|
| `OwnCharacter.CheckWalk` (cobre `RequestWalk` e a aproximação) | `WalkRequestResult.Locked` (novo, no fim) |
| `OwnCombat.Attack` | `AttackResult.Locked` (novo, no fim) |
| `OwnCombat.PickUp` | `false` |
| `OwnSkillUse.CheckOwn` (cobre `Choose`, `UseOnUnit`, `UseOnCell` e o `UseFromItem` da 0026) | `SkillUseResult.Locked` (novo, no fim) |

- `OwnInput` não muda.

### 4.4 Texto

Satisfies FR-3.

```csharp
namespace Uninarok.UI  { public static class RoColorText { public static string ToRichText(string text); } }
namespace Uninarok.World { public static class NpcTextMarkup { public static string StripLinks(string text, Func<uint, string> itemName); } }
```

- Ordem: `StripLinks` e depois `ToRichText`.
- `StripLinks`: `<ITEM>`, `<ITEMLINK>`, `<NAVI>`, `<URL>`, `<ITEML>` e afins viram só o nome (o trecho antes de `<INFO>`). `<ITEML>` não traz nome: depois de 5 caracteres de posição e 1 marcador vem o id em base62 (`0-9a-zA-Z`); o nome vem de `ItemDatabase.Name(id, true)`. Tag malformada fica como texto.
- `ToRichText`: `^RRGGBB` vira `<color=#RRGGBB>`, fechando a anterior; `^` sem 6 dígitos hex fica literal. Todo `<` do servidor é escapado (`<noparse><</noparse>`), para o texto não injetar tags.
- `^000000` é preto literal (a caixa é clara). A 0022, com fundo escuro, pede uma sobrecarga com cor padrão se precisar.

### 4.5 Vistas

Satisfies FR-3 a FR-7, FR-10.

- Três blocos na `HudLayer` com `UiDragMover` (não são `UiWindow`, sem título nem X), classe `ui-blocks-world`, posição por `UiRoot.Positions` com os ids `NpcDialog.Text`, `NpcDialog.Menu`, `NpcDialog.Input`.
- **Caixa de texto:** `ScrollView` com um `Label` (rich text); ao chegar fala, rola até o fim. O deslocamento é `max(0, highValue)`: texto que cabe na área fica no topo, como no cliente original (emenda T7.4). Botão Avançar ou Fechar conforme `Prompt`.
- **Menu:** linhas em um `ScrollView`, a primeira selecionada; clique seleciona, duplo clique ou OK escolhe; Cancelar. A seleção fica visível ao mover com as setas.
- **Entrada:** `TextField` focado ao abrir, mais OK. Número: só dígitos, até 10; acima de `int.MaxValue` é limitado; vazio não envia. Texto: `maxLength` 70. Enquanto aberta, segura `UiRoot.Keyboard.Capture()` (FR-6).
- Botões, linhas e barras de rolagem com `focusable = false`, para o UI Toolkit não acionar o botão focado com `Enter`/`Espaço`/setas além do nosso caminho.
- A área de arrasto é o fundo/borda de cada bloco (o `UiDragMover` só inicia no próprio alvo); os rótulos decorativos usam `PickingMode.Ignore`.
- **Ilustração:** elemento no fundo da `HudLayer` (`SendToBack`), `PickingMode.Ignore`, sem arrasto. Posição: 0 inferior esquerdo, 1 inferior centro, 2 inferior direito, 3 e 4 centro.

**UXML** (emendas T7.1 a T7.3): a moldura de cada vista é um `.uxml` em `UI/Npc/` (`NpcTextBox.uxml`, `NpcIllustration.uxml`, `NpcMenu.uxml`, `NpcInput.uxml`; as opções do menu, itens dinâmicos, são clonadas de `NpcMenuRow.uxml`), clonado pela vista, que o põe na `HudLayer` e liga eventos e dados (`Q<>` por nome); o `NpcButton` é um `[UxmlElement]` declarado nos `.uxml` (o rótulo de reserva vem de lá e o código o tira quando há imagem no `NpcSkin`). Os `.uxml` são campos do `NpcDialogBinder` (`TextBoxTree`, `IllustrationTree`, `MenuTree`, `MenuRowTree`, `InputTree`), ligados na cena Bootstrap; `NpcDialog.uss` fica na mesma pasta.

### 4.6 `NpcDialogBinder`

Satisfies FR-1, FR-2, FR-4 a FR-7, FR-9.

- Campos: `WorldBootstrap World`, `OwnInput Input`, `UiRoot Root`, `UiWorldBinder Ui`, `NpcSkin Skin`, `StyleSheet Styles`.
- `Input.NpcPressed` chama `World.Session.NpcDialog.Talk(id)`. Assina `Changed` e atualiza as vistas. Não edita o `WorldBootstrap`.
- No `Update`, chama `NpcDialog.Tick(Time.realtimeSinceStartupAsDouble)` (FR-12).
- Carrega o próprio `ItemDatabase` (para o `Func` do `StripLinks`) e o libera no `OnDestroy`.
- "Aceita teclas" = `IsOpen`, `!Root.Dialogs.BlocksInput` e `Input.InputEnabled` (linha de dev fechada). Sem aceitar, o tratador devolve `false`.

| Tecla | Origem | Efeito |
|---|---|---|
| `Enter` | `Keyboard.Submit`, prioridade 10 | Avançar, Fechar, OK do menu ou da entrada. Consome enquanto a conversa está aberta, mesmo esperando o servidor (FR-4) |
| `Espaço` | ação `DialogSpace` | Só Avançar ou Fechar |
| Setas | `DialogUp`/`DialogDown` | Movem a seleção do menu, sem dar a volta |
| `Esc` | `UiEscapeStack`, prioridade 8 | Fechar (se há o botão) ou Cancelar o menu; senão não consome |

- **`Esc`:** `UiWorldBinder` é dono da pilha, hoje privada; esta spec acrescenta `public UiEscapeStack Escape => _escape;`.

### 4.7 Assets do cliente

Satisfies FR-4, FR-5, FR-7.

- `NpcSkin : ScriptableObject` (só botões), gerado por `RoNpcSkinImporter` no molde do `RoHotbarSkinImporter` (menu `Uninarok/RO Import/NPC dialog skin`). Peça ausente: nula, um aviso; o botão mostra um rótulo simples.

| Botão | Normal | Hover | Pressionado |
|---|---|---|---|
| Avançar | `btn_next` | `btn_next_a` | `btn_next_b` |
| Fechar | `btn_close` | `btn_close_a` | `btn_close_b` |
| OK | `btn_ok` | `btn_ok_a` | `btn_ok_b` |
| Cancelar | `btn_cancel` | `btn_cancel_a` | `btn_cancel_b` |

  Arquivos `.bmp` em `texture/유저인터페이스/`. O fundo e a borda das três caixas são desenhados pelo `NpcDialog.uss` (caixa clara), sem imagem (D15).
- `RoNpcIllustrationImporter` (menu `Uninarok/RO Import/NPC illustrations`): converte os `.bmp` e `.png` de `texture/유저인터페이스/illust/` (outros arquivos são ignorados) pelo `Context.Texture` (chave de cor), e registra no grupo Addressables `NpcIllustrations` com endereço `npc-illust/<nome em minúsculas, sem extensão>`. Nome nas duas extensões gera uma entrada só, a do `.bmp` (regra D19 da 0002). O `NpcIllustrationCache` tira `.bmp` ou `.png` do nome recebido e passa a minúsculas antes de montar o endereço (D16).
- `NpcIllustrationCache`: carrega sob demanda pelo endereço e mantém **um** handle, liberado na troca de ilustração, em `WorldLeft` e no `OnDestroy`. Resposta atrasada de um nome que já não vale é liberada. Falha: um `LogWarning` por nome, sem imagem.

### 4.8 NPC camuflado

Satisfies FR-13. Fatos em H11. Desenho mínimo: um campo de opções no modelo, escrito pela entrada e pelo `0x0229`; a visão, o picker, o nome e o cursor passam a ler um único predicado.

```mermaid
flowchart LR
    S[Servidor] -- 0x09FD/09FE/09FF EffectState --> W[WorldSession]
    S -- 0x0229 --> W
    W -- SetOptions --> M[WorldModel.Entity.Options]
    M -- Cloaked --> H[EntityLookMapping.IsHidden]
    H --> P[WorldPresenter: Clear / SetLook]
    H --> K[TargetRules.KindOf = None]
    K --> U[UnitPicker, TargetNamesView, OwnInput]
```

**Pacote** (`Uninarok.Networking`, doc normativo no mesmo commit):

```csharp
[InPacket(PacketIds.UNIT_STATE_CHANGE, Size)]          // 0x0229, 15 bytes
public readonly struct UNIT_STATE_CHANGE
{
    public const int Size = 15;
    public readonly uint UnitId;
    public readonly ushort BodyState, HealthState;      // não usados
    public readonly int EffectState;                    // opções (OPTION_*)
    public readonly byte Karma;                         // não usado
    public UNIT_STATE_CHANGE(ReadOnlySpan<byte> payload);
}
```

Payload curto: `PacketFormatException` (padrão da 0001). `0x0119` (opção de 16 bits, `PACKETVER` < 7) não é enviado em 20220406.

**Modelo** (`Uninarok.World`):

```csharp
// Entity
public int Options;                                     // OPTION_*, do servidor; 0 = nenhuma
public const int OptionCloak = 0x4;
public readonly bool Cloaked => Kind == EntityKind.Npc && (Options & OptionCloak) != 0;  // só NPC (jogador: 0032)

// WorldModel
public void SetOptions(uint id, int options);           // id desconhecido: Trace e nada; sem mudança: nada; senão Options e Version++
```

`SetOptions` não aloca. `Upsert`/`UpsertWalking` mantêm a assinatura: o `WorldSession` chama `SetOptions(p.UnitId, p.EffectState)` logo depois, como já faz com `SetHp`; os dois ficam no mesmo tratador, então nenhum quadro desenha a unidade antes da opção. `OnStand`, `OnNew` e `OnMoveEntry` chamam; novo `OnStateChange(in UNIT_STATE_CHANGE p) => Model?.SetOptions(p.UnitId, p.EffectState)`, registrado no `Subscribe()`.

**Visão** (`Uninarok.World.View`):

```csharp
public static bool IsHidden(in Entity e) => e.Cloaked || IsInvisible(e.Look);   // EntityLookMapping
```

- `WorldPresenter` ganha `bool[] _hidden` (redimensionado em `Resize`, zerado em `Release`). `Show` desenha só se `!IsHidden`; `Update`, dentro do `if (_versions[slot] != e.Version)`, refaz o look quando `IsHidden` ou o look mudou: oculto chama `view.Clear()` (sprite e sombra somem; é o caminho do `FAKE_NPC`), visível chama `SetLook`. Sem alocação por quadro: só a comparação por versão.
- `UnitPicker`, `OwnInput.TargetKindOf` e `TargetNamesView` trocam `!e.IsItem && IsInvisible(e.Look)` por `!e.IsItem && IsHidden(e)`; `TargetRules.KindOf` devolve `None`, então a unidade não é alvo, não pega o cursor de conversa (`NpcPressed` só sai de `TargetKind.Npc`) e não tem nome. Nenhuma alteração em `TargetRules`.
- Jogadores, monstros e o resto: `Cloaked` é falso, nada muda.

Tratamento de erro: opção desconhecida é guardada e ignorada; unidade ainda não conhecida no `0x0229`: `NetLog.Trace`. Unity API só na main thread (os tratadores já rodam nela).

## 5. Threading and lifecycle

- Tudo na thread principal; os tratadores já rodam nela.
- O modelo só tem o `Tick` da barra de progresso, chamado pelo binder. O binder lê três `InputAction` e chama o `Tick`; caixa aberta e parada não aloca. Strings são montadas quando chega pacote.
- Registro na pilha do `Enter` e do `Esc` uma vez (a pilha não tem remoção); os tratadores consultam o estado.
- Fim da conversa (`Close`): solta a trava, limpa texto, pedido e ilustração; a vista solta a captura do teclado. A posição dos blocos (`PlayerPrefs`) fica.

## 6. Test plan

Todos rodam sem servidor. Test-first: pacotes, texto, modelo e trava.

| Teste (assembly) | Cobre | Dados externos |
|---|---|---|
| `PacketDecodeTests.Npc` (Networking): decodificação dos 12 de entrada, bytes dos 8 de saída, acentos | FR-3 a FR-7, FR-11, FR-12 | não |
| `RoColorTextTests` (UI): cores, `^` incompleto, escape de `<` | FR-3 | não |
| `NpcTextMarkupTests` (World): cada tag, `<ITEML>` base62, tag quebrada | FR-3 | não |
| `OwnNpcDialogTests` (World): acumular e avançar; fechar; menu com opções vazias; cancelar fecha; número e texto; `0x00B6` sem caixa (imediato e adiado); `0x00C4`; `0x00F2` envia `0x0193`; barra de progresso (não responde antes, responde uma vez, `0x02F2` cancela, troca de mapa mantém, `Reset` descarta); troca de mapa e morte; `Talk` com conversa aberta | FR-1 a FR-9, FR-11, FR-12 | não |
| `ActionLockTests` (World): andar, atacar, pegar e skill recusados sem envio; `STOP_ATTACK` ao travar; destravar | FR-8 | não |
| `NpcDialogViewTests` (World PlayMode): `Enter`/`Espaço`/`Esc`/setas, duplo clique, só dígitos, captura do teclado, posição lembrada, rich text com `<noparse>` | FR-3 a FR-6, FR-10 | não |
| `RoNpcImporterTests` (RoImport): peças e uma ilustração | FR-4, FR-7 | **sim (GRF)** |
| `PacketDecodeTests.World` (Networking, EditMode): `UNIT_STATE_CHANGE` (campos, payload curto); `EffectState` dos três de entrada, já coberto para o `0x09FF`, ampliar | FR-13 | não |
| `WorldModelOptionsTests` (World, EditMode): entrada com bit 4 em NPC é `Cloaked`; mesmo bit em jogador não; `SetOptions` muda e sobe `Version`, repetido não sobe, id desconhecido não falha; `WorldSession` aplica na entrada e no `0x0229`, com bit ligado e desligado | FR-13 | não |
| `TargetRulesTests` (World): NPC camuflado dá `TargetKind.None` | FR-13 | não |
| `WorldPresenterPlayTests` (PlayMode): NPC camuflado não tem sprite nem sombra; some e reaparece ao mudar a opção; picker não o acha | FR-13 | não |
| Manual, Hercules local, build de release: Kafra (menus, teleporte, armazém), NPC de número, NPC de área, vendedor, script com `progressbar`, comparação visual | critérios §5 | **sim (servidor)** |

Ordem sugerida de tarefas (cada fase compila e passa sozinha):

1. **P0:** arquivos do cliente já confirmados [S-5]; sem tarefa.
2. **P1:** `WireText` e pacotes com docs.
3. **P2:** `RoColorText` e `NpcTextMarkup`.
4. **P3:** `ActionLock`; depois `OwnNpcDialog` e as linhas do `WorldSession`.
5. **P4:** importadores de skin e ilustrações.
6. **P5:** vistas, binder, teclado.
7. **P6:** cena `Bootstrap` (com a `main` integrada) e verificação manual.
8. **P7 (FR-13, emenda):** pacote `UNIT_STATE_CHANGE` com docs (test-first); `Entity.Options`, `SetOptions` e ligação no `WorldSession` (test-first); `IsHidden` na visão, picker, nome e cursor; verificação manual no rAthena (`iz_int`, Wounded Swordsman).

## 7. Migration and compatibility

- `WalkRequestResult`, `AttackResult` e `SkillUseResult` ganham `Locked` no fim; conferir os `switch` existentes.
- Até esta spec, o clique em NPC não fazia nada (a 0021 só levanta `NpcPressed`). Nada salvo muda de formato.
- A 0022 consome `RoColorText`, `WireText.ReadString`/`WriteString`, `ActionLock`, `UiWorldBinder.Escape` e revê o teclado: o campo principal do chat deve ignorar `Enter`, `Espaço` e setas enquanto `NpcDialog.IsOpen` e não houver entrada aberta (FR-4). Com campo de 1:1 ou sala focado, é o `NpcDialogBinder` que não consome essas teclas (a 0022 acrescenta a condição).
- A 0029 troca o tratamento do `0x00C4` e acrescenta o `0x00C5`. A 0030 remove a resposta automática ao `0x00F2`.
- rAthena: sem diferença conhecida ([RATHENA](../RATHENA.md)) nos pacotes de diálogo, que não foram conferidos. A camuflagem (FR-13) é conferida nos dois servidores (H11).
- FR-13 mexe em código já entregue, sem mudar assinatura pública: `WorldSession.OnStand/OnNew/OnMoveEntry` (uma chamada a mais cada), `Entity` (campo novo), `WorldModel`, `WorldPresenter.Show/Update/Release/Resize`, `UnitPicker.TryPick`, `OwnInput.TargetKindOf`, `TargetNamesView` (troca do predicado), `EntityLookMapping`. `IsInvisible` continua; `EquipmentBinder` e `SkillWindowBinder` o usam e não mudam.

## 8. Decisions

| # | Escolha | Rejeitado | Por quê |
|---|---|---|---|
| D1 | Um `OwnNpcDialog` com estado; vistas burras | Estado dentro das vistas | Testável sem cena; ONDA-1 §6 |
| D2 | `0x00B6` sem caixa é respondido com `0x0146`, adiado até `InGame` | Ignorar | O script em `CLOSE` prenderia o personagem (H4); responder sem script é inofensivo |
| D3 | Cancelar o menu fecha a caixa | Esperar o servidor | Ele não responde (H3) |
| D4 | Avançar limpa o texto na hora | Limpar na próxima fala, como o original | O FR-4 diz que o avançar limpa |
| D5 | `Enter` pela pilha da 0023; `Espaço` e setas por ações próprias | Eventos de teclado do UI Toolkit | Um caminho só, sem depender do foco |
| D6 | Trava também em `OwnSkillUse.CheckOwn` | Só `OwnCharacter` e `OwnCombat` | O FR-8 trava o uso de skill, que não passa por nenhum dos dois (ONDA-1 §1) |
| D7 | `Reset()` em todo estado fora do servidor de mapa, inclusive `ConnectingToMap` | Só `state != ConnectingToMap` (ONDA-1 §8) | Script e fechamento adiado são do servidor de mapa que ficou para trás (ONDA-1 §6) |
| D8 | Além de criar, registrar e zerar, o `WorldSession` chama `Close()` (`EndMap`, morte) e `FlushPendingClose()` | Binder assinando eventos de mapa e morte | Regra testável no modelo (ONDA-1 §6) |
| D9 | `0x00C5` não é implementado | Criar o struct agora | Nada o envia até a 0029 (H8; ONDA-1 §6) |
| D10 | `WireText.ReadString`/`WriteString` | `FixedString` ou decodificar em cada pacote | Texto longo e variável; a conversão fica em um lugar só |
| D11 | Ilustrações por Addressables, uma carregada | Referências no `NpcSkin` | Muitas e grandes; só uma na tela |
| D12 | Modal aberto é lido de `UiDialogs.IsOpen`/`BlocksInput` (0023) | `ModalLayer.childCount` | A raiz do Front também é filha da `ModalLayer` (ONDA-1 §8) |
| D13 | O `0x00F2` dispara o `0x0193` | Fechar no `0x0B0B` de `invType` 2 | O `0x00F2` chega sempre na abertura e depois das listas (H9); as listas são do inventário (0026) |
| D14 | A barra de progresso fica no `OwnNpcDialog`, com `Tick` chamado pelo binder | Coroutine no binder; classe própria; usar o relógio do servidor | Regra testável sem cena, no dono dos pacotes de NPC; o relógio do servidor pode saltar e responder cedo |
| D15 | Fundo das caixas desenhado em USS | Usar `win_msgbox.bmp`, `basic_interface/dialog_*` ou `type_dialog_*` | Nenhum é identificável pelo nome como a caixa do NPC; o responsável confere o visual (spec §5) |
| D16 | Endereço da ilustração sem extensão; `.bmp` vence o `.png` de mesmo nome | Extensão no endereço | Os scripts costumam mandar o nome sem extensão, e o `Context.Texture` já dá a mesma saída às duas (0002, D19) |
| D17 | O armazém fecha com `0x0193` (2026-12-13, aprovado pelo responsável) | `0x00F7`, como o plano dizia | Em 20220406, Hercules (`packets.h` 367 e 641) e rAthena (`clif_packetdb.hpp` 503 e 1209) leem `0x00F7` como retirada de item, de 17 bytes |
| D18 | Responder um pedido sem caixa encerra a conversa e solta a trava (2026-12-13, aprovado pelo responsável) | Manter a trava até o servidor mandar algo | Um script que termina sem `close` não envia mais nada, e o personagem ficaria preso sem nada na tela |
| D19 | FR-13 (emenda 2026-12-18, spec revisada): `Entity.Options` escrito por `SetOptions` depois do `Upsert`; `Cloaked` só para `EntityKind.Npc`; predicado `IsHidden` reaproveita o caminho do look invisível (`Clear`) e o `KindOf` já existente | Parâmetro de opções em `Upsert`/`UpsertWalking`; esconder o `GameObject` no presenter; filtro por tipo de NPC ou nome do script; tratar o jogador também | Não quebra os chamadores e os testes do `Upsert`; sprite e sombra somem pelo mesmo caminho do `FAKE_NPC`, sem `SetActive` extra nem alocação; o FR-13 manda tratar por opção, não por NPC; jogador camuflado é da SPEC-0032 |


## 9. Risks

| Risco | Efeito | Tratamento |
|---|---|---|
| Armazém da guild usa o mesmo `0x00F2`/`0x0193` (não conferido no jogo) | Personagem preso se ele abrir sem o `0x00F2` | Conferir na verificação manual |
| `0x02F1` enviado logo após a troca de mapa ou a morte pode ser ignorado | O servidor mantém o personagem ocupado até relogar | Só envia em `InGame` e vivo; raro (script com barra que teleporta) |
| Script com `end` e a caixa aberta sem botão | Caixa e trava ficam até trocar de mapa (FR-4 não deixa o `Esc` fechar) | Raro nos scripts oficiais; reavaliar se aparecer |
| Teleporte externo (GM, outro script) com o script esperando resposta | O servidor continua com o script; o personagem fica preso | Igual ao original; não tratado |
| Morte com menu sem nenhum `mes` antes (H7 não limpa) | Script preso após reviver | Caso de borda; não tratado |
| A 0023 não despachar `Submit` com campo focado | `Enter` não confirma a entrada | Conferir na P5; é requisito do contrato |
| Nome de ilustração em coreano (CP949) decodificado como 1252 | Ilustração não aparece | Aviso no log; scripts do Hercules usam ASCII |
| `<noparse>` se comportar diferente no TextCore | `<` do servidor interpretado | Teste PlayMode |
| `0x0229` de unidade ainda desconhecida (chega antes da entrada) | A camuflagem se perde até a próxima entrada | O servidor manda a opção na entrada também (H11); só `Trace` |
| `OPTION_HIDE` (`0x2`) e `OPTION_INVISIBLE` não são tratados (spec só pede o bit de camuflagem) | NPC escondido por `hideonnpc` e não tirado da visão aparece | Decisão do dono: o servidor manda `clearunit` nesses casos; reavaliar se aparecer |

## 10. Traceability

| FR | Plan sections |
|---|---|
| FR-1 | 1 (0021: cursor e `NpcPressed`), 4.1, 4.2 (`Talk`), 4.6 |
| FR-2 | 2, 4.2, 4.6 |
| FR-3 | 4.1, 4.2, 4.4, 4.5 |
| FR-4 | 4.2, 4.5, 4.6, 4.7 |
| FR-5 | 4.2, 4.5, 4.6 |
| FR-6 | 4.1, 4.2, 4.5 |
| FR-7 | 4.1, 4.2, 4.5, 4.7 |
| FR-8 | 4.2, 4.3 |
| FR-9 | 4.2, 5 |
| FR-10 | 4.5 |
| FR-11 | 1 (H8, H9), 3, 4.1, 4.2 (`0x00C4`, `0x00F2`), 6, 8 (D13) |
| FR-12 | 1 (H10), 3, 4.1, 4.2 (`0x02F0`), 4.6, 5, 6, 8 (D14) |
| FR-13 | 1 (H11), 3, 4.8, 6, 7, 8 (D19), 9 |
