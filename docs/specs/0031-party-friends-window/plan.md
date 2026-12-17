# PLAN-0031: Grupo e amigos

| Implements | [spec.md](spec.md) | Status | Implementing | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

Referência normativa dos pacotes: [INDEX.md](../0001-networking-core/Packets/INDEX.md). Caminhos relativos a `Uninarok-client/Assets/`.

## 1. Constraints and assumptions

- `PACKETVER` 20220406, Hercules ou rAthena. Os IDs e limites usados aqui são iguais nos dois ([RATHENA.md](../RATHENA.md)).
- Limites (12 membros, 40 amigos, 15 níveis) e permissões são do servidor. O cliente não os valida; o `40` do título é constante de exibição.
- Regras da [ONDA-1](../ONDA-1.md): um arquivo e um doc por pacote, `PacketIds` e `INDEX.md` ordenados por ID, subsistema dono dos próprios handlers, skin própria, ações novas no mapa `World`, cena só na task de ligação.
- Nenhuma biblioteca nova. Nenhum comando, tecla ou tela de desenvolvimento novos (nada em `docs/devtools-commands.md`). O menu de import fica em `docs/editor-tools.md`, atualizado junto com o importador.
- O HP dos outros membros só chega quando o servidor manda (`party_hp_mode: 0`, padrão nos dois): membro à vista, membro recém-entrado e membro que aparece. Fora disso o cliente mostra o último valor. O HP do próprio personagem nunca vem por `0x080E`: sai do `OwnStatus`.
- O que o Hercules manda de cada membro (`PACKETVER` 20220406):

| Dado | Quando | Limite |
|---|---|---|
| classe e nível | `0x0AE4` (entrada, login do membro, troca de regra de item), `0x0AE5` (lista, reenviada em subida de nível, troca de mapa e liderança), `0x0ABD` (troca de classe) | o `0x0AE5` pode trazer classe velha: o servidor de mapa só atualiza o nível |
| morte e revive | `0x0AB2`, a todo o grupo menos o próprio; `0x080E` com HP 0 (só à vista) | quem entra depois de uma morte fora da vista não é avisado |
| morte do próprio | estado da própria unidade no mundo | |

- O cliente não tem tabela de nomes de mapa: `(Mapa)` continua sendo o nome interno, como hoje.
- A troca de mapa não reenvia a lista de amigos, e o grupo pode não ser reenviado por inteiro: o estado é mantido entre mapas.

## 2. Architecture

```mermaid
flowchart LR
  S[Map server] -->|0x0AE5 0x0AE4 0x0ABD 0x0AB2 0x080E ...| P[OwnParty]
  S -->|0x0201 0x0206 0x0207 0x0209 0x020A| F[OwnFriends]
  S -->|0x0109| C[OwnChat]
  P --> B[PartyBinder]
  F --> B
  B --> V[PartyView]
  B --> M[PartyMiniWindows]
  B --> W[PartyForms: criar, convidar, Configurar Grupo, Configurar Contatos]
  F -->|é contato?| CB[ChatBinder]
  B -->|OpenWhisper, PlayerMenu, opções de sussurro| CB
  B -->|posição dos menus| MN
  B -->|UseOnUnit| SK[OwnSkillUse]
  B -->|Register Party| MN[BasicInfoBinder]
  P --> CO[CombatOverlay]
  B -->|pedidos| P
  B -->|pedidos| F
  P -->|0x01E8 0x02C4 0x0100 ...| S
  F -->|0x0202 0x0203 0x0208| S
```

`OwnParty` e `OwnFriends` (assembly `Uninarok.World`, sem `UnityEngine.UIElements`) guardam o estado, expõem `Version` e enviam os pedidos. A UI só lê o estado e chama pedidos. O servidor é a fonte da verdade: nenhum pedido altera o estado antes da resposta.

Satisfies FR-1 a FR-28.

## 3. Assemblies and file layout

| Assembly | Arquivos | FR |
|---|---|---|
| `Uninarok.Networking` | `Scripts/Networking/Runtime/Packets/{In,Out}/Map/PARTY_*.cs`, `FRIEND_*.cs`, `PacketIds.cs`; novos `In/Map/PARTY_MEMBER_JOB_LEVEL.cs`, `PARTY_MEMBER_DEAD.cs` | 2-4, 6-10, 12, 18, 19 |
| `Uninarok.World` | `Scripts/World/Social/OwnParty.cs`, `PartyMember.cs`, `OwnFriends.cs`; `Scripts/World/Chat/ChatDestination.cs`; altera `WorldSession.cs`, `Chat/OwnChat.cs`, `Chat/ChatLog.cs` | 2-4, 6-8, 10, 12, 13, 18, 19 |
| `Uninarok.World.View` | altera `View/Combat/CombatOverlay.cs`, `View/WorldInputActions.inputactions` | 1, 5, 23 |
| `Uninarok.World.UI` | `Scripts/World/UI/Social/PartyBinder.cs`, `PartyView.cs`, `PartyForms.cs`, `PartyPrefs.cs`, `PartySkin.cs`; novos `PartyMiniWindows.cs`, `PartyMiniLayout.cs`, `PartyMiniPrefs.cs`, `PartyJobIcon.cs` (ícone e coroa); altera `UI/Chat/ChatBinder.cs`, `UI/Chat/PlayerPrefsChatPrefs.cs`, `UI/BasicInfoBinder.cs`, `UI/BasicInfoView.cs` | 1-4, 6-11, 13-28 |
| `Uninarok.UI` | altera `Scripts/UI/UiWindow.cs`, `UiDragMover.cs` (`MoveTo`) | 17, 23, 27 |
| Editor | `Editor/RoImport/Editor/Ui/RoPartySkinImporter.cs`, asset `Data/UI/PartySkin.asset` | 1, 18, 19, 21, 22 |
| Assets de UI | `UI/Social/PartyWindow.uxml`, `PartyRow.uxml`, `Party.uss`; novos `PartyConfigWindow.uxml`, `PartyContactsWindow.uxml`, `PartyMini.uxml`; removidos `PartyCreateWindow.uxml`, `PartyOptionsWindow.uxml` | 1-4, 7, 8, 17, 18, 20-24 |
| Cena | `Bootstrap.unity`: campos novos do `PartyBinder` | 23-27 |

Docs no mesmo commit do código: `docs/specs/0001-networking-core/Packets/{In,Out}/MapServer/*.md`, `INDEX.md`, `CATALOG.md`.

## 4. Component contracts

### 4.1 Pacotes

Satisfies FR-2, FR-3, FR-4, FR-6, FR-7, FR-8, FR-10, FR-12, FR-18, FR-19.

