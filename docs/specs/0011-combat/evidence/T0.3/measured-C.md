# T0.3 parte C: adaga dupla, katar, ataque duplo (filmagem do Ragnarok Online CLASSIC)

Vídeos (gravações de celular em retrato do RO Classic, 1080 x 1920; quadro = `round(t * fps)`):
- **dual**: `Basic Dual Dagger Assassin`, 60 fps, 89 s. Janela de status no quadro (quadro-chave `C_status-aspd172_dual_t5.jpg`): Aspd **172**, Critical 1, Agi 99+26, duas adagas (+5 Damascus e outra adaga +5), Thief Clothes.
- **a188**: `188aspd permanent crit ... assassin cross`, 29,97 fps, 17,6 s (katar, crítico permanente, 188 ASPD; a janela de status não está na tela).
- **crit**: `Crit SinX v Tao Gunka`, 60 fps, 67 s (katar, críticos; ASPD não está na tela).

Todos os números de quadro abaixo são quadros daquele vídeo; "+n" é n quadros após o quadro indicado (60 fps: 1 quadro = 16,7 ms; a188: 33,4 ms). As contagens de quadros foram lidas a olho em folhas de zoom de 1 a 3 quadros: erro de cerca de +-1 quadro (a188 +-1 quadro = +-33 ms).

## Timeline (plano §4.6)

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| `MultiHitMs` (intervalo entre as partes de um ataque duplo) | 200 ms | **100 ms (6 quadros)** entre a parte 1 e a parte 2 | dual: partes 549 / 549 em f162 e f168; 429 / 429 em f4719 e f4725 (78,65 s, 78,75 s) | alta (2 amostras, ambas 6 quadros) | **contradito**: 100 ms |
| total do multi-hit, quando aparece | com a última parte | um total amarelo aparece **com a primeira parte** (a soma corrente até então) e é **substituído por uma nova soma corrente a cada número seguinte do mesmo ataque**, incluindo o número da mão esquerda (ver "Como nosso timing difere") | dual: amarelo 549 em f162 (com a parte 1), 1098 em f168, 1261 em f184; segunda amostra amarelo 429 (f4719), 858 (f4725), 1009 (f4740) | alta para o padrão, média para a regra por trás | **novo valor** |
| total do multi-hit, sobre um jogador | nenhum | não visível (todas as amostras são em monstros) | - | - | não visível |
| `LeftHandMs` | 350 ms | **número da mão esquerda 20 a 21 quadros após a primeira parte / mão direita: 333 a 350 ms** (cerca de 14 quadros = 233 ms após a segunda parte de um ataque duplo) | dual: f162 -> f182 (20), f4719 -> f4740 (21); ataques não duplos: direita 532 em f227 -> esquerda 168 em cerca de f247 (20) | alta | **confirmado** (333 a 350 ms; manter 350 ou usar 340) |
| `StandbyMs` / pose de standby | -1 | não medido: o personagem está batendo o tempo todo; após um ataque o sprite mostra uma pose de prontidão (braços à frente, f174-f180 e f190-f195, adaga para cima) que mantém até o próximo golpe | folha dual z6 | baixa | não visível (sem período ocioso) |
| momento do acerto (`attackMT`) | At + attackMT | o **flash de acerto do monstro começa no mesmo quadro em que o primeiro número aparece**: f162 para o primeiro golpe, f183 para a mão esquerda; o número e o flash estão sincronizados, o rastro da arma começa ANTES deles (f4708 o rastro começa, f4719 o número: 11 quadros) | folhas dual z2, z6 | média: o início do golpe de cada mão é difícil de distinguir | consistente com "número no momento do acerto", não o bastante para ler início do golpe vs acerto |
| movimento de dano recebido | `attackedMT` | o monstro faz um encolhimento (achatado, rosto escuro) por cerca de 12 quadros (200 ms): f162 a f173 para o primeiro golpe | dual z6 | média | **novo valor**: cerca de 200 ms por golpe, reiniciado pelo golpe seguinte |

