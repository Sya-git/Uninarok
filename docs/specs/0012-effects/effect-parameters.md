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
| `duplicate` | 42 | R | Número de cópias (padrão 1). `-1`: uma cópia por golpe (decisão do owner; só a Soul Strike, id 15, usa). |
| `timeBetweenDupli` | 35 | R | Intervalo entre o início das cópias, ms (padrão 200). |
| `duration` | 224 | R | Vida da parte, ms (padrão 1000). Em `spr`, encerra um sprite que repete. |
| `durationRand` | 8 | R | `min,max`: sorteia a vida. |
| `delayStart`, `delay` | 29 | R/B | Atraso do primeiro início, ms. O usual é `delayStart` em `part` e `ring` e `delay` em `spr`; ver "Regras de combinação". |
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
| `blendMode` | 153 | R | Fator de destino da mistura (origem sempre é o alpha). `2` é aditivo; `1` zera o destino; `8` e ausente são alpha normal. Valores presentes nos dados: `2` (138), `1` (10), `8` (5). |
| `overlay`, `onTop` | 76 | R/B | Desenha sobre tudo, sem teste de profundidade (`onTop` em `spr`). |
| `zIndex` | 133 | B | Ordem de desenho entre partes (padrão 0). |
| `renderBeforeEntities` | 5 | B | Desenha antes das unidades (fica atrás delas). |
| `shadowTexture` | 1 | B | Desenha uma sombra no chão junto da parte. **Ainda não desenhada** (exceção do FR-12): listada como não tratada. |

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

## Regras de combinação

Como o `RoEffectRowParser` converte uma linha nos campos de `EffectRowData`. A precedência é a do `Floating::new` e do `Ring::new` do rustnarok. Em "A < B", B vence A, em qualquer ordem de escrita na linha.

**Geral**

- Um nome fora desta referência, um valor que não se lê como o tipo dela (booleano é `true` ou `false`; faixa é `min,max`) ou um valor que o player não desenha vai para `Unhandled` como `nome=valor`. Um parâmetro vencido por outro mais forte, ou um modificador sem o seu par (`…RandMiddle` sem o `…Rand`), não conta.
- Nome repetido na mesma linha: vale o último.
- `wav` fica só em `Parameters`.

**Tempo**

- `duration` < `durationRand`.
- `HasDuration` é `true` quando a linha escreve `duration` ou `durationRand` com valor legível; sem nenhum dos dois, fica `false` e a vida é o padrão de 1000 ms.
- `delayStart` e `delay` são o mesmo atraso do primeiro início, nunca negativo. Em `spr` vai para `SprDelay`, e `delay` vence `delayStart`, como no rustnarok. Em `part` e `ring` vai para `DelayStart`, e `delayStart` vence `delay`. O rustnarok não lê `delay` em `part`: o parser o trata como atraso de início e o marca em `Doubtful`, a verificar.
- `delayOffset` < `delayLate`.

**Posição, por eixo**

- `…Start` e `…End` (padrão 0) < `pos…` < `pos…Rand` (um só sorteio para as duas pontas) < `pos…StartRand` e `pos…EndRand`, cada um na sua ponta, em torno do respectivo `…RandMiddle`. Uma ponta sorteada à parte desfaz o sorteio único.

**Tamanho, por dimensão**

- `size` < `sizeStart`, `sizeEnd` < `sizeX`, `sizeY` < `sizeStartX`, `sizeStartY`, `sizeEndX`, `sizeEndY` < `sizeRandStartX`, `sizeRandStartY`, `sizeRandEndY` < `sizeRandY` (meio padrão 100) < `sizeRand`.
- Sem nenhum parâmetro de tamanho, a dimensão vale 0.
- `sizeRand` sorteia em torno de `size`; o rustnarok usa um só sorteio para largura e altura.
- `sizeDelta` é guardado em `SizeDelta` e somado por quem amostra; nos dados só acompanha `size`.

**Rotação e órbita**

