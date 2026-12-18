# SPEC-0028: Conversa com NPCs

| | |
|---|---|
| **Status** | Implementing (FR-13 adicionado e aprovado pelo dono em 2026-12-18, em execução; os demais FRs seguem Implemented) |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0021](../0021-world-interaction/spec.md) (clique e cursores), [SPEC-0023](../0023-game-entry/spec.md) (caixas de diálogo e teclado), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0010](../0010-world-session/spec.md) (sessão, cursor, clique no mundo), [SPEC-0002](../0002-ro-import-foundation/spec.md) (imagens), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

NPCs falam com o jogador e perguntam o que ele quer: a Kafra, missões, guias, trocas de classe. O jogador clica no NPC, lê o texto em uma caixa, avança, escolhe opções em uma lista e digita valores quando pedido. Alguns NPCs mostram também uma ilustração.

## 2. Objetivos

1. O jogador conversa com qualquer NPC que use texto, opções e entrada de valores.
2. O personagem nunca fica preso por um diálogo que o cliente não mostra.

## 3. Fora de escopo

- Lojas (SPEC-0029).
- Marcas no minimapa, desenho da barra de progresso, música e sons pedidos pelo NPC.
- Links de item e de navegação no texto (só o nome aparece).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Sobre um NPC o cursor é o de conversa. Clicar nele inicia a conversa, sem andar até ele. | Clicar na Kafra à vista abre a caixa com o texto dela. | Implementado |
| FR-2 | M | A conversa que o servidor inicia sozinho (ao pisar numa área ou usar um item) abre do mesmo jeito. | Entrar na área de um NPC que fala ao toque abre a caixa. | Implementado |
| FR-3 | M | A caixa de texto mostra as falas com as cores e os acentos enviados. As falas se acumulam, com rolagem, até o jogador avançar. Texto curto começa no topo da caixa; o longo rola até o fim. A caixa é declarada em `UI/Npc/NpcTextBox.uxml`. | Um trecho colorido aparece na cor certa. | Emendado (T7.4) |
| FR-4 | M | O botão de avançar pede a continuação e limpa o texto. O botão de fechar encerra a conversa. `Enter` e `Espaço` acionam o que estiver visível, mesmo com o chat sempre focado; `Esc` fecha quando há botão de fechar. | Uma fala de 3 páginas é lida só com `Enter`. | Implementado |
| FR-5 | M | As opções aparecem em uma lista, com OK e Cancelar. Escolhe-se por duplo clique, OK ou `Enter`; as setas mudam a seleção; Cancelar e `Esc` desistem. O menu é declarado em `UI/Npc/NpcMenu.uxml`, e cada opção em `NpcMenuRow.uxml`. Ao aparecer o menu, o último texto da caixa de fala continua visível; ele só é limpo quando a conversa avança. | Escolher a segunda opção leva à resposta dela. Uma fala seguida de um menu mostra a fala acima das opções. | Pendente (emenda 2026-12-15) |
| FR-6 | M | O NPC pode pedir um número ou um texto, digitado em uma caixa e confirmado por OK ou `Enter`. O número só aceita dígitos. Digitar não aciona atalhos. A caixa é declarada em `UI/Npc/NpcInput.uxml`. | Informar `100` num NPC que pede um número envia 100. | Implementado |
| FR-7 | S | A ilustração enviada pelo NPC aparece na posição pedida (cantos inferiores, centro inferior ou centro) e some ao fim da conversa. O elemento é declarado em `UI/Npc/NpcIllustration.uxml`. | A Kafra aparece no canto inferior direito. | Implementado |
| FR-8 | M | Durante a conversa o personagem não anda, não ataca, não pega item e não usa skill. Clicar em outro NPC não faz nada. | Clicar no chão com a caixa aberta não move o personagem. | Implementado |
| FR-9 | M | A conversa fecha quando o servidor manda, na troca de mapa e ao morrer. | Uma Kafra que teleporta não deixa caixa aberta no mapa novo. | Implementado |
| FR-10 | M | As caixas são arrastáveis e têm a posição lembrada, sem barra de título nem X, como no original. | Mover a caixa e falar de novo a mostra no mesmo lugar. | Implementado |
| FR-11 | M | Enquanto o cliente não tiver a loja (SPEC-0029), o pedido de abrir uma é encerrado e o personagem volta a agir. O mesmo vale para o pedido de abrir o armazém, enquanto não houver a janela (SPEC-0030). | Falar com um vendedor, ou escolher o armazém na Kafra, não deixa o personagem preso. | Implementado |
| FR-12 | M | Quando o script pede uma barra de progresso, o cliente espera o tempo pedido e responde, sem desenhar a barra. | Um script com barra de progresso continua depois do tempo, sem prender o personagem. | Implementado |
| FR-13 | M | NPC camuflado pelo servidor (bit de camuflagem nas opções da unidade) não é desenhado, nem sua sombra e seu nome, e não é alvo de clique nem pega o cursor de conversa. A camuflagem vale na entrada da unidade e também quando a opção muda depois: sem o bit o NPC aparece, com o bit some. Vale para qualquer NPC do mapa. O tratamento é por opção da unidade, não por tipo de NPC. | No rAthena local, o Wounded Swordsman de `iz_int` aparece uma vez só (sprite deitado `4_TOWER_01`); depois do clique o segundo NPC aparece e o primeiro some. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador fala com uma Kafra, navega pelos menus, é teleportado, e conclui um diálogo com entrada de número.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- A caixa aberta e parada não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- O texto, as opções e as regras (distância, taxa, o que cada opção faz) são do script do servidor.
- As imagens e ilustrações vêm dos dados do cliente.
- FR-13 (servidores): o rAthena põe dois NPCs na mesma célula do tutorial (`iz_int`, 56,32), um visível e outro camuflado por `cloakonnpc`, e os alterna com `cloakoffnpc`. O Hercules tem um NPC só ali, sem camuflagem. O rAthena envia a camuflagem na entrada da unidade e na mudança de opção (estado da unidade, 0x0229). Jogadores camuflados e montaria usam o mesmo campo, mas não fazem parte deste requisito (ver SPEC-0032).
- FR-10 é uma exceção à SPEC-0018 FR-1 (barra de título e X).

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
