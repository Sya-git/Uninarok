# TASKS-0031: Grupo e amigos

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**Como usar este arquivo**
- Fases seguem a divisão sugerida do plan §6. Executar na ordem.
- **Fora de todo commit:** `Uninarok-client/Assets/AddressableAssetsData/ProfileDataSourceSettings.asset` (alteração não relacionada, já modificada no working tree).
- **Teste-primeiro:** tarefas "Escrever testes" criam o esqueleto mínimo da API (plan §4) só para compilar, com corpo que lança `NotImplementedException`, e os casos com `[Ignore("pending Tn.m")]`. A tarefa de implementação indicada remove o `Ignore`.
- **Pacotes:** um arquivo e um doc por pacote (plan §3). O doc em `Packets/{In,Out}/MapServer/` e as linhas de `INDEX.md` e `CATALOG.md` entram no mesmo commit. `PacketIds` e `INDEX.md` ficam ordenados por ID. Tamanhos conferidos com `HerculesPacketTable.g.cs`.
- **(owner) e dados externos:** T4.2 e T4.3 dependem do GRF do cliente. Não bloqueiam as fases seguintes: sem skin, a janela usa o estilo USS (plan §4.8).
- **Dependência:** T5.5 usa `OwnSkillUse.UseOnUnit`, de [SPEC-0015](../0015-skills/spec.md) (ainda `Implementing`).
- Cada tarefa roda só os testes da própria tarefa.
- Verificações do responsável (visual, dois clientes num Hercules local) estão em `## Acceptance by the owner (not tasks)`, no fim.

---

## Fase 1 (F1): Pacotes

- [x] **T1.1** [core] Escrever os testes de tamanho e decodificação de `0x0AE5` (lista do grupo, entradas de 54 bytes, resto ignorado) e `0x0AE4` (membro) em `PacketSizeTests` e `PacketDecodeTests.Social.cs`, com `[Ignore("pending T1.2")]`. (FR-2, FR-3, FR-4)
  *Done when:* os arquivos compilam e os casos aparecem como ignorados.

- [x] **T1.2** [critical] Implementar os pacotes `0x0AE5` e `0x0AE4` em `PARTY_*.cs` (plan §4.1), com `PacketIds`, os dois docs de entrada e as linhas de `INDEX.md` e `CATALOG.md`; resto de pacote variável que não fecha a entrada vira `LogWarning`; remover o `Ignore`. (FR-2, FR-3, FR-4)
  *Done when:* os casos de T1.1 passam e os dois docs existem e aparecem em `INDEX.md`.

- [x] **T1.3** [core] Escrever os testes de decodificação de `0x00FA`, `0x02C6`, `0x02C5`, `0x0105`, `0x0101`, `0x07D8`, `0x080E`, `0x07FC` e `0x0109` (plan §4.1), com `[Ignore("pending T1.4")]`. (FR-2, FR-3, FR-4, FR-6, FR-7, FR-12)
  *Done when:* os casos compilam e aparecem como ignorados.

- [x] **T1.4** [core] Implementar esses nove pacotes de entrada, com `PacketIds`, docs e linhas de índice; remover o `Ignore`. (FR-2, FR-3, FR-4, FR-6, FR-7, FR-12)
  *Done when:* os casos de T1.3 passam e os docs existem em `INDEX.md`.

- [x] **T1.5** [core] Escrever os testes de tamanho e codificação dos pacotes de saída do grupo `0x01E8`, `0x02C4`, `0x02C7`, `0x0100`, `0x0103`, `0x07D7`, `0x07DA` e `0x0108` (plan §4.1), com `[Ignore("pending T1.6")]`. (FR-2, FR-3, FR-6, FR-7, FR-12)
  *Done when:* os casos compilam e aparecem como ignorados.

- [x] **T1.6** [core] Implementar essas oito saídas, com `PacketIds`, docs e linhas de índice; remover o `Ignore`. (FR-2, FR-3, FR-6, FR-7, FR-12)
  *Done when:* os casos de T1.5 passam.

- [x] **T1.7** [core] Escrever os testes de decodificação de `0x0201` (32 bytes por entrada), `0x0206`, `0x0207`, `0x0209` e `0x020A`, e de codificação de `0x0202`, `0x0203` e `0x0208` (plan §4.1), com `[Ignore("pending T1.8")]`. (FR-8, FR-10)
  *Done when:* os casos compilam e aparecem como ignorados.

- [x] **T1.8** [core] Implementar esses oito pacotes de amizade, com `PacketIds`, docs e linhas de índice; remover o `Ignore`. (FR-8, FR-10)
  *Done when:* os casos de T1.7 passam.

## Fase 2 (F2): Estado do grupo e dos amigos

