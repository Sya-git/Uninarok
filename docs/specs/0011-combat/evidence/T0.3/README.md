# Evidência T0.3: a marca de alvo (FR-16, shot 17)

Medido em `Ragnarok 2026-11-22 22-32-58.mp4` (acólito, mãos nuas, poring), `22-39-21.mp4` e `22-41-02.mp4` (dançarina, Roween), 1920 x 1080, cerca de 59,5 fps (quadro = `round(t * fps)`). Ferramenta: template match do OpenCV na marca (um venv, não mantido); `mark_track_22-32-58.json` contém `(frame, time, score, x, y)` para cada segundo quadro (score acima de 0,75 = marca vista).

## O que é a marca
Um pequeno **diamante branco facetado apontando para baixo** (uma gema lapidada), de cerca de 22 x 15 px em 1080p, com contorno escuro: `mark_sprite_26x18_x8.png` (o recorte de 26 x 18, 8 vezes maior). É uma imagem plana, sempre na vertical, não girada com a câmera, sobre o monstro atacado. Não é um dos colchetes verdes de canto (esse é o cursor da célula do chão).

## Quando aparece e some (22-32-58)
| Trecho (s) | O que acontece | Leitura |
|---|---|---|
| 17,55 a 18,24 | O ponteiro vira o cursor de ataque sobre o poring em 17,55; a marca está lá em 17,63 e permanece durante o golpe cujo número `26` aparece em 17,85; some em 18,24 | ataque único: exibida desde o clique, some após o golpe |
| 20,29 a 21,13 | Clique em 20,2 num poring a 4 células; a marca aparece em 20,29 e **se move com o monstro enquanto o acólito anda até ele**; o número `26` aparece em 21,25; a marca já sumiu em 21,25 | exibida também durante a aproximação; some por volta do momento do acerto (0,1 s antes) |
| 35,40 a 35,91 | Clique num poring parado em 35,3; o número `26` aparece em 35,95; a marca some em 35,91 | some por volta do momento do acerto (0,04 s antes) |
| 3,90 a 7,00 | Vários golpes e erros com a marca permanecendo durante eles (o dono manteve o ataque) | ataque contínuo: permanece até o ataque parar |
| 10,47 a 11,95, 37,05 a 39,5, 40,55 a 43,2, 44,0 a 46,4 | A marca segue monstros que andam | segue o monstro |

Leitura para um ataque **único**: a marca some no momento do acerto do seu próprio golpe (o momento em que seu número aparece), entre 0,12 s antes e 0,4 s depois (três amostras: -0,04 s, -0,12 s e cerca de +0,4 s). Primeiro valor `TargetMarkSingleMs` = 0 após o momento do acerto; a refinar com mais ataques únicos.

## Onde flutua
- Segue a posição do monstro na tela quadro a quadro, e também flutua por conta própria: sobre um poring parado seu y é 514 px em 4,6 a 5,0 s, 527 a 529 em 5,45 a 5,86 s e 515 de novo em 6,66 s, uma flutuação lenta de cerca de 15 px com período de cerca de 2,1 s, igual à ação 3 de `cursors.act` (10 px de sprite x 1,5; encontrada no T11.2). *(Uma leitura anterior, "sem oscilação independente", veio dos 0,3 s de 4,7 a 5,0 s, em que a marca está no topo da sua flutuação.)*
- Altura: **cerca de 66 px acima do topo do sprite em pé** na visão padrão: poring (topo 580, centro da marca 514) e Roween (cerca de 65 a 70). A marca não está presa ao topo do quadro *atual*: sobre uma Roween que se empina a marca fica na altura em pé (`mark_roween_22-39-21_and_22-41-02.jpg`, imagem da esquerda). Os sprites são pequenos, então isso se lê como "uma altura fixa acima dos pés, dependendo do monstro": cerca de 93 px acima dos pés do poring e cerca de 125 px acima dos da Roween.
- O tamanho não muda com o monstro.

## Não resolvido
- Se a altura depende da altura do sprite do próprio monstro ou de um campo de dados do monstro; apenas dois monstros.
- Se a imagem e o seu tamanho mudam com o zoom da câmera (a filmagem está em um só zoom).
- O tempo do ataque único precisa de mais amostras; o vídeo tem três.