| Saída | ID (tamanho) | Campos |
|---|---|---|
| criar | `0x01E8` (28) | name[24], item1 B (coleta), item2 B (divisão) |
| convidar por nome | `0x02C4` (26) | name[24] |
| responder convite | `0x02C7` (7) | partyId L, accept B |
| sair | `0x0100` (2) | |
| expulsar | `0x0103` (30) | AID L, name[24] |
| opções | `0x07D7` (8) | exp L, itemPickup B, itemShare B |
| passar liderança | `0x07DA` (6) | AID L |
| falar no grupo | `0x0108` (var) | `"nome : texto\0"` |
| adicionar amigo | `0x0202` (26) | name[24] |
| remover amigo | `0x0203` (10) | AID L, CID L |
| responder pedido | `0x0208` (14) | AID L, CID L, result L (1 aceita, 0 recusa) |

| Entrada | ID (tamanho) | Campos usados |
|---|---|---|
| resultado da criação | `0x00FA` (3) | result B |
| lista do grupo | `0x0AE5` (var) | partyName[24]; entradas de 54 bytes: AID, CID, name[24], map[16], leader B (0 = líder), offline B, class W, level W |
| membro | `0x0AE4` (89) | AID, CID, leader L, class W, level W, x W, y W, offline B, partyName[24], name[24], map[16], sharePickup B, shareLoot B |
| convite | `0x02C6` (30) | partyId L, partyName[24] |
| resultado do convite | `0x02C5` (30) | name[24], result L |
| saída de membro | `0x0105` (31) | AID, name[24], result B (0 saiu, 1 expulso, 2 não pode sair, 3 não pode expulsar) |
| EXP | `0x0101` (6) | exp L |
| opções | `0x07D8` (8) | exp L (2 = recusado), pickup B, share B |
| HP | `0x080E` (14) | AID, hp L, maxHp L |
| novo líder | `0x07FC` (10) | prevAID, newAID |
| chat do grupo | `0x0109` (var) | AID L, texto |
| lista de amigos | `0x0201` (var) | entradas de 32 bytes: AID, CID, name[24] |
| amigo online | `0x0206` (35) | AID, CID, offline B, name[24] |
| pedido de amizade | `0x0207` (34) | AID, CID, name[24] |
| resultado do pedido | `0x0209` (36) | result W, AID, CID, name[24] |
| amigo removido | `0x020A` (10) | AID, CID |
| classe e nível | `0x0ABD` (10) | AID L, job W, level W |
| morto ou vivo | `0x0AB2` (7) | AID L, dead B |

Textos em Windows-1252 (`WireText`). Os tamanhos conferem com `HerculesPacketTable.g.cs`. Pacote variável com resto que não fecha a entrada: ignora o resto e registra `LogWarning`. Sem consumidor, ficam de fora `0x0107` e `0x02C9`. `0x0AB2` e `0x0ABD` são `PARTY_MEMBER_DEAD` e `PARTY_MEMBER_JOB_LEVEL`, com doc e linha em `INDEX.md` e `CATALOG.md`.

### 4.2 `OwnParty`

Satisfies FR-2, FR-3, FR-4, FR-6, FR-7, FR-13, FR-18, FR-19.

```csharp
namespace Uninarok.World
{
    public enum PartyExp { Each = 0, Even = 1 }

    public sealed class PartyMember
    {
        public uint AccountId, CharId;
        public string Name, Map;          // Map sem ".gat" (MapSceneKeys.MapName)
        public bool Leader, Online;
        public int Hp, MaxHp;             // MaxHp == 0: nunca recebido
        public int Job, Level;            // class_ e base level do servidor
        public bool Dead;
    }

    public sealed class OwnParty
    {
        public int Version { get; }
        public bool InParty { get; }
        public string Name { get; }
        public IReadOnlyList<PartyMember> Members { get; }
        public bool IsLeader { get; }
        public PartyExp Exp { get; }
        public bool ItemPickupShared { get; }
        public bool ItemShareShared { get; }

        public event Action<uint, string> Invited;              // partyId, nome do grupo

        public bool Create(string name, bool pickupShared, bool shareShared);
        public bool Invite(string name);
        public bool ReplyInvite(uint partyId, bool accept);
        public bool Leave();
        public bool Expel(PartyMember member);
        public bool PassLeadership(PartyMember member);
        public bool ChangeOptions(PartyExp exp, bool pickupShared, bool shareShared);
        public bool TryGetMember(uint accountId, out PartyMember member);

        internal void Register(/* Subscriptions */);
        internal void Reset();
    }
}
```

Regras:

- Pedidos devolvem `false` sem enviar quando fora do mundo ou com nome vazio. Nome: aparado e limitado a 23 bytes.
- `0x0AE5` substitui a lista e preserva `Hp`/`MaxHp` de quem continua (chave AID + CID). `0x0AE4` insere ou atualiza, com as duas regras de item. Membro offline zera o HP.
- `0x0105` result 0 ou 1: remove por AID e nome; se for o próprio personagem, limpa o grupo. Result 2 ou 3: só a linha de erro no chat.
- `0x07D8` com `exp == 2`: `Exp = Each` (o servidor volta para "cada um") e linha com a msg 373.
- HP de AID que não é membro é ignorado.
- Nível: vale o último `0x0AE4`, `0x0AE5` ou `0x0ABD`. Classe: `0x0AE4` e `0x0ABD` sempre valem; `0x0AE5` só define a de membro que ainda não estava na lista (a dele pode estar velha).
- Morte: `0x0AB2` define `Dead`; `0x080E` também (`Dead = hp == 0`). Membro offline volta a `Dead = false`. A morte do próprio não passa por aqui: a vista lê o estado da própria unidade.
- Linhas no chat por `OwnChat.AddSystemLine` + `TableText(id)` (id = linha do `msgstringtable` a partir de 0):

| Origem | Código: msg |
|---|---|
| `0x00FA` | 0: 77, 1: 78 (nome em uso), 2: 79 |
| `0x02C5` | 0: 80, 1: 81, 2: 82, 3: 83, 4: 608, 5: 1324, 7: 71, 8: 1388, 9: 1871 |
| saída própria | 84 |

Código sem id na tabela: `LogWarning`, sem linha. Os ids de `0x0105` result 2 e 3 saem dos comentários do `clif.cpp` na task. Recusas que o servidor manda como texto ou como falha de skill básica já são mostradas pelo chat atual.

### 4.3 `OwnFriends`

Satisfies FR-8, FR-10.

```csharp
public sealed class Friend { public uint AccountId, CharId; public string Name; public bool Online; }

public sealed class OwnFriends
{
    public const int Max = 40;
    public int Version { get; }
    public IReadOnlyList<Friend> List { get; }
    public event Action<uint, uint, string> Requested;           // AID, CID, nome

    public bool Add(string name);
    public bool Remove(Friend friend);
    public bool Reply(uint accountId, uint charId, bool accept);

    internal void Register(/* Subscriptions */);
    internal void Reset();
}
```

