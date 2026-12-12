# SPEC-0036: Comércio entre jogadores

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0035](../0035-cart-falcon-mount/spec.md) (carrinho), [SPEC-0031](../0031-party-friends-window/spec.md) (menu do jogador), [SPEC-0026](../0026-inventory-window/spec.md) (inventário, caixa de quantidade, tooltip, descrição), [SPEC-0022](../0022-chat/spec.md) (avisos no chat), [SPEC-0021](../0021-world-interaction/spec.md) (cursor, clique no mundo), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0015](../0015-skills/spec.md) (uso de skills), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Os jogadores negociam entre si de três formas. Na troca, dois jogadores lado a lado põem itens e zeny numa janela e confirmam. Na vendinha, o Mercador põe itens do carrinho à venda e fica parado com uma placa sobre a cabeça. Na loja de compra, o jogador anuncia o que quer comprar e quanto paga, e os outros vendem para ele.

## 2. Objetivos

1. Dois jogadores trocam itens e zeny com segurança.
2. O Mercador vende itens sem precisar responder a cada comprador.
3. O jogador compra materiais deixando uma loja de compra aberta.

## 3. Fora de escopo

- Lojas de NPC (SPEC-0029), correio e loja de cash.
- Busca de lojas pelo Catálogo Universal.
- Vendinha com o jogador desconectado (`@autotrade`).
- O carrinho em si e a janela dele (SPEC-0035).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

### Troca

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | O menu do jogador (SPEC-0031 FR-9) ganha `Negociar`, que pede a troca. | O outro jogador recebe o pedido. | Pendente |
| FR-2 | M | Quem recebe o pedido vê uma caixa com o nome e o nível de quem pediu, e aceita ou recusa. Recusa ou motivo do servidor (longe, ocupado, mapa sem troca) aparece como aviso no chat. | Pedir troca a quem está longe mostra o aviso de distância. | Pendente |
| FR-3 | M | Aceita a troca, os dois veem a janela com o nome do outro, o lado dos próprios itens e o lado dos itens dele, cada um com zeny. Ela usa as imagens do cliente original. | As duas janelas abrem ao mesmo tempo. | Pendente |
| FR-4 | M | O jogador põe até 10 itens arrastando do inventário, com caixa de quantidade em pilha, e digita o zeny, limitado ao que tem. Item posto sai do inventário e não volta a não ser cancelando. | Pôr 5 de 20 poções mostra `5` nas duas telas. | Pendente |
| FR-5 | M | Item que o servidor recusa (não negociável, peso do outro) não entra, com aviso do motivo. | Um item preso à conta continua no inventário. | Pendente |
| FR-6 | M | `OK` trava o próprio lado, e os dois veem que ele travou. Com os dois lados travados, `Trocar` fica disponível. | Antes de o outro dar `OK`, `Trocar` está desabilitado. | Pendente |
| FR-7 | M | A troca só acontece depois que os dois clicam em `Trocar`. Um aviso diz se deu certo ou falhou. | Com um só `Trocar`, nada muda. | Pendente |
| FR-8 | M | Cancelar, `Esc` ou o cancelamento pelo outro lado fecha a janela e devolve tudo. | Cancelar após pôr itens deixa o inventário e o zeny como antes. | Pendente |

### Vendinha

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-9 | M | Usar a skill Vender abre a montagem da loja: os itens do carrinho, a lista à venda (até 2 + nível da skill, máximo 12) com preço e quantidade de cada um, e o nome da loja. | No nível 1 só entram 3 itens. | Pendente |
| FR-10 | M | Cada item pede quantidade e preço, até o limite do servidor. Sem nome ou sem itens a loja não abre. Cancelar volta ao jogo sem loja. | Depois de cancelar, o personagem anda e pode usar a skill de novo. | Pendente |
| FR-11 | M | Loja aberta: os outros veem uma placa com o nome dela sobre o vendedor. O vendedor vê a própria lista e o botão de fechar, e não anda nem usa itens. | Clicar no chão não move o vendedor. | Pendente |
| FR-12 | M | O vendedor vê um relatório de vendas com item, quantidade, zeny recebido e hora, e o aviso do servidor com o nome do comprador. O estoque da loja e o do carrinho baixam na hora. | Vender 1 de 5 poções deixa 4 na lista e no carrinho. | Pendente |
| FR-13 | M | Fechar a loja, pelo botão ou pelo servidor, tira a placa. Itens não vendidos ficam no carrinho. A loja que vendeu tudo fecha. | Após fechar, a placa some para os outros. | Pendente |
| FR-14 | M | Clicar na placa mostra a loja: itens com preço, quantidade, tooltip e descrição (SPEC-0026 FR-8 e FR-9), a lista de compra, o total e o zeny do comprador. Os valores têm separador de milhar. | A descrição de uma arma refinada à venda abre com o botão direito. | Pendente |
| FR-15 | M | O comprador leva vários itens e confirma de uma vez. Falha (zeny, peso, estoque, loja alterada) mostra o motivo e nada muda. | Comprar acima do peso mostra o aviso de peso. | Pendente |

### Loja de compra

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-16 | M | Pela skill de abrir loja de compra ou pelo item de licença, o jogador monta a loja: nome, limite de zeny e os itens desejados com quantidade e preço. O servidor define quantos itens cabem (até 5). Cancelar volta ao jogo sem loja. | Com a licença de 2 espaços, um terceiro item não entra. | Pendente |
| FR-17 | M | Só entram itens que o jogador já carrega e que o servidor aceita. Recusa (zeny, peso, item) mostra o motivo. | Um limite maior que o zeny do jogador é recusado. | Pendente |
| FR-18 | M | Loja aberta: placa própria, diferente da vendinha; o comprador não anda, vê o que falta comprar e o limite restante, e pode fechá-la. | Cada venda recebida baixa o limite. | Pendente |
| FR-19 | M | Clicar na placa mostra o que o comprador quer. O vendedor escolhe itens e quantidades do inventário, vê o total e vende. | Vender 3 itens soma o zeny e os tira do inventário. | Pendente |
| FR-20 | M | A loja fecha quando compra tudo ou o limite de zeny acaba, com aviso ao comprador. | Após a última unidade, a placa some. | Pendente |

## 5. Critérios de sucesso

- Com dois clientes num Hercules local, em build de release: fazer uma troca com item e zeny, abrir uma vendinha e comprar dela, abrir uma loja de compra e vender para ela. Inventário, carrinho e zeny batem com o servidor.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janelas e placas paradas não geram lixo de memória por frame, mesmo com muitas lojas à vista.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Distância, mapas e células proibidos, itens negociáveis e taxa são regras do servidor. O Hercules local exige distância 2 para a troca, vendinha a 3 células de um NPC, preço até 1.000.000.000z. A taxa do vendedor é configurável e o padrão difere no rAthena.
- A loja de compra aceita preço até 99.990.000z e até 9.999 unidades por item, e não aceita item com carta.
- Pedir troca exige Habilidades Básicas nível 1 (regra do servidor).
- A janela de troca e o menu seguem o roBrowserLegacy e as imagens do cliente. O fechamento ao vender tudo (FR-13) e o tamanho máximo do nome da loja não foram confirmados; o responsável confirma no jogo.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
