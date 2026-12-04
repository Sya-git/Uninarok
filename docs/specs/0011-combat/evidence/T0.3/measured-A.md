# T0.3 parte A: valores medidos (vídeos 22-32-58 e 22-47-07)

Vídeos 1920 x 1080. `22-32-58`: 59,43 fps, 3390 quadros. `22-47-07`: 59,70 fps. Quadro f = round(t * fps); os tempos abaixo são f / fps. Todos os comprimentos são pixels de vídeo no zoom padrão do dono.

**Tamanho da célula.** Uma célula do chão tem cerca de **50 px** neste zoom, por dois métodos: o colchete verde do cursor do chão tem 51 x 50 px; e enquanto o acólito anda, o chão rola a cerca de 333 px/s (correlação de fase, 22-32-58 f520 a f620: cerca de (22, -25) px por 0,1 s), que é 1 célula por 150 ms a 50 px. A câmera olha quase direto para baixo: o colchete é um quadrado na tela, então x do chão é x da tela e y do chão é y da tela sem encurtamento de perspectiva. Uma "célula de altura" (z) não pode ser medida separadamente. A câmera também deriva lentamente (cerca de 10 px em 0,5 s) enquanto o acólito se move, o que adiciona cerca de 10 px de erro aos trajetos abaixo.

**ASPD do acólito** (janela de status, `A_stats_aspd_22-32-58_t10.1.jpg`): Aspd 157, Agi 1. No Hercules `ADelay = (200 - 157) * 10 = 430 ms`, `amotion` cerca de 215 ms. Este é o attackMT dos golpes próprios (derivado, não lido de um pacote).

Veredictos: confirmado / contradito / novo valor / não visível. Confiança: n = número de amostras.

## Timeline (plano §4.6)

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| momento do acerto (golpe próprio, poring adjacente) | `At + attackMT` | O cursor de ataque aparece em 17,55 s (clique). O número `26` e o efeito de acerto de corte branco aparecem ambos no f1059 (17,82 s). 0,27 s do clique ao número, contra `amotion` de cerca de 215 ms mais uma curta ida e volta. O número e o efeito de acerto são o mesmo quadro. | 22-32-58 f1040 a f1066, `A_miss_red_and_blow...jpg` | n = 1 limpo; a acólita é vista de costas, então o início do soco não é legível no sprite | consistente com `At + attackMT`, não provado |
| momento do acerto, Medusa | `At + attackMT` (1320 ms) para todo atacante | A pose de golpe da Medusa (tentáculos para cima) vai do f355 ao f379 (5,95 a 6,35 s, cerca de 0,4 s). O texto de esquiva "LUCKY!!" sobre o Arcebispo aparece no f361 (6,05 s), 0,10 s após o início da pose. Nenhum número aparece 1,32 s após o início da pose. O único número de dano do clipe vem no f416 (6,97 s), 1,0 s após o início da pose, com um efeito de habilidade rosa e branco. Não pode ser ligado a este golpe. | 22-47-07 f355 a f424, `A_medusa_attack...jpg` | n = 1 golpe; a pose da Medusa e o Arcebispo se sobrepõem, e não é certo qual movimento pertence a qual resultado | NÃO confirmado: o texto de esquiva veio 0,1 s após o início do golpe, não 1,32 s. A regra do plano para a Medusa precisa de um acerto básico limpo |
| movimento de dano recebido | `attackedMT` | Poring: escondido pelo número 4x e pelo efeito de acerto de f1059 a f1066; nenhuma mudança visível do sprite do poring depois. Arcebispo: não distinguível na sobreposição. | | n/a | não visível |
| `StandbyMs` | -1 | Após o último golpe em cerca de 21,3 s o acólito permanece na mesma pose de punho (braços cruzados à frente) por pelo menos 14 s parado (f1307 a f2080, recortes `pose`). A pose em 1,0 s e 3,0 s, antes de qualquer golpe, é idêntica, então a pose também é o idle simples deste sprite. | 22-32-58 | n = 1 trecho | consistente com -1, mas a pose de combate e a pose idle parecem iguais para o acólito de mãos nuas |
| ataque cancelado | (regra desconhecida) | Nenhuma amostra limpa de cancelamento por caminhada encontrada. O número em 17,82 s é seguido pelo acólito virando e andando a partir de cerca de 18,2 s (f1084 em diante), depois do número. As linhas do README da marca (20,29 s: clique num poring a 4 células, número em 21,25 s na chegada) mostram uma aproximação normal e depois o golpe. | | nenhuma | não respondido |
| `HurtBeforeDeathMs`, morte | 250 ms | Não medido no tempo disponível. Pupa morta em cerca de 55,5 s (`2 3`, depois afunda numa nuvem verde em 56,0 s). Porings deixam corpos rosa achatados em 15 s a 16 s. | | | não medido |