## Animação de ataque

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| um ciclo de ataque (número direito ao próximo número direito) com ASPD 172 | amotion = 2000 - 10 x 172 = **280 ms** (Hercules, abaixo de 190: `amotion = 2000 - aspd x 10`) | **cerca de 533 ms (31 a 32 quadros)**: números da mão direita em f196, f227, f259, f291 (31, 32, 32 quadros) e mais 4 com 30 a 39 quadros. Isso é **cerca de 1,9 x amotion** | folhas dual z5, z6 | alta para os 533 ms; a razão (dual wield, ou este cliente) não é conhecida | **novo valor**; sinalizar para o plano: ver "Regras e surpresas" 1 |
| um ciclo de ataque, katar | ASPD 188 -> amotion 120 ms | **cerca de 230 a 250 ms: 7 quadros a 29,97 fps (a188) e 15 quadros a 60 fps = 250 ms (crit f1226 -> f1241)**, de novo cerca de 2 x amotion (a188 ASPD 188 -> 240 ms; o ASPD de `crit` não está na tela) | folha a188 z7: novos números grandes a cada cerca de 7 quadros; crit z8 | média | **novo valor**, mesmo fator 2 |
| qual de Attack1/2/3 (adaga dupla) | Attack3 | **um movimento contém dois golpes, um com cada adaga**: rastro de corte da adaga direita para a esquerda (f183 a f190), depois o braço esquerdo estendido para a direita com uma estocada (f164 a f166, f197 a f201), depois de volta à pose de prontidão; o movimento não é uma única estocada. Isso bate com o Attack3 de duas armas do assassino; os sprites não foram comparados com uma referência de Attack2 | dual z6 | média (sem clipe de referência de Attack2) | **consistente** com Attack3 |
| qual movimento (katar) | Attack3 | não verificado no nível do sprite (o personagem é pequeno demais e escondido pela explosão estrelada) | - | - | não visível |
| golpes reiniciam ou se sobrepõem | - | os golpes **não** se sobrepõem: o sprite termina o golpe, a pose de prontidão aparece entre eles (f174 a f180, f190 a f195), depois o próximo movimento começa; o ciclo são os 33 quadros de "pose A a pose A" (f165 -> f198) | dual z6 | média | **novo valor** |
| duração do movimento vs ciclo | `FitMs` ajusta o movimento a `attackMT` | o movimento visível ocupa todo o ciclo de 533 ms: pose A f165, prontidão f174 a f180, golpe f183 a f190, prontidão f190 a f195, pose A f197; ou seja, o sprite é esticado ao longo do ciclo, não tocado em 280 ms e depois ocioso | dual z6 | média | consistente com ajuste a um ciclo de cerca de 530 ms |

`attackMT` derivado que o servidor enviaria: a fórmula diz 280 ms (ASPD 172), a filmagem diz que o sprite e os números se repetem a cada 533 ms. Ou o original envia `attackMT` = 2 x amotion para quem usa duas armas, ou este servidor Classic envia. Os dados da parte C não conseguem dizer qual; a cadência de uma mão (não dual) deve vir da filmagem das partes A/B (chicote, mão nua) para comparar.

## Números (plano §4.8)

