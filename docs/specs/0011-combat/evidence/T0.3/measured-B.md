# T0.3 parte B: arco (shot 11) e chicote (shot 13)

Vídeos (1920 x 1080, cerca de 59,5 fps, quadro = `round(t * fps)`, um quadro = 16,8 ms): `Ragnarok 2026-11-22 22-39-21.mp4` (dançarina, arco, Roween) e `22-41-02.mp4` (dançarina, chicote). Lidos por folhas de zoom com um quadro de distância (os números de quadro `f...` abaixo são os do vídeo). As folhas de quadros estão nesta pasta como `B_*.jpg`.

Escala: os colchetes verdes do cursor de célula do chão medem **52 px de largura x 50 px de altura** no zoom da filmagem (quadro 618 de `B_*`, colchetes em abs 1333..1385 x 465..515). As distâncias em células abaixo usam isso (dx/52, dy/50, distância = Euclides) entre as barras de HP do atirador e do alvo (ambas as barras ficam a um deslocamento fixo abaixo dos pés). A escala e o deslocamento da barra são estimativas: as distâncias têm +-0,5 célula.

Janela de status dos jogadores: vídeo 1 ASPD **161** (atraso de ataque 2 x (200 - 161) x 10 = 780 ms); vídeo 2 ASPD **181** (380 ms). Intervalo medido de flecha a flecha no vídeo 1: 47 / 46 quadros = 783 ms, então `attackMT` aqui é cerca de 780 ms.

## Eventos de flecha medidos (vídeo 1)

