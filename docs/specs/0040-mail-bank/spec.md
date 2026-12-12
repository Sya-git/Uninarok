# SPEC-0040: Correio e banco

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0022](../0022-chat/spec.md) (mensagens do servidor), [SPEC-0026](../0026-inventory-window/spec.md) (inventário, caixa de quantidade, tooltip, descrição), [SPEC-0031](../0031-party-friends-window/spec.md) (menu do jogador, amigos), [SPEC-0025](../0025-basic-info-window/spec.md) (menu de botões, zeny), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O Rodex é o correio do jogo: o jogador manda texto, itens e zeny a outro personagem, mesmo desconectado, e recebe prêmios do sistema. O banco guarda zeny fora do personagem.

## 2. Objetivos

1. O jogador recebe, lê e retira o que vem pelo correio.
2. O jogador envia mensagens, itens e zeny.
3. O jogador deposita e saca zeny.

## 3. Fora de escopo

- O correio antigo (anterior ao Rodex) e o leilão.
- Devolver uma carta à mão (o Hercules só devolve as vencidas).
- Armazém (SPEC-0030) e troca (SPEC-0036).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

### Caixa e leitura

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Com carta nova, inclusive ao entrar no jogo, aparecem um ícone de aviso junto ao minimapa e a mensagem do servidor. Clicar no ícone abre a caixa. | Receber uma carta de outro cliente mostra o ícone. | Pendente |
| FR-2 | M | O botão de correio do menu (SPEC-0025) abre e fecha a caixa. Ela segue a SPEC-0018 e usa as imagens do cliente original. | O botão abre a caixa; o `Esc` a fecha. | Pendente |
| FR-3 | M | A caixa tem abas de cartas de personagem, de conta e devolvidas. Cada linha mostra lida ou nova, título, remetente, tipo de anexo e prazo. São 6 por página, com anterior e próxima. | Com 8 cartas há duas páginas. | Pendente |
| FR-4 | M | Um botão atualiza a lista. | Uma carta enviada com a caixa aberta aparece ao atualizar. | Pendente |
| FR-5 | S | O jogador busca cartas por título ou remetente. | Buscar um nome mostra só as cartas dele. | Pendente |
| FR-6 | M | Clicar numa carta a abre ao lado: remetente, título, texto, zeny e itens, com tooltip e descrição como no inventário. Ela passa a lida. | A carta aberta perde a marca de nova, também após reentrar. | Pendente |
| FR-7 | M | O jogador retira o zeny e os itens por botões separados. Falha (peso, espaço ou limite de zeny) mostra o motivo, e o anexo fica na carta. | Retirar itens acima do peso mostra o aviso e nada muda. | Pendente |
| FR-8 | M | Apagar pede confirmação. Carta com anexo não retirado não pode ser apagada. | Tentar apagar carta com zeny mostra um aviso. | Pendente |
| FR-9 | S | Há "receber tudo" e "apagar tudo", com confirmação. "Apagar tudo" pula as cartas com anexo. | "Receber tudo" em 3 cartas leva os anexos ao personagem. | Pendente |

### Escrever

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-10 | M | O jogador escreve pelo botão da caixa ou responde a uma carta, com o destinatário preenchido. | Responder abre a escrita com o nome do remetente. | Pendente |
| FR-11 | M | O botão de conferir mostra o nível e a classe do destinatário. Só dá para enviar depois de conferido. Mudar o nome exige conferir de novo. | Um nome que não existe mostra um aviso. | Pendente |
| FR-12 | M | A carta tem título de 4 a 24 caracteres e texto de até 500, com acentos. Digitar não aciona atalhos. | Um título de 2 caracteres não é enviado. | Pendente |
| FR-13 | M | O jogador anexa itens arrastando do inventário, até 5, com caixa de quantidade em pilhas. A janela mostra o peso anexado e o limite de 2000. Arrastar de volta retira o anexo. | Um sexto item diferente é recusado com aviso. | Pendente |
| FR-14 | M | Item que o servidor não deixa enviar mostra um aviso e não é anexado. | Um item preso ao personagem é recusado. | Pendente |
| FR-15 | M | O jogador anexa zeny. A janela mostra a taxa (2500 z por item anexado mais 2% do zeny) e destaca quando o zeny não basta. | Enviar 100.000 z e 1 item mostra taxa de 4.500 z. | Pendente |
| FR-16 | M | Enviar com sucesso avisa, fecha a escrita e tira itens, zeny e taxa. A falha mostra o motivo, e nada é perdido. | O destinatário recebe exatamente o que foi anexado. | Pendente |
| FR-17 | M | Cancelar, fechar, trocar de mapa ou morrer descarta a carta, e os anexos continuam com o jogador. | Após cancelar, o item segue no inventário. | Pendente |
| FR-18 | S | Usar, equipar ou largar um item enquanto escreve fecha a escrita, com aviso. | Beber uma poção pela barra fecha a escrita. | Pendente |
| FR-19 | S | O menu do jogador (SPEC-0031 FR-9) e a lista de amigos ganham "enviar correio". | A escrita abre com o nome preenchido. | Pendente |

### Banco

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-20 | M | `Ctrl+B`, o botão de banco do menu e um NPC que abre o banco mostram a janela, com o zeny depositado e o zeny na mão. Ela usa as imagens do cliente original. | Os valores batem com o servidor, com separador de milhar. | Pendente |
| FR-21 | M | O jogador digita um valor ou usa os botões de somar e subtrair 1, somar 100 mil, 1 milhão, 10 milhões e máximo. | Dois cliques em 1 milhão mostram 2.000.000. | Pendente |
| FR-22 | M | `Depositar` e `Sacar` movem o valor, e os dois saldos mudam na hora. | Depositar 1.000 z reduz o zeny da janela de informações. | Pendente |
| FR-23 | M | Valor vazio, zero, acima do saldo ou acima do limite mostra o motivo, e nada muda. Banco desligado no servidor mostra um aviso. | Sacar mais que o depositado mostra o aviso. | Pendente |
| FR-24 | M | X e `Esc` fecham o banco. Ele fecha também na troca de mapa e ao morrer. | Após teleportar, a janela não está aberta. | Pendente |

## 5. Critérios de sucesso

- Com dois personagens num Hercules local, em build de release: enviar item e zeny, receber o aviso, retirar, responder, apagar; depositar e sacar. Zeny e inventário batem com o servidor.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janelas abertas e paradas não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Regras do Hercules: até 5 itens, peso 2000, 100 envios por dia, validade de 15 dias, mais 15 para o remetente retirar o que voltou. O banco guarda até 2.147.483.647 z. O servidor recusa o correio durante troca, vendinha, morte e, para escrever, conversa com NPC.
- O cliente original LATAM indica peso 4000 e 300 envios; vale o servidor.
- Os limites do título (FR-12) vêm da iRO wiki e das mensagens do cliente; o Hercules aceita até 40 bytes.
- FR-9, FR-18 e as 6 linhas por página vêm do roBrowserLegacy, das mensagens e das imagens do cliente. O responsável confirma no jogo.
- Não foi achado atalho de teclado para o correio no cliente original.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
