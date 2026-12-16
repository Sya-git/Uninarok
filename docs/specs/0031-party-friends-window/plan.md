# PLAN-0031: Grupo e amigos

| Implements | [spec.md](spec.md) | Status | Implementing | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

Referência normativa dos pacotes: [INDEX.md](../0001-networking-core/Packets/INDEX.md). Caminhos relativos a `Uninarok-client/Assets/`.

## 1. Constraints and assumptions

- `PACKETVER` 20220406, Hercules ou rAthena. Os IDs e limites usados aqui são iguais nos dois ([RATHENA.md](../RATHENA.md)).
- Limites (12 membros, 40 amigos, 15 níveis) e permissões são do servidor. O cliente não os valida; o `40` do título é constante de exibição.
- Regras da [ONDA-1](../ONDA-1.md): um arquivo e um doc por pacote, `PacketIds` e `INDEX.md` ordenados por ID, subsistema dono dos próprios handlers, skin própria, ações novas no mapa `World`, cena só na task de ligação.
- Nenhuma biblioteca nova. Nenhum comando, tecla ou tela de desenvolvimento novos (nada em `docs/devtools-commands.md`). O menu de import entra em `docs/editor-tools.md`.
- O HP dos outros membros só chega quando o servidor manda (`party_hp_mode: 0`, padrão nos dois): membro à vista, membro recém-entrado e membro que aparece. Fora disso o cliente mostra o último valor.
- A troca de mapa não reenvia a lista de amigos, e o grupo pode não ser reenviado por inteiro: o estado é mantido entre mapas.

## 2. Architecture

```mermaid
flowchart LR
  S[Map server] -->|0x0AE5 0x0AE4 0x0105 0x080E ...| P[OwnParty]
  S -->|0x0201 0x0206 0x0207 0x0209 0x020A| F[OwnFriends]
  S -->|0x0109| C[OwnChat]
  P --> B[PartyBinder]
  F --> B
  B --> V[PartyView + formulários UXML]
  B -->|OpenWhisper, PlayerMenu| CB[ChatBinder]
  B -->|UseOnUnit| SK[OwnSkillUse]
  B -->|Register Party| MN[BasicInfoBinder]
  P --> CO[CombatOverlay]
  B -->|pedidos| P
  B -->|pedidos| F
  P -->|0x01E8 0x02C4 0x0100 ...| S
  F -->|0x0202 0x0203 0x0208| S
```

`OwnParty` e `OwnFriends` (assembly `Uninarok.World`, sem `UnityEngine.UIElements`) guardam o estado, expõem `Version` e enviam os pedidos. A UI só lê o estado e chama pedidos. O servidor é a fonte da verdade: nenhum pedido altera o estado antes da resposta.

Satisfies FR-1 a FR-17.

## 3. Assemblies and file layout

| Assembly | Arquivos | FR |
|---|---|---|
| `Uninarok.Networking` | `Scripts/Networking/Runtime/Packets/{In,Out}/Map/PARTY_*.cs`, `FRIEND_*.cs`, `PacketIds.cs` | 2-4, 6-10, 12 |
| `Uninarok.World` | `Scripts/World/Social/OwnParty.cs`, `PartyMember.cs`, `OwnFriends.cs`; `Scripts/World/Chat/ChatDestination.cs` (novo); altera `WorldSession.cs`, `Chat/OwnChat.cs`, `Chat/ChatLog.cs` | 2-4, 6-8, 10, 12, 13 |
| `Uninarok.World.View` | altera `View/Combat/CombatOverlay.cs`, `View/WorldInputActions.inputactions` | 1, 5 |
| `Uninarok.World.UI` | `Scripts/World/UI/Social/PartyBinder.cs`, `PartyView.cs`, `PartyForms.cs`, `PartyPrefs.cs`, `PartySkin.cs`; altera `UI/Chat/ChatBinder.cs` | 1, 3, 4, 6-11, 13-17 |
| Editor | `Editor/RoImport/Editor/Ui/RoPartySkinImporter.cs`, asset `Data/UI/PartySkin.asset` | 1 |
| Assets de UI | `UI/Social/PartyWindow.uxml`, `PartyRow.uxml`, `PartyCreateWindow.uxml`, `PartyOptionsWindow.uxml`, `Party.uss` | 1-4, 7, 8, 17 |

Docs no mesmo commit do código: `docs/specs/0001-networking-core/Packets/{In,Out}/MapServer/*.md`, `INDEX.md`, `CATALOG.md`.

## 4. Component contracts

### 4.1 Pacotes

Satisfies FR-2, FR-3, FR-4, FR-6, FR-7, FR-8, FR-10, FR-12.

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

Textos em Windows-1252 (`WireText`). Os tamanhos conferem com `HerculesPacketTable.g.cs`. Pacote variável com resto que não fecha a entrada: ignora o resto e registra `LogWarning`. Sem consumidor, ficam de fora `0x0107`, `0x0AB2`, `0x0ABD` e `0x02C9`.

