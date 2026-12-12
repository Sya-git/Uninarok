# SPEC-0035: Carrinho, falcão e montaria

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0032](../0032-status-effects/spec.md) (ícones de status, unidade escondida), [SPEC-0030](../0030-storage-window/spec.md) (armazém), [SPEC-0028](../0028-npc-dialog/spec.md) (aluguel na Kafra), [SPEC-0027](../0027-equipment-status-window/spec.md) (janela de equipamento), [SPEC-0026](../0026-inventory-window/spec.md) (inventário, caixa de quantidade, tooltip, descrição), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0015](../0015-skills/spec.md) (uso de skills), [SPEC-0010](../0010-world-session/spec.md) (unidades no mundo), [SPEC-0009](../0009-unit-display/spec.md) (desenho do personagem), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Alguns personagens levam companhia. O Mercador puxa um carrinho com um depósito próprio de itens. O Caçador anda com um falcão. Algumas classes têm montaria própria (Peco, grifo, dragão, lobo, Mado Gear), e quase todas podem usar a montaria universal das Rédeas de Montaria. Todos à volta veem o carrinho, o falcão e a montaria.

## 2. Objetivos

1. O jogador guarda itens no carrinho e os move entre carrinho, inventário e armazém.
2. O carrinho, o falcão e a montaria de qualquer jogador aparecem no mundo.
3. O jogador troca o visual do carrinho e retira o que não quer mais.

## 3. Fora de escopo

- Vendinha e loja de compra.
- Decoração de carrinho (carrinhos 10 a 12).
- Skills que usam o carrinho, o falcão ou a montaria (SPEC-0014 e SPEC-0015).
- Pets, homúnculo e mercenário.
- Montarias de 4ª classe (de classe e universal): o Hercules não tem 4ª classe.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Quem tem carrinho o puxa atrás de si, com o visual que o servidor informa. Ele acompanha a direção e o passo do dono, some quando o dono está escondido e não pode ser clicado. Vale para o próprio e para os outros. | Alugar na Kafra faz o carrinho aparecer atrás do personagem nos dois clientes; andar o move junto. | Pendente |
| FR-2 | S | Super Aprendiz e classes baby usam os carrinhos próprios delas. | O carrinho de um Mercador baby é menor. | Pendente |
| FR-3 | M | `Alt+W` e o botão da janela de equipamento abrem e fecham a janela do carrinho. Sem carrinho, nada acontece. A janela segue a SPEC-0018, tem minimizar e usa as imagens do cliente original. | Com um espadachim, `Alt+W` não faz nada. | Pendente |
| FR-4 | M | A janela mostra os itens em grade, sem abas, com ícone e quantidade. Tooltip e botão direito funcionam como no inventário (SPEC-0026 FR-8 e FR-9). | Botão direito numa arma do carrinho abre a descrição. | Pendente |
| FR-5 | M | O rodapé mostra `itens / limite` e `peso / máximo`, com os números do servidor, e muda na hora. | Guardar uma poção aumenta o peso. | Pendente |
| FR-6 | M | O jogador redimensiona pelo canto, de 6 a 9 colunas e de 2 a 6 linhas, com rolagem. Tamanho, posição, estado aberto e minimizado são lembrados neste computador. | Reabrir o jogo mantém a janela como estava. | Pendente |
| FR-7 | M | Arrastar move itens entre o carrinho e o inventário, e entre o carrinho e o armazém aberto. Em pilha com mais de 1, a caixa de quantidade aparece já com o total; cancelar não move nada. | Levar 5 de 20 poções ao carrinho deixa 15 no inventário. | Pendente |
| FR-8 | M | `Alt`+botão direito move a pilha inteira sem caixa. No carrinho, vai para o armazém se aberto; senão, para o inventário. No inventário, vai para o armazém se aberto; senão, para o carrinho se a janela dele estiver aberta. | Com armazém fechado, o item alterna entre inventário e carrinho. | Pendente |
| FR-9 | M | A mudança só aparece quando o servidor confirma. Recusa não muda nada, e o motivo (peso, espaço ou item não guardável) aparece no chat. | Passar do peso máximo mostra o aviso e o item fica onde estava. | Pendente |
| FR-10 | M | Usar a skill de mudar carrinho abre uma janela com o desenho de cada visual liberado pelo nível do personagem (até 9). Clicar em um troca o carrinho e fecha a janela; o X e o `Esc` fecham sem trocar. | No nível 50 aparecem 2 visuais; escolher o segundo muda o carrinho no mundo. | Pendente |
| FR-11 | M | Quem tem falcão é acompanhado por ele, voando um pouco atrás. Ele não pode ser clicado e some quando o dono está escondido. | Alugar um falcão o mostra nos dois clientes. | Pendente |
| FR-12 | S | Nas skills em que o falcão ataca ou procura, ele voa até o alvo ou a célula e volta. | Usar Blitz Beat faz o falcão ir ao monstro e voltar. | Pendente |
| FR-13 | M | Quando o servidor informa montaria de classe, o personagem é desenhado com o corpo montado da classe e do sexo, parado, andando, atacando e sentado. Vale para todas as da tabela abaixo, inclusive classes transcendidas e baby (baby reduzido). Retirar volta ao corpo a pé. | Cavaleiro no Peco, Lorde no Peco dele, Guardião Real no grifo e Ranger no lobo aparecem assim nos dois clientes; `@mount` de novo os mostra a pé. | Pendente |
| FR-14 | S | O lobo do Ranger, sem estar montado, acompanha o dono no chão como o falcão. | Um Ranger com lobo o mostra andando atrás. | Pendente |
| FR-15 | S | Com a montaria universal (Rédeas de Montaria), o personagem é desenhado no animal da sua classe, conforme a tabela. Classe sem desenho aparece a pé. | Um Mago aparece numa raposa e um Mercador num javali; usar o item de novo desmonta. | Pendente |
| FR-16 | M | A janela de equipamento mostra o botão de retirar quando há montaria de classe, falcão ou carrinho. Ele retira primeiro montaria e falcão e, num segundo clique, o carrinho. Sem carrinho, a janela do carrinho fecha. | Um Caçador fica sem falcão após o clique; um Mercador, sem carrinho e com a janela fechada. | Pendente |
| FR-17 | M | Os itens continuam guardados após retirar o carrinho, morrer, trocar de mapa ou reentrar no jogo. | Retirar, alugar de novo e abrir mostra os mesmos itens. | Pendente |
| FR-18 | M | O Mado Gear tem duas formas, robô e armadura. O personagem é desenhado com a que o servidor informa. | Um Mecânico montado com o tipo armadura não mostra o robô. | Pendente |
| FR-19 | M | O dragão do Cavaleiro Rúnico tem cinco cores (verde, marrom, cinza, azul e vermelho). O personagem é desenhado com a cor que o servidor informa. | Um dragão vermelho dado por NPC aparece vermelho para os dois clientes. | Pendente |

