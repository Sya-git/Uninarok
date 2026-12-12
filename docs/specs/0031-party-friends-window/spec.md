# SPEC-0031: Grupo e amigos

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0022](../0022-chat/spec.md) (chat e comandos), [SPEC-0021](../0021-world-interaction/spec.md) (nomes e alvo sob o mouse), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0010](../0010-world-session/spec.md) (unidades no mundo), [SPEC-0011](../0011-combat/spec.md) (barras de HP), [SPEC-0009](../0009-unit-display/spec.md) (câmera), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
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
| FR-1 | M | `Alt+Z` abre a janela na aba de grupo e `Alt+H` na de amigos. Botões no rodapé trocam de aba. Ela segue a SPEC-0018 e usa as imagens do cliente original. | O título mostra `Party(nome)` ou `Friend(n/40)`. | Pendente |
| FR-2 | M | O jogador cria um grupo informando nome, coleta de itens (cada um ou grupo) e divisão (individual ou compartilhada). | Um nome já usado mostra uma mensagem no chat. | Pendente |
| FR-3 | M | O líder convida pelo nome ou pelo menu do jogador (FR-9). O convidado aceita ou recusa em uma caixa. | Aceitar faz os dois verem o grupo. | Pendente |
| FR-4 | M | Cada membro aparece com nome, mapa e marca de líder; os outros mostram barra e números de HP. Quem está offline fica cinza. | Um membro ferido tem a barra reduzida. | Pendente |
| FR-5 | M | Membros à vista têm a barra de HP sobre o personagem. | A barra acompanha o membro andando. | Pendente |
| FR-6 | M | O jogador sai do grupo. O líder expulsa e passa a liderança (botão direito na linha), com confirmação. | Após expulsar, o nome some das duas telas. | Pendente |
| FR-7 | M | O líder muda a divisão de EXP (cada um ou igual) e de itens. Os demais só veem. Recusa do servidor mostra o motivo no chat. | Divisão igual com mais de 15 níveis de diferença é recusada. | Pendente |
| FR-8 | M | A aba de amigos lista os nomes, destacando quem está online. O jogador remove um amigo, com confirmação. | Um amigo que sai do jogo perde o destaque. | Pendente |
| FR-9 | M | Clique com o botão direito em outro jogador, sem arrastar, abre um menu: convidar para o grupo, adicionar aos amigos, conversar em 1:1 e bloquear (SPEC-0022). Arrastar continua girando a câmera. | Arrastar não abre o menu. | Pendente |
| FR-10 | M | Um pedido de amizade abre uma caixa para aceitar ou recusar. | Recusar não muda nenhuma lista. | Pendente |
| FR-11 | M | A aba, o tamanho e a posição são lembrados neste computador. | Reabrir o jogo mantém os três. | Pendente |
| FR-12 | M | Os membros conversam no canal de grupo do chat, com cor própria e balão sobre quem fala. | Uma fala de grupo chega só aos membros. | Pendente |
| FR-13 | M | Os comandos `/organize nome`, `/invite nome` e `/leave` criam, convidam e saem, como os botões. | `/leave` tira o jogador do grupo. | Pendente |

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