- `0x0201` substitui a lista (todos offline); `0x0206` ajusta `Online`; `0x020A` remove.
- `0x0209`: result 0 insere como online (msg 821); 1: msg 822; 2: msg 819; 3: msg 820. `%s` recebe o nome.
- Lista vazia no Hercules não gera `0x0201`: o estado inicial vazio já cobre.

`WorldSession` ganha só `Party` e `Friends`: criar, `Register` em `Subscribe()` e `Reset()` no bloco `state != ConnectingToMap`.

### 4.4 Chat do grupo e comandos

Satisfies FR-12, FR-13.

```csharp
public enum ChatDestination { All, Party }
// OwnChat
internal void Submit(string line, string whisperTo, ChatDestination destination = ChatDestination.All);
```

- Ordem do roteamento: `/`, comando; `@` e `#`, chat geral (como hoje); destinatário preenchido, sussurro; `destination == Party` com `InParty`, `0x0108`; senão, chat geral.
- `OwnChat` registra o `0x0109`: linha `ChatKind.Party` (novo; categoria `Talk`, cor própria constante) e `Spoke(unit, texto)` para o balão, quando a unidade do AID está no mundo. A própria fala volta pelo mesmo pacote.
- `ChatBinder`: habilita "Enviar p/ grupo" (msg 86) quando `InParty`, guarda o destino escolhido e volta a `All` ao sair do grupo. "Clã" segue desabilitado.
- `/organize nome`, `/invite nome` e `/leave` entram em `ChatCommands` e chamam `OwnParty`. `/organize` cria com coleta "cada um" e divisão "individual". Sem argumento: retorno de uso do comando.

### 4.5 Janela

Satisfies FR-1, FR-2, FR-4, FR-8, FR-11, FR-15, FR-18 a FR-22.

- `UiWindow("party", título, skin)` com conteúdo de `PartyWindow.uxml`. Título: `Grupo (nome)` (`Grupo` sem grupo) ou `Amigos (n/40)`.
- Conteúdo: lista (ou o formulário de criação) e uma barra de botões por aba. Rodapé: rádios "Amigo" e "Grupo" (botões com círculo em USS; os nomes `party-tab-*` continuam), "Nº." com o contador `n/12` (só em grupo) e a alça de tamanho. Saem a linha de regras, a marca de sussurro e os botões de texto.
- Sem grupo, a aba de grupo mostra no lugar da lista o formulário de criação (nome, coleta, divisão, botão "Criar"), dentro do `PartyWindow.uxml`. O campo de nome mantém as classes de campo de chat.
- `PartyRow.uxml`, reaproveitado por posição:
  - membro: ícone com coroa (`PartyJobIcon`), rótulo `Lv.N`, rótulo `Nome(Mapa)` com `text-overflow: ellipsis`, barra e `atual/máximo`, selo `ME`/`ON`/`OFF`. O HP do próprio vem de `session.Status`. Sem `MaxHp`, barra escondida;
  - amigo: só o nome. Clique seleciona (guardado por AID e CID, destaque azul). A linha de membro também destaca o clique e o botão direito.
- `PartyJobIcon.Set(int job, bool leader, bool online, bool dead)`: morto usa a arte `_die`; offline recebe a classe `party-icon--offline` (`filter: grayscale(100%)` no USS, só no ícone, não na coroa). Classe sem arte: quadrado liso do USS e um `LogWarning` por classe. Usado na linha e na mini-janela.
- Dica (FR-20): o UI Toolkit em execução não desenha `tooltip`; usa o `HotbarTooltip` sobre um `Label` do UXML, com o `Nome(Mapa)` inteiro.
- Fundo da aba de amigos: `img_friend1` no canto superior direito e `img_friend2` no inferior direito, atrás da lista, sem pegar ponteiro, cortados pela área.

Barra de botões (26x20, lado a lado; `UiSkin.ApplyStates` com `_a` e `_b`):

| Aba | Ordem (arte) | Desabilitado |
|---|---|---|
| Grupo | agência (`partymaster_01`), Configurar Grupo (`mesbtn_04`), cadeado (`06`/`07`), convidar (`010`), sair (`09`), ordenar (`011`) | agência sempre; configurar, sair e ordenar sem grupo; convidar sem grupo ou sem liderança |
| Amigos | folha (`01`), 1:1 (`02`), "?" (`03`), Configurar Contatos (`04`), lixeira (`05`), cadeado | folha e "?" sempre; 1:1 sem seleção; a lixeira sem seleção não faz nada |

Desabilitado usa `_disable` quando existe; sem ele, `filter: grayscale(100%)` com opacidade reduzida.

Medidas tiradas das capturas, em pixels de escala 1:

| Peça | Medida |
|---|---|
| largura da janela | 280 |
| linha de membro | 33 de altura; ícone 25x25 em (8, 6); coroa 21x10 em (10, 1) |
| textos do membro | `Lv.N` em x 37, 12px negrito escuro; `Nome(Mapa)` em seguida, 12px negrito, até x 252 |
| HP do membro | barra 60x5 em (48, 24); números em x 114, 9px negrito |
| selo | 26x11 em x 220, y 19 |
| linha de amigo | 23 de altura; nome em x 28, 11px |
| porings | `img_friend1` a 14 da direita e 25 do topo da lista; `img_friend2` a 5 da direita e 6 da base |
| barra de botões | 21 de altura (ver 4.13); primeiro botão em x 6 |
| rodapé | 21 de altura, abaixo da barra (ver 4.13); rádio em x 6 ("Amigo") e x 66 ("Grupo"); "Nº." em x 175; contador 40x14 escuro em x 216 |

Cores (amostrar das capturas na tarefa): nome do próprio azul escuro; dos outros, verde azulado; offline cinza. Amigo online alterna azul escuro e verde azulado por linha, como nas capturas; offline preto.

- Atualização: redesenha quando `Version` (grupo ou amigos) muda. Por frame, só compara HP do próprio (dois `long`) e se ele está morto. Textos só são montados quando mudam.
- Tamanho: `UiResizer` em passos de 20 x 33; padrão 14 colunas e 7 linhas. Posição: `UiDragMover` (chave `Uninarok.UI.Window.party`).
- `PartyPrefs` (PlayerPrefs, `Uninarok.party.`): `tab`, `columns`, `rows`, `locked`.

### 4.6 Ações: linhas, menus e caixas

Satisfies FR-3, FR-6, FR-8, FR-9, FR-10, FR-14, FR-15, FR-16, FR-28.

- Convite: `UiDialogs.Confirm` com o nome do grupo + msg 94. Pedido de amizade: msg 818. OK aceita; Cancelar ou `Esc` recusa.
- Menu do jogador: `ChatBinder.PlayerMenu.Add(300, ...)` "Convidar para grupo" (`Invite(target.Name)`) e `Add(400, ...)` "Adicionar aos amigos" (`Friends.Add`). Sempre presentes; o servidor responde quando não é permitido.
- Menus (`UiContextMenu.Show`), nesta ordem:

