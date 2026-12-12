# SPEC-0039: Companheiros (pets, homúnculo e mercenário)

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0028](../0028-npc-dialog/spec.md) (conversa com NPCs), [SPEC-0026](../0026-inventory-window/spec.md) (inventário, tooltip), [SPEC-0022](../0022-chat/spec.md) (mensagens, balões, emotes), [SPEC-0020](../0020-hotbar/spec.md) (barra de atalhos), [SPEC-0019](../0019-skill-ui/spec.md) (skills na interface), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0015](../0015-skills/spec.md) (uso de skills), [SPEC-0011](../0011-combat/spec.md) (combate), [SPEC-0009](../0009-unit-display/spec.md) (unidades no mundo), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O jogador pode ter companheiros. O **pet** é um monstro domesticado que anda ao lado, come, fala, dá bônus e, quando leal, pode evoluir para outra espécie. O **homúnculo** é a criatura do Alquimista, que luta, usa skills e precisa de comida. O **mercenário** é um lutador contratado por tempo limitado.

## 2. Objetivos

1. O jogador captura, choca, cuida e evolui um pet.
2. O jogador cuida do homúnculo e comanda homúnculo e mercenário em combate.
3. Homúnculo e mercenário acompanham e ajudam sem comando a cada passo.

## 3. Fora de escopo

- IA configurável por scripts Lua (`/hoai`, `/merai`, pasta `USER_AI`, `/traceai`). O cliente original permite; aqui a IA é fixa e simples (decisão registrada).
- Skills de invocar, repousar, ressuscitar e evoluir o homúnculo (são skills e itens comuns).
- Homúnculo S além do que a janela e as listas já mostram.
- Espíritos elementais.
- Ranking e missões de domesticação.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

Janelas seguem a SPEC-0018 e usam as imagens do cliente original. Ações que não podem ser desfeitas pedem confirmação. Recusa do servidor não muda nada e mostra o motivo quando ele é enviado.

### Pets

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Usar um item de domesticação mostra um cursor de alvo. Clicar no monstro abre a roleta de captura; o botão tenta, e ela mostra sucesso ou falha. | Com uma Maçã Verde num Poring, o sucesso entrega o ovo; a falha gasta só a isca. | Pendente |
| FR-2 | M | Usar a incubadora abre a lista de ovos. Escolher um choca o pet; cancelar não faz nada. Onde pets são proibidos, o aviso do servidor aparece. | Após escolher o ovo, o pet aparece ao lado do personagem. | Pendente |
| FR-3 | M | `Alt+J` abre a janela do pet: nome, nível, fome, intimidade (por extenso), acessório e a ilustração. Ela se atualiza sozinha e fecha quando não há pet. | A fome muda na janela aberta sem reabrir. | Pendente |
| FR-4 | M | Botão direito no próprio pet abre um menu: ver informações, alimentar, brincar, devolver ao ovo e, se houver, retirar acessório. A janela oferece os mesmos comandos. | "Brincar" faz o pet se exibir. | Pendente |
| FR-5 | M | Alimentar pede confirmação e gasta uma comida. Sem a comida, o aviso diz qual falta. | Sem Suco de Maçã, o aviso cita o item. | Pendente |
| FR-6 | M | Devolver ao ovo remove o pet; o ovo fica no inventário. | O pet some e pode ser chocado de novo. | Pendente |
| FR-7 | M | O nome pode ser trocado na janela, com confirmação de que é uma vez só. Depois o campo fica travado. Nome recusado mostra aviso. | Após renomear, o novo nome aparece sobre o pet. | Pendente |
| FR-8 | M | Usar o acessório certo com o pet fora o equipa. Ele aparece no pet e na janela; retirar devolve ao inventário. | O acessório do Poring muda o visual dele para quem está perto. | Pendente |
| FR-9 | M | O pet fala e faz emotes conforme a situação (comer, caçar, perigo, morte do dono, parado, subir de nível, entrar no jogo), a fome e a intimidade, com os textos do cliente original. Os demais veem. | Alimentar um pet leal mostra uma fala e um emote; outro jogador os vê. | Pendente |
| FR-10 | S | Uma opção liga a alimentação automática, quando o pet permite. O estado é guardado no servidor e cada refeição gera um aviso. | Ligada, o pet come sozinho e o aviso mostra quanto resta. | Pendente |
| FR-25 | M | A janela do pet de uma espécie que evolui tem o botão de evolução. Ele abre a janela de evolução, com os destinos possíveis e, para cada um, os itens exigidos: ícone, nome, quantidade pedida e quantidade que o jogador tem. | Com um Poring, a janela mostra o Mastering e os itens do servidor, e o que falta aparece destacado. | Pendente |
| FR-26 | M | Evoluir pede confirmação. O pedido só é enviado com o pet fora do ovo, com intimidade leal, sem acessório e com todos os itens nas quantidades exigidas. Senão, o aviso do cliente original diz o motivo e nada muda. | Com um pet não leal ou com acessório, ou faltando um item, aparece o aviso e nenhum item é gasto. | Pendente |
| FR-27 | M | No sucesso, os itens são gastos e o pet passa a ser da nova espécie, com a intimidade inicial dela. O cliente mostra o resultado que o servidor enviar (pet já evoluído ao lado ou ovo novo no inventário) e fecha a janela de evolução. A falha mostra o motivo. | Evoluir um Poring leal entrega um Mastering, ao lado do personagem ou no ovo, e os itens saem do inventário. | Pendente |

