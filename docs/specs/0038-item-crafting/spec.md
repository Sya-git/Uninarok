# SPEC-0038: Cartas, identificação, refino e fabricação

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0028](../0028-npc-dialog/spec.md) (refino e reparo por NPC), [SPEC-0027](../0027-equipment-status-window/spec.md) (equipamento vestido), [SPEC-0026](../0026-inventory-window/spec.md) (inventário, tooltip, descrição), [SPEC-0022](../0022-chat/spec.md) (mensagens), [SPEC-0019](../0019-skill-ui/spec.md) (janela de descrição), [SPEC-0015](../0015-skills/spec.md) (uso de skills), [SPEC-0012](../0012-effects/spec.md) (efeitos), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O jogador melhora e cria itens: coloca cartas em equipamentos, identifica o que achou, refina, conserta e fabrica armas, poções, flechas e pratos. O servidor manda a lista do que é possível, o jogador escolhe em uma janela e vê o resultado. Alguns NPCs de refino abrem a janela de refino, onde o jogador põe o item, escolhe o material, vê a chance e o custo e pode protegê-lo com a Bênção do Ferreiro.

## 2. Objetivos

1. O jogador coloca cartas e identifica itens pela interface.
2. O jogador refina, conserta e fabrica itens.
3. O jogador reconhece pelo nome o que um item tem (cartas, criador) e o compara com o que veste.

## 3. Fora de escopo

- Encantamento, grau, reforma e combinação de itens.
- Retirada de carta (é uma conversa com NPC).
- Seleções de skill que não criam item (Auto Spell, Abracadabra).
- Criação de runas, venenos e bombas de 3ª classe além do que as listas genéricas do FR-14 já cobrem.
- Link de item no chat.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