| Onde | Itens |
|---|---|
| linha de outro membro e mini-janela dele | "Abrir Chat particular", "Excluir do grupo" (líder), "Transferir a liderança" (líder; desabilitado se offline), "Adicionar mini-janela de grupo", "Remover mini-janela de grupo" |
| própria linha | "Deixar grupo", "Adicionar mini-janela de grupo", "Remover mini-janela de grupo" |
| própria mini-janela | "Deixar grupo", "Remover mini-janela de grupo" |
| amigo | "Abrir Chat particular", "Deletar" |

- Sair, excluir, transferir e deletar pedem confirmação (msgs 357, 363, 1533, 356). Os botões da barra (sair, lixeira) e os menus usam o mesmo caminho; `/leave` não confirma.
- Duplo clique na linha de grupo ou amigo online: `ChatBinder.OpenWhisper(nome)`. O botão 1:1 abre a do amigo selecionado.
- Cadeado fechado: sem menu (linhas e mini-janelas) e sem duplo clique. Os botões da barra continuam.
- Skill armada (`SkillUse.State == Armed` e `ArmedTarget == SkillTarget.Unit`): clique esquerdo na linha ou na mini-janela de um membro online chama `SkillUse.UseOnUnit(aid, shift)`, com cadeado aberto ou fechado. O uso aceito já desarma a skill. Esse clique não conta para duplo clique. Membro fora da vista ou alvo recusado: o resultado é o de `UseOnUnit` (a skill segue armada).

### 4.7 Barras de HP sobre o personagem

Satisfies FR-5.

`CombatOverlay.DrawBars` passa a desenhar, para cada membro de `session.Party` diferente do próprio, com `MaxHp > 0` e unidade presente no mundo, a mesma barra usada hoje (abaixo dos pés, sem SP, cores `OwnHp`/`OwnHpLow`). A fonte é `OwnParty`, não `Entity.Hp`, que os pacotes de entrada da unidade sobrescrevem. Sem alocação por frame.

### 4.8 Atalhos, menu do jogo e skin

Satisfies FR-1, FR-18, FR-19, FR-21 a FR-24.

- Ações `PartyWindow` (`Alt+Z`), `FriendsWindow` (`Alt+H`) e `PartyConfigWindow` (`Alt+P`, nova) no mapa `World`, atrás de `Ui.ShortcutsAllowed && !AltAndCtrlPressed`. `Z` e `H` só estão no `HotbarSlot`, que ignora `Alt`; `P` não tem outro uso.
- Atalho com a janela fechada ou na outra aba: abre na aba pedida. Na mesma aba: fecha, como as demais janelas.
- `BasicInfoBinder.Register(GameMenuButton.Party, toggle, "Alt+Z")`.
- `RoPartySkinImporter` (menu `Tools/Ragnarok/UI/Import Party Skin`) lê pela fonte do importador (`RoSourceLocation.Resolve()`), de `texture/유저인터페이스/`. A tabela antiga (`grp_*`, `lock_dragwnd`, abas `party1`/`party3`/`btn_friend_*`, mapa errado de `mesbtn_*`) sai inteira.

| Campo do `PartySkin` | Origem |
|---|---|
| `Jobs[]` (`Id`, `Alive`, `Dead`) | `renewalparty/icon_jobs_<id>` e `_die`, achados com `IRoSource.Enumerate` (regex `icon_jobs_?(\d+)(_die)?`; o nome padrão vence o fora do padrão) |
| `Crown`, `BadgeMe`, `BadgeOn`, `BadgeOff` | `renewalparty/ico_partycrown`, `icon_party_me`, `_on`, `_off` |
| `FriendArtTop`, `FriendArtBottom` | `renewalparty/img_friend1`, `img_friend2` |
| `MiniBackground` | `renewalparty/img_partymini_bg.tga` |
| botões (`Normal`, `Over`, `Pressed`, `Disabled`) | `basic_interface/mesbtn_01` a `07`, `09`, `010`, `011`, `partymaster_01` (`_a`, `_b`, `_disable`); `_disable` ausente não gera aviso |

- Imagem ausente: estilo simples do USS e `LogWarning`. `PartySkin.TryGetJob(int job, out PartyJobArt art)` monta o dicionário uma vez.

### 4.9 Mini-janelas

Satisfies FR-15, FR-16, FR-24 a FR-28.

```csharp
// Uninarok.World.UI.Social
internal sealed class PartyMiniPrefs : IWindowPositionStore   // chave "Uninarok.party.mini.<CharId próprio>"
{
    public void Load(uint ownCharId);
    public bool Contains(uint charId);
    public void Add(uint charId, Vector2 position);
    public void Remove(uint charId);
}

internal static class PartyMiniLayout   // puro, testável
{
    public static Vector2 Slot(int index, float top, float panelHeight);
}

internal sealed class PartyMiniWindows
{
    public void Add(PartyMember member);
    public void Remove(uint charId);
    public void Arrange();                        // FR-27
    public void Refresh(WorldSession session);    // chamado no LateUpdate do PartyBinder
}
```

- Ficam na `HudLayer` (abaixo das janelas), com `ui-blocks-world`, escondidas fora de jogo. Independem da janela de grupo.
- `PartyMini.uxml`: fundo 151x37; `PartyJobIcon` em (5, 6); `Lv.N Nome` em x 35, y 5, 12px negrito branco com sombra, com reticências; barra 64x5 em (35, 26). Os filhos não pegam ponteiro, para o `UiDragMover` mover pela raiz.
- Existe quando o jogador está em grupo, o `CharId` está guardado e é de um membro. Quem sai do grupo perde a mini-janela, não o registro; só "Remover mini-janela de grupo" apaga o registro. Offline fica na tela, cinza.
- Posições: JSON único `[{charId, x, y}]`, gravado ao adicionar, remover, soltar o arrasto e ordenar. Texto ilegível: lista vazia e `LogWarning`.
- Clique x arrasto: guarda o ponto do `PointerDown`; no `PointerUp` (registrados antes do `UiDragMover`, em `TrickleDown`), deslocamento de até 4 px é clique, mais que isso é arrasto e não usa skill. Botão direito abre o menu (§4.6), com o cadeado aberto.
- Posição inicial: x 4, y = base do bloco de informações básicas e menus + 4 quando ele está sobre a coluna; senão 4. `BasicInfoBinder` passa a expor `internal Rect Block` (o `worldBound` do bloco). Passo de 39 px; o que não couber na altura do painel vai para a coluna seguinte (passo de 153 px).
- Mini-janela nova usa o primeiro lugar que não cruza outra. `Arrange` recoloca todas na ordem de `OwnParty.Members` usando `UiDragMover.MoveTo` e grava.

