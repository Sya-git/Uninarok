# Parâmetros das partes de efeito (`part`, `ring`, `spr`)

Referência normativa da SPEC-0012 (FR-12, FR-13). Lista todo parâmetro presente no `effects.txt` do rustnarok-client (commit `5f860af`), inclusive os que o cabeçalho do arquivo não explica. Mudou o significado no código, muda aqui no mesmo commit.

**Coluna Pista:** `R` = o rustnarok lê o parâmetro. `B` = o rustnarok **ignora**; o significado vem do renderizador do roBrowserLegacy (GPL v3; só o fato, nenhum código). Os dois são pistas, não o client original: o owner confirma o visual.

## Entidades

Um efeito é iniciado com uma **âncora** (a entidade ou célula onde ele acontece: em geral o alvo; o conjurador nos efeitos "no conjurador") e, quando existe, a **outra entidade** (a outra ponta de um trajeto), além do número de golpes. O rustnarok **não desenha** as linhas com `toSrc` ou `fromSrc`, porque não passa o conjurador a esses efeitos; elas só ficam completas com as duas entidades.

## Âncora, entidades e trajeto

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `attachedEntity` | 220 | R | `true`: a parte segue a entidade âncora a cada frame. Ausente ou `false`: a posição é capturada no nascimento da parte e não muda. |
| `toSrc` | 5 | B | Trajeto que parte da **outra** entidade e chega à âncora. Posições das pontas calculadas uma vez, no nascimento. |
| `fromSrc` | 1 | B | Trajeto que parte da âncora e chega à outra entidade. Com `toSrc` junto, vale `toSrc`. |
| `rotateToTarget` | 7 | B | Gira o desenho na direção do trajeto, na tela. |
| `arc` | 2 | B | Altura extra no meio do trajeto: `arc × sin(π × progresso)`, em células. |
| `retreat` | 2 | B | Recuo contra a direção do trajeto, `× sin(π × progresso)`, em células. |
| `soulStrikePattern` | 1 | B | Cada alma sai por um de 5 lados (72° entre eles), com deslocamento de 2 células que também altera arco e recuo; as cópias seguintes repetem o da primeira. |
| `drainPattern` | 1 | B | Como `soulStrikePattern`, com o lado dado pelo número da cópia e arco e recuo com até 2 sorteados a mais. |
| `zOffsetStart`, `zOffset` | 3 | B | Altura somada à ponta inicial (`zOffsetStart`) ou às duas pontas (`zOffset`) de um trajeto. |

## Cópias e tempo

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `duplicate` | 42 | R | Número de cópias (padrão 1). `-1`: sem limite fixo (a pista usa 999, enquanto o efeito durar); nas skills é onde entra o número de golpes (a verificar). |
| `timeBetweenDupli` | 35 | R | Intervalo entre o início das cópias, ms (padrão 200). |
| `duration` | 224 | R | Vida da parte, ms (padrão 1000). Em `spr`, encerra um sprite que repete. |
| `durationRand` | 8 | R | `min,max`: sorteia a vida. |
| `delayStart`, `delay` | 29 | R/B | Atraso do primeiro início, ms (`delay` só em `spr`). |
| `delayLate`, `delayOffset` | 13 | B | Atraso extra aplicado só quando a parte **reinicia** (repetição), ms. A pista é ambígua: a verificar. |
| `repeat` | 31 | R | Reinicia ao terminar. Em unidade de chão ou status tudo reinicia, salvo `repeat=false`. |
| `repeatDelay` | 2 | B | Espera antes de reiniciar, ms; pode ser negativa (sobrepõe). |

## Posição (células a partir da âncora; z é a altura)

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `posx`, `posy`, `posz` | 185 | R | Valor fixo, igual no início e no fim. |
| `posxStart`, `posyStart`, `poszStart`, `posyEnd`, `poszEnd` | 21 | R | Valor no início e no fim; interpola ao longo da vida. |
| `posxRand`, `posyRand`, `poszRand` | 34 | R | Sorteia um valor em `±n`, igual nas duas pontas. |
| `posxStartRand`, `posyStartRand`, `poszStartRand`, `posxEndRand`, `posyEndRand`, `poszEndRand` | 31 | R | Sorteia a ponta em `meio ± n`. |
| `posxStartRandMiddle`, `posyStartRandMiddle`, `poszStartRandMiddle`, `poszEndRandMiddle` | 29 | R | O `meio` do sorteio acima (padrão 0). |
| `posySmooth`, `poszSmooth` | 2 | R | Interpolação suavizada (curva logarítmica) em vez de linear. |
| `posZ` | 9 | R | Deslocamento fixo do cilindro (`ring`). |

## Tamanho (`part`: pixels em textura, porcentagem em sprite)

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `size` | 25 | R | Largura e altura fixas. |
| `sizeStart`, `sizeEnd` | 262 | R | Largura e altura no início e no fim. |
| `sizeX`, `sizeY` | 12 | R | Só largura (`X`) ou só altura (`Y`), fixa. |
| `sizeStartX`, `sizeStartY`, `sizeEndX`, `sizeEndY` | 20 | R | Uma dimensão no início ou no fim. |
| `sizeRand` | 12 | R | Soma a `size` um sorteio em `±n`. |
| `sizeRandY`, `sizeRandYMiddle` | 10 | R | Sorteia a dimensão em `meio ± n` (`meio` padrão 100). |
| `sizeRandStartX`, `sizeRandStartY`, `sizeRandEndY` | 24 | R | `min,max`: sorteia a ponta. |
| `sizeDelta` | 2 | R | Soma a `size` a cada cópia. |
| `sizeSmooth` | 112 | R | Interpolação suavizada do tamanho. |

