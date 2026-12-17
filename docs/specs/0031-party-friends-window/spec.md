# SPEC-0031: Grupo e amigos

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0015](../0015-skills/spec.md) (skill armada), [SPEC-0022](../0022-chat/spec.md) (chat e comandos), [SPEC-0021](../0021-world-interaction/spec.md) (nomes e alvo sob o mouse), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0010](../0010-world-session/spec.md) (unidades no mundo), [SPEC-0011](../0011-combat/spec.md) (barras de HP), [SPEC-0009](../0009-unit-display/spec.md) (câmera), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Uma só janela tem duas abas. Em `Grupo` o jogador monta um grupo de até 12, vê onde cada membro está e a vida de cada um, e divide EXP e itens. Em `Amigos` ele mantém até 40 nomes e vê quem está online.

## 2. Objetivos

1. O jogador cria, entra, administra e sai de um grupo.
2. O jogador adiciona e remove amigos.

## 3. Fora de escopo

- Chat público e sussurro (SPEC-0022).
- A função da folha com lápis e do balão "?" (amigos), que ficam desabilitados. Hipótese do dono para a folha com lápis, não confirmada: com um amigo online selecionado, preencher o nome no campo de sussurro ou abrir a conversa 1:1, conforme a configuração de contatos.
- "Enviar RODEX" no menu.
- Busca e recrutamento de grupo, incluindo a agência de aventura (lista os grupos disponíveis e permite publicar o grupo).
- Marcas de membros em mapa.
- Guild.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | `Alt+Z` abre a janela na aba de grupo e `Alt+H` na de amigos. Os botões de rádio "Amigo" e "Grupo" no rodapé trocam de aba. O atalho fecha a janela se ela já estiver na aba pedida. Ela segue a SPEC-0018 e usa as imagens do cliente original. Em grupo, o rodapé mostra o contador "Nº. n/12". O título e a barra de botões usam a arte azul do cliente original (título azul, barra de botões em moldura de largura inteira), os botões de fechar (X) e minimizar (-) são texto dentro de um círculo de 1 px azul-escuro com fundo claro, e os rádios "Amigo" e "Grupo" têm o ponto azul-escuro no centro do círculo. O minimizar recolhe a janela só no título; clicar de novo restaura. O estado não é gravado entre sessões. As janelas de configuração (FR-17, FR-23) têm só o X, também no círculo. A faixa do rodapé (rádios, "Nº." e contador), contando a borda inferior da janela, tem 21 px, como no original. | O título mostra `Grupo (nome)` ou `Amigos (n/40)`. Com dois membros, o contador mostra `2/12`. X e - aparecem em círculo. Minimizar deixa só o título; reabrir o jogo mostra a janela inteira. O rodapé mede 21 px. | Implementado |
| FR-2 | M | O jogador cria um grupo informando nome, coleta de itens (cada um ou grupo) e divisão (individual ou compartilhada). Sem grupo, a aba de grupo oferece o formulário de criação. | Sem grupo, dá para criar um pela aba. Um nome já usado mostra uma mensagem no chat. | Implementado |
| FR-3 | M | O líder convida pelo nome ou pelo menu do jogador (FR-9). O convidado aceita ou recusa em uma caixa. | Aceitar faz os dois verem o grupo. | Implementado |
| FR-4 | M | Cada linha de membro mostra "Lv.N Nome(Mapa)", a barra de HP com "atual/máximo" por cima e um selo: "ME" (próprio jogador), "ON" (outro online) ou "OFF" (offline). O próprio jogador também mostra HP. De um membro fora da vista vale o último valor recebido; sem nenhum, a barra fica escondida. A coroa do líder fica um pouco acima do ícone de classe. A barra de HP tem contorno escuro de 1 px, como no original. | Um membro ferido, inclusive o próprio, tem a barra reduzida. Quem desconecta passa a `OFF`. A barra tem o contorno. | Implementado |
| FR-5 | M | Membros à vista têm a barra de HP no personagem, abaixo dos pés, como as demais barras do jogo. | A barra acompanha o membro andando. | Implementado |
| FR-6 | M | O botão direito em uma linha abre o menu do membro. Sobre outro, o líder vê "Abrir Chat particular", "Excluir do grupo", "Transferir a liderança", "Adicionar mini-janela de grupo" e "Remover mini-janela de grupo"; quem não é líder não vê excluir nem transferir. Na própria linha: "Deixar grupo" e as duas opções de mini-janela. Excluir e transferir pedem confirmação. Não há botões "Criar" e "Opções" (ver FR-2 e FR-23). | O menu de quem não é líder não mostra excluir nem transferir. Após excluir, o nome some das duas telas. | Implementado |
| FR-7 | M | O líder muda a divisão de EXP (individual ou igual), quem pega itens (Individual ou Qualquer um) e a divisão de itens (Individual ou Coletivo). Os demais só veem. Recusa do servidor mostra o motivo no chat. | O líder muda quem pega itens e o outro cliente vê a mudança. Divisão igual com mais de 15 níveis de diferença é recusada. | Implementado |
| FR-8 | M | A aba de amigos mostra os nomes em lista simples sobre a arte de fundo do original (porings), destacando quem está online. Um clique seleciona um nome. O botão direito abre "Abrir Chat particular" e "Deletar"; "Deletar" e a lixeira removem o amigo, com confirmação. | O menu mostra as duas opções. Um amigo que sai do jogo perde o destaque. | Implementado |
| FR-9 | M | O menu do botão direito sobre um jogador no mapa (SPEC-0022 FR-36) ganha convidar para o grupo e adicionar aos amigos. | O menu mostra as quatro opções. | Implementado |
| FR-10 | M | Um pedido de amizade abre uma caixa para aceitar ou recusar. | Recusar não muda nenhuma lista. | Implementado |
| FR-11 | M | A aba, o tamanho e a posição são lembrados neste computador. | Reabrir o jogo mantém os três. | Implementado |
| FR-12 | M | Os membros conversam no canal de grupo do chat, com cor própria e balão sobre quem fala. | Uma fala de grupo chega só aos membros. | Implementado |
| FR-13 | M | Os comandos `/organize nome`, `/invite nome` e `/leave` criam, convidam e saem, como os botões. `/organize` cria com coleta "cada um" e divisão "individual". | `/leave` tira o jogador do grupo. | Implementado |
| FR-14 | M | Nas listas de grupo e de amigos, duplo clique em um nome abre a conversa 1:1 (SPEC-0022), e o botão direito abre o menu da linha, que também a oferece como "Abrir Chat particular" (nos amigos e nos outros membros). | Duplo clique em um amigo online abre a janela com o nome dele. | Implementado |
| FR-15 | M | Um cadeado na janela, quando fechado, tranca o duplo clique que abre conversa e o menu do botão direito, nas duas abas e nas mini-janelas. Os botões da barra continuam funcionando. A escolha é lembrada. | Fechado: duplo clique não abre conversa e o botão direito não abre menu, nem na mini-janela. O balão 1:1 e a lixeira ainda funcionam. | Implementado |
| FR-16 | M | Com uma skill de alvo armada, clicar na linha ou na mini-janela de um membro online a usa nele, com o cadeado aberto ou fechado. A skill desarma após cada uso, como no mapa. Arrastar a mini-janela não usa a skill. | Um Acólito cura um membro clicando na linha ou na mini-janela várias vezes, armando a skill a cada uso. | Implementado |
| FR-17 | M | A lupa dos amigos abre ao lado a janela "Configurar Contatos", com três marcas: "Abrir Chat particular entre não-contatos", "Abrir Chat particular entre contatos" (a conversa 1:1 abre ao receber sussurro de quem é ou não amigo) e "Avisar quando receber um Chat particular" (toca o som de botão ao receber sussurro de alguém novo). As três vêm desligadas. A bolinha de marcado tem a cor do ponto dos rádios "Amigo" e "Grupo" (azul-escuro). Só há o X para fechar: a marca vale na hora e é lembrada neste computador. As três substituem a opção única do FR-11 da SPEC-0022, e a marca "Abrir janela ao receber sussurro" sai da aba de amigos. Fechar a janela de grupo e amigos, ou trocar para a aba de grupo, fecha esta janela. | Só com a marca de não-contatos, o sussurro de um desconhecido abre a conversa e o de um amigo não. Fechar e reabrir mantém as marcas. A bolinha marcada tem a cor do ponto dos rádios do rodapé. | Implementado |
| FR-18 | M | Cada linha de membro começa com o ícone da classe. O líder tem a coroa sobre o ícone. O ícone de quem está offline fica cinza. Ícone e nível acompanham mudanças. | Ao passar a liderança, a coroa muda de linha. Ao mudar de classe ou nível, a linha atualiza sem reabrir a janela. | Implementado |
| FR-19 | S | Um membro morto mostra o ícone de caveira no lugar do da classe (vem da arte original, não do pedido). | O membro morre e aparece a caveira; ao reviver, volta o ícone da classe. | Implementado |
| FR-20 | M | Um "Nome(Mapa)" que não cabe é cortado com reticências, e o mouse sobre a linha mostra em dica o texto completo. O nome do próprio jogador tem cor diferente da dos outros. | A dica mostra nome e mapa inteiros. A própria linha se distingue pela cor do nome. | Implementado |
| FR-21 | M | A aba de grupo tem uma barra de botões acima do rodapé, nesta ordem: pessoa com lupa (agência de aventura, desabilitado), lupa (FR-23), cadeado (FR-15), pessoa com + (convidar), mãos acenando (sair do grupo), lista com seta (FR-27). Sem grupo, os botões que exigem grupo ficam desabilitados. Cada botão aparece no tamanho nativo da imagem (26x20), sem esticar nem reamostrar. Os botões ficam colados, sem espaço entre eles (a imagem já traz a divisória à direita), a partir de onde o original começa. A barra ocupa a largura inteira da janela; à direita do último botão, o fundo até o canto arredondado repete o visual do fundo dos botões (branco com leve degradê, como uma célula vazia), terminando na divisória após o último botão. A barra se sobrepõe à parte de cima da moldura inferior (11 dos 32 px de arte da moldura ficam sob a barra), e a altura total da janela bate com a do original. | A ordem confere com o original. Convidar e sair funcionam pela barra. Cada botão mede 26x20, sem espaço entre eles, sem borrão. O fundo à direita não tem a listra do rodapé. | Implementado |
| FR-22 | M | A aba de amigos tem a barra, nesta ordem: folha com lápis (desabilitado), balão 1:1 (abre a conversa com o amigo selecionado), balão "?" (desabilitado), lupa ("Configurar Contatos", FR-17), lixeira (remove o amigo selecionado, com confirmação), cadeado (FR-15). A barra segue o FR-21: botões em tamanho nativo (26x20), colados, fundo vazio à direita e sobreposição com a moldura inferior. | Os dois desabilitados aparecem cinza. Com um amigo selecionado, o balão abre a conversa e a lixeira pede confirmação. Valem as checagens visuais do FR-21. | Implementado |
| FR-23 | M | A lupa da barra do grupo ou `Alt+P` abre a janela "Configurar Grupo" ao lado, com as opções do FR-7 em botões de rádio: "Divisão da EXP" (Dividido individualmente, Dividido igualmente), "Pegar itens" (Individual, Qualquer um) e "Divisão de itens" (Individual, Coletivo). OK aplica; cancel fecha sem mudar. `Alt+P` abre só essa janela, mesmo com a de grupo fechada, e apertado de novo a fecha; sem grupo, não faz nada. Os rádios têm o ponto centralizado dentro do círculo, na cor do ponto dos rádios do rodapé (azul-escuro). Fechar a janela de grupo e amigos, ou trocar para a aba de amigos, fecha esta janela. | A janela abre com as opções atuais marcadas. Após cancel, nada muda. O ponto marcado é azul-escuro. | Implementado |
| FR-24 | M | O menu da linha cria e remove uma mini-janela flutuante do membro, inclusive do próprio jogador. Ela mostra o ícone da classe (como na linha, com coroa, cinza e caveira), "Lv.N Nome" cortado com reticências e a barra de HP, com contorno escuro de 1 px como no FR-4. O fundo é translúcido, como na imagem do original. | Adicionar faz a mini-janela aparecer, sem duplicar; remover a tira. A barra tem o contorno. | Implementado |
| FR-25 | M | O jogador arrasta cada mini-janela pela tela. As posições e os membros destacados são lembrados neste computador; a mini-janela de um membro destacado que sai e volta ao grupo reaparece. | Reabrir o jogo, no mesmo grupo, traz as mesmas mini-janelas nos mesmos lugares. | Implementado |
| FR-26 | M | Uma mini-janela só existe enquanto o jogador está em um grupo e o membro pertence a ele. Ela fica na tela mesmo com a janela de grupo fechada. | Se o membro sai, a mini-janela dele some. Se o jogador sai, somem todas. | Implementado |
| FR-27 | M | O botão de lista com seta ("ordenar mini-janelas") volta todas à posição inicial: canto superior esquerdo da tela, abaixo dos menus do topo, na ordem da lista do grupo e sem sobrepor. Uma mini-janela nova também nasce ali. | Depois de arrastar várias, o botão as alinha de novo no canto, sem cobrir os menus. | Implementado |
| FR-28 | M | O botão direito em uma mini-janela abre um menu. Na própria: "Deixar grupo" e "Remover mini-janela de grupo". Na de outro membro: o mesmo menu da linha dele (FR-6); o original só mostrou a própria, este é o default. | O menu abre na mini-janela e "Remover mini-janela de grupo" a tira. | Implementado |