### 4.10 "Configurar Grupo" e "Configurar Contatos"

Satisfies FR-7, FR-17, FR-23.

- `PartyForms` cria as duas `UiWindow` na primeira vez que forem pedidas, com ou sem a janela de grupo. "Convidar" continua em `UiDialogs.Input`.
- Ao abrir: se a janela de grupo está aberta, a nova vai encostada à direita dela, no mesmo topo (`UiWindow.MoveTo(Vector2)`, novo, que repassa ao `UiDragMover` sem gravar); senão, fica na posição lembrada.
- `PartyConfigWindow.uxml` (280 x ~247): "Divisão da EXP" (Dividido individualmente, Dividido igualmente), "Pegar itens" (Individual, Qualquer um), "Divisão de itens" (Individual, Coletivo); rodapé "OK" e "cancel". Abre com as regras atuais. OK chama `ChangeOptions` e fecha; cancel e X só fecham. Quem não é líder vê tudo desabilitado, inclusive o OK.
- `Alt+P` ou a lupa: abre, ou fecha se já aberta. Sem grupo, nada. Sair do grupo fecha.
- `PartyContactsWindow.uxml` (280 x ~95): três `Toggle`, 16 px por linha, só o X. A marca grava na hora, pelas propriedades do §4.11. A lupa dos amigos abre ou fecha.

### 4.11 Opções de sussurro no chat (SPEC-0022 FR-11)

Satisfies FR-17.

```csharp
// ChatBinder: substituem OpenOnWhisper
public bool OpenOnStrangerWhisper { get; set; }   // Uninarok.chat.openWhisperStranger
public bool OpenOnContactWhisper { get; set; }    // Uninarok.chat.openWhisperContact
public bool NotifyOnWhisper { get; set; }         // Uninarok.chat.notifyWhisper
```

- As três vêm desligadas, em `PlayerPrefsChatPrefs`. `Uninarok.chat.openWhisper` deixa de ser lida, sem migração.
- `OnWhispered`, só para sussurro recebido:
  - contato é o nome presente em `session.Friends.List` (sem diferenciar caixa); abre a 1:1 conforme a opção de contato ou de não-contato;
  - "alguém novo" é o nome sem conversa aberta e ainda não ouvido desde a entrada no mundo (`HashSet<string>`, limpo em `WorldLeft`); com "Avisar" ligado, toca o som uma vez, abrindo a janela ou não;
  - a abertura sozinha não toca som.
- A linha continua indo para a conversa do nome, como hoje.

### 4.12 Ajustes visuais de 2026-12-17

Satisfies FR-1, FR-4, FR-17, FR-21 a FR-24.

- **Título azul:** `titlebar_left/mid/right.bmp` (12 x 17) entram no `PartySkin` (`TitleLeft`, `TitleMid`, `TitleRight`) e na tabela do `RoPartySkinImporter`. `UiWindow` ganha um parâmetro opcional no construtor, `UiTitleStyle` (peças do título e "botões de texto"); sem ele, nada muda para as outras janelas. As janelas de grupo, "Configurar Grupo" e "Configurar Contatos" o usam. Com ele, `UiSkin.ApplyStrip` recebe as peças azuis (altura 17) e o fechar e o minimizar não recebem imagem: são `Button` com "X" e "-" (classe `ui-window__button--text`, sem borda nem fundo, em Window.uss).
- **Barra de botões:** `btnbar_left/mid/right.bmp` (21 x 21) entram no `PartySkin` (`BarLeft`, `BarMid`, `BarRight`); `PartyView` as aplica com `UiSkin.ApplyStrip` a cada `party-bar`, que passa a ocupar a largura inteira da janela (os botões ficam sobre ela, o primeiro em x 6).
- **Rádios:** no USS, `unity-radio-button__checkmark` fica `position: absolute` com deslocamento explícito (círculo 13 px com borda de 1 px: ponto de 7 px em 2, 2). As abas "Amigo" e "Grupo" ganham um filho `party-tab__mark` (7 px, em 2, 2 do círculo de 13 px) que aparece só na aba escolhida; o círculo deixa de ser preenchido.
- **Coroa:** `top` de `party-icon__crown` sobe de -5 para -8 px, conferido na comparação.
- **Mini-janela translúcida:** com a imagem `MiniBackground`, o `background-color` do USS sai (classe `party-mini--skinned`); a transparência vem da própria imagem.
- **Fechar junto:** `PartyBinder` assina `UiWindowManager.Closed`: ao fechar a janela de grupo, `PartyForms.Close()`; e `PartyView.SelectTab` avisa a troca de aba (evento `TabChanged`), que fecha "Configurar Grupo" ao ir para amigos e "Configurar Contatos" ao ir para grupo. `Alt+P` com a janela de grupo fechada não é afetado (não há aba a trocar).

### 4.13 Ajustes visuais de 2026-12-18

Satisfies FR-1, FR-4, FR-17, FR-21 a FR-24. Só a janela de grupo e amigos, "Configurar Grupo", "Configurar Contatos" e a mini-janela mudam; `UiWindow.Footer`, `UiSkin` e o Window.uss das outras janelas ficam como estão (o que é novo no Window.uss vale só com `ui-window__button--text`, ligada por `UiTitleStyle.TextButtons`).

