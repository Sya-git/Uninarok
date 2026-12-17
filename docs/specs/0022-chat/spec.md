# SPEC-0022: Chat e comunicação entre jogadores

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0020](../0020-hotbar/spec.md) (teclas da barra), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0016](../0016-music/spec.md) (música), [SPEC-0015](../0015-skills/spec.md) (recusas de skill), [SPEC-0013](../0013-audio/spec.md) (som), [SPEC-0012](../0012-effects/spec.md) (efeitos), [SPEC-0011](../0011-combat/spec.md) (EXP, coleta, `/noctrl`), [SPEC-0010](../0010-world-session/spec.md) (unidades, sentar, girar, `@`), [SPEC-0009](../0009-unit-display/spec.md) (unidades na tela), [SPEC-0008](../0008-sprite-catalog/spec.md) (emotes), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md), [comandos](../../devtools-commands.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O chat é como os jogadores conversam e como o jogo avisa o que acontece. Uma janela mostra as falas, os avisos e os ganhos. Quem fala ganha um balão sobre a cabeça. O jogador também manda sussurros, usa comandos `/`, mostra emotes e abre salas de chat.

## 2. Objetivos

1. O jogador conversa em público, em particular e em salas.
2. O jogador acompanha num só lugar o que o servidor e o jogo informam.
3. Os comandos e emotes do cliente original funcionam em qualquer build.

## 3. Fora de escopo

- Navegação (`/navi`, `/navi2`): [SPEC-0033](../0033-minimap-navigation/spec.md).
- Conversa de grupo e amigos: [SPEC-0031](../0031-party-friends-window/spec.md). Guild: SPEC-0037.
- Janela de opções (SPEC-0024) e nomes sobre as unidades (SPEC-0021).
- Link de item no chat.
- Comandos de GM iniciados por `/` (os `@` cobrem o mesmo).
- Outros comandos do cliente original (câmera, neblina, aura, snap, resposta automática etc.).
- Chat de voz e filtro de palavrões.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | A janela de chat aparece no canto inferior esquerdo ao entrar no jogo, com o visual do chat do cliente atual: abas sobre um histórico escuro e translúcido e, embaixo, a barra de digitação (destinatário, botão de três pontos, mensagem e dois botões redondos). Segue a SPEC-0018 para arrasto e posição, com uma exceção: não tem X e o `Esc` não a fecha. O histórico continua na troca de mapa e é apagado ao sair para a seleção de personagem. O histórico tem barra de rolagem visível, como a do cliente original: trilho escuro na borda direita, setas de subir e descer nas pontas e um cursor cinza-claro que mostra a posição. | Após um warp, as falas anteriores continuam lá. Com mais falas do que cabem, a barra de rolagem aparece e navega o histórico. | Pendente (emenda 2026-12-15) |
| FR-2 | M | `Enter` leva o cursor ao campo de mensagem. `Enter` de novo envia. `Enter` com o campo vazio ou `Esc` sai do campo. Neste modo a barra de digitação só aparece enquanto o jogador digita. Enquanto o jogador digita, letras, números e símbolos não acionam atalho nem barra. Este é o modo inicial; o FR-33 descreve o outro. | Digitar `qwe` no campo não usa skill. Fora do campo, `Q` usa. | Implementado |
| FR-3 | M | O campo aceita até 100 caracteres, com acentos, e colar texto. No campo de mensagem, as setas para cima e para baixo percorrem as mensagens já enviadas, sem tirar o foco do campo. | Uma seta para cima mostra a última mensagem enviada no próprio campo de mensagem; outra, a anterior. | Implementado |
| FR-4 | M | O histórico rola com a roda do mouse e `Page Up`/`Page Down`. Só acompanha mensagens novas se já estiver no fim. Cada aba guarda as últimas 400 linhas. | Lendo linhas antigas, uma fala nova não move a lista. | Implementado |
| FR-5 | M | `F10` ou o segundo botão redondo da barra alterna entre as alturas, em ciclo, e a borda superior pode ser arrastada. `Alt+F10` esconde e mostra a janela. Altura e visibilidade são lembradas neste computador. | Reabrir o jogo mantém a altura. Escondida, os balões continuam. | Implementado |
| FR-6 | M | Há abas. No início são duas: Público e Batalha. O jogador cria, renomeia e apaga abas, até 6. Cada aba escolhe o que mostra: falas, sussurros, avisos, itens e zeny, EXP e falhas de skill. Abas e filtros são lembrados. | Uma aba sem EXP não mostra os ganhos, e outra com EXP mostra. | Implementado |
| FR-7 | M | Cada tipo de linha tem sua cor, como no cliente original: própria fala, fala dos outros, sussurro, aviso do servidor, ganhos e erros. | A própria fala é verde e um sussurro é amarelo. | Implementado |
| FR-8 | M | Falar envia `nome : texto` a quem está perto (o servidor decide o alcance) e mostra a linha no chat. | Um segundo cliente ao lado vê a fala; um distante não. | Implementado |
| FR-9 | M | Toda fala de jogador, NPC ou monstro abre um balão acima da cabeça de quem falou, sem cobrir o rosto nem o chapéu. Ele acompanha a unidade, some após alguns segundos e é trocado pela fala seguinte. | O balão segue o personagem andando e some sozinho. | Implementado |
| FR-10 | M | Um campo à esquerda recebe o nome do destinatário: preenchido, a mensagem vai só para ele. `Tab` troca de campo e seleciona todo o texto do campo que recebe o cursor. O botão de três pontos, entre os dois campos, abre acima do campo uma lista com os últimos destinatários e, por último, uma opção vazia, que tira o destinatário; o atual fica marcado. Com o campo do destinatário focado, as setas para cima e para baixo percorrem esses nomes. O chat avisa quando o alvo está offline, ignora o jogador ou bloqueia todos. | Sussurrar a um nome offline mostra o aviso. | Implementado |
| FR-11 | M | O jogador abre uma janela de conversa 1:1 com um nome, com histórico próprio e campo de texto. A janela se abre pelo menu do jogador (FR-36) e, com a SPEC-0031, pelas listas de amigos e de grupo. Três opções, em "Configurar Contatos" (SPEC-0031 FR-17), substituem a opção única: abrir essa janela ao receber sussurro de não-contato, abrir ao receber de contato e avisar com o som de botão do cliente original (o mesmo do login). Vêm desligadas e são lembradas. | A resposta aparece na mesma janela 1:1. | Pendente (emenda 2026-12-16) |
| FR-12 | M | `/ex nome` e `/in nome` bloqueiam e liberam sussurros de um nome. `/exall` e `/inall` fazem o mesmo para todos. `/ex` sozinho lista os bloqueados. O servidor confirma ou recusa, e o chat mostra o resultado. A lista não é guardada neste computador: vale enquanto o servidor a mantiver. | Após `/ex Fulano`, Fulano recebe o aviso de que é ignorado. | Implementado |
| FR-13 | M | O chat mostra as mensagens que o servidor envia ao jogador: boas-vindas, respostas de comandos, textos coloridos e mensagens da tabela do cliente original, em português. | A mensagem de boas-vindas aparece ao entrar. | Implementado |
| FR-14 | M | Um anúncio aparece no chat e em letras grandes no topo da tela por alguns segundos, com a cor que o servidor pedir. | `@kami teste`, por um GM, aparece nos dois lugares para todos. | Implementado |
| FR-15 | M | O chat registra os ganhos e as falhas do personagem: item obtido (nome e quantidade), zeny, EXP de base e de classe, coleta recusada e skill recusada (com o motivo). | Pegar 3 itens iguais mostra uma linha com o nome e `3`. | Implementado |
| FR-16 | M | Uma linha iniciada por `@` ou `#` vai ao servidor em qualquer build. | `@where` mostra a resposta do servidor no chat. | Implementado |
| FR-17 | M | Os comandos de ação valem em qualquer build: `/sit`, `/doridori`, `/bangbang` e `/bingbing` (gira no sentido contrário ao de `/bangbang`). `/sit` e os giros seguem a SPEC-0010. Não existe `/stand`. | No build de release, `/sit` senta e levanta. | Implementado |
| FR-18 | M | Comandos de informação: `/where` (mapa e célula), `/who` ou `/w` (jogadores online) e `/help` ou `/h` (lista dos comandos). Comando desconhecido gera um aviso e não é enviado. | `/who` mostra um número. `/xyz` não vira fala. | Implementado |
| FR-19 | M | Comandos que ligam e desligam, lembrados neste computador e com resposta no chat: `/noctrl` ou `/nc` (ataque contínuo), `/bgm` (música), `/sound` (sons), `/effect` (efeitos de skill), `/miss` (texto de erro), `/skillfail` (mensagens de falha de skill) e `/nm` (falas públicas no chat). `/bv 0-127` e `/v 0-127` ajustam o volume da música e dos efeitos. | Após `/bgm`, a música para e continua parada ao reabrir o jogo. | Implementado |
| FR-20 | M | Os emotes aparecem animados sobre a unidade: os do jogador, os dos outros e os de monstros, NPCs e pets. Um novo substitui o anterior. | Um emote enviado por um monstro aparece sobre ele. | Implementado |
| FR-21 | M | O jogador faz emotes pelos comandos do cliente original (`/!`, `/?`, `/ho`, `/lv`, `/swt`, `/gg`, `/dice` etc., com os apelidos `/e1`...). `Alt+L` e `/emotion` abrem a lista, que mostra o ícone de cada emote (sem o texto do comando), em 5 colunas e 30 por página, na ordem do cliente original; um clique faz o emote. Recusa do servidor (habilidade básica ou intervalo) gera aviso. | `/dice` mostra um dado de 1 a 6 nos dois clientes. | Implementado |
| FR-22 | M | `Alt+M` abre os macros: `Alt+1` a `Alt+0`, cada um com um emote, um texto ou um comando. Vêm com `/!`, `/?`, `/ho`, `/lv`, `/swt`, `/ic`, `/an`, `/ag`, `/$` e `/...`. São lembrados neste computador. | Trocar `Alt+1` por um texto faz o personagem dizê-lo. | Implementado |
| FR-23 | M | `Alt+C` ou `/chat` abre a criação de sala: título (até 36), limite (2 a 20), pública ou privada, senha (até 8). Se o servidor recusar (habilidade básica, mapa, local ou NPC perto), o chat diz o motivo. | Sala privada criada com senha aparece para o outro cliente. | Implementado |
| FR-24 | M | Uma sala aparece como uma placa sobre o dono, com título, ocupação e sinal de privada. Vale para salas de jogadores e de NPCs (salas de espera). A placa muda ou some quando a sala muda ou fecha. | A placa passa de `1/20` para `2/20` quando alguém entra. | Implementado |
| FR-25 | M | Clicar na placa pede para entrar, com caixa de senha se for privada. O chat mostra o motivo da recusa: cheia, senha errada, expulso, zeny, nível ou classe. | Senha errada não abre a sala. | Implementado |
| FR-26 | M | Dentro da sala há uma janela com título, ocupação, membros (dono destacado), mensagens e campo de texto. As falas vão só aos membros. Entradas e saídas são avisadas, com um som na entrada. | Quem está fora não vê as falas da sala. | Implementado |
| FR-27 | M | O dono muda título, limite, tipo e senha, passa a liderança e expulsa (botão direito no membro). Quem é expulso não volta àquela sala. | O expulso tenta voltar e é recusado. | Implementado |
| FR-28 | M | `/q`, o X e o `Esc` saem da sala. Dentro dela o personagem não anda nem ataca. | Clicar no chão dentro da sala não move o personagem. | Implementado |
| FR-29 | S | Piada Congelante e Escândalo fazem o personagem dizer uma fala sorteada das listas do cliente original. | Ao usar Piada Congelante, sai uma fala no chat e no balão. | Implementado |
| FR-30 | S | `/savechat` salva a aba atual em um arquivo de texto neste computador e informa onde. | O arquivo tem as linhas da aba. | Implementado |
| FR-31 | M | Somente no editor e em builds de desenvolvimento: os comandos de dev são digitados no chat e substituem a linha de comando separada. Os de dev chamados `/effect` e `/sound` passam a `/fx` e `/playsound`, para não colidir com os do jogador. As teclas de debug que colidem com F1 a F10 (FR-5 e FR-34) passam a outra combinação. O build de release não tem nenhum comando de dev. | No build de desenvolvimento, `/fx` toca um efeito e `/effect` liga e desliga. No release, `/fx` é desconhecido. | Implementado |
| FR-32 | M | `/bm` (ou `/battlemode`), em qualquer build, alterna entre o modo do `Enter` (FR-2) e o modo do campo sempre focado (FR-33). O chat diz qual ficou. A escolha é lembrada neste computador. | Após `/bm`, digitar `q` escreve no campo; repetido `/bm`, `q` usa a barra. Reabrir o jogo mantém o modo. | Implementado |
| FR-33 | M | No modo do campo sempre focado, o que se digita vai para o campo sem `Enter` antes, também após enviar e após clicar no mundo. `Enter` envia e o campo continua focado; `Esc` não tira o foco e age como fora do campo. Atalhos com `Alt` ou `Ctrl`, teclas de função e `Insert` continuam valendo. Outro campo de texto aberto (janela 1:1, sala, diálogo) fica com o teclado enquanto focado. Com conversa de NPC aberta, `Enter`, `Espaço` e setas vão a ela, salvo se o campo de 1:1 ou de sala estiver focado. Com a janela de chat escondida (FR-5), vale o modo do `Enter`. | Digitar `oi` e `Enter` fala `oi` sem passo anterior; `Alt+1` ainda faz o emote; `Esc` ainda fecha a janela aberta. | Implementado |
| FR-34 | M | `F1` a `F9` usam os slots 1 a 9 da primeira barra de atalhos (SPEC-0020), nos dois modos. No modo do campo sempre focado, as teclas de texto das barras (números e letras) não usam slot: as outras barras são usadas por clique. | No modo sempre focado, `F1` usa o slot 1 da primeira barra; `1` e `Q` só escrevem. | Implementado |
| FR-35 | M | O primeiro botão redondo à direita da mensagem abre um menu com o destino das falas: `Enviar p/ todos`, `Enviar p/ grupo` e `Enviar p/ Clã`. A escolha vale até ser trocada. Grupo e clã aparecem no menu e só podem ser escolhidos quando a SPEC-0031 e a SPEC-0037 existirem. | O botão abre o menu como no original; `todos` envia fala pública. | Implementado |
| FR-36 | M | Clique com o botão direito em outro jogador no mapa, sem arrastar, abre um menu com `Conversa 1:1` e `Bloquear`. Arrastar continua girando a câmera. Outras specs acrescentam opções a esse menu. | Escolher `Conversa 1:1` abre a janela com o nome dele; arrastar não abre o menu. | Implementado |
| FR-37 | M | A entrada de alguém em uma sala de chat toca o mesmo som de botão do FR-11. | Quem está na sala ouve o som quando outro entra. | Implementado |
| FR-38 | M | No alto da janela, à direita das abas, há três ícones: o do modo de digitação (ligado enquanto se pode digitar; o clique faz o mesmo que `/bm`), a engrenagem (menu da aba ativa, FR-6) e o cadeado (trava lugar e altura, lembrado). | Com o cadeado fechado, arrastar não move nem redimensiona. | Implementado |

## 5. Critérios de sucesso

- Com dois clientes num Hercules local, em build de release: falar, sussurrar, bloquear, usar um emote por `Alt+1`, criar uma sala privada, entrar, expulsar e sair. Alternar com `/bm` e usar a barra nos dois modos.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janela, balões e placas parados não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit. Imagens, emotes e textos vêm dos dados do cliente.
- O Hercules exige habilidade básica 2 para emote, 3 para sentar e 4 para criar sala. Aceita um emote por segundo e até 20 nomes bloqueados.
- O modo do `Enter` (FR-2) é o "battle mode" do original, ligado por `/bm`; o do campo sempre focado (FR-33) é o do original com ele desligado. No roBrowserLegacy, com o campo focado, letras são escritas e `Alt`, `Ctrl` e `F1`–`F9` continuam como atalhos, sendo `F1`–`F9` a primeira barra. O comportamento com a janela escondida (FR-33) é escolha desta spec.
- A lista de bloqueados (FR-12) fica só na sessão do servidor: Hercules e rAthena a esquecem quando o jogador sai.
- Esta spec assume os comandos de jogo que a SPEC-0010 e a SPEC-0011 deixaram só em builds de desenvolvimento.
- Incertos, a conferir no cliente original: limite de 100 caracteres, 6 abas e 400 linhas (roBrowserLegacy); cores; duração do balão e do anúncio; macros iniciais; abertura da janela 1:1.
- As listas de falas do FR-29 não estão nos dados já extraídos; o responsável as fornece.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
| 2026-12-14 | Visual do chat do cliente atual; barra escondida fora da digitação; setas não trocam de campo e percorrem destinatários; ícones da janela; abas iniciais Público e Batalha | FR-1, FR-2, FR-3, FR-5, FR-6, FR-10, FR-35, FR-38 |
| 2026-12-15 | A lista de emotes mostra os ícones, paginada, como no cliente original | FR-21 |
| 2026-12-15 | Balão acima da cabeça; lista de destinatários com opção vazia e atual marcado; `Tab` seleciona tudo; a marca de abrir a 1:1 sai do chat | FR-9, FR-10, FR-11 |
| 2026-12-16 | A opção única de abrir a 1:1 vira três opções em "Configurar Contatos" (SPEC-0031) | FR-11 |
