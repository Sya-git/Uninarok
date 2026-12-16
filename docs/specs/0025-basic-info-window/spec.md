# SPEC-0025: Janela de informações básicas e menu

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0011](../0011-combat/spec.md) (HP, SP, níveis e EXP), [SPEC-0019](../0019-skill-ui/spec.md) (janela de skills), [SPEC-0022](../0022-chat/spec.md) (chat), [SPEC-0026](../0026-inventory-window/spec.md) (janela de inventário), [SPEC-0027](../0027-equipment-status-window/spec.md) (janelas de equipamento e atributos) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

No canto superior esquerdo fica a janela com o essencial do personagem: nome, classe, níveis, EXP, HP, SP, peso e zeny. Ela tem uma forma compacta e uma completa. Junto dela fica o menu de botões que abre as outras janelas.

## 2. Objetivos

1. O jogador acompanha o estado do personagem o tempo todo.
2. O jogador abre qualquer janela pelo mouse.

## 3. Fora de escopo

- AP (4ª classe).
- As janelas que os botões do menu abrem.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | A janela aparece ao entrar no jogo, no canto superior esquerdo. É arrastável e lembra a posição. Não tem X e o `Esc` não a fecha. | `Esc` com ela na tela não a fecha. | Implementado |
| FR-2 | M | `Alt+V`, o botão do título e o duplo clique no título alternam entre compacta e completa. A escolha é lembrada; na primeira vez, abre completa. | Reabrir o jogo mantém a forma. | Implementado |
| FR-3 | M | A forma compacta mostra o nome no título, `Nv. base / classe / Nv. de classe / Exp. %` e `HP. atual / máximo \| SP. atual / máximo`. O `Exp. %` é o do nível base; sem próximo nível (nível máximo) é 0%. | Como na referência: `Nv. 25 / Noviça / Nv. 22 / Exp. 5 %`. | Implementado |
| FR-4 | M | A forma completa tem o título `Informações básicas` e mostra nome, classe, barras de HP e SP com valores e %, níveis com barras de EXP, peso e zeny (com separador de milhar). Sem próximo nível, a barra de EXP fica em 0%. | Os valores são iguais aos do servidor. | Implementado |
| FR-5 | M | Os valores mudam na hora em que o servidor informa. | Tomar dano reduz a barra de HP. | Implementado |
| FR-6 | M | A barra de HP ou SP fica vermelha abaixo de 25%. O peso fica laranja a partir do limite de "pesado" informado pelo servidor e vermelho a partir de 90%. | Com 20% de HP a barra fica vermelha. | Implementado |
| FR-7 | M | Uma seta abaixo da janela mostra e esconde o menu, com os 21 botões do cliente original em 5 colunas, nesta ordem: status, equipamento, inventário, skills, grupo; guild, quests, mapa, navegação, opções; banco, replay, correio, conquistas, dicas; loja de cash, atalhos, presença, agência de aventureiros, reputação; probabilidades. A escolha é lembrada; na primeira vez, o menu aparece aberto. | O menu aberto é igual ao da referência; recolhido, continua assim ao reentrar. | Implementado |
| FR-8 | M | Cada botão abre e fecha a sua janela. Enquanto a janela não existir no cliente, o botão aparece normal e o clique não faz nada. O tooltip mostra o nome e, se houver, o atalho. | O botão de skills faz o mesmo que `Alt+S`. | Implementado |
| FR-9 | S | Há um aviso no botão: inventário com item novo, status e skills com pontos para gastar. Item novo é o que chega com o inventário fechado, inclusive quando uma pilha aumenta; o aviso some ao abrir o inventário. | Ao subir de nível, o botão de status fica marcado até os pontos acabarem. | Implementado |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador luta, sobe de nível e a janela acompanha; a janela de skills abre pelo menu.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- A janela parada não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Os ícones vêm dos dados do cliente.
- A janela pertence à interface do jogo: o ciclo do `Esc` da SPEC-0018 FR-3 não a fecha.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