## Números (plano §4.8)

Amostra de referência: o primeiro golpe, 22-32-58, f1059 (17,82 s) a f1144 (19,25 s), poring à direita do acólito. `A_number_size`, `A_number_path`, `A_number_fall`.

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| `NumberMs` | 1.500 ms | Visível de f1059 a f1142 (19,22 s) e sumido no f1144: 1,40 s até o desvanecimento torná-lo invisível. Cerca de 1,5 s com o último alpha. | `A_number_fall` | n = 1 medido, outros números (35,9 s, 21,2 s) parecem iguais | confirmado (até cerca de 0,1 s) |
| `NumberScaleStart`, `NumberScaleEnd` (4 -> 0) | 4 a 0 ao longo da vida | Altura do dígito 78 px ao nascer (f1059), 75 (f1062), 62 (f1066), 47 (f1070), 40 (f1074), 28 (f1078), cerca de 20 px de f1082 (0,39 s) **até o fim**; não vai a 0. Então a escala vai **4 -> 1 em cerca de 0,35 s** (lenta, rápida, lenta; tipo smooth-step) e permanece em 1. Em 1 o dígito tem cerca de 20 px de altura e 18 px de largura; avanço do dígito 23 px na escala 1 e 93 px na escala 4. | `A_number_size`, `A_number_path` | n = 1 curva completa; o pequeno tamanho final é o mesmo para 6 números em `A_number_drift_births` | **contradito** (hipótese 4 -> 0) |
| `DigitSpacingPx` | 2 px | O avanço entre dígitos é 23,3 px por unidade de escala em pixels de vídeo. A largura do dígito do sprite não é conhecida, então o espaço de 2 px não pode ser verificado. | | n = 1 | não decidível |
| `NumberDriftX` | 4 células para +x | x do centro do número: 983 (idade 0), 1053 (0,52 s), 1072 (0,66 s), 1110 (0,96 s), 1132 (1,16 s), 1136 (1,40 s). Total **+153 px, 3,1 células**, desacelerando (não linear). Em 5 de 6 números de monstro adicionais a deriva também é para a direita (`A_number_drift_births`). Um número vermelho no jogador em 22-47-07 derivou para a **esquerda** (ver a linha do jogador), e o `1` vermelho no jogador em 25,5 s fica à esquerda do acólito. | 22-32-58, 22-47-07 | n = 1 rastreado, cerca de 6 vistos | **contradito** em tamanho (3,1, não 4) e a direção nem sempre é +x |
| `NumberDriftY` e `NumberHeight...` | arco de subida e descida, 4 células em -y mais `2 + 5 sin` | y do centro: 511 (0), 457 no pico (idade 0,52 s, 35 % da vida), 507 (0,96 s), 566 (1,16 s), 705 (1,40 s). A borda inferior dos dígitos: 550 ao nascer, 467 no pico, então a subida é de **83 px** (cerca de 1,7 células) e a queda do pico ao fim **cerca de 250 px** (5 células). Pico a um terço da vida como diz o seno da hipótese. A queda acelera: 20 px a cada 4 quadros em 1,1 s, 45 px a cada 4 quadros em 1,3 s. | 22-32-58 f1059 a f1142 | n = 1 | tempo do pico confirmado; a amplitude em px é menor que as 5 células da hipótese a menos que 1 célula de altura seja cerca de 17 px; forma (subida, depois queda mais rápida) confirmada |
| posição inicial | sobre o alvo | Centro do número (983, 511) ao nascer. O centro do poring era cerca de x 975 e seus pés cerca de y 515. Os dígitos 4x cobrem o poring e alcançam cerca de 35 px abaixo de seus pés. | f1059 | n = 1 | novo valor |
| alpha | `1 - t` | Sólido até cerca de 0,7 s (f1100), cerca de metade em 1,0 s (f1116), cerca de 0,3 em 1,2 s, invisível em 1,40 s. Parece linear a partir de cerca de 1/3 da vida, não de 0. | `A_number_fall` | a olho, n = 1 | aproximadamente confirmado, não medido exatamente |
| `NumberOnMonster` | branco | Branco com contorno escuro e um sombreado cinza-claro (`26`, `23`) | todos | n muitos | confirmado |
| `NumberOnPlayer` | vermelho | Dígitos vermelhos com contorno escuro no Arcebispo (`244`, 22-47-07 f416) e `1` vermelho no acólito (25 s, 45,5 s de 22-32-58) | `A_medusa_numbers` | n = 3 | confirmado |
| cura | não está no plano | Um `244` **verde** (mesmo tamanho, mesmo arco) aparece no f492 (8,24 s) em 22-47-07, 1,27 s após o `244` vermelho | `A_medusa_numbers` | n = 1 | **novo valor**: números de cura são verdes |
| tamanho e trajeto do número do jogador | como o de monstro | `244` vermelho: 70 px de altura ao nascer, ainda grande em 7,1 s (0,15 s), pequeno (cerca de 20 px) em 7,5 s, depois deriva para a **esquerda** (centro x 940 -> 852 -> 830 -> 805 em 7,0, 7,64, 7,84, 8,04 s) e para baixo (y 520 -> 485 pico em 7,64 s -> 565 em 8,04 s) | `A_medusa_numbers` | n = 1 | mesmo arco dos monstros, x espelhado |
| `NumberCritical`, fundo crítico, `NumberTotal`, multi-hit | | nenhum crítico ou multi-hit nestes dois vídeos | | | não visível |
| ordem | após as unidades, sem teste de profundidade | O número 4x cobre o poring e o acólito, e os dígitos ficam sobre o efeito de acerto branco | f1059 | | confirmado (de forma aproximada) |