- [x] **T2.1** [core] Escrever `OwnPartyTests` (lista substitui e preserva HP por AID+CID, membro offline zera HP, saída própria limpa o grupo, `exp == 2` volta para "cada um", recusa de opções, nome em uso, pedidos fora do mundo devolvem `false`, troca de mapa mantém o grupo) com `[Ignore("pending T2.2")]`. (FR-2, FR-3, FR-4, FR-6, FR-7)
  *Done when:* o arquivo compila e os casos aparecem como ignorados.

- [x] **T2.2** [core] Implementar `PartyExp`, `PartyMember` e `OwnParty` (plan §4.2), com `Version`, `Register`, `Reset` e as linhas de chat pela tabela de ids; remover o `Ignore`. Ids sem entrada na tabela seguem a regra do plan (`LogWarning`, sem linha). (FR-2, FR-3, FR-4, FR-6, FR-7)
  *Done when:* `OwnPartyTests` passam.

- [x] **T2.3** [core] Escrever `OwnFriendsTests` (lista com todos offline, `0x0206` ajusta online, pedido, resposta com as mensagens 821, 822, 819 e 820, remoção) com `[Ignore("pending T2.4")]`. (FR-8, FR-10)
  *Done when:* o arquivo compila e os casos aparecem como ignorados.

- [x] **T2.4** [core] Implementar `Friend` e `OwnFriends` (plan §4.3), com `Max = 40`, `Register`, `Reset` e os pedidos; remover o `Ignore`. (FR-8, FR-10)
  *Done when:* `OwnFriendsTests` passam.

- [x] **T2.5** [core] Ligar `OwnParty` (`Party`) e `OwnFriends` (`Friends`) em `WorldSession`: `Register` em `Subscribe()` e `Reset()` no bloco `state != ConnectingToMap` (plan §4.3 e §5). (FR-4, FR-8, FR-11)
  *Done when:* o projeto compila, `OwnPartyTests` e `OwnFriendsTests` passam, e a troca de mapa não chama `Reset` (conferido no código).

## Fase 3 (F3): Chat do grupo e comandos

- [x] **T3.1** [core] Escrever `OwnChatPartyTests` (ordem do roteamento de `Submit`, linha `ChatKind.Party`, `Spoke` do `0x0109`, `/organize`, `/invite`, `/leave`, uso sem argumento) com `[Ignore("pending T3.2")]` nos casos de roteamento e `0x0109`, e `[Ignore("pending T3.3")]` nos de comando. (FR-12, FR-13)
  *Done when:* o arquivo compila e os casos aparecem como ignorados.

- [x] **T3.2** [core] Implementar `ChatDestination`, o parâmetro opcional `destination` em `OwnChat.Submit` (chamadas atuais não mudam), o roteamento `0x0108`, `ChatKind.Party` com cor própria e o registro do `0x0109` (linha e `Spoke`) em `OwnChat` e `ChatLog` (plan §4.4); remover os `Ignore` correspondentes. (FR-12)
  *Done when:* os casos de roteamento e `0x0109` de `OwnChatPartyTests` passam.

- [x] **T3.3** [core] Implementar `/organize nome` (cria com coleta "cada um" e divisão "individual"), `/invite nome` e `/leave` (sem confirmação) em `ChatCommands`, chamando `OwnParty`; remover o `Ignore` dos comandos. (FR-13)
  *Done when:* os casos de comando de `OwnChatPartyTests` passam.

## Fase 4 (F4): Skin e importador (owner e GRF)

- [x] **T4.1** [core] Criar `PartySkin` (`ScriptableObject`) e `RoPartySkinImporter` no menu `Tools/Ragnarok/UI/Import Party Skin`, com a tabela de peças de plan §4.8 (peça que não converte fica nula com `LogWarning`), e a linha do menu em `docs/editor-tools.md`. (FR-1)
  *Done when:* o projeto compila, o menu aparece no Unity e `docs/editor-tools.md` tem a linha.

- [x] **T4.2** [core] (owner) Escrever `RoPartySkinImporterTests` (`grp_leader`, `grp_online`, `grp_offline`, `lock_dragwnd` e `unlock_dragwnd` convertem; imagem ausente fica nula sem erro; segunda execução idêntica) com `[Ignore("pending T4.3")]`. Usa o GRF do cliente. (FR-1)
  *Done when:* o arquivo compila e os casos aparecem como ignorados.

- [x] **T4.3** [core] (owner) Implementar a importação das imagens de plan §4.8 em `Data/UI/PartySkin.asset`, incluindo as de abas e botões; remover o `Ignore`. A arte de abas e botões ainda está em aberto (plan §9). (FR-1)
  *Done when:* `RoPartySkinImporterTests` passam com o GRF presente e `Data/UI/PartySkin.asset` existe.

