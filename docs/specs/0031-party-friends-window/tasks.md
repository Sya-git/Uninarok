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
- **(owner) e dados externos:** T4.2, T4.3, T10.1 e T10.3 dependem dos dados do cliente (a pasta está disponível nesta máquina, por isso T10.1 e T10.3 não são (owner)). Não bloqueiam as fases seguintes: sem skin, a janela usa o estilo USS (plan §4.8).
- **Revisão de 2026-12-16:** as fases 9 a 16 refazem o que foi implementado nas fases 1 a 8 para o visual do cliente original (plan §1 a §8, revisão). Tarefas de retrabalho citam a tarefa original; as marcadas `[x]` não mudam.
- **Dependência:** T5.5 usa `OwnSkillUse.UseOnUnit`, de [SPEC-0015](../0015-skills/spec.md) (ainda `Implementing`).
- Cada tarefa roda só os testes da própria tarefa.
- **Revisão de 2026-12-18:** a fase 18 corrige os visuais apontados pelo dono sobre as fases 11 a 17 (plan §4.13). Tarefas de retrabalho citam a tarefa original; as marcadas `[x]` não mudam.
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

- [x] **T8.2** [core] Adicionar o `PartyBinder` a `Bootstrap.unity` (única mudança de cena), assinar os eventos quando a sessão muda e desassinar em `OnDestroy`, e fechar formulários e menu em `WorldBootstrap.WorldLeft` (plan §5 e §7). (FR-3, FR-6, FR-9, FR-11)
  *Done when:* `PartyBinder` aparece em `Bootstrap.unity` e o Play no Unity não gera erro novo no log.
  *Nota (T8.1):* na cena, ligar também `BasicInfoBinder.Party` ao `PartyBinder` (registra o botão Grupo do menu) e, no `PartyBinder`, os campos `Ui` e `Input` (atalhos).

## Fase 9 (F9): Classe, nível e morte do grupo (revisão)

- [x] **T9.1** [core] Escrever os testes de decodificação de `0x0ABD` (AID L, job W, level W) e `0x0AB2` (AID L, dead B) em `PacketDecodeTests.Social.cs` e os de tamanho em `PacketSizeTests`, com `[Ignore("pending T9.2")]`. (FR-18, FR-19)
  *Done when:* os casos compilam e aparecem como ignorados.

- [x] **T9.2** [core] Implementar `PARTY_MEMBER_JOB_LEVEL` e `PARTY_MEMBER_DEAD` em `In/Map` (plan §4.1), com `PacketIds`, os dois docs e as linhas de `INDEX.md` e `CATALOG.md`; remover o `Ignore`. (FR-18, FR-19)
  *Done when:* os casos de T9.1 passam e os dois docs aparecem em `INDEX.md`.

- [x] **T9.3** [core] (retrabalho de T2.1) Acrescentar a `OwnPartyTests` os casos novos: classe e nível por `0x0ABD`; `0x0AE5` não troca a classe de membro já listado; morte por `0x0AB2` e por `0x080E` com HP 0; membro offline volta a `Dead = false`; `ChangeOptions` com `pickupShared`. Incluir o esqueleto da sobrecarga `ChangeOptions(exp, pickupShared, shareShared)` (lança `NotImplementedException`); casos com `[Ignore("pending T9.4")]`. (FR-4, FR-6, FR-7, FR-18, FR-19)
  *Done when:* o arquivo compila e os casos novos aparecem como ignorados; os casos antigos seguem verdes.

- [x] **T9.4** [core] (retrabalho de T2.2) Implementar as regras de plan §4.2 em `OwnParty` (classe e nível por `0x0ABD`, `0x0AE5` sem trocar classe conhecida, `Dead` por `0x0AB2` e `0x080E`), registrar `0x0ABD` e `0x0AB2` em `Register`, e trocar a sobrecarga antiga de `ChangeOptions` pela nova; ajustar a chamada de `PartyForms` e os testes antigos; remover os `Ignore`. (FR-4, FR-6, FR-7, FR-18, FR-19)
  *Done when:* `OwnPartyTests` passa por inteiro, sem `Ignore`.

## Fase 10 (F10): Skin e importador (retrabalho de F4)

- [x] **T10.1** [core] (retrabalho de T4.2) Trocar em `RoPartySkinImporterTests` os casos da tabela antiga (`grp_*`, `lock_dragwnd`, abas, `mesbtn_*` antigos) pelos da tabela de plan §4.8: ícones por classe com `_die`, nome fora do padrão, `_disable` ausente sem aviso, segunda execução idêntica; casos com `[Ignore("pending T10.3")]`. Usa o GRF do cliente. (FR-1, FR-18, FR-19, FR-21, FR-22)
  *Done when:* o arquivo compila e os casos novos aparecem como ignorados.

