# SPEC-0029: Loja de NPC (comprar e vender)

| | |
|---|---|
| **Status** | Implemented (FR-9 emendado e aprovado pelo dono em 2026-12-18; código pendente) |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0022](../0022-chat/spec.md) (mensagens), [SPEC-0028](../0028-npc-dialog/spec.md) (clique no NPC), [SPEC-0026](../0026-inventory-window/spec.md) (inventário, caixa de quantidade, tooltip, descrição), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, arrasto, input), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

A loja é onde o jogador troca zeny por itens com um NPC. Ele escolhe comprar ou vender, monta uma lista do que quer negociar, vê o total e confirma. Comerciantes com as skills de desconto e sobrepreço veem o preço ajustado.

## 2. Objetivos

1. O jogador compra vários itens de uma vez.
2. O jogador vende vários itens de uma vez.

## 3. Fora de escopo

- Lojas de cash, de troca de itens (barter), com estoque limitado (market) e de outras moedas.
- Vendinha e loja de compra de jogadores.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Ao falar com um comerciante aparece a escolha `Comprar`, `Vender`, `Cancelar`. Quando o servidor abre a loja direto, a lista dela aparece sem a escolha. | Clicar no vendedor de ferramentas mostra os três botões. | Implementado |
| FR-2 | M | Comprar mostra duas janelas: os itens da loja, com ícone, nome e preço, e a lista de compra, com quantidade e total. Elas usam as imagens do cliente original. | A loja de ferramentas lista a Poção Vermelha com o preço dela. As janelas se chamam `Comprar Itens`, `Comprando Itens`, `Itens para venda` e `Vendendo Itens`, com título azul, fundo e rodapé listrados e barra de rolagem do cliente original (a barra, setas e polegar só aparecem quando há o que rolar); todo item tem o fundo de slot do inventário atrás do ícone; nos carrinhos, sem itens ou com menos que a altura, aparecem slots vazios (só o fundo) até preencher a janela; o preço aparece como `1,000 Z` e, na venda, a quantidade vem pequena no canto do ícone. | Implementado |
| FR-3 | M | Vender mostra duas janelas: os itens vendáveis do jogador, com quantidade e preço, e a lista de venda com total. Só aparecem itens do inventário que o servidor aceita comprar: itens equipados e favoritos ficam de fora. Não há limite de tipos de item por venda. | Um item equipado e um favorito não aparecem para venda. | Implementado |
| FR-4 | M | Arrastar ou dar duplo clique move um item entre as duas listas. Na compra, uma caixa sempre pergunta a quantidade, de 1 a 30000 (limite do servidor); não aceita mais que isso. A caixa é pequena, mostra o nome do item e só o botão OK (`Enter` confirma, `Esc` cancela). Equipamento vai de 1 em 1, sem caixa. Na venda, a caixa aparece conforme o FR-5. | Levar 10 poções para a lista de compra mostra `10` e o total somado; digitar 30001 vira 30000. | Implementado |
| FR-5 | M | A janela de venda tem a opção `Não pergunte a quantidade`. Ligada, mover um item leva a pilha inteira sem caixa. Desligada, pergunta a quantidade (itens empilháveis com mais de 1). `Alt`+botão direito move a pilha inteira de um item, com a opção ligada ou não. A opção é lembrada neste computador. | Com a opção ligada, arrastar 50 itens os move de uma vez; desligada, abre a caixa. Reabrir o jogo mantém a escolha. | Implementado |
| FR-6 | M | Quando o preço tem desconto ou sobrepreço, mostra `preço → preço final`, e o total usa o final. | Um Mercador com Desconto vê os dois valores. | Implementado |
| FR-7 | M | Os valores têm separador de milhar (`1,000 Z`). O carrinho mostra `Total : N Zeny` e, discreto, o zeny do jogador (o cliente original não o mostra). A compra não aceita passar do zeny disponível nem de 30000 por linha. | Com 100z, não é possível pôr na lista mais do que 100z. | Implementado |
| FR-8 | M | Confirmar envia a lista toda de uma vez e encerra a loja. Sucesso atualiza inventário e zeny e mostra no chat a mensagem do cliente original (`The deal has successfully completed.`, msg 54). Falha mostra o motivo no chat e nada muda: zeny insuficiente, excesso de peso, itens demais (sem espaço no inventário), quantidade acima do limite; na venda, falha genérica. | Comprar acima do peso mostra a mensagem de peso no chat; comprar com sucesso mostra a mensagem de sucesso. | Implementado |
| FR-9 | M | `Cancelar`, o X e o `Esc` encerram a loja, sem negociar, e o personagem volta a agir (andar, atacar, falar com NPC) nos dois servidores. Nos passos de compra e de venda o cliente avisa o servidor do cancelamento, com uma lista vazia; o resultado dessa resposta não mostra falha ao jogador. Na escolha entre comprar e vender o cliente não envia nada. A troca de mapa e a morte fecham a loja sem envio, pois o servidor já limpa. | No rAthena local: abrir a loja, escolher comprar ou vender, cancelar (botão, X e `Esc`) e andar logo depois, sem aviso de ocupado e sem mensagem de falha no chat. No Hercules: o mesmo, sem mensagem de falha no chat. Após cancelar, o jogador fala de novo com o NPC. | Pendente |
| FR-10 | M | Com a loja aberta o personagem não anda nem ataca. | Clicar no chão não move o personagem. | Implementado |
| FR-11 | M | Tooltip e botão direito nos itens funcionam como no inventário (SPEC-0026 FR-8 e FR-9). | Botão direito numa faca da loja abre a descrição. | Implementado |
| FR-12 | S | A altura de cada uma das quatro janelas (listas e carrinhos) é ajustável pela alça cinza no canto inferior direito, de 2 a 9 linhas, é individual (mudar uma não muda as outras) e é lembrada por janela, como a posição. | Aumentar `Comprar Itens` não muda `Comprando Itens` nem `Itens para venda`; reabrir a loja mantém o tamanho de cada uma. | Implementado |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador compra poções e uma arma, vende parte de uma pilha e o zeny e o inventário batem com o servidor.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janelas abertas e paradas não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Preços, desconto, sobrepreço e o que pode ser vendido vêm do servidor.
- O zeny aparece também na loja, mesmo com a janela de informações básicas (SPEC-0025).
- FR-9 (servidores): o rAthena prende o personagem (sem andar, atacar ou clicar em NPC, com aviso de ocupado) desde que a lista de compra ou de venda abre, até receber uma lista, mesmo vazia. O Hercules não prende; uma lista vazia só recebe resposta de falha.
- O comportamento das listas (FR-4, FR-5, FR-10, FR-12) vem do roBrowserLegacy; o responsável o confirma no jogo.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