### 4.2 `OwnParty`

Satisfies FR-2, FR-3, FR-4, FR-6, FR-7, FR-13.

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
        public bool ChangeOptions(PartyExp exp, bool shareShared); // pickup vai como está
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

Satisfies FR-1, FR-4, FR-7, FR-8, FR-11, FR-15, FR-17.

- `UiWindow("party", título, skin)` com conteúdo de `PartyWindow.uxml`, registrada no `UiWindowManager`. O título muda pelo `Q<Label>("window-title")`: `Party(nome)` (`Party` sem grupo) ou `Friend(n/40)`.
- `PartyWindow.uxml`: linha de regras (EXP, coleta, divisão), `ScrollView` de linhas, barra de ações, rodapé com as abas, o cadeado, a marca "Abrir janela ao receber sussurro" e a alça de tamanho.
- Ações da aba de grupo: "Criar" (sem grupo), "Convidar" e "Opções" (líder), "Sair" (no grupo). Sem permissão, o botão fica escondido; as regras continuam visíveis a todos.
- `PartyRow.uxml`, clonado e reaproveitado por posição (lista dinâmica): marca de líder, nome, mapa, barra e números de HP. O próprio personagem não tem barra; sem HP recebido, barra escondida; offline, classe `party-row--offline` (cinza). Linha de amigo: marca online/offline e nome, com destaque nos online.
- Atualização por comparação de `Version`; textos só são montados quando mudam, para não alocar com a janela parada.
- Tamanho: `UiResizer` em passos de uma linha, com mínimo e máximo fixos na vista. Posição: `UiDragMover` (chave `Uninarok.UI.Window.party`).
- `PartyPrefs` (PlayerPrefs, `Uninarok.party.`): `tab`, `columns`, `rows`, `locked`.
- A marca de sussurro usa `public bool ChatBinder.OpenOnWhisper { get; set; }`, sobre a mesma instância de prefs do chat.
- `PartyForms`: "Criar" usa `PartyCreateWindow.uxml` (nome, coleta, divisão); "Opções" usa `PartyOptionsWindow.uxml` (EXP e divisão); "Convidar" usa `UiDialogs.Input`.

### 4.6 Ações: linhas, menus e caixas

Satisfies FR-3, FR-6, FR-9, FR-10, FR-14, FR-16.

- Convite: `UiDialogs.Confirm` com o nome do grupo + msg 94. Pedido de amizade: msg 818. OK aceita; Cancelar ou `Esc` recusa.
- Menu do jogador: `ChatBinder.PlayerMenu.Add(300, ...)` "Convidar para grupo" (`Invite(target.Name)`) e `Add(400, ...)` "Adicionar aos amigos" (`Friends.Add`). Sempre presentes; o servidor responde quando não é permitido.
- Botão direito na linha (`UiContextMenu.Show`): grupo, "Conversa 1:1", e para o líder sobre outro membro "Passar liderança" (só online) e "Expulsar"; na própria linha, "Sair do grupo". Amigo, "Conversa 1:1" e "Remover amigo".
- Sair, expulsar, passar liderança e remover amigo pedem confirmação (msgs 357, 363, 1533, 356). Os botões e o menu usam o mesmo caminho; `/leave` não confirma.
- Duplo clique: `ChatBinder.OpenWhisper(nome)`.
- Cadeado fechado: sem menu de linha, sem duplo clique e sem as ações do menu. Os botões da janela continuam.
- Skill armada (`SkillUse.State == Armed` e `ArmedTarget == SkillTarget.Unit`): clique esquerdo na linha de um membro online chama `SkillUse.UseOnUnit(aid, shift)`, com cadeado aberto ou fechado. Esse clique não conta para duplo clique. Membro fora da vista ou alvo recusado: o resultado é o de `UseOnUnit` (a skill segue armada).

### 4.7 Barras de HP sobre o personagem

Satisfies FR-5.

`CombatOverlay.DrawBars` passa a desenhar, para cada membro de `session.Party` diferente do próprio, com `MaxHp > 0` e unidade presente no mundo, a mesma barra usada hoje (abaixo dos pés, sem SP, cores `OwnHp`/`OwnHpLow`). A fonte é `OwnParty`, não `Entity.Hp`, que os pacotes de entrada da unidade sobrescrevem. Sem alocação por frame.

### 4.8 Atalhos, menu do jogo e skin

Satisfies FR-1.