| Linha | Hipótese | Medido | Evidência | Confiança | Veredicto |
|---|---|---|---|---|---|
| número num monstro | branco | **branco** com contorno preto, dígitos altos | dual todos, crit f1212 | alta | confirmado |
| imagem do número, início e movimento | escala 4 -> 0, para cima e +x | uma parte aparece **muito grande (cerca de 4 x), baixa, e encolhe enquanto sobe e desvanece**; os números da mão esquerda e da direita ficam à esquerda e à direita um do outro; nenhuma deriva lateral maior que alguns px foi visível | dual z3, z9 | média | consistente |
| vida `NumberMs` | 1.500 ms | **pelo menos 1,2 s até cerca de 1,5 s**: 519 (f196) ainda é legível em f276 (4,6 s... ver a seguir), 163 (f219) é pequeno em f243 (4,05), então mais curto que 1,5 s para os pequenos; 549 (f162) é visível pequeno em f216 (3,60, 0,9 s) | dual z9 | baixa (os números encolhem até ficar minúsculos; o desvanecimento não é resolvido) | não contradito |
| crítico (katar) | (0,9, 0,9, 0,15) sobre msg 3 | **dígitos amarelos** (amarelo vivo com contorno preto) sobre uma **explosão estrelada de 8 pontas laranja-avermelhada** (msg 3), com linhas de rastro branco-amareladas ao redor do acerto; cada crítico tem a sua própria explosão estrelada; a explosão tem **cerca da largura do número (cerca de 1,3 x a largura de 3 dígitos)** e fica atrás dele | a188 z7, crit z8 | alta | imagem confirmada; a cor do dígito parece (1, 1, 0), amarelo totalmente saturado em vez de 0,9,0,9,0,15 (JPEG 4:2:0; baixa confiança) |
| segundo número do katar | - | um ataque de katar dá **dois críticos**: um grande (cerca de 730 a 740 em `crit`, cerca de 1160 em a188) e um **menor com cerca de 20 % do primeiro** (149 / 150 em `crit`; cerca de 237 em a188 contra 117x?): ambos têm a explosão estrelada; o pequeno aparece **5 quadros (83 ms) depois** do grande (f1241 grande, f1246 pequeno em `crit`); em a188 os dois (117x e 23x) ficam a cerca de 3 quadros (100 ms) de distância | crit z8, a188 z7 | média | **novo valor**: katar = dois números por ataque, a cerca de 85 a 100 ms de distância, ambos críticos quando o ataque é crítico |
| total do multi-hit | (0,9, 0,9, 0,15), amarelo-esverdeado | **amarelo vivo, simples (sem explosão estrelada, sem caixa preta): mesma fonte de um crítico**, menor que as partes quando aparece pela primeira vez (a escala cresce de minúscula a cerca de 1,5 x de uma parte) e depois **fica quase parado por cerca de 2,5 s** | dual z5: 1261 de f184 (3,07 s) a cerca de f336 (5,6 s) | alta | consistente com TotalMs 3.000 ms (2,5 s vistos) e `TotalHeight`: a cerca de 1,5 alturas de dígito acima da cabeça do alvo |
| altura / escala do total (`TotalHeight`, `TotalScale`) | 7 células, 2 | o total fica **cerca de 80 px (cerca de uma altura de personagem) acima da cabeça**, no mesmo lugar a cada atualização; seu primeiro quadro é pequeno (cerca de 0,4 x do tamanho final) e cresce ao longo de cerca de 6 quadros | dual z3 f168 -> f172 | média | **novo valor** (crescimento a partir de pequeno, não 2 constante) |
| densidade de números | mais novo sobre mais antigo | **os números se sobrepõem, não empilham**: voam no mesmo lugar e cobrem uns aos outros, o mais novo desenhado sobre o mais antigo (o 163 branco sobre o 1261 amarelo, etc.); sem reposicionamento | dual z5, a188 z7: até 8 grupos de dígitos ao mesmo tempo | alta | confirmado `order: newer over older` |
| miss sobre um jogador | vermelho | **"Miss" vermelho** aparece sobre o personagem **próprio** (pequeno, à esquerda) em `crit` f1214 a f1224; "Miss" branco sobre o monstro | crit z8, dual z6 ("Miss" branco sobre o poring) | alta | confirmado |
| dano sobre um jogador | vermelho | dígitos vermelhos (`92`, 9 7 5 vermelho em a188 em 7,5 s) | crit 54 s, a188 7,5 s | média (quadros sem zoom) | cor confirmada |

## Como nosso timing difere

Original (adaga dupla, ASPD 172) em números; f = quadro a 60 fps; f0 = o quadro em que o primeiro número de um ataque aparece.

1. **Partes do ataque duplo.** Original: parte 1 em f0 (número branco grande, o monstro se encolhe no mesmo quadro), **parte 2 em f0 + 6 (100 ms)**, cada uma um número branco separado. Nosso: 0 e 200 ms. Mudar `MultiHitMs` para 100.
2. **Total.** Original: um total amarelo aparece **em f0 junto com a parte 1** e mostra a soma corrente (549); em f0 + 6 é **substituído** por 1098; o número da mão esquerda em f0 + 20 o torna **1261** (= 549 + 549 + 163) em f0 + 22. Toda atualização é um número pequeno novo que cresce; o mais antigo some na atualização (1098 visível por cerca de 220 ms, 1261 por cerca de 2,5 s). Nosso: um total com a última parte, apenas sobre um monstro. Então: o original mostra um total corrente, primeiro número na parte 1, e **inclui a mão esquerda** (uma segunda amostra: 429, 858, 1009 = 858 + 151). Um total é mostrado apenas para um ataque com ataque duplo; direita mais esquerda simples (532 + 168) não mostrou nenhum.
3. **Mão esquerda.** Original: **20 a 21 quadros (333 a 350 ms) após a parte 1**, ou seja, 14 a 15 quadros (233 a 250 ms) após a parte 2. Nosso: 350 ms após o número da mão direita (parte 1 ou a última parte?): igual quando contado a partir da parte 1 (confirmado), 100 ms atrasado se contado a partir da última parte.
4. **Ciclo.** Original: a sequência inteira (direita, parte dupla opcional, esquerda) se repete a cada **cerca de 533 ms** com ASPD 172. Um amotion de servidor de 280 ms daria um ciclo de 280 ms; a filmagem mostra 1,9 x isso. Se nosso `UnitClock` tocar o movimento com `attackMT` = 280 ms e repetir, mostraríamos cerca do dobro da taxa de ataque do original, com o número da mão esquerda (+350 ms) caindo depois do número do próximo golpe da mão direita (+280 ms): a ordem seria R L R em vez de R, L, R com a mão esquerda antes da próxima direita (original: R em 0, L em +350, próximo R em +533).
5. **Katar.** Original: dois críticos por ataque, o pequeno 83 a 100 ms após o grande, o ciclo de 230 a 250 ms. O nosso não tem regra de katar (o fluxo de acertos é o do servidor).

