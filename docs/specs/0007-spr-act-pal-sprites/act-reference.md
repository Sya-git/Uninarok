# Fatos de SPR, ACT e PAL (como lidos via GRF)

| | |
|---|---|
| **Pertence a** | [SPEC-0007](spec.md) (material de referência, normativo para o seu tópico) |
| **Status** | Final (levantamento de 2026-11-19; o mapeamento do GRF está em PLAN-0007 §4.1, as regras em §4.3) |
| **Conjunto de dados** | `Uninarok-client/Assets/Editor/GRF Resources~/data/sprite`, `data/palette` e `data/wav` (cliente LATAM) |
| **Método** | SPR/ACT lidos com GRF `Spr`/`Act` em uma ferramenta descartável sobre todas as categorias (até 1.500 arquivos cada); MD5 para arquivos duplicados. Nada faz parse de bytes manualmente. |

Status de cada afirmação: **Confirmed** (verificada nos dados), **Candidate** (consistente com os dados, ainda não verificada no visualizador de referência).

## 1. Ações — Confirmed

- Um ACT é uma lista de ações. Para sprites direcionais, **índice da ação = animação × 8 + direção**; o índice 8 é a animação 1 (walk) na direção 0.
- A direção é `UninarokDirection` ([UninarokPosition](../../data/UninarokPosition.md)): o sprite e a rede usam os mesmos valores (decisão do owner, 2026-11-19).
- O significado do número da animação depende da família do sprite: jogadores 13 animações, monstros 5 ou mais, NPCs geralmente 1. Veja [SpriteAction](../../data/SpriteAction.md).
- **Nem todo arquivo tem toda animação.** Contagens de ações encontradas: 104 (jogadores), 40, 48, 56, 64, 72 (monstros, homúnculos), 8 (NPCs), 1 (itens no chão) e contagens ímpares (10, 41, 47, 98, …). Uma contagem que não é múltiplo de 8 significa um sprite não direcional.

## 2. Ações duplicadas — Confirmed

- Dentro de um arquivo, cerca de **metade das ações são distintas**: monstros 48 %, NPCs 46 %, corpos 56 %, cabeças 56 %, capas 56 %, armas 17 %, escudos 15 %.
- Padrões típicos: monstros repetem pares de direções (0 = 1, 2 = 3, 4 = 5, 6 = 7); corpos de jogador têm 8 direções distintas para idle, walk e sit e pares para o resto; algumas animações (cabeça "freeze 2") usam uma imagem para as 8.
- Camadas espelhadas desenham um lado a partir do outro (a flag de espelhamento é usada em quase todo arquivo).

## 3. Frames e camadas — Confirmed

- Um frame tem **zero ou mais camadas**. Frames de várias camadas: 90 % dos monstros (até 10 camadas), 23 % dos NPCs, 58 % dos efeitos; partes de jogador têm uma (cabeças duas, veja abaixo).
- Cada camada: índice do sprite, tipo de imagem (indexada ou true-colour), offset X/Y em pixels, espelhamento, escala X/Y, rotação em graus, tonalização RGBA. Monstros usam rotação (74 %), escala (83 %) e tonalização (86 %); armas e escudos definem escala e tonalização em todo arquivo.
- **Campos da camada lidos via GRF** (campos públicos de `Layer`): `SpriteType` (0 = `Indexed8`, um frame de paleta; 1 = `Bgra32`, um frame true-colour), `SpriteIndex`, `OffsetX`, `OffsetY`, `Mirror`, `ScaleX`, `ScaleY`, `Rotation` (graus), `Color` (tonalização RGBA), `Width`, `Height`. Frame: `Layers`, `SoundId`, `Anchors` (`OffsetX`, `OffsetY`). Ação: `Frames`, `AnimationSpeed`.
- **`SpriteIndex` conta dentro do seu próprio tipo:** o tipo 0 indexa os frames indexados do SPR, o tipo 1 seus frames true-colour, cada um a partir de 0. Verificado em 8.800 arquivos: nenhum índice fora da lista do seu tipo.
- **`Width` e `Height` são derivados:** em toda camada verificada (3,5 milhões) são iguais ao tamanho da imagem para a qual a camada aponta. Não são armazenados.
- **Uso de paleta por tipo** (camadas que desenham algo, amostra de até 1.500 arquivos por pasta):

| Pasta | Arquivos só indexados | Arquivos só true-colour | Arquivos com ambos | Camadas indexadas | Camadas true-colour |
|---|---:|---:|---:|---:|---:|
| Monstros | 1.119 | 23 | 351 | 1.739.151 | 394.603 |
| NPCs | 1.222 | 18 | 42 | 279.756 | 25.913 |
| Efeitos | 151 | 63 | 10 | 23.201 | 4.203 |
| Headgears | 1.418 | 82 | 0 | 661.031 | 59.545 |
| Corpos, cabeças, armas | 1.474 | 23 | 0 | 217.298 | 2.200 |
| Itens no chão | 1.500 | 0 | 0 | 1.513 | 0 |
| Escudos | 1.319 | 0 | 0 | 63.408 | 0 |

  Todo frame indexado usa a paleta embutida no fim do seu SPR; um arquivo PAL externo (corpos, cabeças) substitui essa paleta.