Todas as janelas de lista seguem a SPEC-0018 (arrasto, posição lembrada), usam as imagens do cliente original, mostram ícone e nome de cada item e têm OK e Cancelar. Duplo clique ou `Enter` confirma.

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Duplo clique em uma carta no inventário abre a lista dos equipamentos que a aceitam. Se o servidor não mandar lista, nada acontece. | Carta de arma lista só armas identificadas, não vestidas e com encaixe livre. | Pendente |
| FR-2 | M | Confirmar coloca a carta: ela sai do inventário e aparece no encaixe do equipamento. Falha mostra um aviso. Cancelar não gasta nada. | A descrição da arma mostra a carta no primeiro encaixe livre. | Pendente |
| FR-3 | M | O nome do item inclui os prefixos e sufixos das cartas, com a marca de repetição (dupla, tripla, quádrupla), no tooltip, na descrição e nas listas. | Uma faca com duas cartas iguais mostra o afixo uma vez, marcado como duplo. | Pendente |
| FR-4 | S | A descrição de uma carta tem um botão que mostra a ilustração dela. | O botão na Carta Poring abre a arte da carta. | Pendente |
| FR-5 | M | A skill Identificar e o duplo clique na lupa abrem a lista dos itens não identificados. Este requisito substitui o cancelamento do FR-16 da SPEC-0026. O `Ctrl`+botão direito (SPEC-0026 FR-15) continua igual. | Com 2 armas não identificadas, a lista mostra as duas. | Pendente |
| FR-6 | M | Confirmar identifica o item e mostra o resultado. Cancelar avisa o servidor e não gasta a lupa nem SP. | Após identificar, o item tem nome e ícone reais. Após cancelar, o personagem usa outra skill. | Pendente |
| FR-7 | M | Refino e conserto por NPC são a conversa da SPEC-0028, salvo quando o servidor abre a janela de refino (FR-19). O cliente mostra o resultado enviado: aviso de sucesso ou falha, efeito visual no personagem e o item atualizado ou destruído. | Refinar uma faca com sucesso mostra o efeito e `+1 Faca`. Numa falha que quebra, a faca some. | Pendente |
| FR-8 | M | A skill de refino de armas abre a lista das armas refináveis, com o refino atual de cada uma. | O Mestre-Ferreiro vê `+4 Espada` na lista. | Pendente |
| FR-9 | M | O resultado do refino por skill mostra a mensagem do cliente original: sucesso, falha, nível de skill insuficiente ou falta de material (com o nome dele). | Sem o minério, o aviso cita o minério que falta. | Pendente |
| FR-10 | M | A skill de conserto abre a lista dos itens quebrados do alvo (o próprio jogador ou outro). Confirmar conserta e mostra sucesso ou falha. | Consertar a armadura de um companheiro de grupo permite que ele a vista de novo. | Pendente |
| FR-11 | M | Item quebrado é marcado no tooltip, na descrição e nas janelas de inventário e equipamento. Quando um item quebra em uso, há um aviso. | Uma arma quebrada em combate gera o aviso e fica marcada no inventário. | Pendente |
| FR-12 | M | Martelos e skills de fabricação abrem a lista do que o personagem pode criar, como o servidor a envia. Confirmar fabrica; cancelar não fabrica (o martelo já gasto não volta). | Usar um Martelo de Ferro mostra as armas de nível 1 possíveis. | Pendente |
| FR-13 | M | Ao forjar uma arma, um segundo passo mostra 3 espaços de material extra: Fragmentos de Estrela (até 3) e no máximo uma pedra elemental, arrastados do inventário. Cancelar os devolve. | Com 3 fragmentos e uma Flame Heart, a quarta peça é recusada. | Pendente |
| FR-14 | M | Fabricar Flechas, preparar poções, cozinhar e as demais listas de fabricação que o servidor enviar usam a mesma forma de janela. | Fabricar Flechas lista os itens do inventário que viram flecha; escolher um entrega as flechas. Um kit de culinária lista os pratos possíveis. | Pendente |
| FR-15 | M | Toda fabricação mostra o resultado: mensagem e efeito visual de sucesso ou falha, visíveis também para quem está perto quando o servidor os envia. | Preparar uma poção mostra o efeito e a mensagem. | Pendente |
| FR-16 | M | Item forjado ou preparado mostra o nome de quem o fez, o elemento e os fragmentos, no tooltip e na descrição. | Uma adaga forjada com Flame Heart aparece como de fogo e com o nome do Ferreiro. | Pendente |
| FR-17 | S | Um botão no inventário liga a comparação. Ligada, abrir pelo inventário a descrição de um equipamento mostra ao lado a descrição do que está vestido no mesmo slot. A opção é lembrada. | Botão direito numa armadura mostra as duas descrições. Sem nada vestido ali, só uma. | Pendente |
| FR-18 | M | Há no máximo uma lista aberta. Ela fecha no `Esc`, na troca de mapa e ao morrer, sempre sem deixar o personagem preso. | Morrer com a lista aberta a fecha; após reviver, as skills funcionam. | Pendente |
| FR-19 | M | Quando o servidor pede, a janela de refino do cliente original abre, com o espaço do item no centro. Ela segue a SPEC-0018. `Esc` e o X a fecham e avisam o servidor. | Num servidor com a janela ligada, falar com o NPC de refino a abre; fechada, o personagem volta a andar. | Pendente |
| FR-20 | M | O jogador arrasta um equipamento do inventário para o espaço. A janela mostra os materiais que o servidor aceita para aquele item e nível, com ícone, nome e quantos o jogador tem. Item que não refina mostra o aviso e não entra. | Uma arma de nível 1 mostra os materiais dela. Uma poção ou um item não identificado mostra "O item não pode ser refinado". | Pendente |
| FR-21 | M | Ao escolher um material, a janela mostra a chance e o custo em zeny enviados pelo servidor. O botão de refinar só fica ativo com material e zeny suficientes; senão, o motivo aparece. | Sem zeny, o botão fica desativado com o aviso. A chance muda ao trocar de minério comum para enriquecido. | Pendente |
| FR-22 | M | Quando o nível aceita Bênção do Ferreiro, a janela mostra a quantidade exigida e quantas o jogador tem. O jogador liga ou desliga o uso; sem a quantidade, não liga. | Em `+9`, o espaço da bênção pede 2. Em `+3`, ele não aparece. | Pendente |
| FR-23 | M | Antes de refinar, a janela avisa o que a falha faz: o item quebra, perde um nível (material HD) ou, com a bênção, não sofre nada. Com chance de 100%, não há aviso. | Em `+5` com Elunium, o aviso é de quebra; com HD Elunium, de perda de nível. | Pendente |
| FR-24 | S | Se o nível aceita a bênção e ela está desligada, refinar pede confirmação, com a opção de não perguntar de novo. | Recusar a confirmação não gasta nada. | Pendente |
| FR-25 | M | Ao refinar, a janela anima a tentativa e mostra sucesso ou falha. Item, inventário e zeny seguem o servidor; o resultado sozinho nunca remove item. | Numa falha que quebra, o item some do inventário. Numa falha com bênção, ele continua com o mesmo refino. | Pendente |
| FR-26 | S | Depois do resultado, o jogador volta à escolha ou tenta de novo com o mesmo item, material e bênção. Sem material, zeny ou bênção, ou com o item destruído, a repetição fica desativada com o motivo. | Com o último minério gasto, "tentar de novo" avisa que faltam minérios. | Pendente |
| FR-27 | S | Quando o servidor anuncia o refino de alguém, a mensagem do cliente original aparece no chat. | Um segundo cliente vê o sucesso em `+10` de outro jogador. | Pendente |
| FR-28 | M | Com a janela de refino aberta, o personagem não age. Morrer ou trocar de mapa a fecha, sem deixar o personagem preso. | Morrer com a janela aberta e reviver: o personagem usa skills e fala com NPCs. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador coloca uma carta, identifica um item, refina pela janela de refino (com e sem bênção) e, com ela desligada no servidor, por conversa com o NPC, forja uma arma, fabrica flechas e uma poção, e o inventário bate com o servidor.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janelas abertas e paradas não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Listas, chances, materiais, custos e resultados são do servidor.
- A janela de refino (Refinery UI) é suportada pelo `PACKETVER` 20220406, com os mesmos pacotes no Hercules e no rAthena. O servidor envia, por material, o item, a chance e o zeny, e a quantidade de Bênçãos do Ferreiro do nível.
- Hercules: a janela vem desligada. É preciso ligar `enable_refinery_ui` e `replace_refine_npcs`; então os refinadores comuns, HD e de equipamento sombrio a abrem (há também o comando `@refineui`).
- rAthena: `feature.refineui` vem ligado, mas só os NPCs que a chamam a abrem (por padrão, o refinador de `+10` ou mais).
- O servidor não informa o que a falha faz. O aviso do FR-23 vem do material: HD baixa um nível e os demais quebram, como nos dois bancos padrão. Um servidor que mude isso deixa o aviso errado.
- Hercules não responde a um pedido sem zeny ou material, e a falha protegida pela bênção aponta para outro espaço do inventário (o rAthena usa um código próprio); daí os FR-21 e FR-25.
- O Hercules ignora o fechamento da janela enviado com o personagem morto: o cliente o reenvia ao reviver (FR-28).
- A janela usa a arte renovada do cliente original (a da forja com o espírito); a versão exata de 20220406 e o gesto de pôr o item o responsável confirma no jogo.
- Os afixos de carta (FR-3) precisam das tabelas do cliente, que não estão na pasta de dados extraída; o responsável as fornece.
- Sem captura confirmada das janelas de carta, identificação e fabricação: o fluxo vem do bROWiki (cartas), do iRO wiki (forja) e do roBrowserLegacy; o responsável o confirma no jogo.
- A ativação da comparação (FR-17) vem do roBrowserLegacy e das imagens do cliente.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
