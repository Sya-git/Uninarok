# SPEC-0034: Quests

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0022](../0022-chat/spec.md) (mensagens, emotes), [SPEC-0028](../0028-npc-dialog/spec.md) (conversa com NPCs), [SPEC-0033](../0033-minimap-navigation/spec.md) (minimapa), [SPEC-0025](../0025-basic-info-window/spec.md) (menu de botões), [SPEC-0026](../0026-inventory-window/spec.md) (tooltip, descrição), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Quests são as missões que os NPCs dão. A janela de missões mostra o que o jogador está fazendo, quantos monstros faltam e quanto tempo resta. Um balão sobre o NPC e uma marca no minimapa mostram quem tem algo para ele.

## 2. Objetivos

1. O jogador acompanha suas missões e o progresso delas sem perguntar ao NPC.
2. O jogador acha os NPCs que têm missão para ele.

## 3. Fora de escopo

- Dar, concluir e premiar missões (é do servidor, pela conversa da SPEC-0028).
- Aba `Info` (missões recomendadas pelo cliente).
- O caminho da navegação e as marcas de NPC que não são de quest (SPEC-0033).
- Abandonar uma missão pela janela.
- Conquistas e reputação (SPEC-0041).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | `Alt+U` e o botão de quests do menu (SPEC-0025) abrem e fecham a janela. Ela segue a SPEC-0018 e usa as imagens do cliente original. | O atalho e o botão fazem o mesmo; o tooltip do botão mostra `Alt+U`. | Pendente |
| FR-2 | M | A janela tem as abas `Ativa` e `Inativa`. Cada missão aparece com ícone, título e resumo. | Uma missão recém-recebida aparece em `Ativa`. | Pendente |
| FR-3 | M | Um botão na linha move a missão entre `Ativa` e `Inativa`. O estado é guardado no servidor. | Após reentrar no jogo, a missão continua em `Inativa`. | Pendente |
| FR-4 | M | Clicar numa missão abre os detalhes: descrição, objetivos, tempo e prêmios (EXP base, EXP de classe e itens). | Os textos são os do cliente original para a mesma missão. | Pendente |
| FR-5 | M | Cada objetivo de caça mostra o alvo e `atual/total`. O alvo pode ser um monstro, um tipo de monstro ou qualquer monstro de um mapa. | Matar um alvo muda `0/10` para `1/10` com a janela aberta. | Pendente |
| FR-6 | M | Missão com prazo mostra o tempo restante, em contagem regressiva. Vencido, mostra zero até o servidor mudar a missão. | Uma missão de 1 hora mostra o tempo diminuindo. | Pendente |
| FR-7 | M | Missão recebida, atualizada ou removida pelo servidor muda a janela na hora, sem reabrir. | Entregar a missão ao NPC a tira da lista. | Pendente |
| FR-8 | M | Cada abate contado escreve no chat a missão, o monstro e `atual/total`. | Aparece `Da missão [X], você derrotou [Poring]. (1/10)`. | Pendente |
| FR-9 | S | Receber e perder uma missão escreve um aviso no chat. | Aceitar uma missão mostra `Você recebeu uma nova missão.` | Pendente |
| FR-10 | S | Um rastreador no lado direito da tela lista até 5 missões ativas marcadas, com título e contagens. Há uma caixa por missão e uma geral, lembradas neste computador. | Desmarcar a caixa geral esconde o rastreador; reabrir o jogo mantém. | Pendente |
| FR-11 | M | NPC com missão disponível ou em andamento mostra o balão que o servidor indica sobre a cabeça. O balão some quando o servidor o remove. | Ao aceitar a missão, o balão do NPC muda ou some. | Pendente |
| FR-12 | M | Cada NPC com balão tem uma marca no minimapa, na posição e na cor que o servidor indica (amarelo, laranja, verde ou roxo), mesmo fora de vista. A marca some com o balão. | Um NPC com missão do outro lado do mapa aparece no minimapa. | Pendente |
| FR-13 | S | O botão de quests fica marcado quando chega uma missão nova, até a janela ser aberta. | Após abrir a janela, a marca some. | Pendente |
| FR-14 | M | Missão que os dados do cliente não conhecem aparece pelo número, com objetivos e tempo. | Uma missão criada só no servidor é listada, sem erro. | Pendente |
| FR-15 | S | Um link de navegação no texto dos detalhes inicia a rota até o lugar (SPEC-0033 FR-14). | Clicar no nome do NPC na descrição mostra o caminho. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador aceita uma missão de caça, acompanha a contagem, entrega e vê o balão e a marca mudarem.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janela, rastreador e balões parados não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Objetivos, contagem (inclusive em grupo), prazo e quais balões aparecem vêm do servidor. O Hercules permite até 3 objetivos por missão.
- Título, resumo, descrição e prêmios vêm dos dados do cliente. Se divergirem do servidor, vale o que o servidor entrega.
- O número de missões no rastreador (FR-10) é incerto: o roBrowserLegacy mostra 4, outras fontes 5. O responsável confirma no cliente original.
- O roBrowserLegacy também mostra um balão de progresso sobre o personagem; não foi confirmado no original e ficou de fora.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
