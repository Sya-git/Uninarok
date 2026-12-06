# SPEC-0018: UI de skills

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-06 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0015](../0015-skills/spec.md) (lista de skills, uso, delays), [SPEC-0014](../0014-skill-data/spec.md) (catálogo), [SPEC-0010](../0010-world-session/spec.md) (sessão, input, cursor), [SPEC-0008](../0008-sprite-catalog/spec.md) (ícones), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Por quê

A SPEC-0015 deixou a UI de skills fora de escopo: em build de release ninguém aprende nem usa uma skill, porque só a janela dev e `/skill` chamam o uso. Esta spec dá ao jogador a janela de skills e a barra de atalhos, com os atalhos guardados no servidor.

## 2. Objetivos

1. O jogador vê suas skills, aprende com os pontos que tem e as usa, tudo em build de release.
2. Os atalhos de skill sobrevivem a trocar de mapa e de sessão, guardados no servidor.

## 3. Fora de escopo

- Regras de uso, alcance, delay e recusa: SPEC-0015. Dados e ícones: SPEC-0014 e SPEC-0008. Esta spec só os usa.
- Itens na barra (entradas de item recebidas do servidor são preservadas, não mostradas), segunda aba e rotação de linha da barra.
- Árvore de pré-requisitos desenhada como no cliente original, descrição e tooltip de skills (a SPEC-0014 não tem descrições), skills de outros jogadores, homúnculo, buffs e status, chat.
- A janela e os comandos dev da SPEC-0015 continuam como estão.

## 4. Requisitos

Prioridade: **M** = deve, **S** = deveria.

| ID | Pri | Requisito | Aceitação |
|---|---|---|---|
| FR-1 | M | **Pontos de skill:** o cliente mantém os pontos de skill restantes do personagem como o servidor os envia (na entrada no jogo e a cada mudança), sem calculá-los. | Após aprender uma skill, o valor mostrado é igual ao de `@stats` do servidor. |
| FR-2 | M | **Janela de skills:** `Alt+S` e um botão fecham/abrem a janela, que lista em uma lista simples (sem árvore) as skills do job e da cadeia `Parent` (como a janela dev da SPEC-0015): ícone, nome, nível aprendido (ou vazio se 0), SP e os pontos restantes no topo. Passivas e skills sem nível aparecem sem ação de uso. Atualiza quando a lista de skills ou o job muda. | Um swordsman novo vê as skills de novice e de swordsman; aprender Bash atualiza nível e pontos sem reabrir; uma passiva não tem ação de uso. |
| FR-3 | M | **Aprender:** cada linha `Upgradable` mostra o botão `+` habilitado enquanto há ponto de skill; o clique envia `UPGRADE_SKILL` (`0x0112`) uma vez. Sem ponto ou sem `Upgradable`, o botão fica desabilitado. O nível só muda quando o servidor responde. | Com 0 pontos todos os `+` estão desabilitados; com 1 ponto, um clique em Bash envia um pedido e o nível sobe só na resposta. |
| FR-4 | M | **Usar pela janela:** duplo clique em uma linha aprendida e ativa chama o uso do FR-2 da SPEC-0015 no nível aprendido (self-target imediato, alvo arma o cursor). A recusa já é mostrada pela SPEC-0015. | Duplo clique em Endure usa sem mudar o cursor; em Fire Bolt arma o cursor de alvo. |
| FR-5 | M | **Barra de atalhos:** uma barra de 9 slots (primeira linha da aba 0) sempre visível no jogo, cada slot com atalho `F1`-`F9`, ícone, nível aprendido da skill e feedback de estado: em delay ou cooldown (SPEC-0015), SP insuficiente e skill não mais aprendida aparecem distintos de um slot normal. O clique no slot ou a tecla usa a skill como no FR-4. Slot vazio não faz nada. | `F1` com Bash no slot 1 usa Bash; durante o delay o slot aparece em delay e o uso é recusado pela SPEC-0015; com SP abaixo do custo aparece como sem SP. |
| FR-6 | M | **Montar a barra:** arrastar uma linha da janela para um slot o preenche (substituindo o anterior); arrastar de um slot para outro troca; arrastar um slot para fora da barra ou clicar nele com o botão direito o esvazia. Só skills são aceitas. | Arrastar Bash para o slot 3 mostra Bash no slot 3; arrastar para fora o esvazia; arrastar uma passiva é recusado. |
| FR-7 | M | **Persistência no servidor:** a lista de atalhos vem do servidor na entrada no jogo (`ZC_SHORTCUT_KEY_LIST` `0x0B20`, 271 bytes, aba + 38 entradas `{tipo u8, id u32, nível u16}`, PACKETVER 20220406) e cada mudança de slot envia `CZ_SHORTCUT_KEY_CHANGE2` (`0x0B21`, 13 bytes: aba, índice, entrada) só para o slot alterado, com aba 0 e skill (`tipo 1`, id, nível aprendido) ou vazio (`tipo 0`, id 0, nível 0). Entradas de item e as outras abas são mantidas sem alteração. Sobre pacotes recebidos, o cliente não presume que o servidor tenha salvo: mostra o que ele enviou. | Montar a barra, trocar de mapa e reentrar mostra os mesmos slots; uma entrada de item recebida no índice 20 não é alterada nem enviada de volta; `0x0B20` e `0x0B21` decodificam com os tamanhos acima. |
| FR-8 | M | **Input:** `Alt+S` e `F1`-`F9` são ignorados fora do jogo (login, personagem, carregamento) e não disparam o andar, o cursor de ataque nem os atalhos dev (F7 etc.) já existentes. Clique na janela ou na barra não conta como clique no mundo. | Clicar num slot não anda o personagem; `F7` continua abrindo o HUD dev. |
| FR-9 | M | **UI Toolkit e custo:** a janela e a barra são UI Toolkit, com ícones e nomes vindos do catálogo. A atualização por frame (estados dos slots) não aloca; a lista da janela só é reconstruída quando a lista de skills, o job ou os pontos mudam. | Captura do profiler com a barra cheia e a janela aberta mostra 0 B de GC por frame fora das reconstruções. |

