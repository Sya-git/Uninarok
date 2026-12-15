# SPEC-0021: Interação no mundo

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0018](../0018-ui-windows/spec.md) (interface, input), [SPEC-0015](../0015-skills/spec.md) (cursor de alvo de skill), [SPEC-0011](../0011-combat/spec.md) (ataque, pegar item), [SPEC-0010](../0010-world-session/spec.md) (unidades, itens no chão, clique, cursor), [SPEC-0009](../0009-unit-display/spec.md) (unidades na tela, câmera), [SPEC-0008](../0008-sprite-catalog/spec.md) (tabela de itens), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Antes de clicar, o jogador precisa saber o que está sob o mouse e o que o clique vai fazer. No cliente original o cursor muda conforme o alvo e o nome aparece junto dele: jogadores, NPCs, monstros e itens no chão. O clique escolhe o alvo e começa a ação sobre ele: atacar, pegar ou conversar. Alvos pequenos também são fáceis de acertar. Ao pegar um item, o jogo avisa o que entrou no inventário.

## 2. Objetivos

1. O jogador sabe, só de passar o mouse, o que é o alvo e o que o clique fará.
2. Quando há coisas sobrepostas, o clique acerta a que o jogador espera.
3. Alvos pequenos, como um Familiar, são fáceis de acertar.
4. O jogador pega um item e sabe o que pegou.

## 3. Fora de escopo