- **Rodapé de 21 px (FR-1, FR-21).** Causa: o `UiWindow.Footer` tem 32 px de arte (`skill_botbar_*`) e a barra de botões fica acima dele, em fluxo, somando 22 + 32. No original a barra de 21 px cobre os 11 px de cima da moldura e sobram 21 px abaixo dela. Escolhido: as duas barras (`party-bar-party`, `party-bar-friends`) saem do `party-body` e vão, no `PartyWindow.uxml`, para um filho `party-bars` do `party-footer`, com `position: absolute; left: 0; right: 0; top: -21px; height: 21px`. Filho do `Footer` é desenhado depois do conteúdo, então a barra fica por cima da moldura e da parte de baixo da lista sem mexer na ordem da hierarquia. O `party-body` ganha `padding-bottom: 10px` (a parte da barra que sai do `Footer`); o `party-footer` passa a `top: 11px` (os 21 px visíveis sob a barra: rádios, "Nº." e contador mantêm as medidas relativas a ele). Altura total abaixo da lista: 10 + 32 = 42 = 21 + 21, como no original. `Collapsed` esconde o `Footer` e a barra junto. O `PartyView` não muda (`Q` por nome).
- **Botões (FR-21, FR-22).** `.party-bar__button`: `margin: 0` (a divisória está na arte), `width: 26px; height: 20px`, `top: 0` com `align-items: flex-start` na barra (hoje `center` num pai de 21 px põe os botões em y 0,5: borra). A barra mede 21 px, sem `padding-top`. Sem reamostragem: o import já é `filterMode: Point`; o `UiSkin.ApplyStates` dimensiona pelo `sprite.rect` (26x20), e a classe `--skinned` ganha `-unity-background-scale-mode: stretch-to-fill`, sem escala. A causa exata da distorção fica para a primeira task, por teste: medir `layout.width/height` e `worldBound` dos botões e peças, com o `PanelSettings` real; se a escala do painel não for inteira, o mesmo teste mostra e a correção vai ao arredondamento da posição da janela (`UiDragMover`), registrada em §8.
- **Fundo vazio à direita (FR-21).** A arte não tem botão vazio (`mesbtn_01` a `011` e `partymaster_01` têm todos ícone; `btnbar_*` é a listra branca de 21 px). Escolhido: `PartySkin.BarFill` (`Sprite`), uma coluna de 1 x 20 do fundo do botão, sem ícone nem divisória (coluna escolhida na task, em `mesbtn_01.bmp`, lido pelo importador pela GRF), gerada pelo `RoPartySkinImporter` como sub-sprite e esticada na horizontal. No `PartyView.SetupBars`, cada barra ganha um filho `party-bar__fill` (`position: absolute; left: 6px; right: <largura de BarRight>; top: 0; height: 20px`), inserido antes dos botões: os botões o cobrem e ele só aparece à direita do último, até a peça `BarRight`. Sem a imagem: `background-color` liso do USS, amostrado da coluna. Rejeitado: repetir uma peça de botão com `background-repeat` (carrega o ícone); gradiente em USS (não existe).
- **Pontas da barra (T18.12, FR-21).** Medido em `1.png`: o original é um retângulo de cantos arredondados (raio 5 px, contorno `rgb(181, 181, 181)` de 1 px), com o fundo do botão até a ponta; as peças `btnbar_left/right` só têm o canto de baixo arredondado e a listra branca. Escolhido, sem arte nova: `btnbar_left` e `btnbar_right` ficam como `piece-left` e `piece-right`, mas viram pontas de 6 px (`PartyView.AddFill` fixa a largura; USS `.party-bar__cap--left/right`: `background-position` na borda de fora, `background-size: auto`, contorno de 1 px nos três lados de fora e `border-radius` de 5 px nos cantos de fora). A peça do meio fica sob o fundo, de 6 px a `width - 6`; o `party-bar__fill` vai de 6 px a `right: 6px` (o recorte `overflow: hidden` com raio na barra não funcionou nesta versão do Unity, por isso o raio está nas pontas). Os botões (x 6) não encostam nas pontas. A listra branca de 19 px à direita some.
- **Contorno do HP (FR-4, FR-24).** `.party-row__hp-bar` e `.party-mini__hp`: `border-width: 1px; border-color: rgb(16, 24, 156)` (azul do original, medido em `3.png` e `7.png`), fundo vazio `rgb(66, 66, 66)` e enchimento `rgb(16, 239, 33)` (o cinza do offline continua), mantendo 60x5 e 64x5 de medida externa (o USS conta a borda dentro da largura; o enchimento fica com 58x3 e 62x3). O `hp-fill` já ocupa 100% do interior. Conferido na comparação; se o original tiver o contorno por fora, as medidas crescem 2 px.
- **Bolinha de marcado (FR-17, FR-23).** `.party-config__choices .unity-radio-button__checkmark` e `.party-form__choices ...` (e o `unity-toggle__checkmark` de Contatos): `background-color` e `-unity-background-image-tint-color: rgb(40, 70, 150)`, a mesma de `.party-tab__mark`. Sem constante nova: o valor se repete no USS, com comentário apontando a origem. **Correção (T18.11):** nas marcas de Contatos o `background-color` azul pintava a caixa inteira (o `unity-toggle__checkmark` é a própria caixa, e o ✓ é a imagem dele). O toggle fica com `background-color` branco e só a tinta do ✓ azul; o `background-color` azul vale só para o ponto dos rádios.
- **X e - em círculo (FR-1, FR-17, FR-23).** Medido em `1.png` (T18.14): círculos de 9 px, 14 px entre os centros (vão de 5 px), o X a 5 px da borda direita da janela, contorno de 1 px `rgb(41, 66, 123)` e glifo pequeno `rgb(8, 33, 90)` (confere com o enunciado). `.ui-window__button--text` (Window.uss): `width/height: 9px; border-width: 1px; border-color: rgb(41, 66, 123); border-radius: 5px` (acima de 4,5 px: círculo), `font-size: 8px` em negrito, `margin: 0 0 0 5px`, `background-color` `rgb(150, 172, 224)` (média do miolo do original) e o `:hover` mais claro. Na comparação final (T18.10) o hífen do "-" em 8 px saiu fino e claro; só o minimizar (`#window-minimize`) fica com `font-size: 14px`, o que dá o traço escuro de cerca de 5 x 2 px do original. A barra de título ganha `ui-window__title--text-buttons` (`padding-right: 5px`, em vez dos 2 px comuns) só com `UiTitleStyle.TextButtons`, então só as janelas de grupo e configuração mudam.
- **Minimizar (FR-1).** `PartyView` faz `Window.ShowMinimize = true` e `Window.MinimizeClicked += () => Window.Collapsed = !Window.Collapsed` (SPEC-0026). Sem `PartyPrefs` novo: o estado não é gravado. "Configurar Grupo" e "Configurar Contatos" não ligam o minimizar (`ShowMinimize` fica `false`).

Tasks: a do teste de medição vem primeiro (test-first); depois rodapé e botões (UXML, USS, `PartyView`); fundo vazio (`PartySkin`, importador, `SetupBars`); contorno, bolinha e círculo (só USS); minimizar; por fim a comparação visual.

Testes novos, em `PartyWindowPlayTests` (PlayMode, sem dados externos), medindo o layout resolvido:

| Teste | Mede | FR |
|---|---|---|
| `Bar_Buttons_AreNativeSizeAndAdjacent` | cada botão com `layout` 26x20, `x` inteiro, `y == 0`, `x[i+1] == x[i] + 26` | 21, 22 |
| `Bar_Fill_CoversRightOfLastButton` | `party-bar__fill` existe, termina onde começa `BarRight`, sem listra | 21 |
| `Footer_StripBelowBar_Is21px` | da base da barra à base da janela: 21; altura total abaixo da lista: 42; `Collapsed` esconde barra e rodapé | 1, 21 |
| `HpBars_HaveOneRoundBorder` | `resolvedStyle.borderTopWidth == 1`, cor do contorno `rgb(16, 24, 156)` e medidas 60x5 e 64x5, na linha e na mini-janela | 4, 24 |
| `RadioCheckmark_UsesDotBlue` | cor do checkmark nos rádios de Configurar Grupo e nas marcas de Contatos == a de `.party-tab__mark` | 17, 23 |
| `TitleButtons_AreCircles` | X (e "-" na janela de grupo) com 9x9 px, borda 1 px, raio >= 4 e cor azul-escura; as outras janelas sem borda | 1, 17, 23 |
| `Minimize_CollapsesToTitleAndRestores` | botão "-" visível só na janela de grupo; clique deixa só o título; novo clique restaura; reabrir a cena não grava | 1 |

