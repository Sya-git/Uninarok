# SPEC-0042: Monstros e objetos 3D (Granny)

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0002](../0002-ro-import-foundation/spec.md) (importação), [SPEC-0006](../0006-rsw-map-scene/spec.md) (cena de mapa), [SPEC-0009](../0009-unit-display/spec.md) (exibição de unidades), [SPEC-0010](../0010-world-session/spec.md) (mundo), [SPEC-0011](../0011-combat/spec.md) (ataque, dano, morte), [SPEC-0021](../0021-world-interaction/spec.md) (cursor e nomes), [SPEC-0037](../0037-guild/spec.md) (emblema da guilda) |
| **Reference** | [GR2.MD](https://github.com/Duckwhale/RagnarokFileFormats/blob/master/GR2.MD) (pista sobre o formato) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Poucas unidades do Ragnarok são modelos 3D animados, e não sprites: o Emperium, os guardiões de castelo, a bandeira de guilda e o baú do tesouro. O cliente original os guarda no formato Granny (`.gr2`). Sem eles, a Guerra do Emperium não tem alvo nem defensores, e as bandeiras de prontera não aparecem.

## 2. Objetivos

1. Os modelos 3D do cliente original são importados e aparecem no mundo.
2. Eles se animam, são clicáveis e lutam como as outras unidades.
3. A bandeira mostra o emblema da guilda dona.

## 3. Fora de escopo

- Emblema de guilda (envio, download, cache) e regras de guilda e castelo: SPEC-0037.
- Barricadas, pedras guardiãs e outros objetos de guerra que o cliente desenha como sprite: SPEC-0009.
- Teleporte pelo clique na bandeira: é uma conversa com NPC (SPEC-0028).
- Sons próprios dos modelos 3D.
- Modelos Granny novos ou feitos pela comunidade.
- Ler Granny dentro do jogo: só o importador lê esses arquivos.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Uma verificação lista os modelos e animações Granny presentes nos dados de trabalho e os que faltam. Ela só lê. | O relatório nomeia cada modelo e animação, presente ou ausente. | Pendente |
| FR-2 | M | A importação converte cada modelo com malha, esqueleto, texturas e as animações dele, com um leitor próprio que só existe no importador, no menu e no relatório dos outros importadores. Um arquivo ruim gera um aviso e os demais seguem. | Os modelos do cliente são importados. Importar de novo não muda nada. | Pendente |
| FR-3 | M | Uma tabela editável liga cada job id ao modelo, como no cliente: bandeira (722), guardiões (1285 a 1287), Emperium (1288), baú (1324 a 1363) e os job ids extras que reusam esses modelos. | Trocar o modelo de um job id muda o que aparece, sem mudar código. | Pendente |
| FR-4 | M | A unidade desses job ids aparece como o modelo 3D na sua célula, sobre o chão, com tamanho, direção, textura e transparência do original. Aparece e some como as outras unidades. | `@monster 1288` mostra o Emperium igual ao cliente original, lado a lado. | Pendente |
| FR-5 | M | Parada, a unidade toca a animação de espera do modelo, em laço. | A bandeira tremula. | Pendente |
| FR-6 | M | Andando, o guardião toca a animação de caminhada e vira para a direção do movimento. | Um guardião que persegue o personagem anda sem deslizar parado. | Pendente |
| FR-7 | M | Ao atacar, toca a animação de ataque uma vez, no ritmo do ataque enviado pelo servidor. | Um guardião ataca e o número de dano sai no golpe. | Pendente |
| FR-8 | M | Ao sofrer dano, toca a animação de dano uma vez. | Bater num guardião ou num baú faz o modelo reagir. | Pendente |
| FR-9 | M | Ao morrer, toca a animação de morte uma vez e depois a unidade é removida. | Matar um guardião mostra a queda antes de ele sumir. | Pendente |
| FR-10 | M | Sem animação para uma ação, o modelo mantém a espera. O Emperium não tem animações de ação. | Bater no Emperium mostra o dano, sem erro nem aviso. | Pendente |
| FR-11 | M | A bandeira mostra o emblema da guilda dona. Sem guilda ou sem emblema, a área do emblema não aparece. A troca de dono atualiza a bandeira à vista. | Duas bandeiras de guildas diferentes mostram emblemas diferentes. | Pendente |
| FR-12 | M | O modelo aceita cursor, nome, clique e ataque como qualquer unidade. Nome, barra de HP e números ficam acima do topo do modelo. | Clicar em qualquer parte visível do Emperium o ataca. | Pendente |
| FR-13 | M | O modelo recebe a luz do mapa e se ordena em profundidade com o cenário e os sprites. | Um personagem atrás do Emperium fica coberto. Na frente, cobre o modelo. | Pendente |
| FR-14 | M | Um job id de modelo sem arquivo importado mostra um marcador visível e um aviso por modelo. A unidade continua clicável. | Sem o arquivo do baú, ele aparece como marcador e pode ser atacado. | Pendente |
| FR-15 | S | Um visualizador, só no editor, mostra cada modelo importado e toca cada animação dele, com um emblema de teste na bandeira. | Escolher o guardião e "ataque" toca a animação sem entrar no jogo. | Pendente |

## 5. Critérios de sucesso

- Num Hercules local, o responsável vê bandeiras em prontera, o Emperium, os três guardiões e um baú, e confirma o visual contra o cliente original.
- Com 8 bandeiras e 10 guardiões animando à vista, não há lixo de memória por frame.
- Os testes rodam sem servidor.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Os job ids, o emblema e a guilda da bandeira vêm do servidor.
- **Decisão:** a biblioteca GRF não lê Granny. Como exceção à regra de ler arquivos do RO só por ela, o importador tem um leitor próprio, escrito do zero a partir de documentação pública.
- **Restrição:** nenhum código derivado do SDK Granny vazado é portado nem consultado. Isso exclui o `granny-ro-js` e o que se baseia nele. Do roBrowserLegacy vêm só os fatos aqui registrados, não o leitor.
- Risco: a documentação pública pode não bastar para o Oodle0 ou para o codec de textura. Nesse caso o responsável decide antes de se usar outra fonte.
- O responsável extrai à mão as pastas `3dmob` (modelos) e `3dmob_bone` (animações). Hoje elas estão vazias nos dados de trabalho.
- Os modelos usam compressão Oodle0 e texturas embutidas, algumas em codec próprio do Granny (pista: roBrowserLegacy).
- Animações conhecidas (pista, confirmar nos arquivos): guardiões têm caminhada, ataque, dano e morte; baú tem dano e morte; Emperium e bandeira só a espera.
- Arquivos do Ragnarok são da Gravity: os dados originais e convertidos seguem a regra dos demais importados.
- Incerto, a confirmar no cliente original: se há sombra sob o modelo (o roBrowserLegacy não desenha) e se estes modelos têm sons.
- A tabela do FR-3 parte do roBrowserLegacy (só fatos). Ele cita ainda modelos para os job ids 1181 e 1284, que não desenha; a presença deles se confirma no FR-1.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