- `angle` < `angleRand`.
- `toAngle` só vale com `rotate`. Em `ring`, `rotate` é o giro vertical (`Spin`).
- `rotateLate` e `rotateLateDelta` são guardados em `OrbitPhase` e `OrbitPhaseDelta` como estão no arquivo, em unidades de 90°. Quem amostra converte.

**Cor, opacidade e mistura**

- `red`, `green` e `blue` menores ou iguais a 0 valem 1.
- `alphaMax` é saturado em [0, 1]. Com `alphaMaxDelta`, o parser o guarda sem saturar, e a saturação é feita depois da soma de cada cópia. Em `ring`, `alphaMax` menor ou igual a 0 vale 1.
- `fade` liga as duas rampas em `ring`. Fora de `ring` liga só `fadeOut` e vai para `Doubtful`.
- `blendMode` (origem sempre SrcAlpha, código D3D 5): `2` dá destino 2; `1` dá destino 1; `8` e ausente dão destino 6. Outro valor vai para `Unhandled`.
- `toSrc` vence `fromSrc`; `soulStrikePattern` vence `drainPattern`.
- `overlay` ou `onTop` ligam `Overlay`.

**Textura e sprite**

- `file` < `fileList` < `textureName`. Os caminhos completos são `texture/<file>` e `texture/effect/<textureName>.tga`.
- `spriteName` < `absoluteSpriteName`, que só é aceito sob `sprite/이팩트/`. Havendo textura, o sprite não é usado.
- Em `spr`, o sprite vem da coluna do arquivo, e a coluna "segue" vale `Follows` e `AttachedEntity`.
- `circleSides` é limitado a `totalCircleSides`.

**`head`**

- Sem `yOffset`, `head=true` grava `YOffset` = -100 px (y para baixo, ou seja, 100 px para cima). Essa subida fica só no parser: o player aplica `YOffset` e não soma nada por causa de `Head`.

## Regras de amostragem (`part`)

Escolhas do `EffectRowSampler` onde as tabelas acima não bastam. São pistas a confirmar pelo owner.

- Com trajeto, a posição da linha (`pos…`, órbita) é somada ao ponto do trajeto.
- `soulStrikePattern` e `drainPattern`: o lado é um ângulo múltiplo de 72° no chão; a ponta inicial se desloca 2 células nesse ângulo, `2 × cos` soma ao recuo e `2 × sin` ao arco. Na Soul Strike o lado é um sorteio da instância; no dreno é o número da cópia, com até 2 células sorteadas a mais no arco e no recuo.
- O ângulo na tela é anti-horário, com 0 na imagem em pé. `rotateToTarget` aponta o alto da imagem para o fim do trajeto e, nesse caso, o giro da câmera não é somado.
- Um sorteio único de tamanho (`sizeRand`) vale para largura e altura.

## Regras de desenho (`part`, `ring`, `spr`)

Escolhas do `EffectRowPart` fora do sampler. São pistas a confirmar pelo owner.

- `ring` com `rotateWithCamera`: o player gira o cilindro e o seu deslocamento (`posX`, `posY`, `posZ`) em torno do eixo vertical da âncora pelo giro da câmera (o `SampleRing` não recebe a câmera).
- `ring`: o giro vertical vem primeiro, depois a inclinação em x, y e z, e por último o giro da câmera.
- `repeat`: o ciclo seguinte nasce `repeatDelay` + `delayLate` depois do fim do anterior; `delayStart` só atrasa o primeiro.
- `spr` com `repeat`: com `duration`, os quadros se repetem até a duração acabar; sem ela, a instância dá a volta como em `part`.
- `restart` (`spr`): um novo pedido do mesmo asset na mesma âncora encerra os anteriores e recomeça, em vez de se somar a eles.
- A ação de um sprite (`frame`, `sideAction`) é o número dela no ACT, sem o agrupamento por direção.
- `circlePattern` com sprite: o quadro fica centrado no ponto do raio (só um quad de textura parte dele).