## Mensagens: miss e lucky (plano §4.8)

Amostras: Miss branco sobre um poring (22-32-58 f1388 a f1466), Miss vermelho sobre o acólito (f1005 a f1094), "Miss" repetido sobre a Medusa e "LUCKY!!" (22-47-07).

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| **âncora do Miss** | (não está na hipótese; assumido sobre o alvo) | O Miss é mostrado sobre o **atacante**, não o alvo. Sobre um poring parado ao lado do acólito enquanto ela não faz nada (23,4 s) é branco; sobre o acólito quando seu próprio golpe errou (pupa, que nunca ataca, em 53,5 s e 54,0 s; também o poring em 16,9 s e 17,4 s) é vermelho. Em 22-47-07 os muitos Miss brancos começam na Medusa. | `A_miss_white`, `A_miss_red_and_blow` | n cerca de 6 | **nova regra**: o Miss vem da unidade que erra; tom branco para monstro, vermelho para jogador |
| `MessageMs` | 800 ms | Miss branco: primeiro em f1388 (23,355 s), invisível em f1466 (24,67 s): **1,31 s**. Miss vermelho: primeiro f1005 a f1008 (16,95 s), tênue em f1092 (18,37 s): **cerca de 1,4 s**. O alpha é 1 no início e diminui aproximadamente de forma linear, então a vida real é cerca de 1,5 s | `A_miss_fade` | n = 2 | **contradito** (cerca de 1,4 a 1,5 s, não 0,8 s) |
| `MessageScale` | 0,5 | Tamanho constante: largura 45 px, altura cerca de 14 px, do primeiro ao último quadro (sem mudança de escala) | | n = 2 | tamanho 45 x 14 px novo valor (o tamanho da imagem na escala 0,5) |
| `MessageHeightStart`, `End` (3,5 -> 7 células) | sobe 3,5 células | Sobe a constantes 100 a 110 px/s (1,7 a 1,9 px por quadro): **cerca de 130 px (2,6 células a 50 px)** em 1,3 s. Centro y do Miss branco 488 -> cerca de 358. Começa cerca de 20 px acima dos pés do poring (pés do poring y cerca de 515, centro do Miss 495 ao nascer), então cerca de 0,4 célula acima dos pés e termina cerca de 3 células acima | `A_miss_white` | n = 2 | **contradito** em tamanho (subida de 2,6 células, velocidade constante) |
| tom | branco sobre monstro, vermelho sobre jogador | Branco (contorno cinza) sobre o poring e a Medusa; vermelho escuro com contorno escuro sobre o acólito | | n muitos | confirmado |
| x do Miss | | x não deriva (x do Miss branco 862 a 904 por 1,3 s) | | n = 1 | novo valor: sem deriva |
| lucky | `msg` 4, 5, sobe como o Miss | "LUCKY!!" (letras laranja, contorno vermelho) aparece **sobre a cabeça do Arcebispo** (a unidade que esquiva), f361 (6,05 s), totalmente visível até f388 (6,50 s), sumido em f394 (6,60 s): **cerca de 0,55 s**. **Não sobe**: y 440 no f361 e no f388. Aparece 0,10 s após o início da pose de golpe da Medusa. | `A_medusa_attack` | n = 1 | **contradito** (sem subida, cerca de 0,55 s) |
| contagem de Miss | | Vários Miss ao mesmo tempo sobre a Medusa (até 3 na tela), surgindo a intervalos de 0,2 a 0,7 s | 22-47-07 f293 a f418 | | novo: muitos Miss estão vivos ao mesmo tempo, empilham-se em alturas diferentes |
| `TotalMs`, `TotalHeight` | | não visto | | | não visível |

