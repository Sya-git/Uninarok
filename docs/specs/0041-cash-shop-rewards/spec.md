# SPEC-0041: Loja de cash e recompensas

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0025](../0025-basic-info-window/spec.md) (menu de botões), [SPEC-0026](../0026-inventory-window/spec.md) (inventário, tooltip, descrição), [SPEC-0029](../0029-npc-shop/spec.md) (lista de compra), [SPEC-0040](../0040-mail-bank/spec.md) (prêmio de presença pelo correio), [SPEC-0027](../0027-equipment-status-window/spec.md) (janela de equipamento), [SPEC-0021](../0021-world-interaction/spec.md) (nomes no mundo), [SPEC-0022](../0022-chat/spec.md) (avisos), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

São as janelas de recompensa abertas pelo menu. A loja de cash vende itens por moeda própria. O check de presença dá um item por dia de jogo. As conquistas registram feitos e dão itens, bônus e títulos para o nome do personagem.

## 2. Objetivos

1. O jogador compra itens com cash.
2. O jogador recebe o prêmio diário de presença.
3. O jogador acompanha conquistas, retira prêmios e usa títulos.

## 3. Fora de escopo

- Reputação: o Hercules não a implementa (o rAthena sim). O botão do menu segue sem ação (SPEC-0025 FR-8).
- Obter ou recarregar cash e links externos.
- Venda relâmpago, presentear item e prévia do item no personagem.
- NPCs que vendem por cash ou por pontos.
- Fixar conquistas na tela.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

### Loja de cash

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | O botão de loja de cash do menu abre e fecha a janela, com as imagens do cliente original. Em mapa que a proíbe, aparece o aviso do servidor. | Em um mapa proibido, a janela não abre. | Pendente |
| FR-2 | M | Há abas `Novo`, `Popular`, `Limitado`, `Aluguel`, `Permanente`, `Pergaminhos`, `Consumíveis` e `Outros`, com 9 itens por página: ícone, nome e preço. Tooltip e botão direito como no inventário. | Os itens e preços são os do servidor. | Pendente |
| FR-3 | S | Uma busca acha itens por nome em todas as abas. | Buscar `Poção` lista itens de mais de uma aba. | Pendente |
| FR-4 | M | O jogador põe itens no carrinho por botão ou arrasto, muda a quantidade e remove. A janela mostra o total, o saldo de cash e o de pontos livres. | Dois itens de 100 mostram total 200. | Pendente |
| FR-5 | S | O jogador informa quantos pontos livres usar no pagamento. | Usar 50 pontos num total de 200 desconta 150 de cash. | Pendente |
| FR-6 | M | Comprar pede confirmação. O sucesso atualiza saldo e inventário. A falha (saldo, peso, espaço ou limite) mostra o motivo. | Comprar sem saldo mostra o aviso e nada muda. | Pendente |
| FR-7 | M | Fechar a janela (X, `Esc`, troca de mapa ou morte) esvazia o carrinho. | Reabrir mostra o carrinho vazio. | Pendente |

### Presença

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-8 | M | A janela abre pelo botão do menu e sozinha ao entrar no jogo, quando o prêmio do dia não foi retirado. | Após retirar, reentrar no mesmo dia não a abre. | Pendente |
| FR-9 | M | Ela mostra os dias com item e quantidade, os já retirados, o de hoje destacado e o período do evento. A lista e o período são os do servidor local; o cliente recebe os mesmos na geração dos seus dados. | Os itens e o período mostrados são os do servidor. | Pendente |
| FR-10 | M | Clicar no dia de hoje retira o prêmio, que chega pelo correio (SPEC-0040). Só há um por dia. | O item chega numa carta, e o dia fica marcado. | Pendente |
| FR-11 | M | Fora do período do evento, a janela não abre e aparece o aviso do servidor. | Com o evento vencido, o botão mostra o aviso. | Pendente |

### Conquistas e títulos

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-12 | M | `Alt+K` e o botão do menu abrem a janela, com um resumo e as categorias do cliente original. O topo mostra pontos, nível de conquista e o progresso até o próximo. | Os valores mudam ao concluir uma conquista. | Pendente |
| FR-13 | M | Cada categoria lista as conquistas, distinguindo concluídas. O detalhe mostra descrição, objetivos com progresso e prêmios. | Matar um alvo avança o objetivo. | Pendente |
| FR-14 | M | Conquista concluída com prêmio tem o botão de receber. Cada prêmio é retirado uma só vez. | O item vai para o inventário e o botão some. | Pendente |
| FR-15 | M | Concluir uma conquista mostra um aviso na hora, mesmo com a janela fechada. | Aparece `Conquista desbloqueada < nome >.` | Pendente |
| FR-16 | M | A janela de equipamento ganha a aba `Título`, com os títulos já ganhos e a opção de remover. A escolha é guardada no servidor e muda o nome na hora (SPEC-0021 FR-7). | Só títulos ganhos aparecem; um segundo cliente vê o escolhido. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: comprar na loja de cash, retirar a presença pelo correio, concluir uma conquista, receber o prêmio e usar o título.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janelas abertas e paradas não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Suporte do Hercules nesta versão:

| Função | Suporte | Observação |
|---|---|---|
| Loja de cash | Sim | 8 abas; itens, preços e saldos vêm do servidor. Sem venda relâmpago. |
| Presença | Sim, ligada | Lista de 20 dias, repetida. A configuração atual encerra o evento em 2018-03-31; o responsável estende a data. |
| Conquistas | Sim, ligada | 357 no banco do servidor. Itens de prêmio vão direto ao inventário, não pelo correio. |
| Título | Sim | 16 conquistas dão título. O servidor aceita até um título não ganho; o cliente não o oferece. |
| Reputação | Não | Só existem as imagens e textos no cliente. |

- Nomes e textos de conquistas e títulos vêm dos dados do cliente.
- **Decisão:** a lista e o período da presença não chegam pela rede. O servidor local é a referência; mudou nele, os dados do cliente são gerados de novo.
- No rAthena a presença também é entregue pelo correio; lista e período ficam em um banco próprio, sem evento por padrão.
- As abas, a paginação e o carrinho vêm do roBrowserLegacy e das imagens do cliente. O responsável confirma no jogo.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