## 5. Critérios de sucesso

- Com dois clientes num Hercules local, em build de release: criar grupo, convidar, ver HP e mapa, passar a liderança, sair; virar amigos e remover.
- O responsável confirma o visual comparando com as capturas do cliente original.
- Os testes rodam sem servidor.
- Janela e barras paradas não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- O Hercules limita o grupo a 12, amigos a 40 e a divisão igual a 15 níveis de diferença.
- Requisitos de skill básica para criar ou entrar em grupo são do servidor.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
| 2026-12-16 | Visual conforme o cliente original: títulos, linhas de membro, barras de botões, menus, "Configurar Grupo" (o líder muda as três regras), "Configurar Contatos", cadeado, HP do próprio jogador e mini-janelas. | Alterados: FR-1, FR-2, FR-4, FR-6, FR-7, FR-8, FR-14, FR-15, FR-16, FR-17. Novos: FR-18 a FR-28. |
| 2026-12-17 | Ajustes visuais após conferência: título azul, botões de fechar e minimizar em texto, barra de botões de largura inteira, rádios com ponto centralizado, coroa mais alta, mini-janela translúcida, e "Configurar Grupo/Contatos" fecham com a janela de grupo e amigos ou ao trocar de aba. | Alterados: FR-1, FR-4, FR-17, FR-21, FR-22, FR-23, FR-24. |
| 2026-12-18 | Correções visuais pedidas pelo dono: botões da barra em 26x20 e colados, fundo vazio à direita, rodapé de 21 px com sobreposição da moldura, contorno nas barras de HP, bolinha azul-escura nas marcas, X e - em círculo, e botão de minimizar na janela de grupo e amigos (antes a spec dizia que não havia). | Alterados: FR-1, FR-4, FR-17, FR-21, FR-22, FR-23, FR-24 (Pendente). |