## Barras (plano §4.8, shot 10)

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| `HpBarPx` (monstro) | 60 x 5 | 60 px de largura incluindo a moldura de 1 px (preenchimento 58 px), 5 linhas de altura: linha de moldura, 2 linhas de preenchimento, mais 2 linhas (preenchimento 56 px de 58 com 50 % de HP na contagem de pixels) | 22-32-58 f1062 | n = 3 quadros | confirmado |
| `HpSpBarPx` (próprio) | 60 x 9 | 60 de largura, 9 linhas: borda, 3 linhas de HP, 1 divisor, 3 linhas de SP, borda (linhas 554 a 562 no f1062) | | n = 3 | confirmado |
| `OwnHp`, `OwnSp`, moldura | `#10ef21`, `#1863de`, `#10189c` | Pixels: preenchimento de HP (31, 255, 32) = `#1fff20`; preenchimento de SP (39, 99, 218) = `#2763da`; divisor e moldura (0, 21, 163) = `#0015a3`. Próximo da hipótese, deslocado pela compressão do vídeo | | n = 1 | confirmado dentro do erro de cor do vídeo |
| `MonsterHp` | `#ff00e7` | magenta, moldura azul-escura e parte vazia azul-escura visíveis | | n = 3 | confirmado |
| `BarBelowFeet` (0,5 célula) | 0,5 | Linhas da barra do monstro 534 a 538 contra pés em cerca de 520 a 530: a barra começa diretamente sob os pés do poring (0 a 14 px). O topo da barra própria fica 2 a 6 px sob a linha mais baixa dos sapatos do acólito. Cerca de 0,2 célula, não 0,5 | f1062 | a linha dos pés é difícil de ler | provavelmente contradito (espaço cerca de 10 px, não 25); uma amostra |
| quando a barra do monstro aparece | | A barra aparece no f1052 (17,70 s), 0,15 s após o clique (17,55 s) e 0,12 s antes do número. A barra própria está presente o tempo todo neste vídeo (aparece quando ela entra em combate; ausente antes de 17 s) | f1049 a f1052 | n = 1 | novo valor |
| HP próprio caindo | | Em 22-47-07 o comprimento do preenchimento verde não muda após o `244` vermelho (f400 a f700) | `A_ownbar_22-47-07` | o Arcebispo provavelmente tem um HP muito grande, ou o número veio com uma cura | não visível |
| `BarLowShare` | 25 % | não visto (nenhuma barra baixa) | | | não visível |

## Entrada e restart (shot 14)

| Linha | Valor | Medido | Veredicto |
|---|---|---|---|
| `HoldAttackMs`, `PickMinPx` | 300 ms, 24 px | O cursor muda para o cursor de ataque (espada) sobre o poring no f1040 (17,50 s) e o clique acontece cerca de 0,05 s depois; nenhuma amostra de segurar ou soltar encontrada. Um jogador parado na frente de um monstro e um clique no chão logo após um golpe não foram isolados no tempo disponível. | não respondido |

## Regras e surpresas

