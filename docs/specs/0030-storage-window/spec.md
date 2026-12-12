# SPEC-0030: Janela de armazém

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0028](../0028-npc-dialog/spec.md) (conversa com a Kafra), [SPEC-0026](../0026-inventory-window/spec.md) (inventário, caixa de quantidade, tooltip, descrição), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, arrasto, input), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O armazém é o depósito de itens da conta, compartilhado entre os personagens. Na janela o jogador vê o que está guardado, separado em 7 abas verticais (`Item`, `Kafra`, `Armad.`, `Mão`, `Muniç.`, `Carta`, `Etc.`), e move itens entre ela e o inventário. Com o armazém aberto o personagem fica parado.

## 2. Objetivos

1. O jogador vê os itens guardados e os encontra pelas abas.
2. O jogador guarda e retira itens, inteiros ou em parte.

## 3. Fora de escopo

- Armazém da guild e carrinho.
- Senha do armazém.
- Taxa da Kafra (script do servidor).
- Expandir o limite de itens.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | A janela abre quando o servidor abre o armazém. O título mostra o nome que ele envia. Ela segue a SPEC-0018 (arrasto, posição lembrada) e usa as imagens do cliente original. | Escolher o armazém na conversa com a Kafra abre a janela. `@storage 1` na linha de comando dev também. | Pendente |
| FR-2 | M | O X, o botão de fechar e o `Esc` pedem ao servidor o fechamento; a janela fecha quando ele confirma. Ela também fecha quando o servidor fecha o armazém (troca de mapa, teleporte). | Após fechar, o personagem anda e o armazém pode ser reaberto. | Pendente |
| FR-3 | M | Com o armazém aberto, o personagem não anda, não ataca, não pega nem larga itens. | Clicar no chão não move o personagem. | Pendente |
| FR-4 | M | As abas são: `Item` (consumíveis), `Kafra` (itens de cash), `Armad.` (armaduras, equipamentos sombrios, ovos de pet), `Mão` (armas, acessórios de pet), `Muniç.`, `Carta` e `Etc.` (o resto). | Poção em `Item`, faca em `Mão`, flecha em `Muniç.`, carta em `Carta`. | Pendente |
| FR-5 | M | Os itens aparecem em grade, com ícone e quantidade, na ordem do servidor. Tooltip e botão direito funcionam como no inventário (SPEC-0026 FR-8 e FR-9). | Botão direito numa arma guardada abre a descrição dela. | Pendente |
| FR-6 | M | O jogador redimensiona a janela só na altura, de 8 a 17 linhas. Itens que não cabem são vistos por rolagem. | Arrastar o canto muda o número de linhas; a largura não muda. | Pendente |
| FR-7 | M | O rodapé mostra `itens guardados / limite`, com os números do servidor. | Guardar um item novo soma 1. Somar a uma pilha existente não muda o número. | Pendente |
| FR-8 | M | Arrastar do inventário para o armazém guarda; do armazém para o inventário retira. Em pilha com mais de 1, a caixa de quantidade aparece, já com o total; cancelar não move nada. | Guardar 5 de 20 poções deixa 15 no inventário e 5 no armazém. | Pendente |
| FR-9 | M | `Alt`+botão direito move a pilha inteira para o outro lado, sem caixa. | Numa poção do inventário, ela vai toda para o armazém; no armazém, volta. | Pendente |
| FR-10 | M | A mudança só aparece quando o servidor confirma. Se ele recusa (item que não pode ser guardado, limite, peso), nada muda. | Um item não guardável continua no inventário. | Pendente |
| FR-11 | M | A aba e a altura são lembradas neste computador. | Reabrir o jogo mantém as duas. | Pendente |
| FR-12 | M | O jogador ordena a lista: padrão (a ordem do servidor), nome A-Z ou nome Z-A. | Em nome A-Z, `Faca` vem antes de `Poção`; voltar ao padrão restaura a ordem. | Pendente |
| FR-13 | M | O jogador busca pelo nome, ignorando maiúsculas, em todas as abas. Limpar a busca volta à aba. | Buscar `poção` mostra só as poções, mesmo com a aba `Mão` selecionada. | Pendente |
| FR-14 | M | Abrir o armazém abre também o inventário, se estiver fechado. | Com o inventário fechado, abrir o armazém mostra as duas janelas. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, em build de desenvolvimento: o jogador abre o armazém, guarda parte de uma pilha e um equipamento, fecha, reentra no jogo, retira os dois e o inventário volta ao que era.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janela aberta e parada, com 600 itens, não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- O limite e o nome do armazém vêm do servidor (padrão de 600 itens nos dois).
- Quem abre o armazém é o servidor (NPC ou comando). O cliente não tem pedido próprio para abrir.
- `@storage` é um comando do servidor. Quem pode usá-lo é definido por grupo em `conf/groups.conf`; o grupo de jogadores não o tem por padrão. A linha de comando que o envia é só de desenvolvimento.
- O Hercules só entrega a lista ordenada por item se `client_sort_storage` estiver ligado; o local está desligado.
- Usar item com o armazém aberto é recusado pelo servidor na configuração padrão; equipar é permitido.
- As abas e os limites do FR-6 vêm do roBrowserLegacy e das imagens do cliente; o responsável os confirma no jogo.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