### Homúnculo e mercenário

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-11 | M | `Alt+R` abre a janela do homúnculo: nome, nível, HP, SP, EXP, fome, intimidade (por extenso), `Atk`, `Matk`, `Hit`, `Critical`, `Def`, `Mdef`, `Flee`, `Aspd` e pontos de skill. Ela se atualiza sozinha. | Levar dano baixa o HP na janela aberta. | Pendente |
| FR-12 | M | A janela tem Alimentar (com confirmação) e Apagar (com confirmação e aviso de perda definitiva). | Apagar remove o homúnculo; cancelar não muda nada. | Pendente |
| FR-13 | M | O homúnculo pode ser renomeado uma vez, com confirmação. | Após renomear, o campo fica travado e o nome novo aparece no mundo. | Pendente |
| FR-14 | S | O cliente avisa quando o homúnculo está passando fome. Uma opção liga a alimentação automática, guardada no servidor. | Com fome crítica, aparece o aviso do cliente original. | Pendente |
| FR-15 | M | `Ctrl+R` abre a janela do mercenário: nome, nível, HP, SP, os mesmos atributos de combate, tempo restante do contrato, abates e lealdade. Ela tem o botão Dispensar, com confirmação. | O tempo restante diminui. Dispensar remove o mercenário. | Pendente |
| FR-16 | M | Fim de contrato, morte, dispensa e fuga mostram o aviso correspondente e fecham as janelas. | Ao fim do tempo aparece o aviso de contrato encerrado. | Pendente |
| FR-17 | M | Cada um tem a sua lista de skills, aberta pela janela, com nível e custo de SP. No homúnculo, pontos disponíveis permitem subir o nível. | Gastar um ponto sobe a skill e baixa o saldo. | Pendente |
| FR-18 | M | A skill é usada por duplo clique na lista, escolhendo o alvo quando preciso. Quem a executa é o companheiro. | A skill de cura do Lif mostra o cursor de alvo e o efeito sai dele. | Pendente |
| FR-19 | S | Skills de companheiro podem ir para a barra de atalhos. Sem o companheiro presente, o slot não faz nada. | A tecla do slot usa a skill com a lista fechada. | Pendente |
| FR-20 | M | O próprio homúnculo e o próprio mercenário mostram barras de HP e SP sob eles. | A barra baixa quando ele apanha. | Pendente |
| FR-21 | M | Comandos do homúnculo: `Alt`+botão direito no chão o move; em um monstro o marca; `Alt`+duplo botão direito manda atacar. | Ele anda até a célula clicada e ataca o monstro indicado. O personagem não se move. | Pendente |
| FR-22 | M | Comandos do mercenário: o mesmo do FR-21, com o botão esquerdo. Com os dois presentes, cada comando atinge só o seu. | `Alt`+clique esquerdo no chão move o mercenário e não o homúnculo. | Pendente |
| FR-23 | M | `Alt+T` (homúnculo) e `Ctrl+T` (mercenário) alternam o modo de espera: ele cancela o que fazia, volta ao dono e não ataca. | Em espera, um monstro atacando o dono é ignorado. | Pendente |
| FR-24 | M | IA fixa, fora da espera: segue o dono; volta quando fica longe; cumpre o último comando. Ajuda e revida sozinho: ataca o monstro que o dono ataca ou que ataca o dono ou ele. Vale para o homúnculo e o mercenário. Não começa lutas nem usa skills sozinho. | Andar pelo campo sem atacar não inicia lutas. Atacar um monstro faz o companheiro ajudar. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador captura, choca, alimenta, renomeia, evolui e devolve um pet; um Alquimista luta com o homúnculo, sobe uma skill e o alimenta; um mercenário é contratado, comandado e dispensado.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janelas abertas e a IA rodando não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Captura, fome, intimidade, contrato, lealdade e efeitos de skill são do servidor. O movimento e o ataque de homúnculo e mercenário são pedidos pelo cliente; por isso a IA (FR-24) roda no cliente.
- **Decisão:** não há IA em Lua configurável. O original permite; o custo não se justifica agora.
- **Decisão:** o homúnculo ajuda e revida sozinho (FR-24), embora o iRO, desde 2020, só o faça atacar sob comando.
- Evolução (FR-25 a FR-27): o servidor não envia as receitas. O original as lê de um arquivo do cliente; aqui elas são geradas do banco de pets do servidor local, para não divergirem. Mudou no servidor, gera de novo. O servidor confere intimidade, itens e receita.
- Evolução no Hercules: o pet volta para um ovo novo da nova espécie, com o nome padrão, e é preciso chocá-lo de novo. Ele não recusa pet com acessório (que se perderia) e pode gastar parte dos itens se faltar quantidade: por isso o cliente barra antes (FR-26).
- Evolução no rAthena: o pet evolui sem voltar ao ovo, mantém o nome se já foi renomeado, recusa pet com acessório e tem uma opção que desliga a evolução (ligada por padrão). As listas de evolução dos dois servidores são diferentes.
- Os textos de fala do pet (FR-9) são dados do cliente que não estão na pasta extraída; o responsável os fornece.
- Atalhos e comandos vêm do iRO wiki, que se contradiz em parte (botão do mercenário, clique simples ou duplo, `Alt+T`); o responsável os confirma no jogo.
- Sem capturas das janelas (inclusive a de evolução); o conteúdo vem do iRO wiki, do roBrowserLegacy e das imagens do cliente.
- No editor do Unity, atalhos com `Alt` podem abrir menus (ver BACKLOG); em build funcionam.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
