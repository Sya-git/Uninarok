# SPEC-0020: Barra de atalhos

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-08 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0018](../0018-ui-windows/spec.md) (aparência, input, arrasto), [SPEC-0019](../0019-skill-ui/spec.md) (janela de skills, escolha de nível, janela de descrição), [SPEC-0015](../0015-skills/spec.md) (uso, delays), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Usar skills pela janela é lento. Esta spec dá ao jogador barras de atalhos, guardadas no servidor.

## 2. Objetivos

1. O jogador usa suas skills por tecla ou clique.
2. As barras sobrevivem a trocar de mapa e de sessão.

## 3. Fora de escopo

- Mostrar itens nas barras (ícone, nome, quantidade, descrição): um slot que guarda item aparece vazio.
- Rotação de linha.
- Regras de uso, alcance, delay e recusa: SPEC-0015.
- Remapear teclas.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Há 4 barras (0 a 3) de 9 slots, usados por clique ou tecla: barra 0 em `1`-`9`, barra 1 em `Q`-`O`, barra 2 em `A`-`L`, barra 3 em `Z`-`.`. As teclas valem mesmo com a barra escondida, e não com `Alt` ou `Ctrl` pressionado. Slot vazio não faz nada. Segurar a tecla não repete o uso. | Com Bash no slot 1 da barra 1, `Q` usa Bash, visível ou não. `Alt+S` abre a janela e não usa o slot de `S`. Digitar na linha de comando dev não usa skill. | Implementado |
| FR-2 | M | O jogador move as barras arrastando, como um bloco só. Elas não saem da tela e a posição é lembrada neste computador; a posição inicial é uma configuração do projeto. `Esc` não as fecha. Fora do jogo (seleção de personagem, carregamento) elas não aparecem. | Mover, fechar o jogo e voltar mostra as barras no mesmo lugar. Na seleção de personagem não há barra. `Hotbar.uxml` e `HotbarSlot.uxml` abrem no UI Builder. | Emendado (T5.2) |
| FR-3 | M | O slot mostra ícone e nível. Durante o delay global, o ícone fica mais cinza; durante o cooldown da própria skill, fica mais escuro; os dois se somam. Skill não mais aprendida aparece em cinza, sem nível. | Após usar Disparo de Esferas Espirituais, cujo cooldown é um pouco maior que o delay global, todos os slots ficam cinza durante o delay, e o dela continua mais escuro até o fim do cooldown. | Implementado |
| FR-4 | M | Arrastar uma skill ativa aprendida da janela para um slot o preenche. Arrastar entre slots os troca, também com um slot que guarda item (o item vai para o outro slot). Arrastar para fora da interface o esvazia; soltar sobre outra janela não faz nada. | Cada ação tem o efeito descrito. Uma passiva é recusada. | Implementado |
| FR-5 | M | O slot guarda o nível escolhido ao arrastar. Se a skill não permite escolha, ou o guardado passa do aprendido, usa o aprendido. | Slot com Fire Bolt 3 continua no 3 após subir a skill. Um slot de Endure acompanha o nível aprendido. | Implementado |
| FR-6 | M | As barras vêm do servidor ao entrar no jogo (`0x0B20`), o cliente as mantém nas trocas de mapa e envia cada slot alterado (`0x0B21`). Um slot com item aparece vazio; o item só é substituído se o jogador puser uma skill ali. As duas versões (FR-8) são carregadas e salvas assim. | Após trocar de mapa, e após sair e entrar de novo, os slots são os mesmos. Um item guardado num slot continua no servidor enquanto nenhuma skill é posta ali. | Implementado |
| FR-7 | M | `F12` alterna as barras visíveis em ciclo: só a 0; 0 e 1; 0 a 2; 0 a 3; nenhuma; e volta à primeira. Se as barras foram fechadas pelo X (FR-10), o primeiro `F12` as reabre como estavam. A visibilidade é lembrada neste computador; a inicial é só a 0. | Cinco toques em `F12` voltam ao ponto de partida. Reabrir o jogo mantém a mesma visibilidade. | Implementado |
| FR-8 | M | As barras têm duas versões, cada uma com seus próprios slots. Um botão no canto superior esquerdo, com `1` e `2`, alterna a versão a cada clique, troca as 4 barras de uma vez e destaca a atual. Cliques e teclas usam a versão atual. A escolha é lembrada neste computador; a inicial é a 1. | Com Bash na versão 1 e Heal no mesmo slot da versão 2, a tecla usa a skill da versão atual. | Implementado |
| FR-9 | M | No canto inferior direito, a seta para cima mostra uma barra a menos e a seta para baixo uma a mais, entre 1 e 4. As setas nunca escondem todas. Com 1 barra só há a seta para baixo; com 4, ela fica desabilitada. | Com 4 barras, três cliques na seta para cima deixam só a barra 0. Depois, `F12` segue o ciclo a partir desse estado. | Implementado |
| FR-10 | M | Um X no canto superior direito fecha as barras. As teclas continuam usando as skills. | Com 3 barras, fechar pelo X, usar `1` e tocar `F12` mostra as 3 barras de novo. | Implementado |
| FR-11 | M | Há 2 slots extras, num bloco à parte, sem tecla. Recebem skills e são salvos como os outros. O bloco se move sozinho, com posição própria lembrada neste computador. Aparece e some junto com as barras (`F12` e X); as setas não o afetam. Os slots extras usam o mesmo visual das barras de 9 slots (moldura e fundo brancos do cliente original, não a skin azul). | Mover um bloco não move o outro. Fechar pelo X esconde os dois, e `F12` mostra os dois. Uma skill num slot extra continua lá após reentrar no jogo. Barra de 9 slots e slots extras lado a lado têm a mesma aparência. | Pendente (emenda 2026-12-15) |
| FR-12 | M | Com o mouse sobre um slot com skill aparece um tooltip com o atalho, o nome completo e `Use Lv N (Sp.: X)`, com o nível que o slot usa e o SP desse nível. Sobre um slot vazio aparece só o atalho; sem atalho (slots extras), nada. | Sobre Teleporte nível 2 no slot de `Q`: `Q`, `Teleporte`, `Use Lv 2 (Sp.: 9)`. Sobre o slot vazio de `W`, só `W`. | Implementado |
| FR-13 | M | Clique com o botão direito num slot com skill abre a janela de descrição da SPEC-0019 (FR-10) para essa skill, a mesma janela, com o mesmo botão de conjuração. Aberta pela barra, ela não fecha junto com a janela de skills. Slot vazio: nada. | Clique direito em Teleporte na barra mostra a mesma janela que o clique direito na janela de skills. | Implementado |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador monta as barras, usa Bash com `1` e com `Q`, usa as duas versões, alterna com `F12`, troca de mapa, reentra no jogo e as barras continuam iguais.
- O responsável confirma o visual no jogo.
- Os testes rodam sem servidor.
- Com as 4 barras cheias, em qualquer versão, e visíveis, a interface não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406 (Hercules). Interface em UI Toolkit.
- A interface não envia nem recebe pacotes: o conteúdo das barras pertence ao jogo, e a interface o mostra e repassa os pedidos do jogador.
- `0x0B20` (271 bytes): rotação (u8), aba (u16) e 38 entradas `{tipo u8, id u32, nível u16}`. `0x0B21` (13 bytes): aba, índice e entrada. Tipo 1 é skill; vazio é tudo zero.
- Na troca de mapa o servidor não reenvia as barras (`clif.cpp`, `connect_new`). A aba 0 vem sempre e a aba 1 só se tiver conteúdo.
- As versões 1 e 2 são as abas 0 e 1. Em cada uma, as 4 barras são os índices 0 a 35, 9 por barra, e os slots extras são os índices 36 e 37.
- Trocar de versão não envia nada: o Hercules não tem pacote para a versão atual.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