- O ataque em si (golpe único ou contínuo, `/noctrl`, aproximação, alcance): SPEC-0011. O uso da skill no alvo: SPEC-0015.
- Os comandos `/snap` e `/itemsnap` do original (o cursor salta para o alvo): o FR-3 já resolve a mira.
- A conversa que o clique no NPC inicia (SPEC-0028) e as lojas (SPEC-0029).
- O menu de botão direito sobre um jogador (SPEC-0031).
- Salas de chat, linhas de chat e comandos `/` (SPEC-0022). Placas de vendinha (SPEC-0036). Emblema de guild (SPEC-0037).
- O desenho do portal no mapa e as placas flutuantes sobre lojas.
- Contorno ou brilho no alvo: o cliente original não tem; o destaque é o cursor e o nome.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | O cursor usa as animações do cliente original e muda pelo que está sob o mouse: chão (normal), célula não andável (SPEC-0010 FR-11), monstro (ataque), NPC (conversa), item no chão (pegar), portal (porta). Jogadores, o próprio personagem, pets e companheiros mantêm o normal. Todos são cursores do sistema (sem atraso em relação ao mouse) e reduzidos na mesma proporção, para o maior deles caber nos 32 px do ponteiro: trocar de um para outro não muda a escala nem faz o ponteiro saltar. | Passar por uma poção, a Kafra, um poring e um portal de prontera mostra quatro cursores diferentes. | Implementado |
| FR-2 | M | O cursor também reage às ações: cursor de rotação ao girar a câmera. Apertar o botão no chão não muda o cursor. Com uma skill armada vale o cursor de alvo (SPEC-0015). Sobre a interface é o normal. | Arrastar com o botão direito mostra o cursor de rotação; sobre uma janela, o de pegar não aparece. | Implementado |
| FR-3 | M | Um alvo é acertado pelo desenho dele, ou pela área mínima do FR-15 quando o desenho é menor. Monstros e itens também são sempre acertados pela célula que ocupam. | Clicar na célula de um poring, ao lado da área dele, o ataca em vez de andar até ela. | Implementado |
| FR-4 | M | Com alvos sobrepostos vale a ordem: monstro, item, NPC, depois os demais. Entre dois do mesmo tipo, o acerto no desenho ou na área mínima vence o acerto só pela célula; no empate, o que está mais perto da câmera. O cursor e o nome são sempre os do alvo que o clique pegaria. | Com um poring sobre uma Jellopy, o cursor é o de ataque; morto o poring, vira o de pegar. | Implementado |
| FR-5 | M | Jogadores e o próprio personagem não bloqueiam o clique: sem nada acima deles na ordem, o clique vai para a célula. Monstros mortos e unidades invisíveis não são alvo; jogadores mortos continuam sendo. | Clicar num item sob um jogador o pega; clicar no próprio personagem sem nada embaixo se comporta como clique no chão. | Implementado |
| FR-6 | M | Com skill de suporte armada, jogadores e companheiros passam à frente dos monstros. Com skill ofensiva vale a ordem do FR-4. Itens e NPCs não são alvo de skill. | Curar um jogador coberto por um monstro cura o jogador. | Implementado |
| FR-7 | M | Passar o mouse sobre um jogador, o próprio incluído, mostra o nome junto a ele. O que o servidor informar aparece assim: `Nome (Grupo)` na primeira linha, `Guild [Cargo]` na segunda e o título entre colchetes antes do nome. | Um membro de guild e grupo mostra as duas linhas; um novato sem nada mostra só o nome. | Implementado |
| FR-8 | M | NPCs e monstros mostram o nome que o servidor informa, com nível e HP quando ele os envia. O trecho depois de `#` fica oculto. Portais não têm nome. | Um poring mostra `Poring`; um NPC com nome `Kafra#prt` mostra só `Kafra`. | Implementado |
| FR-9 | M | Um item no chão mostra nome e quantidade, no formato do cliente original (`Nome : N un`). Item não identificado mostra o nome de não identificado. | Três poções largadas mostram `Poção Vermelha : 3 un`. | Implementado |
| FR-10 | M | Os nomes usam as cores do cliente original por tipo (jogador e item em branco, monstro em rosa claro, NPC em azul claro, GM em amarelo), com contorno preto de 1 px em volta da letra, sem cobrir o preenchimento. O nome aparece já na posição final, sem deslizar. Somem quando o mouse sai ou o alvo deixa a tela, acompanham quem anda e não mostram dado antigo quando o servidor o atualiza. A moldura e cada nome são declarados em `UI/Target/TargetNames.uxml` e `TargetName.uxml`. | O nome segue um NPC ambulante; após sair do grupo, o nome não mostra mais o grupo. | Implementado |
| FR-11 | S | O nome do monstro que o personagem está atacando continua visível mesmo sem o mouse sobre ele. | Durante um ataque contínuo o nome permanece até o alvo morrer. | Implementado |
| FR-12 | M | Ao clicar num item, o cursor de pegar toca a animação de clique e o personagem se vira para o item. A caminhada e o movimento de pegar são os da SPEC-0011 FR-10. | Clicar numa poção ao lado vira o personagem para ela antes do movimento de pegar. | Implementado |
| FR-13 | M | Cada item que entra no inventário mostra, no alto e ao centro, o aviso do cliente original: ícone, nome e ` - N obtido.`. Dura alguns segundos; um item novo substitui o anterior. O aviso é declarado em `UI/Target/PickupNotice.uxml`. O aviso só fica visível já com o visual final (fundo e ícone prontos), sem nenhum quadro com o visual quebrado. | Pegar 2 Jellopys mostra o ícone e `Jellopy - 2 obtido.`, que some sozinho. Pegar itens em sequência nunca mostra um quadro com o fundo errado. | Pendente (emenda 2026-12-15) |
| FR-14 | M | Quando o servidor recusa a coleta, o jogador vê o motivo com o texto do cliente original (peso, inventário cheio, limite do item, item de outro). O item continua no chão. | Tentar pegar com excesso de peso mostra o aviso de peso. | Implementado |
| FR-15 | M | Todo alvo clicável tem uma área mínima de clique, centrada no desenho e medida em pixels de tela, sem acompanhar o zoom: 90 x 90 para monstros, NPCs e demais unidades; 50 x 50 para itens no chão. O valor é uma configuração do projeto. | Com um Familiar ou um mini poring de desenho menor que a área, clicar a 40 px do centro dele o ataca; clicar a 40 px do centro de um item, fora da célula e do desenho dele, não o pega. | Implementado |
| FR-16 | M | Sem skill armada, apertar o botão sobre um monstro, item ou NPC age nele e nunca anda para a célula sob o mouse: num monstro, pede o ataque; num item, a coleta; num NPC, a conversa (SPEC-0028). O alvo é o do aperto: segurar o botão e mover o mouse, ou o alvo se mexer, não o troca. Shift + clique continua girando (SPEC-0010 FR-13). | Clicar num poring que pula e segurar, arrastando o mouse para fora, ataca o mesmo poring e não anda. | Implementado |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador passa o mouse por NPCs, jogadores, monstros e itens de prontera e prt_fild08, mata porings e pega todo o loot, sem andar por engano. Um Familiar e um mini poring são acertados sem esforço.
- O responsável confirma cursores, nomes e aviso comparando com o cliente original.
- Os testes rodam sem servidor.
- Mouse parado ou em movimento sobre alvos já conhecidos não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Nomes, grupo, guild e título vêm do servidor, pedidos ao passar o mouse. Ele decide o que envia (ex.: nível e HP de monstro, desligados por padrão; nome do grupo sem guild).
- Cursores e textos vêm dos dados do cliente.
- A ordem do FR-4, as cores do FR-10 e a falta de nome em portais vêm do roBrowserLegacy; o responsável as confirma no jogo. O mesmo vale para o nome do próprio personagem (FR-7) e a permanência do nome do alvo (FR-11).
- O portal pode ainda não ter desenho; o cursor (FR-1) é então o único sinal dele.
- A área mínima do FR-15 (60 x 60 e 30 x 30) vem do cálculo do retângulo de clique do roBrowserLegacy, não de fonte oficial; o responsável a ajusta comparando no jogo.
- Esta spec passa a ser a dona da escolha do alvo sob o mouse. Substitui, nesse ponto, a SPEC-0011 FR-2 (cursor sobre o monstro e qual monstro o clique pega; o pedido de ataque e suas regras continuam lá) e FR-10 (qual item o clique pega; a coleta continua lá), e abre exceção à SPEC-0010 FR-9 (clique sobre um alvo não anda). Substitui também a regra do plano da SPEC-0011 (§4.10) em que um jogador ou NPC na frente esconde o monstro.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
| 2026-12-13 | Conferência do responsável em jogo: nomes saíam pretos (o contorno cobria a letra) e deslizavam ao aparecer; cursores mudavam de tamanho; área mínima pequena demais; nome de item passa a branco. | FR-1, FR-10, FR-15 |
| 2026-12-13 | O cursor desenhado pelo jogo ficava atrás do mouse: todos voltam a ser do sistema, reduzidos na mesma proporção (escolha do responsável). | FR-1 |
| 2026-12-13 | A mão ao clicar no chão não existe no cliente original. | FR-2 |