Verificação visual (obrigatória, como em §6): o render em escala 1 lado a lado com as capturas do original, nos estados de grupo e amigos, "Configurar Grupo", "Configurar Contatos" e mini-janela, conferindo rodapé de 21 px, botões sem distorção nem espaço, fundo à direita, contorno do HP, cor do ponto e círculo do X e do "-". O par de imagens vai ao responsável; não entra no repositório.

## 5. Threading and lifecycle

Satisfies FR-4, FR-5, FR-11, FR-25, FR-26.

- Janela, barras e mini-janelas paradas não alocam por frame: redesenho por `Version`, sem LINQ nem montagem de texto no `LateUpdate`.
- Ao trocar de personagem, `PartyMiniWindows` remove os elementos e recarrega o registro pelo `CharId` novo. A troca de mapa não mexe neles.
- Handlers, estado e UI rodam na thread principal, pelo despacho de pacotes atual. Sem threads novas.
- `Register` em `LoadingMap`/`InGame`; `Reset` só na saída para outro personagem ou login. A troca de mapa, inclusive de servidor de mapa, mantém grupo e amigos.
- `PartyBinder` (cena `Bootstrap`) assina os eventos quando a sessão muda e desassina em `OnDestroy`. Em `WorldBootstrap.WorldLeft`, fecha formulários e menu; janelas e caixas são fechadas pelo fluxo atual.

## 6. Test plan

Nenhum teste precisa de servidor. Só o do importador precisa de dados externos (pasta do cliente original). Test-first: pacotes, `OwnParty`, `OwnFriends`, roteamento de chat, opções de sussurro e `PartyMiniLayout`.

| Teste | Cobre | FR |
|---|---|---|
| `PacketSizeTests`, `PacketDecodeTests.Social.cs`, `SocialPacketEncodeTests` | layouts da seção 4.1, com `0x0ABD` e `0x0AB2` | 2-4, 6-10, 12, 18, 19 |
| `OwnPartyTests` (EditMode) | lista, HP preservado, saída própria, três regras, classe, nível e morte (inclusive `0x0AE5` sem sobrescrever a classe) | 2-4, 6, 7, 18, 19 |
| `OwnFriendsTests` (EditMode) | lista, online, pedido, remoção | 8, 10 |
| `OwnChatPartyTests` (EditMode) | roteamento, `0x0109`, comandos | 12, 13 |
| `PartyMiniLayoutTests` (EditMode) | posição inicial, ordem, colunas, sem sobrepor | 27 |
| `ChatSoundTests` (reescrito nos casos de sussurro) | três opções, contato x não-contato, "alguém novo", padrão desligado, lembradas | 17 |
| `RoPartySkinImporterTests` (EditMode, dados do cliente) | tabela nova, ícones por classe, nome fora do padrão, `_disable` ausente, segunda execução idêntica | 18, 19, 21, 22 |
| `PartyWindowPlayTests` | títulos, contador, formulário sem grupo, linhas, ícone, coroa, cinza, caveira, HP próprio, reticências e dica, barras de botões, seleção, cadeado, duplo clique, skill, prefs, `Alt+Z`/`Alt+H` | 1, 2, 4, 8, 11, 14-16, 18-22 |
| `PartyActionsPlayTests` | caixas, confirmações, menus, menu do jogador | 3, 6, 8, 9, 10, 14 |
| `PartyConfigPlayTests` (novo) | Configurar Grupo (líder, não-líder, cancel, `Alt+P`, sem grupo) e Configurar Contatos | 7, 17, 23 |
| `PartyMiniPlayTests` (novo) | adicionar, remover, sem duplicar, arrasto x clique, skill, cadeado, menu, saída do membro, persistência, ordenar | 15, 16, 24-28 |
| `PartyBarPlayTests` | barra segue o membro | 5 |
| `PartyAllocationPlayTests` (ampliado) | janela, barras e mini-janelas paradas sem GC por frame | 4, 5, 24 |

**Comparação visual (obrigatória antes do aceite).** Montar o nosso render em escala 1, nos mesmos estados das capturas do responsável, lado a lado com cada uma: amigos; grupo com um e dois membros; menus de membro, próprio e amigo; "Configurar Grupo"; "Configurar Contatos"; mini-janelas, seu menu e sua posição sob os menus. O par de imagens vai ao responsável; não entra no repositório. Offline, morto e botões desabilitados também são conferidos (o cinza por filtro, inclusive).

Validação manual: dois clientes num Hercules local em build de release (troca de classe, subida de nível, morte e revive).

Divisão sugerida: pacotes `0x0ABD`/`0x0AB2` e `OwnParty`; importador e skin; linha e ícone; barras de botões e rodapé; menus, seleção e criação inline; Configurar Grupo e `Alt+P`; opções de sussurro no chat e Configurar Contatos; mini-janelas (layout e prefs, depois tela e interação); cena; comparação visual.

## 7. Migration and compatibility

Satisfies FR-7, FR-9, FR-12, FR-13, FR-17.

- `OwnChat.Submit` ganha parâmetro opcional; chamadas atuais não mudam.
- O menu do jogador ganha dois itens pelo registro existente.
- Sobre o código já implementado:
  - `OwnParty.ChangeOptions` ganha `pickupShared` (chamadas e testes mudam);
  - `ChatBinder.OpenOnWhisper` e `PartyView.BindWhisperMark` saem (mudam `ChatSoundTests`, `ChatPlayFixture` e `PartyWindowPlayTests`);
  - `PartyForms`, `PartyView`, os UXML, o USS, o `PartySkin`, o importador e seu teste são refeitos; `PartyCreateWindow.uxml` e `PartyOptionsWindow.uxml` são apagados;
  - `PartyActionsPlayTests` muda nos rótulos de menu, formulários e títulos.
- `PartySkin.asset` é reimportado pelo menu; `Bootstrap.unity` recebe `ConfigTree`, `ContactsTree`, `MiniTree` e `BasicInfo` no `PartyBinder` e perde `CreateTree` e `OptionsTree`.
- As demais preferências `Uninarok.party.*` continuam valendo.

## 8. Decisions