### Montarias

| Montaria | Quem usa (com transcendidas e baby) | Coberta por |
|---|---|---|
| Peco Peco | Cavaleiro / Lorde; Templário / Paladino (cada par com o seu desenho) | FR-13 |
| Grifo | Guardião Real | FR-13 |
| Dragão, 5 cores | Cavaleiro Rúnico | FR-13, FR-19 |
| Lobo | Ranger (montado; solto, segue o dono) | FR-13, FR-14 |
| Mado Gear, robô ou armadura | Mecânico | FR-13, FR-18 |
| Universal: Poring | Aprendiz, Super Aprendiz, Taekwon e Mestre Taekwon | FR-15 |
| Universal: Peco | Espadachim, Justiceiro, Rebelde | FR-15 |
| Universal: leão | linhas do Cavaleiro e do Templário, até Cavaleiro Rúnico e Guardião Real | FR-15 |
| Universal: raposa | linhas do Mago | FR-15 |
| Universal: avestruz | linhas do Arqueiro | FR-15 |
| Universal: javali | linhas do Mercador | FR-15 |
| Universal: alpaca | linhas do Noviço | FR-15 |
| Universal: cérbero | linhas do Gatuno | FR-15 |
| Universal: sapo | Ninja, Kagerou, Oboro, Espiritualista | FR-15 |
| Universal: haetae | Mestre Estelar, Ceifador de Almas | FR-15 |
| Sem desenho | Invocador (Doram) | a pé |
| 4ª classe | todas | fora (§3) |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: um Mercador aluga um carrinho, move itens com o inventário e o armazém, troca o visual, retira e aluga de novo; um Caçador usa o falcão; um Cavaleiro, um Cavaleiro Rúnico, um Ranger e um Mecânico montam e desmontam; um Mago usa a montaria universal. Um segundo cliente vê cada passo.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janela aberta e parada e 100 unidades com carrinho, falcão ou montaria não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Quem pode alugar, montar e guardar, a velocidade e o custo são do servidor.
- Falcão e montaria de classe chegam como bits de opção da unidade: Peco e grifo usam o mesmo bit; cada cor de dragão, o lobo montado e o Mado Gear têm o seu. O tipo do Mado Gear e a montaria universal chegam como status visíveis. O carrinho chega como um status visível, com o número do visual; os bits antigos de carrinho não são usados neste `PACKETVER`.
- Os bits e status são iguais no Hercules e no rAthena. Na montaria universal o servidor não deixa atacar nem usar skill, e ela não se soma à de classe; o botão de retirar não a tira (usa-se o item).
- Comandos para testar: `@mount` nos dois; montaria universal com `@cashmount` (Hercules) ou `@mount2` (rAthena). A cor do dragão sai por NPC no Hercules e por `@mount 2` a `@mount 5` no rAthena.
- O botão do FR-16 não retira o lobo montado em nenhum dos dois pelo pedido clássico; ele sai pela skill. O Hercules tem um pedido novo, por tipo, que o retira; o rAthena trata esse pedido como o clássico.
- O rAthena tem 4ª classe, com desenhos nos dados do cliente; entra em outra spec se o servidor mudar.
- Os dados do cliente têm os desenhos de todas as montarias da tabela. O animal de cada classe na universal segue esses desenhos; o responsável os confirma no jogo, em especial Mestre Estelar e Ceifador de Almas.
- O carrinho tem 100 espaços. O peso máximo vem do servidor (8.000 no padrão).
- Os níveis do FR-10 são os do servidor: acima de 40, 65, 80, 90, 100, 110, 120 e 130, além do primeiro visual.
- Os dados de trabalho não têm sprites dos carrinhos 10 a 12.
- Os limites do FR-6 e o seguimento do carrinho e do falcão vêm do roBrowserLegacy (só fatos); o responsável os confirma no jogo.
- Incerto: como o cliente original mostra o carrinho quando o dono morre ou senta, e se pede confirmação antes de retirar (o FR-16 não pede).

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