| # | Distância atirador-alvo | Início do ataque (primeira pose alterada) | Flecha vista pela primeira / última vez | Número + dano recebido + arco branco de acerto vistos pela primeira vez | Folha |
|---|---|---|---|---|---|
| 1 | cerca de 7,1 células (dx 356 px, dy 92 px, monstro quase parado) | f621 (10,45 s) | f636 (10,70) / f645 (10,85) = 10 quadros | f647 (10,89 s) | `B_arrow7cells_22-39-21_10.40s.jpg`, `B_attackstart_...` |
| 2 | cerca de 5,3 células (dx 270, dy 60); o monstro ANDA em direção à arqueira | f668 inferido (47 quadros após o #1) | f683 (11,49) / f689 (11,59) = 7 quadros | f694 (11,67 s) | `B_arrow5cells_movingtarget_22-39-21_11.25s.jpg` |
| 3 | cerca de 1,2 célula (adjacente, dx 43, dy 39) | f714 (12,02 s) | f729 (12,27) / f731 (12,30) = 3 quadros (parcialmente atrás dos sprites) | f740 (12,46 s) | `B_arrow1cell_22-39-21_12.17s.jpg` |
| 4 | longe, cerca de 11 células na horizontal, 7 células para cima (cerca de 13 euclidianas; além do limite de 8 células) | não enquadrado (cerca de f1917) | f1932 (32,50) / f1942 (32,67) = 11 quadros | f1943 (32,68 s) | `B_arrowfar_launch_...32.30s.jpg`, `B_arrowfar_hit_...32.60s.jpg` |
| 5 | cerca de 9,5 células (o monstro anda para a direita, afastando-se) | não enquadrado | f2025 (34,07) / f2032 (34,19) = 8 quadros (a ponta termina 110 px antes do ponto onde o monstro estava no lançamento) | f2035 (34,24 s) | `B_arrow9cells_22-39-21_34.02s.jpg` |

Derivado: início do ataque até a flecha vista pela primeira vez = **15 quadros (252 ms)** no #1 e #3 (e 15 no #2 por inferência); flecha vista pela primeira vez até o número = **11 quadros (185 ms)** no #1, #2, #3, #4, e 10 quadros (168 ms) no #5; início do ataque até o número = 26 quadros (437 ms) no #1 e #3. Velocidade da flecha na tela: 34 a 44 px/quadro (cerca de 2.000 a 2.600 px/s), constante ao longo do voo.

## Projéteis (plano 4.7)

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| `FlightMs` | 192 ms | a flecha do tiro distante (#4) fica visível 11 quadros = 185 ms (f1932 a f1942), a ponta terminando no corpo do monstro; o número no quadro seguinte | vídeo 1, f1932..f1943 | 1 amostra distante limpa, mais 1 (#5) com 8 quadros (ponta parou antes, ver surpresas) | confirmado (dentro de um quadro) |
| `FlightFullCells` (o voo escala com as células até 8) | `192 x cells / 8` | flecha visível 10 quadros a 7,1 células (hipótese 10,0 quadros), 7 quadros a 5,3 células (hipótese 7,6), 3 quadros a 1,2 célula (hipótese 1,7; primeiros quadros escondidos atrás dos sprites), 11 quadros a mais de 8 células (limite, hipótese 11,4) | eventos #1 a #4 | 4 amostras, dispersão de cerca de 1 quadro | confirmado |
| lançamento (jogador) | `At + hitFrame x 24 x attackMT / 432`, número no lançamento + voo | lançamento = início do ataque + 15 quadros (252 ms). Com `attackMT` = 780 ms e hit frame 6 a hipótese dá 260 ms: bate. O hit frame que dá 252 ms é **5,8** (a hipótese diz que o roBrowserLegacy tem um caso especial 5,85: provavelmente este) | #1, #3 (#2 inferido) | 2 medidos, iguais | confirmado (hit frame 5,8 a 6) |
| a espera do número | número no lançamento + voo (então mais curto para um alvo próximo) | **número no lançamento + cerca de 185 ms (11 quadros) para 1,2, 5,3, 7,1 e mais de 8 células por igual**, então NÃO encurta com a distância; a flecha some 8 quadros (#3), 5 quadros (#2), 1 quadro (#1, #4) antes do número. Total início do ataque até o número = 26 quadros (437 ms) nos dois eventos enquadrados | #1, #2, #3, #4 (#5: 10 quadros) | 5 amostras, 10 a 11 quadros | **contradito se o plano quer dizer "lançamento + voo"; confirmado se quer dizer os 192 ms fixos do texto do plano 4.7** (a linha de referência diz "lançamento + voo"; corrigir a linha) |
| dano recebido e arco branco de acerto | com o número | a pose de dano do monstro, um arco de corte branco curvo mais faíscas no alvo, e o número começam todos no mesmo quadro (#1 f647, #3 f740, #4 f1943, #5 f2035) | todos | 4 amostras | novo valor (o arco branco é um efeito de acerto; SPEC-0013 ou um detalhe do overlay) |
| lançamento (monstro) | no momento do acerto | não visível (nenhum monstro atirador na filmagem) | | | não visível |
| `ProjectileHeight` | 1 célula (primeiro valor) | cerca de 35 a 40 px acima dos pés do atirador no lançamento (cauda da flecha perto do quadril); no alvo a ponta fica no meio do corpo, cerca de 30 a 40 px acima dos pés do monstro; na tela a flecha mantém a mesma inclinação da linha do chão entre os pés (-0,27 medido, -0,26 para o chão), então a altura é constante ao longo do voo. 40 px a 50 px/célula na vertical = 0,8 célula na tela, que é cerca de 1 célula em altura de mundo | #1, #4 | 2 | novo valor: cerca de 0,8 a 1 célula, manter 1 |
| trajeto da flecha | linha reta | reta, sem arco, sem queda; velocidade constante | #1, #4, #5 | muitos quadros | confirmado |
| segue um alvo em movimento? | não (voa até a posição no lançamento) | **Não.** No #2 o monstro anda em direção à arqueira; a flecha voa até onde o monstro estava no lançamento, passa pelo corpo do monstro em f687 a f689 (monstro agora à esquerda da ponta da flecha), depois some naquele ponto em f690; o número e o dano recebido aparecem então no lugar atual do monstro 5 quadros depois. No #5 o monstro se afasta andando e a flecha para 110 px antes do ponto de lançamento do monstro em f2032 | #2, #5 | 2 | confirmado |
| imagem da flecha | não está na hipótese | linha fina e plana: haste marrom-escura de cerca de 2 px de espessura, uma ponta branco-acinzentada na frente e uma pena branco-acinzentada atrás, comprimento cerca de 85 px no zoom padrão (cerca de 1,6 célula), apontando ao longo da linha de voo | `B_arrowpicture_22-39-21_10.74s.jpg` | 1 close-up, mesma aparência em todos os eventos | novo valor |
| rotação da flecha | não está na hipótese | um ângulo fixo durante todo o voo, igual à direção na tela do atirador ao alvo (15 graus acima da horizontal no #1; cerca de 25 graus no #4); a ponta sempre à frente; sem giro, sem rolar | #1, #4 | 2 | novo valor |
| ordem de desenho da flecha | | desenhada sobre o sprite do monstro ao cruzá-lo (#2 f687 a f689), sobre o sprite da arqueira no lançamento | #2, #1 | 2 | novo valor |
| flecha na posição de lançamento | | primeiro visível com a cauda já no corpo da arqueira (altura do quadril), ponta cerca de 70 a 100 px à frente do corpo | #1 f636, #2 f683 | 2 | novo valor |
| hit frame (arco) | 6 | cerca de 5,8 (ver lançamento) | | | confirmado |
| hit frame (chicote) | 6 | cerca de **4** (ver chicote) | vídeo 2 | 2 amostras | contradito |
| linhas de movimento de ataque | Dancer: 14 -> 2, 11 -> 3 | o arco mostra uma pose de puxar e soltar (um movimento; não consigo distinguir Attack3 de Attack2 sem o arquivo act); o chicote mostra um movimento com o chicote se desenrolando | | | não decidível pelas imagens |
| `ProjectilePool` | 32 | não exibido. Sobreposição: os tiros ficam 783 ms afastados e uma flecha vive no máximo 190 ms, então há 1 flecha na tela por vez | | | não visível |
| miss com arco | | **não está na filmagem** (todos os tiros de arco no vídeo 1 acertam; o número aparece todas as vezes) | | | não visível |
| ângulos de câmera | | a câmera não gira e o zoom não muda em nenhum dos vídeos | | | não visível |

## Chicote (shot 13, vídeo 2)

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| projétil para o chicote | nenhum | nenhum: nenhum objeto voador. O chicote vermelho faz parte do movimento do sprite da dançarina: enrolado na mão em repouso (f1132 a f1139), desenrolado numa linha longa apontando para cima e à direita (f1140 a f1146; cerca de 130 px de comprimento, passando do monstro adjacente, então não mira o alvo), depois enrolado de novo (f1152) | `B_whip_22-41-02_19.01s.jpg` | 3 ataques vistos iguais | confirmado |
| início do ataque até o número | hit frame 6 (cerca de 7,6 quadros com attackMT 380) | o chicote se desenrola em f1140 (19,09 s); o número, o dano recebido do alvo e o arco branco aparecem em f1145 (19,18 s): **5 quadros = 84 ms**. O ataque anterior: arco branco em f1125, 20 quadros antes de f1145. 84 ms = 4 quadros de 24 ms x (380 / 432), então o hit frame é cerca de 4 | f1139 a f1146; acerto anterior f1125 (mesma regra de pose) | 2 amostras | **contradito** (não 6; 4 ou 3,6 a 4,5) |
| duração do movimento | ajustada a `attackMT` | o movimento de desenrolar até o recuo dura f1140 a f1152 = 12 quadros (210 ms); o intervalo entre ataques é 20 quadros (336 ms) com ASPD 181 (amotion 380 ms pela fórmula; o ASPD exibido pode incluir uma mudança de buff) | | 2 amostras | novo valor |
| o número | | mostrado no alvo quando o acerto começa, com o arco branco; sem espera | f1145 | 2 | novo valor |
| efeito | | arco de corte branco curvo mais uma faísca no alvo no hit frame, o mesmo efeito do acerto do arco | | | novo valor |

## Outras linhas que estes vídeos respondem

| Seção / linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| Timeline: momento do acerto | `At + attackMT` | para o arco: At + 252 ms (lançamento da flecha) + 185 ms = At + 437 ms com `attackMT` cerca de 780; então o número fica em `At + 0,56 x attackMT`, não `At + attackMT` | #1, #3 | 2 amostras | **contradito** para ataques à distância (a própria fórmula do plano 4.7, lançamento + 192, dá 260 + 192 = 452 ms, que bate) |
| Timeline: momento do acerto (chicote) | `At + attackMT` | At + 84 ms com `attackMT` cerca de 380 | vídeo 2 | 2 | contradito |
| `NumberMs` (1.500 ms), alpha, escala | `Damage.js` | o número do #4 (primeiro em f1943 = 32,68 s) ainda é fracamente visível em 33,45 s (0,8 s depois) e sumido em 34 s: plausível com desvanecimento de 1,5 s, não medido exatamente | vídeo 1 | 1 | não medido |
| tamanho do número | tamanho de mundo | os dígitos escalam de grande para pequeno enquanto sobem, como na hipótese (ver as folhas `B_arrow*`, a série "3 7 3") | vídeo 1 | qualitativo | confirmado qualitativamente |

## Regras e surpresas (que o plano não conhece)

1. **O número não espera pela flecha, espera 11 quadros fixos (cerca de 185 ms, igual ao voo de 8 células) após o lançamento, qualquer que seja a distância.** Um alvo próximo vê a flecha sumir até 8 quadros antes do número. Fazer `Times` retornar `arrives = launch + 192 ms` para o número quando o atacante é um jogador (o texto "número no lançamento + 192 ms" do plano); a linha de referência "lançamento + voo" está errada para o número (certa para o desaparecimento da flecha).
2. A flecha voa até a posição do alvo no lançamento e some ali mesmo se o alvo se moveu (#2, #5). O número e o dano recebido ficam no lugar atual do alvo.
3. Início do ataque até o lançamento da flecha é 15 quadros com attackMT 780 (hit frame 5,8): o 6 da hipótese está certo para o arco (dentro de 1 quadro). Para o chicote é cerca de 4. O hit frame precisa de um valor por arma (arco 5,8 a 6, chicote 4).
4. O arco de corte branco curvo mais faíscas no alvo em todo acerto (arco e chicote, acertos normais) é um efeito de acerto que não está no plano.
5. Comprimento da flecha cerca de 85 px (cerca de 1,6 célula), fina; a cauda da flecha já está no corpo da arqueira no seu primeiro quadro, então o desenho pode começar na posição do atirador.
6. No #5 a flecha termina 110 px (cerca de 2 células) antes da posição do monstro no lançamento em f2032, após apenas 8 quadros; o voo ali não teve o comprimento total. Causas possíveis: as posições mostradas no lançamento diferem do que li, ou o voo da flecha usa a célula alvo que o servidor conhecia. Uma amostra: não confiar nisso.
7. Escala da célula: 52 x 50 px por célula no zoom padrão (o cursor do chão), inclinação quase de cima para baixo.
8. A pose de dano recebido do monstro, o número e o arco começam no mesmo quadro; para um arco o monstro não é ferido quando a flecha passa por ele (#2).

## Não respondido por esta filmagem

- Miss com arco ou chicote; imagens de miss próprio; variantes de ângulo de câmera; monstros arqueiros (shot 12); armas de fogo, shuriken, instrumentos.
- O quadro exato de início de ataque dos eventos #2, #4, #5 (inferido ou não enquadrado).
- Se o número do movimento de ataque é 2 ou 3 para o arco (precisa de comparação de `act`).
- O hit frame do chicote precisa de mais amostras com outro ASPD.

## Quadros-chave salvos (nesta pasta)

- `B_attackstart_22-39-21_10.40s.jpg`: a dançarina f618 a f641, início do ataque f621, flecha em f636.
- `B_arrow7cells_22-39-21_10.40s.jpg`: evento 1, f618 a f653 (flecha, número e arco de acerto em f647).
- `B_arrow5cells_movingtarget_22-39-21_11.25s.jpg`: evento 2, a flecha passando por um monstro que anda.
- `B_arrow1cell_22-39-21_12.17s.jpg`: evento 3, alvo adjacente, flecha sumida 8 quadros antes do número.
- `B_arrowfar_launch_22-39-21_32.30s.jpg`, `B_arrowfar_hit_22-39-21_32.60s.jpg`: evento 4, o tiro distante.
- `B_arrow9cells_22-39-21_34.02s.jpg`: evento 5.
- `B_arrowpicture_22-39-21_10.74s.jpg`: o close-up da flecha, 8 vezes.
- `B_whip_22-41-02_19.01s.jpg`, `B_whip_wide_22-41-02_18.85s.jpg`: o ataque de chicote f1125 a f1157.
- `B_aspd_bow_22-39-21_11.00s.jpg`, `B_aspd_whip_22-41-02_19.00s.jpg`: as janelas de status (ASPD 161 e 181).