## 5. Critérios de sucesso

- Em um Hercules local, em build de release: um novice sobe de nível, aprende skills pela janela, monta a barra, usa Bash com `F1` e Endure por clique, troca de mapa e reentra com a barra igual.
- Nenhum código novo é somente dev, e a janela e `/skill` da SPEC-0015 continuam presentes só em dev.
- Testes offline cobrem pontos de skill, linhas da janela, regra do botão `+`, estado dos slots, montagem da barra e codificação e decodificação de `0x0B20` e `0x0B21` com sessão gravada.
- O responsável confirma o visual no jogo por screenshots em `evidence/`.

## 6. Premissas e restrições

- PACKETVER 20220406 usa o par `0x0B20`/`0x0B21` (`packets_struct.h`, ramo `>= 20190522`); `0x0B22` (rotação de linha) fica fora de escopo. O servidor envia a lista ao entrar no mapa (`clif.cpp`, `hotkeysAll`), com a aba 0 sempre e a aba 1 só se tiver conteúdo.
- Os pontos de skill chegam pelo parâmetro de personagem de pontos de skill do servidor, já usado para o SP; o plano confere o id e o tratamento.
- UI do jogo em UI Toolkit, como as views existentes. Teclas padrão (`Alt+S`, `F1`-`F9`) fixas; remapear fica fora de escopo.
- Pacotes novos documentados em `docs/specs/0001-networking-core/Packets` na mesma mudança.

## 7. Perguntas em aberto

Nenhuma.

## 8. Revisões
<!-- Só após a primeira aprovação. Uma linha por revisão; ids de FR nunca são renumerados. -->
| Date | Change | FRs affected |
|---|---|---|