## Fase 5 (F5): Janela

- [x] **T5.1** [quick] Criar `PartyWindow.uxml`, `PartyRow.uxml`, `PartyCreateWindow.uxml`, `PartyOptionsWindow.uxml` e `Party.uss` em `UI/Social/`, com a moldura de plan §4.5 (rótulo `window-title`, rodapé de abas, cadeado, marca de sussurro, alça de tamanho, `ScrollView` de linhas); sem lógica. (FR-1, FR-4, FR-7, FR-8, FR-17)
  *Done when:* os cinco arquivos existem e o Unity importa os UXML sem erro no log.

- [x] **T5.2** [core] Escrever `PartyWindowPlayTests` (título `Party(nome)`, `Party` sem grupo e `Friend(n/40)`; linhas de grupo e de amigo; prefs `tab`, `columns`, `rows`, `locked`; cadeado; duplo clique; skill armada; marca de sussurro; atalhos `Alt+Z` e `Alt+H`) com `Ignore` por bloco: `pending T5.3` (base), `pending T5.4` (cadeado e duplo clique), `pending T5.5` (skill armada), `pending T5.6` (marca) e `pending T8.1` (atalhos). (FR-1, FR-4, FR-8, FR-11, FR-14, FR-15, FR-16, FR-17)
  *Done when:* o arquivo compila e os casos aparecem como ignorados.

- [x] **T5.3** [core] Criar `PartyBinder` (classe, sem cena) e `PartyPrefs` (PlayerPrefs `Uninarok.party.*`), `PartyView` (título, linhas, atualização só quando `Version` muda), `UiWindow("party")` registrada no `UiWindowManager`, abas, `UiResizer` com mínimo e máximo fixos e `UiDragMover` com a chave `Uninarok.UI.Window.party` (plan §4.5); remover o `Ignore` do bloco base. (FR-1, FR-4, FR-8, FR-11)
  *Done when:* os casos do bloco base de `PartyWindowPlayTests` passam.

- [x] **T5.4** [core] Implementar o cadeado (`locked`, linhas travadas) e o duplo clique em nome de grupo ou amigo online chamando `ChatBinder.OpenWhisper(nome)`; remover os `Ignore` correspondentes. (FR-14, FR-15)
  *Done when:* com o cadeado fechado, o duplo clique repetido num membro não abre conversa, e o duplo clique num amigo online abre a conversa (casos de `PartyWindowPlayTests`).

- [x] **T5.5** [core] Implementar o alvo armado na linha de membro online: com `SkillUse.State == Armed` e `ArmedTarget == SkillTarget.Unit`, o clique chama `SkillUse.UseOnUnit(aid, shift)`, com cadeado aberto ou fechado, sem contar para o duplo clique (plan §4.6); remover o `Ignore`. (FR-16)
  *Done when:* os casos de skill armada de `PartyWindowPlayTests` passam.

- [x] **T5.6** [core] Adicionar `ChatBinder.OpenOnWhisper { get; set; }` sobre a mesma instância de prefs do chat, e a marca "Abrir janela ao receber sussurro" na janela (plan §4.5); remover o `Ignore` da marca. (FR-17)
  *Done when:* o caso de marca de sussurro passa e a preferência gravada é a mesma de SPEC-0022.

## Fase 6 (F6): Formulários, caixas e menus

- [x] **T6.1** [core] Escrever `PartyActionsPlayTests` (formulários Criar, Opções e Convidar; caixa de convite; caixa de pedido de amizade; confirmações de sair, expulsar, passar liderança e remover amigo; menu da linha; menu do jogador com as quatro opções; "Enviar p/ grupo" habilitado com `InParty` e volta a `All` ao sair) com `Ignore` por bloco: `pending T6.2` (formulários), `pending T6.3` (caixas), `pending T6.4` (menus), `pending T6.5` (chat). (FR-2, FR-3, FR-6, FR-7, FR-9, FR-10, FR-14)
  *Done when:* o arquivo compila e os casos aparecem como ignorados.

- [x] **T6.2** [core] Implementar `PartyForms` (Criar com `PartyCreateWindow`, Opções com `PartyOptionsWindow`, Convidar com `UiDialogs.Input`) e os botões Criar, Convidar, Opções e Sair, escondidos quando não há permissão; remover os `Ignore` de formulários. (FR-2, FR-3, FR-6, FR-7)
  *Done when:* os casos de formulário de `PartyActionsPlayTests` passam.