| # | Escolhido | Rejeitado e motivo |
|---|---|---|
| D1 | `OwnParty` e `OwnFriends` separados de `WorldSession` | Um só "social": estados e pacotes não se cruzam. Handlers em `WorldSession`: viola a ONDA-1 |
| D2 | Convite sempre por nome (`0x02C4`) | `0x00FC` por AID no menu do jogador: dois pacotes para a mesma ação |
| D3 | HP de grupo em `OwnParty` | `WorldModel.SetHp`: perdido quando a unidade sai e volta |
| D4 | Último HP conhecido quando o membro sai da vista | Esconder a barra: FR-4 pede barra e números |
| D5 | `0x0109` tratado em `OwnChat` | Evento de `OwnParty` repassado ao chat: o chat já é dono das linhas e do balão |
| D6 | Barras no `CombatOverlay` | Componente novo: duplica projeção e desenho |
| D7 | Moldura, formulários e linha em UXML; linhas clonadas em código | UI toda em código: contra o CLAUDE.md. `ListView`: no máximo 40 linhas, sem ganho |
| D8 | Formulário próprio para criar o grupo | `UiDialogs.Input`: só tem um campo |
| D9 | Ícone offline cinza por `filter: grayscale` do UI Toolkit | Sprites cinza gerados no importador: dobra os assets com código próprio. Tint: escurece, mas mantém a cor |
| D10 | Ícones de classe em lista no `PartySkin` | Addressables ou atlas próprio: cerca de 600 imagens de 25x25 não justificam |
| D11 | Barras de HP da linha e da mini-janela em cor lisa no USS | `img_hpbar_*`: 100x6 e 60x5 não batem com a mini-janela das capturas, e offline não mostra barra |
| D12 | Criação do grupo dentro da aba | Janela própria: o FR-6 tira o botão "Criar" |
| D13 | Regras só em "Configurar Grupo", desabilitada para quem não é líder | Linha de regras na janela: não existe no original |
| D14 | Mini-janelas na `HudLayer`, com `UiDragMover` e registro próprio | `UiWindow` por membro: título, X e moldura que a mini-janela não tem, e o gerente não remove janelas |
| D15 | Registro de mini-janelas por personagem próprio | Global: um personagem herdaria os destaques de outro. Por nome de grupo: o nome se repete entre grupos refeitos |
| D16 | Sem migrar `Uninarok.chat.openWhisper` | Ligar as duas novas: a spec diz que vêm desligadas |

**Revisão do plano (2026-12-16).** A spec foi emendada para o visual do cliente original: FR-1, 2, 4, 6, 7, 8, 14 a 17 alterados e FR-18 a 28 novos; SPEC-0022 FR-11 com três opções. Mudaram as seções 1 a 8 e 10 (decisões D9 a D16). A alternativa rejeitada foi retocar só a arte da janela anterior: linhas, barras, formulários e mini-janelas têm outra estrutura.

**Ajustes visuais (2026-12-18).** A spec foi emendada (FR-1, 4, 17, 21 a 24 Pendentes); mudou a seção 4.13, e a medida da barra e do rodapé na 4.5 aponta para ela.

| # | Escolhido | Rejeitado e motivo |
|---|---|---|
| D17 | Barras dentro do `Footer`, com `top: -21px` (-10 relativo ao `Footer`) e `padding-bottom: 10px` no corpo, por janela | `margin-top: -11px` no `Footer`: ele é desenhado depois do conteúdo e cobriria a barra. Trocar a ordem dos filhos do `UiWindow`: muda o fluxo e afeta as outras janelas. Mudar `UiWindow.Footer` para todas: muda o visual das demais |
| D18 | Fundo vazio: sub-sprite `BarFill` de 1x20 do fundo do botão, gerado no importador | Repetir um botão com ícone; gradiente em USS (não há); cor lisa (só como queda sem a imagem) |
| D19 | Círculo do X e "-" em USS (`border-radius`) | Imagem de círculo: as imagens escalam mal (já decidido em 4.12) |

## 9. Risks

- SPEC-0015 (Skills) ainda está `Implementing`. O alvo armado existe (`OwnSkillUse.UseOnUnit`), mas pode mudar até o fechamento. (FR-16)
- `SkillRules.Allows` recusa alvo morto: ressuscitar clicando na linha não funciona, como também não funciona no mapa. (FR-16)
- HP desatualizado de membro distante pode enganar o jogador. (FR-4)
- `ChatBinder` e `Bootstrap.unity` são tocados por outras specs: conflito de merge. (FR-9, FR-12, FR-17)
- Ícone pode ficar na classe antiga se o membro trocou de classe antes do nosso login, até o próximo login dele: limite do Hercules. (FR-18)
- Membro que morreu fora da vista antes de entrarmos aparece vivo até o servidor mandar estado ou HP. (FR-19)
- `filter` do UI Toolkit é recente; se falhar no render ou custar caro, cai para sprite cinza no importador (registrar em §8). (FR-18)
- Medidas e cores vêm de capturas pequenas: ajustes saem da comparação lado a lado. (FR-1)
- A causa da distorção dos botões não está confirmada no código (a barra pede 26x20 e o import é Point); a task de medição decide entre escala não inteira do painel, posição fracionária e tema do `Button`. (FR-21)
- O `unity-toggle__checkmark` de Contatos é um tique, não uma bolinha; só a cor muda, e a forma fica como o tema do Unity a desenha. (FR-17)
- A coluna do `BarFill` pode não existir sem ícone em 26 px; a task escolhe a coluna ou cai na cor lisa. (FR-21)

## 10. Traceability

| FR | Plan sections |
|---|---|
| FR-1 | 3, 4.5, 4.8, 4.12, 4.13 |
| FR-2 | 4.1, 4.2, 4.5 |
| FR-3 | 4.1, 4.2, 4.6 |
| FR-4 | 1, 4.1, 4.2, 4.5, 4.12, 4.13 |
| FR-5 | 4.7, 5 |
| FR-6 | 4.1, 4.2, 4.6 |
| FR-7 | 4.1, 4.2, 4.10, 7 |
| FR-8 | 4.1, 4.3, 4.5, 4.6 |
| FR-9 | 4.6, 7 |
| FR-10 | 4.1, 4.3, 4.6 |
| FR-11 | 4.5, 5 |
| FR-12 | 4.1, 4.4 |
| FR-13 | 4.2, 4.4 |
| FR-14 | 4.6 |
| FR-15 | 4.5, 4.6, 4.9 |
| FR-16 | 4.6, 4.9, 9 |
| FR-17 | 4.10, 4.11, 7, 4.12, 4.13 |
| FR-18 | 1, 4.1, 4.2, 4.5, 4.8, 9 |
| FR-19 | 1, 4.1, 4.2, 4.5, 4.8, 9 |
| FR-20 | 4.5 |
| FR-21 | 4.5, 4.8, 4.12, 4.13 |
| FR-22 | 4.5, 4.8, 4.12, 4.13 |
| FR-23 | 4.8, 4.10, 4.12, 4.13 |
| FR-24 | 4.8, 4.9, 4.12, 4.13 |
| FR-25 | 4.9, 5 |
| FR-26 | 4.9, 5 |
| FR-27 | 4.9, 6 |
| FR-28 | 4.6, 4.9 |