## Regras e surpresas

1. O ciclo visível do original (533 ms com ASPD 172; 230 a 250 ms com ASPD 188 e em `crit`) é cerca de **2 x (2000 - 10 x ASPD)**. Não sabemos se o servidor envia o amotion dobrado em `attackMT`/`sDelay` de `ZC_NOTIFY_ACT` (dual wield do Hercules: o amotion da direita e da esquerda são somados, depois x 7/10, então para duas adagas o amotion é cerca de 1,4 x o de uma adaga) ou se este servidor Classic difere. Deve ser verificado no T9 contra o Hercules ao vivo: usar o `amotion` do próprio servidor, nunca uma fórmula.
2. O total amarelo inclui o dano da mão esquerda e é atualizado conforme os números chegam; não é "amarelo-esverdeado" neste cliente: é o mesmo amarelo dos dígitos críticos, sem a explosão estrelada.
3. A ordem de desenho dos números segue a chegada; os dígitos se sobrepõem (ver densidade).
4. As partes de um ataque duplo são **brancas** (alvo monstro), como acertos únicos: confirmado (`2 9`, `4 2 9` branco grande).
5. Este é o Classic: a fonte tem espaçamento maior que o `DigitSpacingPx` 2 do plano (não medido); os totais amarelos pequenos que permanecem são desenhados menores que as partes.
6. Não respondível pela parte C: a duração exata e o desvanecimento do número, a pose ociosa após uma luta, Attack2 vs Attack3 no nível do sprite (precisa de um clipe de referência de uma classe de Attack2), a cadência de uma mão com um ASPD conhecido, um ataque duplo sobre um jogador.

## Quadros-chave (nesta pasta)

- `C_doubleattack-parts-L_dual_t2.6-3.6.jpg`: f156 a f216 a cada 2 quadros, ataque duplo 549 + 549 (f162, f168), amarelo 549 -> 1098 -> 1261, mão esquerda 163 em f182.
- `C_player-poses_dual_t2.6-3.4.jpg`: todos os quadros f156 a f203, recorte próximo do personagem: poses, o encolhimento do monstro.
- `C_doubleattack-429_dual_t78.4-78.8.jpg`: todos os quadros f4704 a f4727, segundo ataque duplo, 429 em f4719 e f4725, 429 / 858 amarelos minúsculos.
- `C_RL-cadence_dual_t3.6-6.0.jpg`: números direito e esquerdo alternando (163 / 532, 168 / 531, 167 / 533, 159 / 495, 201 / 508), 3 quadros de distância.
- `C_number-lifetime_dual_t3.6-4.6.jpg`: recorte largo, como os números sobem, encolhem, permanecem; o 1261 amarelo.
- `C_status-aspd172_dual_t5.jpg`: janela de status, Aspd 172, equipamento.
- `C_katar-crit_188aspd_t1.5-2.5.jpg`: críticos de katar a cada quadro a 29,97 fps (explosão estrelada, dígitos amarelos).
- `C_katar-crit-pairs_critTao_t20.2-20.8.jpg`: críticos de katar a cada quadro a 60 fps: 149 f1214, 728 f1226, 730 f1241, 149 f1246; "Miss" vermelho sobre o personagem próprio.
