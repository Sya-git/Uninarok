# SPEC-0026: Janela de inventário

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0021](../0021-world-interaction/spec.md) (dados de item), [SPEC-0023](../0023-game-entry/spec.md) (caixas de diálogo), [SPEC-0015](../0015-skills/spec.md) (uso da skill Identificar), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, arrasto, input), [SPEC-0019](../0019-skill-ui/spec.md) (janela de descrição), [SPEC-0020](../0020-hotbar/spec.md) (barra de atalhos), [SPEC-0010](../0010-world-session/spec.md) (itens no chão, `/drop`), [SPEC-0008](../0008-sprite-catalog/spec.md) (tabela de itens), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O inventário é a janela onde o jogador vê e administra o que carrega. Os itens aparecem como ícones em uma grade, separados em 4 abas verticais (`Item`, `Equip`, `Etc`, `Fav`). Por ela o jogador lê a descrição de um item, usa, equipa, identifica, favorita e larga no chão, acompanha peso e espaços, e põe itens na barra de atalhos.

## 2. Objetivos

1. O jogador vê e organiza os itens que carrega.
2. O jogador usa, equipa, identifica e larga itens pela janela, como no cliente original.
3. O jogador usa itens pela barra de atalhos.

## 3. Fora de escopo

- Armazém, carrinho, troca, venda e compra, correio.
- Janela de equipamento (SPEC-0027).
- Colocar carta em equipamento (SPEC-0038).
- Zeny.
- Comparação com o item equipado (SPEC-0038).
- Expandir o número de espaços (a janela só respeita o limite do servidor).
- Ordenar, buscar e travar itens contra negociação.
- Link de item no chat.
- Prefixos e sufixos de carta no nome do item (SPEC-0038).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | `Alt+E` ou `Ctrl+E` abre e fecha a janela. Ela segue a SPEC-0018 (arrasto, X, `Esc`, posição lembrada) e usa as imagens do cliente original. | O atalho abre e fecha. Digitar no campo do chat não abre. | Implementado |
| FR-2 | M | O botão de minimizar deixa só o título; clicar de novo restaura. | Minimizada, a janela mostra só o título e volta ao mesmo tamanho e aba. | Implementado |
| FR-3 | M | O jogador redimensiona pelo canto inferior direito, em passos de um slot: 6 a 9 colunas e 3 a 8 linhas. Itens que não cabem são vistos por rolagem. | Arrastar o canto muda o número de colunas e linhas. Com mais itens que slots, a roda do mouse rola a grade. `InventoryWindow.uxml` e `InventorySlot.uxml` abrem no UI Builder. | Emendado (T7.4) |
| FR-4 | M | As abas são: `Item` (consumíveis), `Equip` (armas, armaduras, equipamentos sombrios, ovos e acessórios de pet), `Etc` (cartas, munição e o resto) e `Fav` (favoritos). Um favorito aparece só em `Fav`. Itens vestidos não aparecem, exceto a munição. | Poção em `Item`, faca em `Equip`, carta e flecha em `Etc`. Ao equipar a faca, ela sai da lista. | Implementado |
| FR-5 | M | Cada slot mostra o ícone e, em item empilhável, a quantidade. Item não identificado usa o ícone e o nome de não identificado. A ordem é a do inventário no servidor. | 20 poções aparecem em um slot com `20`. | Implementado |
| FR-6 | M | A janela reflete na hora o que o servidor diz: item recebido, gasto, largado, equipado, retirado ou favoritado. | Pegar um item do chão o mostra sem reabrir a janela. | Implementado |
| FR-7 | S | Item que chegou com a janela aberta fica marcado como novo até a janela fechar. | Uma poção recebida aparece destacada; após reabrir, não. | Implementado |
| FR-8 | M | Mouse sobre um item mostra um tooltip com o nome e a quantidade. O nome inclui refino e número de encaixes (`+7 Faca [3]`), no idioma da tabela de itens do projeto. | Sobre 20 poções: `Poção Vermelha: 20`. Sobre a faca refinada: `+7 Faca [3]`. | Implementado |
| FR-9 | M | Botão direito abre a janela de descrição do item: imagem grande, nome, descrição e, em equipamento, os encaixes e as cartas neles. Botão direito no mesmo item a fecha. | A descrição de uma arma com 1 carta mostra a carta e os encaixes livres. `ItemDescriptionWindow.uxml` e `ItemDescriptionLine.uxml` abrem no UI Builder. A janela mostra o rodapé da skin (borda arredondada de baixo), como o inventário. | Emendado (T7.7) |
| FR-10 | M | Duplo clique usa um consumível ou equipa um equipamento ou munição. Item não identificado ou danificado não é equipado. Recusa do servidor não muda nada. | Duplo clique em poção cura e baixa a quantidade. Duplo clique em faca a equipa. | Implementado |
| FR-11 | M | Arrastar um item para fora da interface o larga no chão. Em pilha com mais de 1, uma caixa pede a quantidade, já preenchida com o total; cancelar não larga nada. | Arrastar 20 poções e confirmar 5 deixa 15 na janela e 5 no chão. | Implementado |
| FR-12 | M | Uma opção no rodapé trava o descarte: ligada, arrastar para fora não larga. A opção é lembrada neste computador. | Com a trava ligada, arrastar para o chão não faz nada. | Implementado |
| FR-13 | M | Arrastar um item para a aba `Fav` o favorita; arrastá-lo de `Fav` para outra aba o desfavorita e ele volta à aba do seu tipo. O favorito é guardado no servidor. | Após sair e entrar de novo, o item continua em `Fav`. | Implementado |
| FR-14 | M | A aba, o tamanho e o estado minimizado são lembrados neste computador. | Reabrir o jogo mantém os três. | Implementado |
| FR-15 | M | `Ctrl`+botão direito em um item não identificado o identifica, gastando uma lupa do inventário. Vale para qualquer classe e não usa a skill Identificar. Sem lupa, nada acontece. | Com 2 lupas, identificar uma arma a revela e deixa 1 lupa. Sem lupa, a arma continua não identificada. | Implementado |
| FR-16 | M | O duplo clique na lupa e a skill Identificar abrem a janela de identificação com os itens não identificados. Confirmar identifica o item escolhido; cancelar fecha e avisa o servidor. Quando a lupa e o SP são gastos é decisão do servidor. | Com 2 armas não identificadas, a janela mostra as duas; após confirmar, o item tem nome e ícone reais; após cancelar, o personagem continua andando. `IdentifyWindow.uxml` e `IdentifyRow.uxml` abrem no UI Builder. | Emendado (T7.6) |
| FR-17 | M | O rodapé mostra o peso (`atual / máximo`) e os espaços usados (`n / limite`). O peso fica laranja a partir do limite de "pesado" informado pelo servidor e vermelho a partir de 90%. | Com o servidor em 70%, o peso fica laranja em 70% e vermelho em 90%. Mudar o limite no servidor muda o cliente sem novo build. | Implementado |
| FR-18 | M | Arrastar um consumível, equipamento ou munição do inventário para um slot da barra de atalhos o guarda no servidor. O item continua no inventário. Os slots se trocam e esvaziam como os de skill. | Após reentrar no jogo, a poção continua no slot. | Implementado |
| FR-19 | M | O slot com item mostra o ícone e o total que o jogador carrega. Sem nenhum, fica cinza com `0`, e volta ao normal ao receber outro. | Gastar a última poção deixa o slot cinza. | Implementado |
| FR-20 | M | A tecla ou o clique no slot usa o consumível ou equipa o equipamento ou a munição. O tooltip mostra o atalho, o nome e a quantidade, e o botão direito abre a descrição do item (FR-9). | Com a poção no slot de `Q`, `Q` a usa com a janela de inventário fechada. | Implementado |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador pega um item, usa uma poção pela janela e pela barra, identifica e equipa uma arma, favorita, larga parte de uma pilha e reentra no jogo com o mesmo inventário.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- A janela e as barras com itens, paradas, não geram lixo de memória por frame, com o inventário cheio.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- O inventário pertence ao jogo; a janela o mostra e repassa os pedidos do jogador.
- Os itens na barra (FR-18 a FR-20) substituem o fora de escopo da SPEC-0020 sobre itens (slot com item vazio).
- O limite de "pesado" é configurado no servidor, por classe, e enviado ao cliente (`0x0ADE`). O valor padrão varia por servidor (50% no Hercules local, 70% no rAthena).
- A identificação do FR-15 usa o pedido de um clique (`0x0A35`); a lupa é a `611` ou a lupa de novato.
- O servidor permite até 200 espaços; o limite em uso vem dele (100 sem expansão).
- Peso, alcance, mapas e itens que não podem ser largados ou usados são regras do servidor.
- Os limites de tamanho do FR-3 vêm do roBrowserLegacy e de capturas; o responsável os confirma no jogo.
- No editor do Unity, `Alt+E` abre o menu Edit (mesmo caso do `Alt+S`, ver BACKLOG); em build funciona.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