## Rotação

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `angle` | 9 | R | Ângulo inicial na tela, graus. |
| `angleRand` | 8 | R | `min,max`: sorteia o ângulo inicial. |
| `rotate` | 30 | R | `part`: gira de `angle` até `toAngle` ao longo da vida. `ring`: gira em torno do eixo vertical, 0,25° por ms. |
| `toAngle` | 6 | R | Ângulo final quando `rotate` (padrão 0). |
| `angleX`, `angleY` | 14 | R | Inclinação do cilindro, graus, aplicada nessa ordem (`…Random` soma um sorteio). |
| `rotateWithCamera` | 22 | B | Soma o giro da câmera ao ângulo (cilindro: também ao deslocamento). |
| `rotatePosX`, `rotatePosY` | 4 | B | Órbita em torno da âncora com esse raio, em células; substitui a posição no eixo. |
| `nbOfRotation` | 2 | B | Voltas da órbita (padrão 1). |
| `rotateLate`, `rotateLateDelta` | 4 | B | Fase inicial da órbita (unidades de 90°); `Delta` soma a cada cópia. |
| `rotationClockwise` | 2 | B | Inverte o sentido da órbita no eixo X. |

## Cor, transparência e ordem de desenho

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `red`, `green`, `blue` | 465 | R | Cor multiplicada, 0 a 1 (padrão 1). |
| `alphaMax` | 207 | R | Opacidade máxima, 0 a 1 (padrão 1; há linhas com valores acima de 1, saturadas em 1). |
| `alphaMaxDelta` | 13 | R | Soma à opacidade a cada cópia. |
| `alpha` | 2 | R | Opacidade do `spr`, 0 a 255. |
| `fadeIn`, `fadeOut` | 281 | R/B | Sobe no primeiro quarto da vida; desce no último. |
| `fade` | 35 | R | As duas rampas (`ring`). Em `part` o rustnarok trata como só `fadeOut`: a verificar. |
| `sparkling`, `sparkNumber`, `sparkNumberRand` | 16 | B | Pisca a opacidade; `sparkNumber` é a frequência (fixa ou sorteada em `min,max`). |
| `blendMode` | 153 | R | Fator de destino da mistura (origem sempre é o alpha). `2` é aditivo; ausente é alpha normal. Valores presentes nos dados: `2` (138), `1` (10), `8` (5). |
| `overlay`, `onTop` | 76 | R/B | Desenha sobre tudo, sem teste de profundidade (`onTop` em `spr`). |
| `zIndex` | 133 | B | Ordem de desenho entre partes (padrão 0). |
| `renderBeforeEntities` | 5 | B | Desenha antes das unidades (fica atrás delas). |
| `shadowTexture` | 1 | B | Desenha uma sombra no chão junto da parte. |

## Textura e sprite

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `file` | 167 | B | Textura em `data\texture\`. |
| `fileList`, `frameDelay` | 7 | R | Lista de texturas trocadas a cada `frameDelay` ms (padrão 10). |
| `spriteName`, `absoluteSpriteName` | 4 | R | Sprite no lugar da textura (em `sprite\이팩트\` ou caminho completo). |
| `playSprite` | 3 | R | Anima o sprite durante a vida da parte. |
| `circlePattern` | 8 | R | Raios em volta da âncora, no ângulo de cada cópia: a textura se estende do centro para fora. |
| `circleInnerSize`, `circleOuterSizeRand` | 16 | B | Raio interno e raio externo (`min,max`) por onde o raio se move. |

## Cilindro (`ring`)

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `textureName` | 49 | R | Textura em `data\texture\effect\`, `.tga`. |
| `topSize`, `bottomSize`, `height` | 147 | R | Raio do topo, raio da base e altura, em células. |
| `animation` | 30 | R | 0 fixo; 1 altura cresce; 2 topo abre; 3 raios fecham e altura sobe e desce; 4 raios abrem; 5 altura sobe e desce. |
| `totalCircleSides`, `circleSides` | 36 | R | Lados do círculo (padrão 20) e quantos são desenhados (arco parcial). |
| `repeatTextureX` | 2 | R | Repetições da textura na volta. |

## Só `spr`

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `frame`, `sideAction` | 9 | R | Ação do ACT (`sideAction`: a do corte lateral). |
| `firstFrame`, `delayFrame`, `frameTicks`, `frameTicksRan` | 75 | R | Frame inicial; ms por frame; ou ticks de 16 ms por frame, com sorteio (`Ran`). |
| `drawn`, `stopAtEnd`, `hold`, `restart` | 19 | R | Máximo de ticks exibidos; parar no último frame (`stopAtEnd`, `hold`); recomeçar a cada novo pedido (`restart`). |
| `scale`, `yOffset`, `head` | 14 | R | Escala; deslocamento em pixels; `head` sobe o sprite à altura da cabeça. |

## Som

| Parâmetro | Usos | Pista | Significado |
|---|---|---|---|
| `wav` | 35 | R | Som da parte; tocado pela SPEC-0013 a partir da tabela da SPEC-0014, não pelo player de efeitos. |
