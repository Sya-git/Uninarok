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
- Janelas pequenas destacadas por membro.
- Busca e recrutamento de grupo.
- Marcas de membros em mapa.
- Guild.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | `Alt+Z` abre a janela na aba de grupo e `Alt+H` na de amigos. Botões no rodapé trocam de aba. O atalho fecha a janela se ela já estiver na aba pedida. Ela segue a SPEC-0018 e usa as imagens do cliente original. | O título mostra `Party(nome)` ou `Friend(n/40)`. | Implementado |
| FR-2 | M | O jogador cria um grupo informando nome, coleta de itens (cada um ou grupo) e divisão (individual ou compartilhada). | Um nome já usado mostra uma mensagem no chat. | Implementado |
| FR-3 | M | O líder convida pelo nome ou pelo menu do jogador (FR-9). O convidado aceita ou recusa em uma caixa. | Aceitar faz os dois verem o grupo. | Implementado |
| FR-4 | M | Cada membro aparece com nome, mapa e marca de líder; os demais membros (não o próprio jogador) mostram barra e números de HP. De um membro fora da vista vale o último valor recebido; sem nenhum, a barra fica escondida. Quem está offline fica cinza. | Um membro ferido tem a barra reduzida. | Implementado |
| FR-5 | M | Membros à vista têm a barra de HP no personagem, abaixo dos pés, como as demais barras do jogo. | A barra acompanha o membro andando. | Implementado |
| FR-6 | M | O jogador sai do grupo (botão "Sair" ou o menu da própria linha); a janela tem também os botões "Criar", "Convidar" e "Opções". O líder expulsa e passa a liderança (botão direito na linha), com confirmação. | Após expulsar, o nome some das duas telas. | Implementado |
| FR-7 | M | O líder muda a divisão de EXP (cada um ou igual) e a divisão de itens (individual ou compartilhada). A coleta de itens fica fixada na criação. Os demais só veem. Recusa do servidor mostra o motivo no chat. | Divisão igual com mais de 15 níveis de diferença é recusada. | Implementado |
| FR-8 | M | A aba de amigos lista os nomes, destacando quem está online. O jogador remove um amigo, com confirmação. | Um amigo que sai do jogo perde o destaque. | Implementado |
| FR-9 | M | O menu do botão direito sobre um jogador no mapa (SPEC-0022 FR-36) ganha convidar para o grupo e adicionar aos amigos. | O menu mostra as quatro opções. | Implementado |
| FR-10 | M | Um pedido de amizade abre uma caixa para aceitar ou recusar. | Recusar não muda nenhuma lista. | Implementado |
| FR-11 | M | A aba, o tamanho e a posição são lembrados neste computador. | Reabrir o jogo mantém os três. | Implementado |
| FR-12 | M | Os membros conversam no canal de grupo do chat, com cor própria e balão sobre quem fala. | Uma fala de grupo chega só aos membros. | Implementado |
| FR-13 | M | Os comandos `/organize nome`, `/invite nome` e `/leave` criam, convidam e saem, como os botões. `/organize` cria com coleta "cada um" e divisão "individual". | `/leave` tira o jogador do grupo. | Implementado |
| FR-14 | M | Nas listas de grupo e de amigos, duplo clique em um nome abre a conversa 1:1 (SPEC-0022), e o botão direito abre o menu da linha, que também a oferece. | Duplo clique em um amigo online abre a janela com o nome dele. | Implementado |
| FR-15 | M | Um cadeado na janela trava as linhas: sem menu, sem conversa 1:1 e sem as ações do menu. A escolha é lembrada. | Com o cadeado fechado, duplo clique repetido num membro não abre conversa. | Implementado |
| FR-16 | M | Com uma skill de alvo armada, clicar na linha de um membro online a usa nele, com o cadeado aberto ou fechado. A skill desarma após cada uso, como no mapa. | Um Acólito cura um membro clicando na linha várias vezes, armando a skill a cada uso. | Implementado |
| FR-17 | M | A janela traz a marca "Abrir janela ao receber sussurro" (a opção do FR-11 da SPEC-0022). | Com a marca, o sussurro de alguém novo abre a conversa 1:1. | Implementado |

## 5. Critérios de sucesso

- Com dois clientes num Hercules local, em build de release: criar grupo, convidar, ver HP e mapa, passar a liderança, sair; virar amigos e remover.
- O responsável confirma o visual comparando com o cliente original.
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
