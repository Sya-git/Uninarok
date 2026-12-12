# SPEC-0033: Minimapa, mapa-múndi e navegação

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0031](../0031-party-friends-window/spec.md) (grupo), [SPEC-0028](../0028-npc-dialog/spec.md) (texto do NPC), [SPEC-0025](../0025-basic-info-window/spec.md) (botões do menu), [SPEC-0022](../0022-chat/spec.md) (comandos no chat), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0010](../0010-world-session/spec.md) (posição, troca de mapa), [SPEC-0006](../0006-rsw-map-scene/spec.md) (cena de mapa), [SPEC-0002](../0002-ro-import-foundation/spec.md) (imagens), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O jogador se orienta por três coisas. O minimapa, no canto superior direito, mostra onde ele está, para onde olha e o que há por perto. O mapa-múndi mostra o mundo e onde está o grupo. A navegação indica o caminho até um mapa, NPC, monstro ou coordenada. Ao chegar a um lugar, o jogo mostra o nome dele.

## 2. Objetivos

1. O jogador sabe onde está e acha os serviços da cidade.
2. O jogador encontra o grupo.
3. O jogador chega a um destino sem consultar nada fora do jogo, pela janela ou por comando.

## 3. Fora de escopo

- Teleporte pelo mapa-múndi (Passaporte), anotações no mapa ampliado e arquivos de coordenadas do jogador.
- O comando `/where` (SPEC-0022).
- Navegação a partir de uma missão (SPEC-0034). Administração de guild (SPEC-0037).
- Andar sozinho até o destino.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Ao entrar num mapa diferente do anterior aparece a placa dele, com a arte e o título e subtítulo dos dados do cliente. Some sozinha em uns 6 s e não bloqueia cliques. Mapa sem placa não mostra nada. | Chegar em prontera mostra a placa da capital; um warp dentro do mesmo mapa não a repete. | Pendente |
| FR-2 | M | O minimapa fica no canto superior direito, com a imagem do mapa vinda dos dados do cliente, a seta do personagem na posição e direção dele e as coordenadas abaixo. Sem imagem, o quadro fica vazio e o resto funciona. | As coordenadas batem com o `@where` do servidor e a seta gira ao mudar de direção. | Pendente |
| FR-3 | M | O zoom muda pelos botões do minimapa ou por `Ctrl` + `+` e `Ctrl` + `-`. `Ctrl+Tab` alterna entre opaco, semitransparente e oculto. Zoom e aparência são lembrados. | Reabrir o jogo mantém os dois. | Pendente |
| FR-4 | S | Um botão do minimapa abre a versão ampliada do mapa atual, com as mesmas marcas. | O mapa ampliado mostra a seta no mesmo lugar do minimapa. | Pendente |
| FR-5 | M | Em cidades, o minimapa mostra os ícones de serviço dos dados do cliente (utilidades, armas, armaduras, ferreiro, guia, estalagem, Kafra etc.). Um botão os esconde. Passar o mouse mostra o nome; clicar navega até lá. | Prontera mostra os ícones de Kafra; clicar num deles inicia a navegação. | Pendente |
| FR-6 | M | As marcas pedidas por um NPC aparecem como cruzes piscantes na cor enviada, pelo tempo pedido: temporária (15 s), até ser removida, ou removida. Somem na troca de mapa. | Perguntar pela Kafra a um guia de cidade marca o ponto no minimapa. | Pendente |
| FR-7 | M | Os membros do grupo no mesmo mapa aparecem no minimapa, cada um com uma cor estável, e se movem com eles. Somem ao sair do mapa, do jogo ou do grupo. | Um segundo cliente andando é visto andando no minimapa. | Pendente |
| FR-8 | S | Os membros da guild no mesmo mapa aparecem com a marca própria do cliente original (triângulo rosa). | Um colega de guild aparece com marca diferente da do grupo. | Pendente |
| FR-9 | S | A posição de um MVP informada pelo servidor (Espelho Convexo) aparece com o ícone de chefe. | Usar o Espelho Convexo num mapa com MVP vivo marca o lugar dele. | Pendente |
| FR-10 | M | O mapa-múndi abre e fecha por `Ctrl+'` (a tecla à esquerda do 1), pelo botão do minimapa e pelo botão de mapa do menu (SPEC-0025). Usa a arte do cliente, marca o mapa atual e mostra o nome do mapa sob o mouse. | Em prt_fild08 o campo ao sul de prontera está marcado. | Pendente |
| FR-11 | M | O mapa-múndi mostra em que mapa está cada membro do grupo, inclusive os de masmorras, na entrada delas. | Um membro em prontera aparece sobre prontera. | Pendente |
| FR-12 | S | O mapa-múndi alterna a exibição dos monstros e níveis de cada mapa (`Tab` ou botão) e permite escolher outro mundo (Midgard, Norte de Midgard etc.). Monstros e níveis vêm dos dados do cliente. Clicar num mapa navega até ele. | Ligar os monstros mostra Poring em prt_fild08; clicar no mapa inicia a navegação. | Pendente |
| FR-13 | M | A janela de navegação, aberta pelo botão do menu (SPEC-0025), busca mapas, NPCs e monstros dos dados do cliente, pelo nome, e monstros por faixa de nível (`$$lv14~16`). Escolher um resultado navega até ele. | Buscar `Kafra` lista as Kafras; escolher uma inicia a navegação. | Pendente |
| FR-14 | M | Navegando, o caminho é indicado no chão a partir do personagem, atravessando mapas pelos portais, e o destino pisca em amarelo no minimapa. A indicação acompanha o jogador e é refeita se ele sai do caminho. Ela só termina ao trocar de destino ou cancelar, pela janela de navegação (FR-13). | De prontera a um ponto de prt_fild08, o rastro leva ao portal sul e continua no campo. | Pendente |
| FR-15 | S | O jogador escolhe se a rota pode usar Kafra, aeroplano e pergaminhos de teleporte, e a rota indica com quem falar ou o que usar. Sem caminho possível, um aviso diz isso. | Para Izlude, com Kafra ligada, a rota pode apontar a Kafra; um destino sem rota mostra o aviso. | Pendente |
| FR-16 | M | Quando o servidor ou um link de navegação no texto de um NPC pede uma rota, ela começa como no FR-14. O link aparece clicável. | Um NPC que chama a navegação mostra o rastro sem o jogador digitar nada. | Pendente |
| FR-17 | M | `/navi mapa x/y`, digitado no chat em qualquer build, inicia a navegação (FR-14) até a célula, com as escolhas atuais do FR-15. Sintaxe errada, mapa desconhecido ou destino sem caminho geram um aviso no chat e não mudam a navegação em curso. | `/navi prt_fild08 170/370`, de prontera, mostra o rastro; `/navi prt_fild08` mostra o aviso de sintaxe. | Pendente |
| FR-18 | S | `/navi2 mapa x/y a/b/c` faz o mesmo que o FR-17 e define, com `1` ou `0`, se a rota pode usar pergaminhos, Kafra e aeroplano, nesta ordem. | `/navi2 izlude 100/100 0/0/0` traça a rota só por portais; com `0/1/0` ela pode apontar a Kafra. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, em build de release, com dois clientes em grupo: entrar em prontera, achar a Kafra pelo minimapa, ver o outro no minimapa e no mapa-múndi, e navegar até prt_fild08, pela janela e por `/navi`.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Minimapa, mapa-múndi e rastro parados não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit; o rastro usa o que o Unity oferece.
- Imagens, placas, ícones de serviço, mapa-múndi e tabelas de navegação vêm dos dados do cliente. Eles descrevem o servidor oficial: um NPC ou monstro pode não estar onde o Hercules o coloca.
- Marcas de NPC, posições de grupo, guild e MVP e pedidos de rota vêm do servidor. Posições de grupo chegam cerca de uma vez por segundo.
- Só há cena para prontera, izlude e prt_fild08; a aceitação usa esses mapas.
- A entrega segue a ordem: placa e minimapa (FR-1 a FR-9), mapa-múndi (FR-10 a FR-12), navegação (FR-13 a FR-18). A navegação usa os dois primeiros.
- A forma `/navi mapa x/y` vem do browiki. A de `/navi2` e a ordem das três opções vêm de wiki de terceiros (o segundo item aparece como "zeny" ou "Kafra"); o responsável as confirma no cliente original, junto com o padrão do `/navi` e o uso de pergaminhos.
- Comandos e atalhos seguem o browiki. O comportamento do mapa-múndi e da navegação é confirmado no cliente original; a duração da placa (FR-1) e o movimento dos ícones vêm do roBrowserLegacy.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