- Ações `PartyWindow` (`Alt+Z`) e `FriendsWindow` (`Alt+H`) no mapa `World`, atrás de `Ui.ShortcutsAllowed && !AltAndCtrlPressed`. `Z` e `H` só estão no `HotbarSlot`, que ignora `Alt`.
- Atalho com a janela fechada ou na outra aba: abre na aba pedida. Na mesma aba: fecha, como as demais janelas.
- `BasicInfoBinder.Register(GameMenuButton.Party, toggle, "Alt+Z")`.
- `RoPartySkinImporter` (menu `Tools/Ragnarok/UI/Import Party Skin`) lê pelos membros GRF, de `basic_interface`: `grp_leader`, `grp_online`, `grp_offline`, `lock_dragwnd`, `unlock_dragwnd` e a arte de abas e botões escolhida na task. Imagem ausente: estilo simples do USS e `LogWarning`.

## 5. Threading and lifecycle

Satisfies FR-4, FR-5, FR-11.

- Handlers, estado e UI rodam na thread principal, pelo despacho de pacotes atual. Sem threads novas.
- `Register` em `LoadingMap`/`InGame`; `Reset` só na saída para outro personagem ou login. A troca de mapa, inclusive de servidor de mapa, mantém grupo e amigos.
- `PartyBinder` (cena `Bootstrap`) assina os eventos quando a sessão muda e desassina em `OnDestroy`. Em `WorldBootstrap.WorldLeft`, fecha formulários e menu; janelas e caixas são fechadas pelo fluxo atual.

## 6. Test plan

Nenhum teste precisa de servidor. Só o do importador precisa de dados externos (GRF). Test-first: pacotes, `OwnParty`, `OwnFriends` e roteamento de chat.

| Teste | Cobre | FR |
|---|---|---|
| `PacketSizeTests`, `PacketDecodeTests.Social.cs`, `SocialPacketEncodeTests` | layouts da seção 4.1 | 2-4, 6-10, 12 |
| `OwnPartyTests` (EditMode) | lista, HP preservado, saída própria, recusa de opções, mensagens | 2-4, 6, 7 |
| `OwnFriendsTests` (EditMode) | lista, online, pedido, remoção | 8, 10 |
| `OwnChatPartyTests` (EditMode) | roteamento, `0x0109`, comandos | 12, 13 |
| `RoPartySkinImporterTests` (EditMode, GRF) | imagens importadas | 1 |
| `PartyWindowPlayTests` | abas, título, linhas, cadeado, duplo clique, skill armada, prefs, marca de sussurro | 1, 4, 8, 11, 14-17 |
| `PartyActionsPlayTests` | caixas, confirmações, menu do jogador | 3, 6, 9, 10 |
| `PartyBarPlayTests` | barra segue o membro | 5 |
| `PartyAllocationPlayTests` | janela e barras paradas sem GC por frame | 4, 5 |

Validação manual: dois clientes num Hercules local em build de release e comparação visual com o cliente original.

Divisão sugerida: pacotes do grupo; pacotes de amigos; `OwnParty`; `OwnFriends`; chat e comandos; importador e skin; janela; formulários e ações; barras; ligação na cena, atalhos e menu do jogo.

## 7. Migration and compatibility

Satisfies FR-9, FR-12, FR-13.

- `OwnChat.Submit` ganha parâmetro opcional; chamadas atuais não mudam.
- O menu do jogador ganha dois itens pelo registro existente; testes que contam itens precisam ser ajustados.
- `ChatBinder` ganha `OpenOnWhisper` e o destino. A preferência gravada é a mesma.
- Nenhuma preferência antiga muda. `Bootstrap.unity` só recebe o `PartyBinder`.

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

## 9. Risks

- SPEC-0015 (Skills) ainda está `Implementing`. O alvo armado existe (`OwnSkillUse.UseOnUnit`), mas pode mudar até o fechamento. (FR-16)
- `SkillRules.Allows` recusa alvo morto: ressuscitar clicando na linha não funciona, como também não funciona no mapa. (FR-16)
- A arte original das abas e botões da janela ainda não foi identificada com certeza. (FR-1)
- HP desatualizado de membro distante pode enganar o jogador. (FR-4)
- `ChatBinder` e `Bootstrap.unity` são tocados por outras specs: conflito de merge. (FR-9, FR-12, FR-17)

## 10. Traceability

| FR | Plan sections |
|---|---|
| FR-1 | 3, 4.5, 4.8 |
| FR-2 | 4.1, 4.2, 4.5 |
| FR-3 | 4.1, 4.2, 4.6 |
| FR-4 | 4.1, 4.2, 4.5 |
| FR-5 | 4.7, 5 |
| FR-6 | 4.1, 4.2, 4.6 |
| FR-7 | 4.1, 4.2, 4.5 |
| FR-8 | 4.1, 4.3, 4.5 |
| FR-9 | 4.6, 7 |
| FR-10 | 4.1, 4.3, 4.6 |
| FR-11 | 4.5, 5 |
| FR-12 | 4.1, 4.4 |
| FR-13 | 4.2, 4.4 |
| FR-14 | 4.6 |
| FR-15 | 4.5, 4.6 |
| FR-16 | 4.6, 9 |
| FR-17 | 4.5, 7 |