1. **O Miss pertence ao atacante.** O número vai sobre o alvo, o Miss sobre quem errou. O Miss de um monstro flutua para cima em branco a partir do monstro; o Miss do próprio acólito flutua para cima em vermelho a partir do acólito. O plano diz "sobre um jogador ou um monstro" sem dizer qual dos dois.
2. **A escala do número é 4 -> 1, depois fixa em 1** (feito em cerca de 0,35 s), não 4 -> 0. Na escala 1 um dígito tem cerca de 20 px de altura e 23 px de distância no vídeo.
3. **O número vive 1,5 s, o Miss vive cerca de 1,3 a 1,5 s** (não 0,8 s), e o Miss sobe a velocidade constante sem deriva em x.
4. **Os números derivam em sua maioria para +x, mas um número no jogador foi para a esquerda** (22-47-07, e o `1` vermelho em 25,5 s). O sinal pode depender de onde o atacante está (os atacantes do jogador estavam à esquerda; para o poring o atacante estava à esquerda e o número foi para a direita, então não é simplesmente "para longe do atacante").
5. **Números de cura são verdes** e usam o mesmo arco do dano (22-47-07 f492).
6. **"LUCKY!!" é uma mensagem curta e fixa** (cerca de 0,55 s, sem subida) sobre a unidade que esquiva, e aparece 0,1 s após o início da pose de golpe da Medusa. Um resultado que aparece 0,1 s após o início do golpe não se encaixa em "momento do acerto = At + 1320 ms" para a Medusa; é preciso um acerto básico limpo para decidir.
7. Muitas mensagens Miss estão vivas ao mesmo tempo sobre um monstro, espaçadas pelo seu tempo de surgimento, sem limite visto (até 3 na tela).
8. O efeito de acerto (lâminas de corte brancas) começa no mesmo quadro do número e dura cerca de 0,2 s (f1059 a f1066).
9. As barras de HP e SP próprias têm 9 px de altura, a barra do monstro 5 px; a barra do monstro aparece cerca de 0,15 s após o clique.
10. A câmera segue lentamente o acólito, então as posições de tela dos números flutuantes incluem cerca de 10 px de rolagem.

## Não respondido (precisa de mais filmagem ou outra ferramenta)

- Duração do movimento de dano recebido do poring e do Arcebispo, e a pose após o golpe (o sprite do poring está escondido pelo efeito de acerto).
- Um ataque cancelado (caminhada após o clique).
- Tempo da morte e tempo do corpo (porings deixam corpos rosa achatados em 15 s a 16 s; a pupa morre em cerca de 55,5 s).
- Shot 14 (segurar, soltar, um jogador na frente, um clique no chão logo após um golpe).
- Um acerto básico limpo da Medusa (todos os ataques básicos aqui erraram).

## Quadros-chave salvos (12 folhas JPEG nesta pasta)

| Arquivo | Mostra |
|---|---|
| `A_number_size_22-32-58_t17.8.jpg` | nascimento e encolhimento do número, f1058 a f1090, grade de 20 px |
| `A_number_path_22-32-58_t17.9-18.6.jpg` | trajeto do número f1062 a f1106 |
| `A_number_fall_22-32-58_t18.5-19.3.jpg` | número caindo, f1098 a f1146 |
| `A_number_drift_births_22-32-58.jpg` | mais 6 números, deriva para +x |
| `A_miss_red_and_blow_22-32-58_t17.4-18.4.jpg` | Miss vermelho sobre o acólito e o golpe, f1034 a f1092 |
| `A_acolyte_blow_22-32-58_t17.6-18.5.jpg` | sprite do acólito f1044 a f1102 |
| `A_miss_white_22-32-58_t23.3-24.5.jpg` | Miss branco sobre o poring, subida |
| `A_miss_fade_22-32-58_t23.3-24.9.jpg` | o Miss desvanecendo, últimos quadros |
| `A_stats_aspd_22-32-58_t10.1.jpg` | janela de status, Aspd 157 |
| `A_medusa_attack_22-47-07_t5.5-7.1.jpg` | pose de golpe da Medusa, LUCKY, Miss, 244 vermelho |
| `A_medusa_numbers_22-47-07_t6.9-8.4.jpg` | arco do 244 vermelho, cura 244 verde |
| `A_ownbar_22-47-07_t6.7-11.7.jpg` | barra de HP e SP própria, inalterada |