- [x] **T10.2** [core] (retrabalho de T4.1) Reescrever `PartySkin` (campos de plan §4.8, `PartyJobArt`, `TryGetJob` com dicionário montado uma vez) e `RoPartySkinImporter` (tabela nova, `IRoSource.Enumerate` com a regex de plan §4.8), removendo a tabela antiga; ajustar as referências existentes aos campos novos. Imagem ausente segue como antes (nula e `LogWarning`). Menu `Tools/Ragnarok/UI/Import Party Skin` mantido. (FR-1, FR-18, FR-19, FR-21, FR-22)
  *Done when:* o projeto compila e o importador não contém mais `grp_leader` nem `lock_dragwnd`.

- [x] **T10.3** [quick] (retrabalho de T4.3) Reimportar `Data/UI/PartySkin.asset` pelo menu com o GRF presente e remover os `Ignore` de `RoPartySkinImporterTests`. (FR-1, FR-18, FR-19, FR-21, FR-22)
  *Done when:* `RoPartySkinImporterTests` passa com o GRF e `Data/UI/PartySkin.asset` existe.

## Fase 11 (F11): Janela, linhas e barras (visual do original)

Capturas do original (1.png a 11.png), usadas pelas tarefas desta fase e pela F16: `C:\Users\catdo\AppData\Local\Temp\claude\d9c463d6049f2734\12c2f505-da0a-447c-a190-2d157f99220e\images\`. Pasta temporária; o plano não pede cópia.

- [x] **T11.1** [core] (retrabalho de T5.1, T5.3 e T6.1) Refazer a moldura em `PartyWindow.uxml` e `Party.uss`: título `Grupo (nome)`, `Grupo` ou `Amigos (n/40)`; rodapé com rádios "Amigo" e "Grupo" (círculo em USS, nomes `party-tab-*`), "Nº." com contador `n/12` só em grupo e alça; sem linha de regras, sem marca de sussurro (sai `PartyView.BindWhisperMark`) e sem botões de texto; fundo `img_friend1`/`img_friend2` atrás da lista, sem pegar ponteiro; largura 280; `UiResizer` em passos de 20 x 33, padrão 14 colunas e 7 linhas (`PartyPrefs`). Ajustar `PartyWindowPlayTests` e `PartyActionsPlayTests` que nomeiam ou contam esses elementos. (FR-1, FR-11)
  *Done when:* títulos, contador, rádios, tamanho padrão e prefs `tab`, `columns`, `rows` passam em `PartyWindowPlayTests`; a janela não tem marca de sussurro.

- [x] **T11.2** [core] Criar `PartyJobIcon` (`Set(job, leader, online, dead)`: arte `_die` quando morto, classe `party-icon--offline` com `filter: grayscale(100%)` só no ícone, quadrado liso e um `LogWarning` por classe sem arte) e a coroa sobre o ícone, como em plan §4.5. (FR-18, FR-19)
  *Done when:* em `PartyWindowPlayTests`, ícone, coroa, cinza e caveira passam, e trocar a classe ou o líder via `Version` atualiza a linha sem reabrir a janela.

- [x] **T11.3** [core] (retrabalho de T5.3) Refazer `PartyRow.uxml` e a montagem das linhas em `PartyView` (plan §4.5): membro com `Lv.N` (x 37), `Nome(Mapa)` até x 252 com reticências, barra 60x5 em (48, 24) com `atual/máximo` em x 114, selo `ME`/`ON`/`OFF` 26x11 em x 220; sem barra quando não há `MaxHp`; HP do próprio vindo de `session.Status`; amigo com nome em x 28 (23 de altura). Textos só são montados quando mudam. (FR-4, FR-8, FR-18, FR-20)
  *Done when:* em `PartyWindowPlayTests`, textos, selo, barra escondida sem `MaxHp` e HP próprio passam; a linha de amigo mostra só o nome.

- [x] **T11.4** [core] Dica, cores e seleção nas linhas: dica com `HotbarTooltip` sobre um `Label` do UXML com `Nome(Mapa)` inteiro (FR-20); nome do próprio em azul escuro, dos outros em verde azulado, offline em cinza; amigo online alterna azul escuro e verde azulado por linha, offline preto; seleção de amigo guardada por AID e CID (destaque azul), e a linha de membro também destaca o clique. (FR-8, FR-20)
  *Done when:* em `PartyWindowPlayTests`, dica, cor do próprio nome e seleção por AID e CID passam.

- [x] **T11.5** [core] Barras de botões do grupo e dos amigos (plan §4.5), na ordem da tabela: `_a`/`_b` por `UiSkin.ApplyStates`, `_disable` ou `filter: grayscale(100%)` com opacidade reduzida quando não existe; desabilitados conforme a tabela (agência sempre; configurar, sair e ordenar sem grupo; convidar sem liderança; folha e "?" sempre; 1:1 sem seleção). Só a aparência; as ações vêm em F12 e F13. (FR-21, FR-22)
  *Done when:* em `PartyWindowPlayTests`, a ordem dos botões e o estado desabilitado de cada um passam.

## Fase 12 (F12): Menus, cadeado e ações da barra

- [x] **T12.1** [core] (retrabalho de T6.4) Refazer os menus da linha, nesta ordem (plan §4.6): outro membro "Abrir Chat particular", "Excluir do grupo" (líder), "Transferir a liderança" (líder; desabilitado se offline), "Deixar grupo" só na própria linha; amigo "Abrir Chat particular" e "Deletar"; excluir, transferir e deletar com confirmação (msgs 357, 363, 1533, 356). Os itens de mini-janela ficam para T15.4. Ajustar as contagens e rótulos de `PartyActionsPlayTests`. (FR-6, FR-8, FR-14)
  *Done when:* os casos de menu da linha de membro, própria e de amigo passam; o menu de quem não é líder não mostra excluir nem transferir.

- [x] **T12.2** [core] (retrabalho de T5.4) Cadeado (`locked`) tranca o duplo clique e o botão direito das linhas nas duas abas; os botões da barra e o balão 1:1 seguem funcionando; a skill armada segue valendo com o cadeado fechado (plan §4.6). Duplo clique em amigo online ou membro abre a 1:1 via `ChatBinder.OpenWhisper`. (FR-14, FR-15, FR-16)
  *Done when:* em `PartyActionsPlayTests` e `PartyWindowPlayTests`, com cadeado fechado, o duplo clique não abre conversa e o menu não abre; com ele aberto, o duplo clique num amigo online abre a conversa.

- [x] **T12.3** [core] (retrabalho de T6.2 e T6.3) Ligar a barra: no grupo, convidar (`UiDialogs.Input`, desabilitado sem liderança), sair (com confirmação 357), cadeado; agência desabilitada; nos amigos, 1:1 abre a conversa do selecionado, lixeira remove o selecionado com confirmação (356); folha e "?" sem ação. (FR-3, FR-8, FR-21, FR-22)
  *Done when:* em `PartyActionsPlayTests`, convidar e sair pela barra funcionam, e a lixeira sem seleção não faz nada.

## Fase 13 (F13): Configurar Grupo e criação inline

- [x] **T13.1** [core] Criar `PartyConfigWindow.uxml` (280 x ~247: "Divisão da EXP", "Pegar itens", "Divisão de itens" em rádios; rodapé "OK" e "cancel"), `UiWindow.MoveTo(Vector2)` e `UiDragMover.MoveTo` (sem gravar); `PartyForms` cria a janela sob demanda, encostada à direita da de grupo no mesmo topo, senão na posição lembrada. OK chama `ChangeOptions` e fecha; cancel e X só fecham; não-líder vê tudo desabilitado. Remover o formulário antigo de Opções de `PartyForms`. Criar `PartyConfigPlayTests` (bloco Configurar Grupo). (FR-7, FR-23)
  *Done when:* `PartyConfigPlayTests` passa para líder, não-líder, cancel e X; após cancel nada muda.

- [x] **T13.2** [core] Lupa da barra do grupo e ação `PartyConfigWindow` (`Alt+P`) em `WorldInputActions.inputactions`, atrás de `Ui.ShortcutsAllowed && !AltAndCtrlPressed` (plan §4.8): abre ou fecha só essa janela, sem grupo não faz nada, sair do grupo fecha. (FR-23)
  *Done when:* em `PartyConfigPlayTests`, `Alt+P` abre e fecha com a de grupo fechada, e a lupa faz o mesmo.

- [x] **T13.3** [core] (retrabalho de T6.2) Criação inline: sem grupo, a aba de grupo mostra o formulário (nome, coleta "cada um" ou "grupo", divisão "individual" ou "compartilhada", botão "Criar") dentro de `PartyWindow.uxml`; `Criar` chama `OwnParty.Create`; nome em uso mostra a linha no chat. Deixar de usar `PartyCreateWindow` em `PartyForms`. Ajustar os casos de formulário de `PartyActionsPlayTests`. (FR-2, FR-3)
  *Done when:* sem grupo, criar pela aba funciona e um nome em uso aparece no chat (casos de `PartyActionsPlayTests`).

## Fase 14 (F14): Opções de sussurro e Configurar Contatos (SPEC-0022 FR-11)

- [x] **T14.1** [core] Escrever em `ChatSoundTests` os casos das três opções: contato x não-contato (nome de `session.Friends.List`, sem diferenciar caixa), "alguém novo" (sem conversa aberta e não ouvido desde a entrada) com som uma vez, abrir sem som, padrão desligado, valores lembrados. Esqueleto das propriedades `OpenOnStrangerWhisper`, `OpenOnContactWhisper` e `NotifyOnWhisper` (lançam `NotImplementedException`); casos com `[Ignore("pending T14.2")]`. (FR-17)
  *Done when:* o arquivo compila e os casos novos aparecem como ignorados; os antigos seguem verdes.

- [x] **T14.2** [core] Implementar as três opções em `ChatBinder` e `PlayerPrefsChatPrefs` (chaves `Uninarok.chat.openWhisperStranger`, `Uninarok.chat.openWhisperContact`, `Uninarok.chat.notifyWhisper`, todas desligadas; `Uninarok.chat.openWhisper` não é lida, sem migração), o `OnWhispered` e o `HashSet` de "alguém novo" limpo em `WorldLeft`. Remover `ChatBinder.OpenOnWhisper`, ajustar `ChatSoundTests` e `ChatPlayFixture`; remover os `Ignore`. (FR-17)
  *Done when:* `ChatSoundTests` passa por inteiro e `ChatPlayFixture` compila e passa.

- [x] **T14.3** [core] Criar `PartyContactsWindow.uxml` (280 x ~95, três `Toggle` de 16 px, só o X) e a janela "Configurar Contatos" sob demanda em `PartyForms`; as marcas gravam na hora pelas propriedades de T14.2; a lupa da barra de amigos abre ou fecha a janela. Criar `PartyConfigPlayTests` (bloco Configurar Contatos). (FR-17, FR-22)
  *Done when:* fechar e reabrir mantém as três marcas, e a lupa abre e fecha a janela (casos de `PartyConfigPlayTests`).

## Fase 15 (F15): Mini-janelas

- [x] **T15.1** [core] Escrever `PartyMiniLayoutTests` (posição inicial x 4, y = base do bloco + 4 quando sobre a coluna, senão 4; passo de 39; próxima coluna a cada 153; sem sobrepor; ordem da lista) e o esqueleto de `PartyMiniLayout.Slot`, com `[Ignore("pending T15.2")]`. (FR-27)
  *Done when:* o arquivo compila e os casos aparecem como ignorados.

- [x] **T15.2** [core] Implementar `PartyMiniLayout.Slot` e `PartyMiniPrefs` (`IWindowPositionStore`, JSON `[{charId, x, y}]` na chave `Uninarok.party.mini.<CharId próprio>`; texto ilegível vira lista vazia com `LogWarning`); expor `BasicInfoBinder.Block` (`internal Rect`); remover os `Ignore`. (FR-25, FR-27)
  *Done when:* `PartyMiniLayoutTests` passa, incluindo o caso de JSON ilegível.

- [x] **T15.3** [core] Criar `PartyMini.uxml` (151 x 37, `PartyJobIcon` em (5, 6), "Lv.N Nome" em x 35, y 5, com reticências, barra 64x5 em (35, 26); filhos sem ponteiro) e `PartyMiniWindows` na `HudLayer` com `ui-blocks-world`, escondidas fora de jogo: `Add` sem duplicar, `Remove` apaga o registro, sair do grupo tira as janelas sem apagar o registro, membro que sai tira a sua, trocar de personagem recarrega pelo `CharId` novo; `Refresh` no `LateUpdate` do `PartyBinder`; offline fica na tela, cinza. Criar `PartyMiniPlayTests` (adicionar, sem duplicar, remover, sair, persistência, offline). (FR-24, FR-25, FR-26)
  *Done when:* os casos de adicionar, sem duplicar, remover, sair do grupo e persistência de `PartyMiniPlayTests` passam.

- [x] **T15.4** [core] Arrasto e interação das mini-janelas: `UiDragMover` (chave por membro) e posição gravada ao soltar; mini-janela nova usa o primeiro lugar livre; clique (deslocamento até 4 px no `PointerUp`) usa a skill armada (`UseOnUnit`), arrasto não usa; cadeado tranca o botão direito; menu (§4.6 "própria mini-janela" e "outro membro") com "Remover mini-janela de grupo" que apaga o registro. Acrescentar à linha de membro os itens "Adicionar mini-janela de grupo" e "Remover mini-janela de grupo" (ajustar contagens de `PartyActionsPlayTests`). (FR-15, FR-16, FR-24, FR-25, FR-28)
  *Done when:* em `PartyMiniPlayTests`, arrasto x clique, skill armada, cadeado, menu e remoção pelo menu passam.

- [x] **T15.5** [core] Ordenar: `PartyMiniWindows.Arrange` volta todas à posição inicial, na ordem de `OwnParty.Members`, com `UiDragMover.MoveTo` e gravação; ligar o botão de lista com seta da barra do grupo (FR-21) a `Arrange`. Rodar `PartyAllocationPlayTests` ampliado (janela, barras e mini-janelas paradas). (FR-21, FR-27)
  *Done when:* `PartyMiniPlayTests` (ordenar) e `PartyAllocationPlayTests` passam.

## Fase 16 (F16): Cena, limpeza e comparação visual

- [x] **T16.1** [quick] Em `Bootstrap.unity`, o `PartyBinder` recebe `ConfigTree`, `ContactsTree`, `MiniTree` e `BasicInfo` e perde `CreateTree` e `OptionsTree`; apagar `PartyCreateWindow.uxml` e `PartyOptionsWindow.uxml` (com os `.meta`), que já não têm uso. (FR-23, FR-24)
  *Done when:* os campos estão no `PartyBinder` da cena, os dois UXML não existem, e o Play no Unity não gera erro novo no log.

- [x] **T16.2** [core] Comparação visual: montar o nosso render em escala 1, nos mesmos estados das capturas do original (amigos; grupo com um e dois membros; menus de membro, próprio e amigo; Configurar Grupo; Configurar Contatos; mini-janelas, seu menu e sua posição sob os menus; offline, morto e botões desabilitados), e um par lado a lado com cada captura. Os pares ficam fora do repositório. (FR-1, FR-4, FR-6, FR-7, FR-8, FR-18, FR-19, FR-21, FR-22, FR-23, FR-27)
  *Done when:* existe um par para cada estado listado (caminho no relatório da tarefa) e nenhum arquivo novo entra no repositório.

## Fase 17 (F17): Ajustes visuais após conferência (2026-12-17)

Plan §4.12. Rodar só os testes da própria tarefa.

- [x] **T17.1** [core] Título azul e botões de texto: `PartySkin` ganha `TitleLeft/Mid/Right` e `BarLeft/Mid/Right` (`titlebar_*` e `btnbar_*`), na tabela do `RoPartySkinImporter` e no `PartySkin.asset` (atribuir pelas imagens já importadas, sem reimportar tudo); `UiWindow` ganha `UiTitleStyle` opcional; as três janelas de grupo o usam; `ui-window__button--text` em Window.uss. Casos novos em `RoPartySkinImporterTests` e `PartyWindowPlayTests`. (FR-1, FR-17, FR-23)
  *Done when:* os testes mostram o título com as peças azuis e os botões como "X" e "-" sem imagem, e `UiWindow` sem o parâmetro continua igual (testes da SPEC-0018 verdes).

- [x] **T17.2** [core] Barra de botões de largura inteira com `btnbar_*` nas duas abas (`PartyView`, `Party.uss`, `PartyWindow.uxml` se preciso). (FR-21, FR-22)
  *Done when:* `PartyWindowPlayTests` confere que cada barra tem as três peças e a largura da janela.

- [x] **T17.3** [core] Rádios com ponto centralizado: `party-tab__mark` nas abas (UXML, USS, `PartyView`), e o `checkmark` dos rádios de "Configurar Grupo" e do formulário em posição explícita. (FR-1, FR-23)
  *Done when:* um teste mede que o centro do ponto coincide com o do círculo (até 0,5 px) nas abas e em "Configurar Grupo", e as abas mostram o ponto só na escolhida.

- [x] **T17.4** [core] Coroa em -8 px e mini-janela translúcida (`party-mini--skinned`, sem `background-color`). (FR-4, FR-24)
  *Done when:* `PartyMiniPlayTests` confere que o fundo da mini-janela é transparente com a imagem, e `PartyWindowPlayTests` a nova posição da coroa.

- [x] **T17.5** [core] "Configurar Grupo" e "Configurar Contatos" fecham com a janela de grupo e amigos, e ao trocar de aba (plan §4.12); `Alt+P` com a janela fechada segue abrindo só a configuração. (FR-17, FR-23)
  *Done when:* em `PartyConfigPlayTests`, fechar a janela, trocar de aba e fechar com `Alt+Z` fecham a configuração certa e `Alt+P` sozinho continua funcionando.

- [x] **T17.6** [core] Comparar de novo os pares de T16.2 (amigos, grupo com dois membros, Configurar Grupo, Configurar Contatos, mini-janelas) e corrigir o que for defeito nosso. Os pares ficam fora do repositório. (FR-1, FR-4, FR-21 a FR-24)
  *Done when:* os cinco pares existem e título, barra, rádios, coroa e mini-janela conferem com o original.

## Fase 18 (F18): Correções visuais pedidas pelo dono (2026-12-18)

Plan §4.13. Rodar só os testes da própria tarefa. A ordem segue §4.13: testes de medição primeiro, depois rodapé, botões, fundo, contornos, ponto, círculo, minimizar e a comparação final.

- [x] **T18.1** [core] Escrever em `PartyWindowPlayTests` os sete testes de medição da tabela de plan §4.13: `Footer_StripBelowBar_Is21px`, `Bar_Buttons_AreNativeSizeAndAdjacent`, `Bar_Fill_CoversRightOfLastButton`, `HpBars_HaveOneRoundBorder`, `RadioCheckmark_UsesDotBlue`, `TitleButtons_AreCircles` e `Minimize_CollapsesToTitleAndRestores`. Cada caso fica com `[Ignore]` do seu bloco: `pending T18.2` (rodapé), `pending T18.3` (botões), `pending T18.5` (fundo), `pending T18.6` (contorno), `pending T18.7` (ponto), `pending T18.8` (círculo) e `pending T18.9` (minimizar). Os testes medem o layout resolvido com o `PanelSettings` real. (FR-1, FR-4, FR-17, FR-21, FR-22, FR-23, FR-24)
  *Done when:* o arquivo compila e os sete casos aparecem como ignorados.

- [x] **T18.2** [core] (retrabalho de T11.1 e T17.2) Rodapé de 21 px: em `PartyWindow.uxml`, as barras `party-bar-party` e `party-bar-friends` saem do `party-body` e vão para um filho `party-bars` do `party-footer`, com `position: absolute; left: 0; right: 0; top: -10px; height: 21px`. Em `Party.uss`, `party-body` ganha `padding-bottom: 10px` e `party-footer` passa a `top: 11px`; rádios, "Nº." e contador seguem medidos a partir do rodapé. `Collapsed` esconde o `Footer` e a barra junto. Decisão D17 do plan. (FR-1, FR-21)
  *Done when:* `Footer_StripBelowBar_Is21px` passa (21 px da base da barra à base da janela, 42 px abaixo da lista, `Collapsed` esconde barra e rodapé), com o `Ignore` removido.

- [x] **T18.3** [core] (retrabalho de T11.5 e T17.2) Botões em tamanho nativo: `.party-bar__button` com `margin: 0`, `width: 26px; height: 20px` e `top: 0`; a barra com `align-items: flex-start` e sem `padding-top` (mede 21 px); a classe `--skinned` ganha `-unity-background-scale-mode: stretch-to-fill`, sem reamostragem (o import já é `Point`); `UiSkin.ApplyStates` dimensiona pelo `sprite.rect` (26x20). A medição decide a causa da distorção. Se ela apontar algo fora de plan §4.13 (por exemplo, escala não inteira do painel), a tarefa para e o caso vai ao responsável como issue do plano, sem desenhar a correção aqui. (FR-21, FR-22)
  *Done when:* `Bar_Buttons_AreNativeSizeAndAdjacent` passa nas duas abas (cada botão 26x20, `x` inteiro, `y == 0`, passo de 26), com o `Ignore` removido.

- [x] **T18.4** [core] (retrabalho de T17.1) Fundo vazio, dados: `PartySkin` ganha o campo `BarFill` (`Sprite`); o `RoPartySkinImporter` gera a coluna de 1 x 20 do fundo de `mesbtn_01`, sem ícone nem divisória, como sub-sprite (a coluna é escolhida nesta tarefa); `Data/UI/PartySkin.asset` recebe `BarFill` por script de editor, sem reimportar o resto (como T17.1). Se a coluna não existir, a cor lisa amostrada entra como queda e a escolha fica no relatório da tarefa. Decisão D18 do plan. (FR-21)
  *Done when:* `PartySkin.asset` tem `BarFill` de 1 x 20 atribuído (ou, sem a coluna, a cor lisa registrada no relatório), e `RoPartySkinImporterTests` passa com o GRF presente.

- [x] **T18.5** [core] (retrabalho de T17.2) Fundo vazio na tela: `PartyView.SetupBars` põe em cada barra um filho `party-bar__fill` (`position: absolute; left: 6px; right: <largura de BarRight>; top: 0; height: 20px`), inserido antes dos botões, com `PartySkin.BarFill` (ou o `background-color` liso sem a imagem). Remover o `Ignore` de `Bar_Fill_CoversRightOfLastButton`. (FR-21)
  *Done when:* `Bar_Fill_CoversRightOfLastButton` passa: o fundo começa depois do último botão e termina onde começa `BarRight`, sem listra.

- [x] **T18.6** [quick] (retrabalho de T11.3 e T15.3) Contorno das barras de HP: `.party-row__hp-bar` e `.party-mini__hp` em `Party.uss` com `border-width: 1px; border-color: rgb(20, 20, 20)`, mantendo 60x5 e 64x5 de medida externa; o `hp-fill` ocupa o interior (58x3 e 62x3). Remover o `Ignore` de `HpBars_HaveOneRoundBorder`. (FR-4, FR-24)
  *Done when:* `HpBars_HaveOneRoundBorder` passa na linha de membro e na mini-janela (borda de 1 px, cor escura, medida externa 60x5 e 64x5).

- [x] **T18.7** [quick] (retrabalho de T17.3) Cor do ponto: `.party-config__choices .unity-radio-button__checkmark`, `.party-form__choices ...` e o `unity-toggle__checkmark` de Contatos em `Party.uss` com `background-color` e `-unity-background-image-tint-color: rgb(40, 70, 150)`, a mesma de `.party-tab__mark`, com comentário apontando a origem. Remover o `Ignore` de `RadioCheckmark_UsesDotBlue`. (FR-17, FR-23)
  *Done when:* `RadioCheckmark_UsesDotBlue` passa: a cor do ponto em "Configurar Grupo" e nas marcas de Contatos é a de `.party-tab__mark`.

- [x] **T18.8** [core] (retrabalho de T17.1) X e "-" em círculo: `.ui-window__button--text` em `Window.uss` com `border-width: 1px; border-color: rgb(40, 70, 150); border-radius: 7px`, `background-color` claro (`rgb(232, 238, 250)`) e `:hover` mais claro. A classe só entra com `UiTitleStyle.TextButtons`, então as outras janelas não mudam. Se `7px` não fizer círculo, `50%` só se o Unity do projeto aceitar em USS (plan §4.13). Remover o `Ignore` de `TitleButtons_AreCircles`. (FR-1, FR-17, FR-23)
  *Done when:* `TitleButtons_AreCircles` passa: X (e "-" na janela de grupo) com borda de 1 px, raio >= 6 e cor azul-escura, e as outras janelas sem borda.

- [x] **T18.9** [core] (ajuste de T11.1) Minimizar na janela de grupo e amigos: `PartyView` faz `Window.ShowMinimize = true` e `Window.MinimizeClicked += () => Window.Collapsed = !Window.Collapsed` (SPEC-0026), sem `PartyPrefs` novo; "Configurar Grupo" e "Configurar Contatos" mantêm `ShowMinimize` falso. Remover o `Ignore` de `Minimize_CollapsesToTitleAndRestores`. (FR-1)
  *Done when:* `Minimize_CollapsesToTitleAndRestores` passa: "-" só na janela de grupo e amigos, o clique deixa só o título, um novo clique restaura, e reabrir a cena não grava.

- [ ] **T18.10** [core] Comparação visual e fechamento: montar o nosso render em escala 1 nos estados de amigos, grupo com dois membros, "Configurar Grupo", "Configurar Contatos" e mini-janelas, lado a lado com as capturas do original (1.png a 11.png, pasta da F11). Corrigir o que for defeito nosso dentro de plan §4.13; o que sair dele vai ao responsável como issue do plano. Os pares ficam fora do repositório. (FR-1, FR-4, FR-17, FR-21 a FR-24)
  *Done when:* existe um par para cada estado (caminho no relatório da tarefa), rodapé, botões, fundo, contorno, ponto e círculo conferem com o original, e nenhum arquivo novo entra no repositório.


- [x] **T18.11** [core] (corrige T18.7) Marcas de "Configurar Contatos": o `background-color` azul em `.party-contacts__toggle .unity-toggle__checkmark` pinta a caixa inteira (sem ✓, mesmo desmarcada). Tirar o `background-color` do toggle e manter só a tinta do ✓ (`-unity-background-image-tint-color: rgb(40, 70, 150)`), com a caixa branca; o rádio de "Configurar Grupo" segue como está. Ajustar `AssertDotBlue` em `RadioCheckmark_UsesDotBlue` para exigir a tinta (e o `background-color` só nos rádios). Registrar a correção em plan §4.13. (FR-17)
  *Done when:* no render, a caixa desmarcada de Contatos é branca e vazia, a marcada mostra o ✓ azul-escuro, e `RadioCheckmark_UsesDotBlue` passa.

- [ ] **T18.12** [core] (ajuste de T17.2 e T18.5) Pontas da barra de botões: a arte `btnbar_*` não dá as tampas arredondadas do original (esquerda e direita) e deixa uns 19 px brancos à direita do fundo. Comparar com `1.png` e `orig-bottom.png` e fazer a barra terminar como o original: fundo `BarFill` até uma ponta arredondada com borda (use as peças que existem; se nenhuma serve, medir e descrever em plan §4.13 a peça/USS escolhida, sem arte nova de fora). Se não houver arte que sirva, parar e reportar. (FR-21)
  *Done when:* no par lado a lado, as duas pontas da barra e o fundo à direita do último botão conferem com o original, e `Bar_Fill_CoversRightOfLastButton` e `Bar_Buttons_AreNativeSizeAndAdjacent` passam.

- [ ] **T18.13** [core] (ajuste de T18.6) Cores das barras de HP do original, medidas em `3.png` e `7.png`: contorno `rgb(16, 24, 156)`, fundo vazio `rgb(66, 66, 66)`, enchimento `rgb(16, 239, 33)` (linha do grupo e mini-janela; o cinza do offline continua). Atualizar plan §4.13 e `HpBars_HaveOneRoundBorder` (a verificação passa a ser a cor azul do contorno, borda 1 px e medidas 60x5 e 64x5), sem remover verificações. (FR-4, FR-24)
  *Done when:* no render as barras têm contorno azul, fundo `rgb(66,66,66)` e enchimento `rgb(16,239,33)`, e `HpBars_HaveOneRoundBorder` e os testes de razão do fill passam.

- [ ] **T18.14** [core] (ajuste de T18.8) X e "-" no tamanho do original, medido em `1.png`: círculos de 9 px com 14 px entre os centros, a cerca de 5 px da borda direita, com o glifo azul-escuro e pequeno. Ajustar `.ui-window__button--text` em `Window.uss` (e a margem da barra de título só para quem usa `TextButtons`), atualizar plan §4.13 e `TitleButtons_AreCircles` (borda 1 px, raio >= 4, azul-escuro, 9 px), sem tocar nas outras janelas. (FR-1, FR-17, FR-23)
  *Done when:* no par lado a lado, X e "-" têm o tamanho, o espaçamento e a posição do original, e `TitleButtons_AreCircles`, `UiWindowPlayTests` e `UiSkinPlayTests` passam.

---

## Acceptance by the owner (not tasks)

- Com dois clientes num Hercules local, em build de release: criar grupo, convidar, ver HP e mapa, passar a liderança e sair (FR-2, FR-3, FR-4, FR-6).
- Com dois clientes: criar e remover amigo, e ver o destaque sair quando o amigo sai do jogo (FR-8).
- Divisão igual com mais de 15 níveis de diferença é recusada pelo servidor e o motivo aparece no chat (FR-7).
- Um Acólito cura um membro clicando na linha várias vezes, armando a skill a cada uso (FR-16).
- Uma fala de grupo chega só aos membros, com a cor própria e o balão (FR-12).
- Visual da janela, abas, botões e barras comparado com o cliente original (FR-1, FR-4, FR-5).
- Visual conforme o original, pelos pares de T16.2: amigos; grupo com um e dois membros; menus de membro, próprio e amigo; Configurar Grupo; Configurar Contatos; mini-janelas, seu menu e sua posição sob os menus; offline, morto e botões desabilitados (FR-1, FR-4, FR-6, FR-7, FR-8, FR-18 a FR-23, FR-27).
- Com a marca de não-contatos ligada em Configurar Contatos, o sussurro de um desconhecido abre a conversa e o de um amigo não; fechar e reabrir mantém as marcas (FR-17).
- Alt+Z, Alt+H e Alt+P abrem as janelas certas; a lupa dos amigos abre Configurar Contatos (FR-1, FR-17, FR-23).
- Cadeado fechado: duplo clique e botão direito não fazem nada nas linhas nem nas mini-janelas; a skill armada ainda cura pela linha e pela mini-janela (FR-15, FR-16).
- Mini-janelas: arrastar pela tela, reabrir o jogo no mesmo grupo e ver as mesmas posições, e "ordenar" voltar todas ao canto superior esquerdo sem cobrir os menus (FR-24 a FR-27).
- Ícone de classe, coroa do líder, cinza offline e caveira morto conferem nas linhas e nas mini-janelas, e trocar de classe ou subir de nível atualiza sem reabrir a janela (FR-18, FR-19).
- Reticências e dica do "Nome(Mapa)" completo; o próprio nome em outra cor (FR-20).
- Correções de 2026-12-18 conferidas com o original: rodapé de 21 px, botões sem distorção nem espaço, fundo à direita, contorno do HP, ponto azul nos rádios e marcas, X e "-" em círculo, minimizar na janela de grupo e amigos (FR-1, FR-4, FR-17, FR-21 a FR-24).