- [x] **T6.3** [core] Implementar as caixas e confirmações em `PartyBinder`: convite com `UiDialogs.Confirm` (nome do grupo e msg 94; Esc recusa), pedido de amizade (msg 818), confirmações (msgs 357, 363, 1533 e 356); remover os `Ignore` de caixas. (FR-3, FR-6, FR-8, FR-10)
  *Done when:* os casos de caixa de `PartyActionsPlayTests` passam e recusar um pedido de amizade não muda nenhuma lista.

- [x] **T6.4** [core] Implementar os menus: da linha (`UiContextMenu.Show`, com grupo, "Conversa 1:1", "Passar liderança" e "Expulsar" para o líder, "Sair do grupo" na própria linha; amigo, "Conversa 1:1" e "Remover amigo") e do jogador (`ChatBinder.PlayerMenu.Add(300, ...)` "Convidar para grupo" e `Add(400, ...)` "Adicionar aos amigos"); ajustar os testes que contam itens do menu; remover os `Ignore` de menus. (FR-6, FR-9, FR-14)
  *Done when:* os casos de menu passam, o menu do jogador mostra as quatro opções e os testes de contagem existentes passam.

- [x] **T6.5** [core] Implementar "Enviar p/ grupo" (msg 86) em `ChatBinder`: habilitado com `InParty`, guarda o destino escolhido e volta a `All` ao sair do grupo; "Clã" segue desabilitado (plan §4.4); remover o `Ignore` do chat. (FR-12)
  *Done when:* os casos de chat de `PartyActionsPlayTests` passam e `OwnChatPartyTests` segue verde.

## Fase 7 (F7): Barras sobre o personagem

- [x] **T7.1** [core] Escrever `PartyBarPlayTests` (barra segue o membro; sem barra no próprio personagem; sem `MaxHp` não desenha; fora da vista usa o último valor) com `[Ignore("pending T7.2")]`. (FR-4, FR-5)
  *Done when:* o arquivo compila e os casos aparecem como ignorados.

- [x] **T7.2** [core] Implementar em `CombatOverlay.DrawBars` as barras dos membros de `OwnParty` (plan §4.7), sem alocação por frame; remover o `Ignore`. (FR-5)
  *Done when:* `PartyBarPlayTests` passam.

- [x] **T7.3** [core] Escrever e rodar `PartyAllocationPlayTests` (janela e barras paradas sem GC por frame); se o caso falhar, corrigir na mesma tarefa a atualização que aloca (plan §6). (FR-4, FR-5)
  *Done when:* `PartyAllocationPlayTests` passa.

## Fase 8 (F8): Ligação na cena, atalhos e menu do jogo

- [x] **T8.1** [core] Criar as ações `PartyWindow` (`Alt+Z`) e `FriendsWindow` (`Alt+H`) no mapa `World` de `WorldInputActions.inputactions`, atrás de `Ui.ShortcutsAllowed && !AltAndCtrlPressed`; com a janela fechada ou em outra aba, abre na aba pedida; na mesma aba, fecha; e `BasicInfoBinder.Register(GameMenuButton.Party, toggle, "Alt+Z")` (plan §4.8). Remover os `Ignore` de atalhos. (FR-1)
  *Done when:* os casos de atalho de `PartyWindowPlayTests` passam.

- [ ] **T8.2** [core] Adicionar o `PartyBinder` a `Bootstrap.unity` (única mudança de cena), assinar os eventos quando a sessão muda e desassinar em `OnDestroy`, e fechar formulários e menu em `WorldBootstrap.WorldLeft` (plan §5 e §7). (FR-3, FR-6, FR-9, FR-11)
  *Done when:* `PartyBinder` aparece em `Bootstrap.unity` e o Play no Unity não gera erro novo no log.
  *Nota (T8.1):* na cena, ligar também `BasicInfoBinder.Party` ao `PartyBinder` (registra o botão Grupo do menu) e, no `PartyBinder`, os campos `Ui` e `Input` (atalhos).

---

## Acceptance by the owner (not tasks)

- Com dois clientes num Hercules local, em build de release: criar grupo, convidar, ver HP e mapa, passar a liderança e sair (FR-2, FR-3, FR-4, FR-6).
- Com dois clientes: criar e remover amigo, e ver o destaque sair quando o amigo sai do jogo (FR-8).
- Divisão igual com mais de 15 níveis de diferença é recusada pelo servidor e o motivo aparece no chat (FR-7).
- Um Acólito cura um membro clicando na linha várias vezes, armando a skill a cada uso (FR-16).
- Uma fala de grupo chega só aos membros, com a cor própria e o balão (FR-12).
- Visual da janela, abas, botões e barras comparado com o cliente original (FR-1, FR-4, FR-5).
- Com a marca de sussurro, o sussurro de alguém novo abre a conversa 1:1 (FR-17).