- **Índice de sprite −1 = camada vazia** (não desenha nada). Toda cabeça (sua primeira camada), arma e escudo usa isso (frames em que o item está oculto).
- **Ações vazias são dados, não lacunas.** Armas e escudos sempre têm todas as 104 ações; onde o item está oculto, todo frame é vazio. Proporção de ações totalmente vazias por animação (amostra de 164–400 arquivos):

| Animação | 0 idle | 1 walk | 2 sit | 3 pick | 4 standby | 5 atk1 | 6 hurt | 7 frz1 | 8 dead | 9 frz2 | 10 atk2 | 11 atk3 | 12 cast |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Armas (swordman, knight) | 100 % | 100 % | 99–100 % | 99–100 % | 12 % | 100 % | 100 % | 100 % | 100 % | 100 % | 18–19 % | 80–81 % | 100 % |
| Escudos | 100 % | 100 % | 100 % | 100 % | 0 % | 98 % | 100 % | 100 % | 100 % | 100 % | 100 % | 100 % | 100 % |
| Headgears | 2–10 % em toda animação |||||||||||||
| Capas, monstros | nenhuma |||||||||||||

- Algumas ações são apenas **parcialmente** vazias (o item desaparece em alguns frames de um ataque): 268–428 dessas ações por pasta de job de armas, 754 em 400 headgears, 468 em 400 monstros.
- **Âncoras:** partes de jogador carregam uma âncora por frame (corpo: onde a cabeça se prende; cabeça e equipamento: seu próprio ponto de fixação). Monstros 5 %, NPCs 2 %.
- **Eventos:** um frame pode nomear um evento da lista de eventos do arquivo: `atk` (momento do golpe) ou um som `.wav`. Exemplo: `poring.act` tem `poring_move.wav` em walk, `poring_attack.wav` em attack, `poring_damage.wav` em hurt, `poring_die.wav` em die.
- **Frames true-colour (BGRA):** 26 % dos monstros, 6 % dos NPCs, 7 % dos headgears, 33 % dos efeitos; nenhum em corpos, cabeças, capas, escudos.
- **Versões:** 2.1, 2.3, 2.4, 2.5 (2.5 é 78–100 % de cada categoria).

## 4. Tempo — Confirmed

- O GRF expõe `Action.AnimationSpeed` e `Action.Interval`; em toda ação **`Interval` (ms) = `AnimationSpeed` × 25** (4 → 100 ms, 2.5 → 62 ms, 1 → 25 ms). Um valor; `Interval` é derivado.
- `AnimationSpeed` é um **fator de atraso do frame**: um valor maior é uma animação **mais lenta** (4 = 100 ms por frame).
- Valores comuns: 4 (todas as categorias), 3, 2, 2.5, 1, 8.
- Escalar a animação de walk pela velocidade de movimento da unidade pertence à spec de movimento/exibição.

## 5. SPR e paletas — Confirmed

- Um SPR contém frames indexados (uma paleta de 256 cores por arquivo) e, em alguns arquivos, frames true-colour. O índice 0 é o fundo transparente.
- **Arquivos SPR idênticos são comuns** entre pastas: capas 60.438 SPR → 294 distintos, escudos 1.320 → 29, headgears 4.812 → 2.830, monstros 1.493 → 1.322.
- Um ACT pode **não ter SPR próprio** e usar a folha de outro arquivo (20.901 ACT de capa usam a folha raiz da sua pasta). O arquivo ACT não nomeia seu SPR (§6): o pareamento é decidido por quem pede a conversão.
- Um arquivo PAL é uma tabela de 256 cores que substitui a paleta do SPR; o índice 0 continua transparente. Existem paletas para corpos (cor da roupa) e cabeças (cor do cabelo).

## 6. Vínculo ACT ↔ SPR — Confirmed

- Um arquivo ACT **não contém referência a um SPR** (nem nome de arquivo, nem hash). O `Act.Sprite` do GRF é um vínculo em memória definido pelo chamador (`new Act(actData, sprData)` ou `SetSprite`); carregar apenas o ACT (`new Act(actData)`) dá um `Spr` vazio com 0 imagens.
- O cliente pareia arquivos por nome (mesma pasta e mesmo nome base), com regras por categoria para folhas compartilhadas (capas, doram).
- Alguns ACT contêm texto `.spr` solto em bytes não usados (por exemplo `아이템/book_of_sorcery.act`, `몬스터/ep19_hallucigenia.act`): restos da ferramenta de autoria, não lidos pelo GRF e não uma referência.

## 7. Eventos de som → `data/wav` — Confirmed

- Nomes de evento terminados em `.wav` são nomes de arquivo relativos a `data/wav/` (nenhuma subpasta em nenhum nome de evento).
- Verificado em 25.422 ACT (todas as categorias exceto capas): 1.849 nomes de evento distintos, **1.845 encontrados** em `data/wav`; ausente: `spore_move.wav`; nomes que não são som além de `atk`: `a`, `atk.txt` (erros de digitação, ignorados).
- `data/wav` contém 2.990 arquivos WAV (mais as subpastas `effect/…` para skills, não usadas por eventos de ACT).
