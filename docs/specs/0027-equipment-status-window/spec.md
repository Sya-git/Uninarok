# SPEC-0027: Janela de equipamento e atributos

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0026](../0026-inventory-window/spec.md) (inventário, tooltip, descrição), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, arrasto, input), [SPEC-0014](../0014-skill-data/spec.md) (nomes de skill), [SPEC-0009](../0009-unit-display/spec.md) (visual do personagem), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

A janela de equipamento mostra o que o personagem veste, slot a slot, em volta do próprio personagem. Abaixo dela fica a parte de atributos: os seis atributos, os pontos para distribuir e os valores de combate. Por ali o jogador equipa, desequipa e evolui o personagem. Um botão abre `Bônus de Equip`, a lista dos efeitos que o equipamento dá e que não aparecem nos atributos, como a redução de conjuração.

## 2. Objetivos

1. O jogador vê e troca o que está vestido.
2. O jogador distribui seus pontos de atributo e vê o efeito.
3. O jogador vê, somados, os efeitos do que veste.

## 3. Fora de escopo

- Ver o equipamento de outros jogadores.
- Aba `Título` (SPEC-0041) e aba `Dano` (escolhe o visual e a direção dos números de dano).
- Botão `Troca de equipamento` (alterna entre dois conjuntos) e botão que desequipa tudo de uma vez, ambos no rodapé.
- Opção de avisar no chat o que mudou nos bônus ao equipar.
- Atributos de 4ª classe (POW, STA e os demais).
- Carrinho, falcão e montaria (botão de retirar).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | `Alt+Q` abre e fecha a janela. `Alt+A` mostra e esconde os atributos, abrindo a janela se preciso. Ela segue a SPEC-0018, tem minimizar e usa as imagens do cliente original. | `Alt+A` com a janela fechada a abre com os atributos. | Pendente |
| FR-2 | M | A aba `Equip` tem os slots: topo, meio e baixo da cabeça, armadura, mão direita, mão esquerda, capa, sapatos, dois acessórios e munição. Cada um mostra ícone e nome, com refino e encaixes. | Uma faca `+7 [3]` aparece na mão direita com esse nome. | Pendente |
| FR-3 | M | A aba `Especial` tem os slots de visual e de equipamento sombrio. | Um chapéu de visual aparece só nessa aba. | Pendente |
| FR-4 | M | Item que ocupa mais de um slot aparece em todos eles. | Um arco aparece nas duas mãos. | Pendente |
| FR-5 | M | No centro aparece o personagem, de frente e parado, com o visual atual. | Trocar de chapéu muda o personagem na janela. | Pendente |
| FR-6 | M | Duplo clique num slot desequipa. Botão direito abre a descrição. Arrastar um equipamento do inventário para a janela o equipa, destacando os slots onde cabe. | Desequipar leva o item de volta ao inventário. | Pendente |
| FR-7 | M | A janela reflete na hora o que o servidor confirma. Recusa não muda nada. | Equipar um item acima do nível do personagem não muda o slot. | Pendente |
| FR-8 | M | Os atributos são `Str`, `Agi`, `Vit`, `Int`, `Dex` e `Luk`, cada um com valor, bônus, custo do próximo ponto e botão de aumentar. O botão só fica ativo com pontos suficientes. O custo vem do servidor. | Com 3 pontos e custo 2, um clique gasta 2 e o botão desativa. | Pendente |
| FR-9 | M | São mostrados `Atk`, `Matk`, `Hit`, `Critical`, `Def`, `Mdef`, `Flee`, `Aspd`, pontos disponíveis e guild, nos formatos do original (`12 + 45`). | Os valores são iguais aos do cliente original no mesmo personagem. | Pendente |
| FR-10 | S | Uma opção `Show Equip` permite ou nega que outros vejam o equipamento. É guardada no servidor. | Após reentrar, a opção continua marcada. | Pendente |
| FR-11 | M | A aba, os atributos visíveis e o estado minimizado são lembrados neste computador. | Reabrir o jogo mantém os três. | Pendente |
| FR-12 | M | O rodapé da janela tem o botão `Bônus de Equip`, com esse tooltip. Ele abre e fecha a janela de mesmo nome. | Um clique abre a janela; outro a fecha. | Pendente |
| FR-13 | M | A janela `Bônus de Equip` segue a SPEC-0018, usa as imagens do cliente original, rola e é redimensionável pelo canto. Posição e tamanho são lembrados neste computador. | Reabrir o jogo mantém a janela onde e como estava. | Pendente |
| FR-14 | M | Abas verticais filtram por categoria: `Tud`, `Atb`, `Bon`, `Bat`, `Efe`, `Raç`, `Hab` e `Etc`. `Tud` mostra todas, na ordem do cliente original. Categoria sem efeito fica vazia. | Um bônus de dano contra uma raça aparece em `Raç` e em `Tud`. | Pendente |
| FR-15 | M | Cada linha mostra o valor e o efeito, com os textos e a ordem do cliente original. Efeitos iguais de peças diferentes somam numa linha. Efeito sem número mostra só o texto. | Duas peças de `+100` HP máximo dão a linha `+200` `HP máx.`; uma peça que dá Curar mostra `Nv.1` `Habilita Curar`. | Pendente |
| FR-16 | M | A lista soma tudo o que vem das peças vestidas, das duas abas e da munição: valores do item (como ATQ e DEF), efeitos do item, cartas e encantamentos, refino, grau, opções aleatórias e conjuntos, com as condições deles (refino, classe, nível de skill). | Completar um conjunto, pôr carta ou refinar muda as linhas correspondentes. | Pendente |
| FR-17 | M | Só entra o que vem do equipamento. Atributos, skills passivas, buffs e comida ficam de fora. | A conjuração variável menor não muda ao subir `Dex`. | Pendente |
| FR-18 | M | A lista muda na hora quando o equipamento ou uma condição muda (equipar, desequipar, quebrar, refinar, pôr carta, aprender skill, mudar de classe). Sem nada vestido, fica vazia. | Desequipar um item tira as linhas dele com a janela aberta. | Pendente |
| FR-19 | S | Peça sem dados de propriedade fica fora da soma, sem erro, e as demais continuam. | Vestir um item desconhecido do cliente não esvazia nem trava a janela. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador desequipa e equipa uma arma e uma armadura, gasta pontos e os valores batem com o servidor.
- Com um conjunto, uma carta, um refino e uma opção aleatória vestidos, `Bônus de Equip` mostra as mesmas linhas do cliente original.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janela aberta e parada não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Quem pode equipar o quê, custos e valores derivados são do servidor.
- O layout segue a captura do cliente oficial (abas `Equip`, `Especial`, `Título` e `Dano`, com os atributos abaixo).
- `Bônus de Equip` é montado pelo cliente. Não há pacote para ele no Hercules nem no rAthena: o servidor só manda os totais dos atributos (conferido nos valores de status que os dois enviam). Por isso não depende do `PACKETVER`.
- A fonte são os arquivos de propriedades de equipamento do cliente original, presentes nos dados extraídos: valores e efeitos por item, cartas e conjuntos, bônus de refino e grau, ligação com as opções aleatórias, categorias, ordem e textos em português. O refino, o grau, as cartas e as opções de cada peça vêm do inventário que o servidor envia; classe e skills, do personagem.
- Os efeitos são regras com condições, não valores fixos: a soma é refeita a partir do estado atual.
- Decisão do owner (2026-12-12): os números vêm dos arquivos do cliente, como no original. Item alterado no servidor pede a atualização desses arquivos.
- Esses arquivos não são o banco do servidor, que é quem vale no combate. Uma comparação aproximada com o banco do Hercules achou, em 5.578 armas, armaduras, cartas e munições, 522 ausentes no cliente e 1.434 com efeito no servidor e sem efeito no arquivo (parte são efeitos que a lista não mostra).
- Não confirmado: se o cliente de 2022 já tinha o botão (o iRO anunciou a janela em abril de 2026) e se ela tem tecla de atalho.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
