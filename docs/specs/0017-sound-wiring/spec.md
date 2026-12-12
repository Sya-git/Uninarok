# SPEC-0017: Sons de unidades e de combate

| | |
|---|---|
| **Status** | Implementing |
| **Created** | 2026-11-30 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0007](../0007-spr-act-pal-sprites/spec.md) (animações), [SPEC-0008](../0008-sprite-catalog/spec.md) (importação de tabelas), [SPEC-0009](../0009-unit-display/spec.md) (unidades), [SPEC-0011](../0011-combat/spec.md) (golpes e números de dano), [SPEC-0013](../0013-audio/spec.md) (sons) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Unidades e combate são mudos. As animações já nomeiam seus sons, e o cliente tem uma tabela com o som de acerto de cada arma. Falta tocá-los.

## 2. Objetivos

1. As unidades são ouvidas andando, atacando, sofrendo dano e morrendo.
2. Um golpe que causa dano soa conforme a arma do atacante.

## 3. Fora de escopo

- Música e som ambiente do mapa: SPEC-0016.
- Sons de skill e de efeito: já feitos pelas SPEC-0014 e SPEC-0015.
- Pacote de som do servidor e sons de interface.
- Ferramentas de desenvolvimento novas.

## 4. Requisitos

**M** = deve, **S** = deveria. "Unidade" é jogador, monstro, NPC, homúnculo ou mercenário.

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Quando a animação de uma unidade entra em um quadro que nomeia um wav, o som toca na unidade, na categoria de volume das unidades. Vale para todas as partes desenhadas (corpo, arma, escudo, garment, headgear). Sons iguais no mesmo instante são ouvidos como um só. Nomes que não são wav (como `atk`) não são sons. Um wav ausente dos dados fica em silêncio, sem erro. | Um poring é ouvido andando, atacando, sofrendo dano e morrendo. Um golpe cujo som está no corpo e na arma é ouvido uma vez. |
| FR-2 | M | O som toca uma vez a cada entrada no quadro, inclusive a cada volta de um loop. Um quadro pulado por uma reprodução rápida também toca o seu. Virar a unidade ou a câmera, trocar o visual ou ficar parado no último quadro não repete o som. | Três ciclos de caminhada dão três sons. Um ataque acelerado não perde o som. Girar a câmera não acrescenta nenhum. |
| FR-3 | M | Os sons de uma unidade carregam junto com ela, sem atrasar sua aparição. São liberados na troca de mapa. | A unidade aparece mesmo com os sons ainda carregando. Após um warp, os sons das unidades do mapa anterior não estão mais carregados. |
| FR-4 | M | A tabela tipo de arma → som de acerto do cliente (`WeaponHitWaveNameTable`, em `data/luafiles514/lua files/datainfo/weapontable.lub`) é importada para uma tabela editável. A mão nua não usa o som dessa tabela: a cada acerto, toca um entre `_hit_fist1.wav` e `_hit_fist4.wav`, sorteado. Há uma linha para atacantes que não são jogadores, vazia por padrão. As edições do responsável sobrevivem a uma reimportação. Os sons da tabela ficam sempre carregados. | Trocar o som de uma linha muda o que se ouve, sem mudar código, e a troca continua após reimportar. O primeiro acerto após um warp já é ouvido. Vários socos seguidos não repetem sempre o mesmo som. |
| FR-5 | M | Quando surge cada número de dano maior que zero de um ataque normal, o som de acerto do atacante toca no alvo, na categoria das unidades: um som por número. Números de dano de skills não tocam o som de acerto. Os números da primeira mão usam o tipo da arma direita; o da segunda mão, o tipo da própria arma esquerda. Se uma das mãos está sem arma (como no katar), os dois usam o tipo da arma que existe. Quem não é jogador usa a sua linha. Miss, lucky dodge, dano zero e linha vazia são silenciosos. | Uma flecha soa quando o número aparece, não no disparo. Um golpe com duas armas soa conforme cada uma. Um miss não tem som de acerto, nem o dano de uma skill. Um monstro só tem som de acerto se a sua linha for preenchida. |
| FR-6 | M | Quando um jogador sem arma começa um ataque normal, `attack_fist.wav` toca no atacante, na categoria das unidades, acertando ou errando. O som é editável na tabela de FR-4 e sobrevive a uma reimportação. Ataques com arma, de skill ou de quem não é jogador não o tocam. | Um soco que erra é ouvido. Um soco que acerta dá o som do golpe e depois o do acerto. Atacar com uma espada não toca o som de soco. |

## 5. Critérios de sucesso

- Num Hercules local, em prt_fild08, uma luta com um poring tem sons de movimento, ataque, acerto, dano e morte. O responsável confirma de ouvido.
- Os sons de animação e de acerto não geram lixo de memória por frame.
- Os testes rodam sem servidor e sem dispositivo de áudio, e sem erros.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406 (Hercules). Nenhum pacote novo.
- A importação de animações já guarda o nome do evento de cada quadro. Hoje só o do corpo é avisado, ninguém o escuta, e um quadro pulado não avisa nada.
- Têm evento `.wav` 1084 dos 1398 monstros importados. Corpos, armas, escudos e garments também têm (repetem sons de ataque); quase nenhum headgear tem.
- Os 106.412 ACT dos dados de trabalho só nomeiam sons `.wav`. Os outros nomes são `atk` e erros de digitação (`a`, `atk.txt`).
- A tabela de sons de acerto ainda não é importada.
- Os nomes são resolvidos pelo catálogo da SPEC-0013. Sabe-se que `spore_move.wav` falta nos dados.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
| 2026-12-08 | Mão sem arma usa o tipo da arma que existe (katar). | FR-5 |
| 2026-12-08 | Mão nua sorteia entre os quatro sons de soco. | FR-4 |
| 2026-12-08 | Som do golpe de mão vazia. | FR-6 |
