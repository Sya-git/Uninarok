# Conferência visual das skills (SPEC-0014)

Compare cada skill em jogo com o GIF dela na cópia local, `gifs/<IdName>.gif` (vindo do browiki; a origem de cada um está em `gifs/index.csv`), e preencha `Resultado` e `Observação`. Só essas duas colunas são editadas à mão; as outras são refeitas pelo comando `Tools/Ragnarok/Skills/Update Visual Check List`. Uma barra vertical na observação se escreve `\|`.

Em `Efeitos`, `PorGolpe <id>` é o efeito por golpe que a regra dá à skill; o `PorGolpe` só toca se a skill causar dano.

Valores aceitos em `Resultado`:

- `não conferida`: ainda não comparada
- `aprovada`: o visual confere
- `reprovada`: a observação diz o que difere
- `sem GIF`: a skill não tem página ou GIF
- `fora do escopo`: pertence a outra spec ou ao BACKLOG; a observação diz o motivo. Com só parte do visual fora, o resto é conferido e dá o resultado, e a observação diz qual parte ficou fora

Contagens (skills na lista: 366):

- não conferida: 304
- aprovada: 54
- reprovada: 6
- sem GIF: 0
- fora do escopo: 2

## Lista

| Id | IdName | Nome (en-US) | Nome (pt-BR) | Job | Efeitos | Resultado | Observação |
|---|---|---|---|---|---|---|---|
| 142 | NV_FIRSTAID | First Aid | Primeiros Socorros | JT_NOVICE | Caster 309; Hit 0; Success 309; PorGolpe 16 | reprovada | O visual confere, mas em jogo o 309 toca duas vezes juntas (papéis Caster e Success). |
| 143 | NV_TRICKDEAD | Play Dead | Fingir de Morto | JT_NOVICE | sem efeito; PorGolpe 16 | aprovada | Sem efeito, como no GIF. O uso (0x09CB, sem ação de uso) mostra o nome, e o ícone 29 deita o personagem pela ação Dead: cai e fica deitado, como no GIF. Confirmado pelos testes TrickDeadTests e ADeadUnit_Falls_AndOneThatComesIntoViewDead_Lies e pelos quadros do ACT. Conferido no preview e no código, não em jogo. |
| 5 | SM_BASH | Bash | Golpe Fulminante | JT_SUPERNOVICE | Casting 16; Hit 0, 1; PorGolpe 16 | aprovada | Cast instantâneo; o clarão 16 por golpe toca uma vez e os golpes 0 e 1 conferem com o GIF. Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/SM_BASH.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; no GIF os golpes 0 e 1 se sobrepõem (quadros 15 e 16) e o anel não se separa; nada contradiz. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/SM_BASH.gif, em compare-gamma/compare-SM_BASH.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere em Gamma: o clarão 16 no espadachim de 0 a +500 ms, o anel do golpe 0 e os raios do 1, na cor e no brilho do GIF; o golpe sai 100 ms antes só pelo atraso de ataque da simulação. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 6 | SM_PROVOKE | Provoke | Provocar | JT_SUPERNOVICE | Casting 16; Hit 0; Success 67; PorGolpe 16 | aprovada | Reconferida após a T14.1 (saiu o Target 67, que só tocava com dano). Sem dano (0x09CB): o Success 67 (anel e bobo) toca uma vez no alvo, como no GIF. Conferido no preview e no código, não em jogo. |
| 7 | SM_MAGNUM | Magnum Break | Impacto Explosivo | JT_SUPERNOVICE | Caster 17; Casting 16 | aprovada | A cúpula 17 toca uma vez no conjurador, como no GIF (o GIF mostra a cúpula, não o 49), e o Casting 16 não toca (sem cast). Sem o Hit 49 (D35), os alvos ficam limpos durante e depois da cúpula, só com o número. Reconferida após a Fase 17 (T17.7) contra gifs/SM_MAGNUM.gif; conferido no preview e no código, não em jogo. Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/SM_MAGNUM.gif, em compare-gamma/compare-SM_MAGNUM.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere em Gamma: a cúpula 17 cresce em +100 ms, fica cheia em +200 ms e some até +400 ms, na cor e no brilho do GIF. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 8 | SM_ENDURE | Endure | Vigor | JT_SUPERNOVICE | Caster 11; Casting 16; Hit 0; PorGolpe 16 | aprovada | Depois da T13.4 o 11 toca uma vez (Caster, no 0x09CB); confere com o GIF. Conferido no preview e no código, não em jogo. |
| 10 | MG_SIGHT | Sight | Chama Reveladora | JT_SUPERNOVICE | sem efeito; PorGolpe 12 | fora do escopo | A chama que gira em volta do mago é visual do estado Sight (efeitos por status, BACKLOG); a skill em si não tem efeito, como no cliente. |
| 11 | MG_NAPALMBEAT | Napalm Beat | Ataque Espiritual | JT_SUPERNOVICE | Hit 0, 1 | aprovada | A aura de cast e os golpes 0 e 1 conferem, e o lock-on (60) toca em laço no alvo durante o cast e o segue: anel com estrela que gira e alterna ciano e vermelho, como no GIF. Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/MG_NAPALMBEAT.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; nos quadros 49 e 50 o anel aparece quase de frente, baixo em volta do cristal: o alvo virado para o sul. Quem golpeia está a oeste; o rumo antigo o mostraria de perfil. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. |
| 12 | MG_SAFETYWALL | Safety Wall | Escudo Mágico | JT_SUPERNOVICE | sem efeito | aprovada | O cast (aura 58 e marcador 513) confere. A unidade 126 toca o 315 no modo de unidade: a espiral rosa (safetywall.str, Loop once, com o ef_glasswall) sobe uma vez e as três paredes rosa (rising_bands/315.proc) ficam de pé, numa coluna sólida da largura de cerca de uma célula, até a unidade sair (vistas até 15 s), como no GIF. Reconferida após a Fase 17 (T17.7) contra gifs/MG_SAFETYWALL.gif; conferido no preview e no código, não em jogo. |
| 13 | MG_SOULSTRIKE | Soul Strike | Espíritos Anciões | JT_SUPERNOVICE | ToTarget 15; Hit 0, 1 | aprovada | Cast com aura e lock-on, como no GIF. No dano de 5 golpes o 15 lança cinco almas brancas com rastro, em arco, do conjurador ao alvo; cada chegada dá o tempo do golpe (resultado retido) e toca o Hit 0 e o 1 com o número, a cerca de 175 ms um do outro, como no GIF (cerca de 170 ms). Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/MG_SOULSTRIKE.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; nos cinco golpes (quadros 56 a 75) o anel é o mesmo, quase de frente e baixo em volta do cristal: o alvo virado para o sul, como no Ataque Espiritual sobre o mesmo cristal. Quem golpeia está a oeste; a repetição descarta um rumo sorteado. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. |
| 14 | MG_COLDBOLT | Cold Bolt | Lanças de Gelo | JT_SUPERNOVICE | Target 26; Hit 51 | aprovada | A queda das lanças (26) e o 51 conferem, e o lock-on (60) toca em laço no alvo durante o cast e o segue: anel com estrela que gira e alterna ciano e vermelho, como no GIF. Conferido no preview e no código, não em jogo. Fica fora o erro no sprite das lanças que o dono viu em jogo (BACKLOG). |
| 15 | MG_FROSTDIVER | Frost Driver | Rajada Congelante | JT_SUPERNOVICE | ToTarget 27; Hit 28 | aprovada | Cast com aura e lock-on, a linha de espinhos 27 do conjurador ao alvo e o estouro 28 conferem com o GIF, e o quadrado de gelo do 51 não toca mais (D37). O bloco de gelo do congelado é estado (BACKLOG), fora do escopo. Reconferida após a Fase 17 (T17.7) contra gifs/MG_FROSTDIVER.gif; conferido no preview e no código, não em jogo. |
| 16 | MG_STONECURSE | Stone Curse | Petrificar | JT_SUPERNOVICE | Hit 0; Success 23 | aprovada | Reconferida após a T14.1 (saiu o Target 23, que só tocava com dano). Aura e lock-on (60) durante o cast; sem dano, o Success 23 (pedras, coluna e anéis) toca uma vez no alvo, como no GIF. Conferido no preview e no código, não em jogo. |
| 17 | MG_FIREBALL | Fire Ball | Bolas de Fogo | JT_SUPERNOVICE | ToTarget 24; Hit 49, 1 | aprovada | Cast com aura e lock-on conferem. O 24 dá o golpe na chegada (HitOnArrival, D59): o resultado é retido e o 49, o 1 e o número saem quando a última bola chega (832 ms depois do pacote na simulação), com as bolas já no alvo, como no GIF. Reconferida após a Fase 17 (T17.7) contra gifs/MG_FIREBALL.gif; conferido no preview e no código, não em jogo. |
| 18 | MG_FIREWALL | Fire Wall | Barreira de Fogo | JT_SUPERNOVICE | Hit 49 | aprovada | Cast com aura e marcador 513 e o 49 em cada golpe conferem. As três unidades 127 tocam o 25 no modo de unidade (D34): a parte de 640 ms recomeça a cada 512 ms e as chamas ficam acesas o tempo todo até a unidade sair (vistas até 6 s), como no GIF. Reconferida após a Fase 17 (T17.7) contra gifs/MG_FIREWALL.gif; conferido no preview e no código, não em jogo. |
| 19 | MG_FIREBOLT | Fire Bolt | Lanças de Fogo | JT_SUPERNOVICE | Target 31; Hit 49 | aprovada | As lanças 31 e o 49 conferem, e o lock-on (60) toca em laço no alvo durante o cast e o segue: anel com estrela que gira e alterna ciano e vermelho, como no GIF. Conferido no preview e no código, não em jogo. |
| 20 | MG_LIGHTNINGBOLT | Lightning Bolt | Relâmpago | JT_SUPERNOVICE | Target 29; Hit 52 | aprovada | O raio 29 e o 52 conferem, e o lock-on (60) toca em laço no alvo durante o cast e o segue: anel com estrela que gira e alterna ciano e vermelho, como no GIF. Conferido no preview e no código, não em jogo. |
| 21 | MG_THUNDERSTORM | Thunder Storm | Tempestade de Raios | JT_SUPERNOVICE | Ground 30; Hit 0 | aprovada | Cast com aura e marcador 513 confere. Sem o Target 30 (D36), toca uma tempestade só, a do Ground 30 no centro, e o Hit 0 em cada golpe, como no GIF. A unidade 0x86 é tipo sem desenho (D38): nenhum quadrado laranja. Reconferida após a Fase 17 (T17.7) contra gifs/MG_THUNDERSTORM.gif; conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/MG_THUNDERSTORM.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; nos quadros 128 e 140 o mesmo arco aparece no alto à esquerda do cristal em golpes diferentes (rumo fixo por alvo), mas os raios cobrem o resto e a direção não se determina; nada contradiz. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. |
| 24 | AL_RUWACH | Ruwach | Revelação | JT_SUPERNOVICE | Hit 1; PorGolpe 12 | fora do escopo | A esfera azul que gira em volta do noviço no GIF é visual do estado Ruwach (efeitos por status, BACKLOG); o uso chega sem dano (0x09CB), sem Success, e não toca efeito. O Hit 1 e o PorGolpe 12 só tocam quando o estado revela alguém (pacote de dano), o que só se confere em jogo. Conferido no código, não em jogo. |
| 25 | AL_PNEUMA | Pneuma | Escudo Sagrado | JT_SUPERNOVICE | Hit 0; PorGolpe 12 | aprovada | O 141 da unidade 133 (redemoinho e nuvem com brilho verde) toca no centro e confere com o GIF. As oito células 0x86 em volta são tipo sem desenho (D38): nada aparece em volta, como no GIF. Reconferida após a Fase 17 (T17.7) contra gifs/AL_PNEUMA.gif; conferido no preview e no código, não em jogo. |
| 26 | AL_TELEPORT | Teleport | Teleporte | JT_SUPERNOVICE | sem efeito; PorGolpe 12 | aprovada | Sem cast e sem efeito, como no GIF (só o menu de mapas, interface); o uso chega sem dano, sem Success, e o PorGolpe 12 não toca. Conferido no código, não em jogo. |
| 27 | AL_WARP | Warp Portal | Portal | JT_SUPERNOVICE | sem efeito | aprovada | O cast (aura 12 e marcador 513) e os anéis do 316 conferem. O 317 autorado (D42) toca os anéis 0 e 3 importados com o ef_readyportal e o ef_portal, e 300 ms depois a coluna clara (warp_portal/column.cylinder, raio 0,7 célula, a largura do anel de dentro) sobe em cerca de 0,4 s e fica, como no GIF. Raio, altura e alpha da coluna medidos no GIF, a verificar em jogo. Reconferida após a Fase 17 (T17.7) contra gifs/AL_WARP.gif; conferido no preview e no código, não em jogo. |
| 28 | AL_HEAL | Heal | Curar | JT_SUPERNOVICE | Target 312; Hit 320; Success 312 | reprovada | Sem dano (0x09CB): o Success 312 (coluna verde que sobe) toca uma vez no alvo, com o número da cura, como no GIF; sempre o 312 (decisão do owner). Em morto-vivo (dano) tocam Target 312 e Hit 320, caso sem GIF. Conferido no preview e no código, não em jogo. Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/AL_HEAL.gif, em compare-gamma/compare-AL_HEAL.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Difere a duração do Success 312: a coluna verde sobe como no GIF (+100 ms em diante), mas no GIF ela quase some em +1300 ms e some em +1400 ms, e a nossa ainda está inteira em +1400 ms (compare-gamma/heal-end.png). Cor e brilho conferem. BACKLOG. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 29 | AL_INCAGI | Increase Agility | Aumentar Agilidade | JT_SUPERNOVICE | Target 37; Hit 0, 1; Success 37 | aprovada | Aura do cast; sem dano, o Success 37 (AGI UP! e traços) toca uma vez no alvo, como no GIF (em si mesmo, sem lock-on). Conferido no preview e no código, não em jogo. |
| 30 | AL_DECAGI | Decrease Agility | Diminuir Agilidade | JT_SUPERNOVICE | Target 38; Hit 0; Success 38 | aprovada | Aura e lock-on (60) no alvo durante o cast; sem dano, o Success 38 (SLOW e traços que caem) toca uma vez no alvo, como no GIF. Conferido no preview e no código, não em jogo. |
| 31 | AL_HOLYWATER | Aqua Benedicta | Aqua Benedicta | JT_SUPERNOVICE | Caster 39; Target 39; Hit 0; PorGolpe 12 | aprovada | A aura confere e o 39 toca uma vez, pelo Caster (sem dano; o Target não toca). Depois da T14.5 o 39 desenha o sprite da garrafa (prims/first.rs, HOLY_WATER, na família layered_parts), com o som ef_aqua: os brilhos que se espalham em volta do noviço, se juntam numa bola de luz na cabeça e viram a garrafa acima dela, como no GIF; a bola fica a 1,1 da altura do boneco acima dos pés e a garrafa logo acima da cabeça, com 0,3 dessa altura de largura, como no GIF. Conferido no preview, com um noviço de referência, e no código, não em jogo. |
| 32 | AL_CRUCIS | Signum Crucis | Signum Crucis | JT_SUPERNOVICE | Caster 40; Target 40; Hit 0 | aprovada | A aura e a cruz 40 conferem; o servidor manda um 0x09CB só para o noviço (os inimigos da área não recebem pacote) e o 40 toca uma vez, pelo Caster. Conferido no preview e no código, não em jogo. |
| 33 | AL_ANGELUS | Angelus | Angelus | JT_SUPERNOVICE | Caster 41; Target 41; Hit 0 | aprovada | A aura e o 41 (sino, anéis e penas) conferem com o GIF; o servidor manda um 0x09CB por membro do grupo, com ele mesmo de lançador, e o Caster 41 toca uma vez em cada um. Conferido no preview e no código, não em jogo. |
| 34 | AL_BLESSING | Blessing | Bênção | JT_SUPERNOVICE | Target 42; Hit 0, 1; Success 42 | aprovada | O uso chega sem dano (0x09CB) e toca o Success 42 no alvo, uma vez (Target e Hit só com dano). Depois da T14.4, com a escala medida no GIF em proporção ao personagem: os anjos animados ficam de 0,9 a 1,3 da altura do boneco acima dos pés, à altura da cabeça como no GIF (Lift 20), o brilho ciano deitado tem duas células de lado (cerca de 0,9 da altura do boneco, como no GIF) e as faíscas têm 0,45 do tamanho natural, bem menores que um anjo. Fica uma diferença de ritmo, mantido o do rustnarok: as faíscas se afastam até umas três células, no GIF ficam perto do corpo. Conferido no preview, com uma noviça de referência, e no código, não em jogo. |
| 35 | AL_CURE | Cure | Medicar | JT_SUPERNOVICE | Target 66; Hit 0; Success 66; PorGolpe 12 | aprovada | Sem dano: o Success 66 (figura, bolha e brilhos verdes) toca uma vez no alvo, como no GIF; no GIF a figura sai dourada porque soma sobre a grama. Conferido no preview e no código, não em jogo. |
| 40 | MC_IDENTIFY | Item Appraisal | Identificar Item | JT_SUPERNOVICE | sem efeito; PorGolpe 16 | aprovada | O GIF só mostra a janela de identificação (interface), sem efeito e sem nome sobre o personagem. O servidor não manda pacote de uso (só a lista), então nada toca e o nome do uso sem cast (0015 T11.1) também não sai. Conferido no código, não em jogo. |
| 41 | MC_VENDING | Vending | Comércio | JT_SUPERNOVICE | sem efeito; PorGolpe 16 | aprovada | O GIF só mostra a janela de montar a loja (interface), sem efeito e sem nome sobre o personagem. O servidor não manda pacote de uso (só abre a janela), então nada toca e o nome do uso sem cast (0015 T11.1) também não sai. Conferido no código, não em jogo. |
| 42 | MC_MAMMONITE | Mammonite | Mammonita | JT_SUPERNOVICE | Target 10; Casting 16; Hit 0; Success 10; PorGolpe 16 | aprovada | Sem cast; no pacote de dano o clarão 16 (PorGolpe) toca uma vez no mercador e, no acerto, o 10 (anão com o saco, anel e moedas) no alvo, com o Hit 0 e o número, como no GIF. Depois da 0015 T11.1 o "Mammonita !!" sai sobre o mercador no uso, uma vez, como no GIF. Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/MC_MAMMONITE.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; no quadro 18 o anel é uma fatia em pé à direita da Pupa: o alvo virado para o leste. Quem golpeia está ao norte; o rumo antigo o mostraria de frente. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/MC_MAMMONITE.gif, em compare-gamma/compare-MC_MAMMONITE.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere em Gamma: o clarão 16, o anão com o saco, o anel, o halo amarelo e as moedas do 10, na ordem, na cor e no brilho do GIF; tudo 100 ms antes só pelo atraso de ataque da simulação. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 45 | AC_CONCENTRATION | Improve Concentration | Concentrar | JT_SUPERNOVICE | Caster 153; Casting 43; Hit 0; PorGolpe 43 | aprovada | Depois da T13.4 o 153 toca uma vez (Caster, no 0x09CB); confere com o GIF. Conferido no preview e no código, não em jogo. |
| 50 | TF_STEAL | Steal | Furto | JT_SUPERNOVICE | Casting 16; Hit 0; Success 18; PorGolpe 16 | aprovada | Sem cast; o sucesso chega sem dano (0x09CB): o Success 18 (estrelas douradas que se espalham e somem) toca uma vez no alvo e o "Furto !!" sai no uso, como no GIF. Casting, Hit e PorGolpe não tocam. Conferido no preview e no código, não em jogo. Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/TF_STEAL.gif, em compare-gamma/compare-TF_STEAL.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere em Gamma: as estrelas douradas do 18 se espalham e somem até +500 ms, na cor e no brilho do GIF. As gotas que aparecem perto da pedra no GIF (+500 a +900 ms) se repetem em ciclo: parecem do mapa, não da skill. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 51 | TF_HIDING | Hiding | Esconderijo | JT_SUPERNOVICE | Hit 0; Success 16 | aprovada | Reconferida após a T16.1: o uso sem dano (0x09CB) toca o Success 16 (o clarão de raios brancos) onde o gatuno se esconde, sem nome, como no GIF; o Hit 0 importado só tocaria com dano. O personagem sumir (só a sombra) é estado (efeitos por status, BACKLOG), fora do escopo. Conferido no código, não em jogo. |
| 52 | TF_POISON | Envenom | Envenenar | JT_SUPERNOVICE | Casting 16; Hit 1; PorGolpe 16 | aprovada | Reconferida após a T16.1: sem cast; no pacote de dano o clarão 16 (PorGolpe) toca no gatuno e o Hit 1 (raios amarelos e lilás) toca no alvo com o número, como no GIF. O tom roxo do envenenado é estado (BACKLOG), fora do escopo. Conferido no código, não em jogo. |
| 53 | TF_DETOXIFY | Detoxify | Desintoxicar | JT_SUPERNOVICE | Target 21; Casting 16; Hit 0; Success 21; PorGolpe 16 | aprovada | Sem cast; sem dano (0x09CB): o Success 21 (brilhos ciano que sobem) toca uma vez no alvo e o "Desintoxicar !!" sai no uso, como no GIF. O fim do tom do veneno no alvo é estado (BACKLOG), fora do escopo. Conferido no preview e no código, não em jogo. |
| 146 | SM_AUTOBERSERK | Berserk | Instinto de Sobrevivência | JT_SWORDMAN | sem efeito; PorGolpe 16 | aprovada | Sem efeito visual no GIF e no cliente. |
| 157 | MG_ENERGYCOAT | Energy Coat | Proteção Arcana | JT_MAGICIAN | Caster 169; Hit 0 | aprovada | A aura de cast (12) e o 169 tocam uma vez cada (T13.4); conferem com o GIF. Fica fora o tom roxo do personagem, visual de status. |
| 46 | AC_DOUBLE | Double Strafe | Rajada de Flechas | JT_ARCHER | Casting 16; Hit 0, 1; PorGolpe 16 | aprovada | Sem cast, o Casting 16 não toca. No pacote o 16 por golpe (clarão de raios brancos) toca no arqueiro, e os golpes 0 e 1 tocam no alvo duas vezes, a 200 ms, com os números, como no GIF. O GIF não mostra flecha em voo, e o cliente também não desenha. Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/AC_DOUBLE.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; nos quadros 22 e 24 o mesmo crescente estreito sobe à direita do alvo nos dois golpes: o alvo virado para leste ou nordeste. Quem golpeia está a nordeste, então este GIF não separa os dois rumos. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/AC_DOUBLE.gif, em compare-gamma/compare-AC_DOUBLE.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere em Gamma: o clarão 16 de 0 a +400 ms e os dois golpes (anel e raios) na cor e no brilho do GIF; os golpes saem antes só pelo atraso de ataque da simulação. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 47 | AC_SHOWER | Arrow Shower | Chuva de Flechas | JT_ARCHER | ToTarget 100002; Ground 100001; Hit 0, 1 | aprovada | Sem clarão no conjurador; o golpe 1 em cada alvo e a 0x86 sem quadrado (D38) conferem; as flechas (100001 e 100002) saem do arqueiro depois de 432 ms até o alvo e as células em volta. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/AC_SHOWER.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; nos quadros 20 e 21 as flechas e o golpe 1 cobrem o alvo e o anel não se vê; nada contradiz. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. |
| 147 | AC_MAKINGARROW | Arrow Crafting | Fabricar Flechas | JT_ARCHER | sem efeito; PorGolpe 16 | aprovada | Sem efeito visual no GIF e no cliente (a janela de escolha do item não é desta lista). |
| 148 | AC_CHARGEARROW | Arrow Repel | Disparo Violento | JT_ARCHER | Casting 16; Hit 0; PorGolpe 16 | aprovada | O clarão 16 toca uma vez no início do cast (0015 T10.2, sem laço) e de novo no golpe (PorGolpe), e o lock-on (60) fica em laço no alvo durante o cast: confere com o GIF. Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/AC_CHARGEARROW.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; nos quadros 35 e 36 o anel é uma fatia quase de perfil que anda para a direita: o alvo virado para o leste (cerca de 80°). Quem golpeia está a cerca de 68°, perto disso, então este GIF não separa os dois rumos. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. |
| 156 | AL_HOLYLIGHT | Holy Light | Luz Divina | JT_ACOLYTE | Hit 0, 152 | aprovada | Aura sagrada (58) e lock-on (60) durante o cast; com dano, o 152 (estrela, cruz e anel) toca uma vez no alvo pelo Hit, junto do Hit 0, como no GIF (sem Target desde a T14.2). Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/AL_HOLYLIGHT.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; no quadro 42 o anel aparece quase de frente, baixo em volta do cristal: o alvo virado para o sul. Quem golpeia está a leste; o rumo antigo o mostraria de perfil. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. |
| 153 | MC_CARTREVOLUTION | Cart Revolution | Cavalo-de-Pau | JT_MERCHANT | Caster 170; Casting 170; Hit 170 | aprovada | Sem cast; o 170 toca no mercador (Caster) e no alvo (Hit), como no GIF. Depois da T15.1 o 170 tem, além dos raios e do anel vermelho do str, a cúpula clara e o anel amarelo (prims/first.rs CART_REVOLUTION, família layered_parts), com os raios × 0,9 medidos no GIF pela altura do boneco. O pacote de abertura (dano -30000) não mostra número nem repete o Hit 170 (0015 T11.2), e o "Cavalo-de-Pau !!" sai no uso (0015 T11.1). Conferido no preview, com um mercador de referência, e no código, não em jogo. |
| 154 | MC_CHANGECART | Change Cart | Personalizar Carrinho | JT_MERCHANT | sem efeito; PorGolpe 16 | aprovada | Sem efeito, como no GIF (0x09CB sem Success), e a janela de carrinhos é interface. Depois da 0015 T11.1 o "Personalizar Carrinho !!" sai no uso, como no GIF. Fora do escopo: a troca do desenho do carrinho, que o cliente ainda não desenha (BACKLOG). Conferido no código, não em jogo. |
| 155 | MC_LOUD | Crazy Uproar | Grito de Guerra | JT_MERCHANT | Caster 311; Target 311; Hit 0; PorGolpe 16 | aprovada | No cast tocam a aura e o "Grito de Guerra !!", que não se repete no uso (0015 T11.1); o servidor manda um 0x09CB por membro do grupo, com ele mesmo de lançador, e o 311 (dois bonecos com megafone e anel branco) toca uma vez em cada um, pelo Caster, como no GIF. Conferido no preview e no código, não em jogo. |
| 2544 | MC_CARTDECORATE | Cart Decoration | Decorar Carrinho | JT_MERCHANT | sem efeito; PorGolpe 16 | aprovada | Sem efeito, como no GIF (0x09CB sem Success), e a janela de carrinhos é interface. Depois da 0015 T11.1 o "Decorar Carrinho !!" sai no uso, como no GIF. Fora do escopo: a troca do desenho do carrinho, que o cliente ainda não desenha (BACKLOG). Conferido no código, não em jogo. |
| 149 | TF_SPRINKLESAND | Sand Attack | Chutar Areia | JT_THIEF | Target 310; Casting 16; Hit 0 | aprovada | Reconferida após a T16.2: no acerto o Target 310 espalha 80 grãos de areia que sobem e somem em cerca de 1 s onde o alvo estava, com o Hit 0, o número e o "Chutar Areia !!", como no GIF; tamanho e espalhamento em proporção ao personagem conferem, o tom fica um pouco mais claro que o dourado do GIF. Sem cast e sem PorGolpe. Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/TF_SPRINKLESAND.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; no quadro 10 o arco sobe da cabeça do gatuno e desce à direita do ovo: o alvo virado para nordeste. Quem golpeia está a noroeste; o rumo antigo fica 90° fora. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. |
| 150 | TF_BACKSLIDING | Back Slide | Recuar | JT_THIEF | sem efeito; PorGolpe 16 | aprovada | Reconferida após a T16.1: sem efeito e com o "Recuar !!" no uso, como no GIF. Com FastMove na linha de movimento, o ZC_HIGHJUMP que chega depois do 0x09CB vira deslize de cerca de 0,4 s para trás, como no GIF. Conferido no código, não em jogo. |
| 151 | TF_PICKSTONE | Find Stone | Procurar Pedras | JT_THIEF | sem efeito | aprovada | Cast com nome e barra, sem aura e sem efeito; o gatuno se abaixa uma vez no começo e fica de pé pelo resto do cast, como no GIF. Conferido no código e por teste, não em jogo. |
| 152 | TF_THROWSTONE | Stone Fling | Arremessar Pedra | JT_THIEF | Hit 0; BeforeHit 308 | aprovada | Reconferida após a T16.2: a pedra (308, no BeforeHit) sai do gatuno e voa ao alvo num arco, girando, cerca de 0,2 s antes do golpe, e some na chegada; depois o Hit 0, o número e o "Arremessar Pedra !!", como no GIF. A pedra pequena (cerca de um décimo da altura do personagem) confere. Sem cast e sem PorGolpe. Conferido no preview e no código, não em jogo. Reconferida na T18.3 da TASKS-0012 (PLAN-0012 D63) contra gifs/TF_THROWSTONE.gif: o anel do golpe 0 sai na direção para onde o alvo está virado; no quadro 9 o arco sai dos pés do gatuno, passa abaixo e à esquerda do ovo e sobe à direita dele: o alvo virado para sudoeste. Quem golpeia está a noroeste; o rumo antigo fica 90° fora. A direção do alvo não se vê no GIF (sprite sem direção); vale a que reproduz a imagem. Conferido em renders, não em jogo. |
| 56 | KN_PIERCE | Pierce | Perfurar | JT_KNIGHT | Caster 148; PrimeiroGolpe 100003 | aprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_PIERCE.gif, em compare-gamma/compare-KN_PIERCE.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: o estouro do 148 sobre o cavaleiro, no peito, com a cabeça atrás, aparece até +150 ms e some até +480 ms, como no GIF; brilho e alfa agora como no GIF (a mistura em gama resolveu a diferença da T21.1); golpe de lança virado para o alvo; o anel dourado (100003) só no primeiro golpe, à esquerda do alvo; três números. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 57 | KN_BRANDISHSPEAR | Brandish Spear | Brandir Lança | JT_KNIGHT | Caster 144; GolpeRecebido 70 | reprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_BRANDISHSPEAR.gif, em compare-gamma/compare-KN_BRANDISHSPEAR.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: montado, o clarão do 144 nos pés da montaria e a onda ciano do 70 sobre o cavaleiro na hora, na cor e no brilho do GIF (+60 a +570 ms); nome só no uso; sem borda quadrada depois da D69 (antes um degrau reto em +240 e +330 ms). Difere o lock-on (60) do cast: o ciclo rosa, vermelho, ciano é mais lento que no GIF (o GIF fica ciano em -180 ms, o nosso em cerca de -60 ms; strip em compare-gamma/lockon-KN_BRANDISHSPEAR.png). BACKLOG. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 58 | KN_SPEARSTAB | Spear Stab | Estocada | JT_KNIGHT | Caster 150; Hit 100003 | reprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_SPEARSTAB.gif, em compare-gamma/compare-KN_SPEARSTAB.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: a explosão do 150 no peito, na frente do cavaleiro e com a cabeça atrás, em 0 e +60 ms, na cor do GIF; o anel dourado (100003) à esquerda do alvo de +510 a +630 ms; um número. Difere o fim do 150: em +150 ms o GIF ainda tem a explosão inteira e a nossa já quase sumiu (o alfa cai cedo; não é o espaço de cor). BACKLOG. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 59 | KN_SPEARBOOMERANG | Spear Boomerang | Lança Bumerangue | JT_KNIGHT | Caster 151; ToTarget 80 | aprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_SPEARBOOMERANG.gif, em compare-gamma/compare-KN_SPEARBOOMERANG.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: o brilho do 151 sobre o cavaleiro de 0 a cerca de +210 ms e o traço horizontal da lança (80) de +150 a +210 ms, na hora, na cor e no brilho do GIF; o cavaleiro virado para o alvo. O número sai com o atraso de ataque da simulação (no jogo, o do pacote). Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 60 | KN_TWOHANDQUICKEN | Two Hand Quicken | Rapidez com Duas Mãos | JT_KNIGHT | Caster 130; Target 130; Hit 0 | aprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_TWOHANDQUICKEN.gif, em compare-gamma/compare-KN_TWOHANDQUICKEN.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: o Caster 130 no cavaleiro, a esfera de +30 a +90 ms, o estouro em raios de +120 a +180 ms e o fim até +270 ms, como no GIF; em Gamma a esfera ficou mais discreta e o estouro com o brilho do GIF (em Linear a esfera saía mais clara e esverdeada). Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 61 | KN_AUTOCOUNTER | Counter Attack | Contra-Ataque | JT_KNIGHT | Interrompido 131 | reprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_AUTOCOUNTER.gif, em compare-gamma/compare-KN_AUTOCOUNTER.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: o 131 (anel ciano em +500 ms, estouro azul, anel amarelo, fim em +900 ms) na hora, na cor e no brilho do GIF, e a placa COUNTER acima da cabeça. Difere a ação: no uso (0x09CB) a nossa cavaleira dá um golpe (+200 a +400 ms) e outro no contra-ataque; no GIF ela fica na postura até o contra-ataque (+700 ms). BACKLOG. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 62 | KN_BOWLINGBASH | Bowling Bash | Impacto de Tyr | JT_KNIGHT | Caster 149; PrimeiroGolpe 0 | reprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_BOWLINGBASH.gif, em compare-gamma/compare-KN_BOWLINGBASH.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: os raios do 149 em volta da cavaleira de 0 a +120 ms, na cor e no brilho do GIF; nome só no uso; o anel do golpe (0) e o número no primeiro golpe em +570 ms, como no GIF. Difere o lock-on (60) do cast, como na Brandir Lança: o vermelho dura mais e o ciano chega cerca de 120 ms depois do GIF. BACKLOG. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 495 | KN_ONEHAND | One Handed Quicken | Rapidez com Uma Mão | JT_KNIGHT | Caster 130; Target 130 | aprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_ONEHAND.gif, em compare-gamma/compare-KN_ONEHAND.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: o Caster 130 no uso (esfera em +100 ms, estouro em +200 ms, fim até +300 ms), na hora, na cor e no brilho do GIF (o GIF é de outra classe; o efeito é o mesmo). Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 1001 | KN_CHARGEATK | Charge Attack | Avanço Ofensivo | JT_KNIGHT | Hit 1 | aprovada | Reconferida na T22.1 da TASKS-0014 (projeto em Gamma, PLAN-0012 D68; borda esmaecida D69) contra gifs/KN_CHARGEATK.gif, em compare-gamma/compare-KN_CHARGEATK.png (GIF em cima, nossa embaixo, alinhado pelo uso; a de Linear em compare-gamma/linear/). Confere: o deslize até o alvo, o golpe de espada e o Hit 1 (raios em volta do alvo) com o número em +540 ms, de +540 a +720 ms, na cor e no brilho do GIF. Conferido em renders (palco de preview, simulação da SkillTimeline, fundo de grade escuro; os GIFs têm chão claro) e no código, não em jogo. |
| 54 | ALL_RESURRECTION | Resurrection | Ressuscitar | JT_PRIEST | Target 77, 140; Hit 152; Success 77; PorGolpe 12 | não conferida |  |
| 66 | PR_IMPOSITIO | Impositio Manus | Impositio Manus | JT_PRIEST | Target 84; Hit 0; Success 84; PorGolpe 12 | não conferida |  |
| 67 | PR_SUFFRAGIUM | Suffragium | Suffragium | JT_PRIEST | Target 88; Hit 0; Success 88; PorGolpe 12 | não conferida |  |
| 68 | PR_ASPERSIO | Aspersio | Aspersio | JT_PRIEST | Target 86; Hit 0; Success 86; PorGolpe 12 | não conferida |  |
| 69 | PR_BENEDICTIO | B.S Sacramenti  | B.S Sacramenti | JT_PRIEST | Target 91; Ground 91; Hit 0; PorGolpe 12 | não conferida |  |
| 70 | PR_SANCTUARY | Sanctuary | Santuário | JT_PRIEST | Target 83; Ground 319; Hit 0; PorGolpe 12 | não conferida |  |
| 71 | PR_SLOWPOISON | Slow Poison | Retardar Veneno | JT_PRIEST | Target 136; Hit 0; Success 136; PorGolpe 12 | não conferida |  |
| 72 | PR_STRECOVERY | Status Recovery | Graça Divina | JT_PRIEST | Target 78; Hit 0; Success 78; PorGolpe 12 | não conferida |  |
| 73 | PR_KYRIE | Kyrie Eleison | Kyrie Eleison | JT_PRIEST | Caster 112; Target 112; Hit 0; PorGolpe 12 | não conferida |  |
| 74 | PR_MAGNIFICAT | Magnificat | Magnificat | JT_PRIEST | Caster 76; Target 76; Hit 0; PorGolpe 12 | não conferida |  |
| 75 | PR_GLORIA | Gloria | Glória | JT_PRIEST | Caster 75; Target 75; Hit 0; PorGolpe 12 | não conferida |  |
| 76 | PR_LEXDIVINA | Lex Divina | Lex Divina | JT_PRIEST | Target 87; Hit 0; Success 87; PorGolpe 12 | não conferida |  |
| 77 | PR_TURNUNDEAD | Turn Undead | Esconjurar | JT_PRIEST | Caster 82; Hit 152 | não conferida |  |
| 78 | PR_LEXAETERNA | Lex Aeterna | Lex Aeterna | JT_PRIEST | Target 85; Hit 0; Success 85; PorGolpe 12 | não conferida |  |
| 79 | PR_MAGNUS | Magnus Exorcismus | Magnus Exorcismus | JT_PRIEST | Target 113; Ground 318; Hit 152; PorGolpe 12 | não conferida |  |
| 1014 | PR_REDEMPTIO | Redemptio | Martírio | JT_PRIEST | sem efeito; PorGolpe 16 | não conferida |  |
| 80 | WZ_FIREPILLAR | Fire Pillar | Coluna de Fogo | JT_WIZARD | Target 96; Ground 138; Hit 97; Success 96; PorGolpe 12 | não conferida |  |
| 81 | WZ_SIGHTRASHER | Sightrasher | Supernova | JT_WIZARD | Caster 62; Target 62; Hit 49; PorGolpe 12 | não conferida |  |
| 83 | WZ_METEOR | Meteor Storm | Chuva de Meteoros | JT_WIZARD | Target 92; Ground 92; Hit 49; PorGolpe 12 | não conferida |  |
| 84 | WZ_JUPITEL | Jupitel Thunder | Trovão de Júpiter | JT_WIZARD | ToTarget 93; Hit 0, 94; PorGolpe 12 | não conferida |  |
| 85 | WZ_VERMILION | Lord of Vermilion | Ira de Thor | JT_WIZARD | Target 90; Ground 90; Hit 52; PorGolpe 12 | não conferida |  |
| 86 | WZ_WATERBALL | Waterball | Esfera d'Água | JT_WIZARD | Caster 117; Hit 117; BeforeHit 116 | não conferida |  |
| 87 | WZ_ICEWALL | Ice Wall | Barreira de Gelo | JT_WIZARD | Ground 74; Hit 0; PorGolpe 12 | não conferida |  |
| 88 | WZ_FROSTNOVA | Frost Nova | Congelar | JT_WIZARD | Caster 28; Hit 51; Success 28; PorGolpe 12 | não conferida |  |
| 89 | WZ_STORMGUST | Storm Gust | Nevasca | JT_WIZARD | Ground 89; Hit 51; PorGolpe 12 | não conferida |  |
| 90 | WZ_EARTHSPIKE | Earth Spike | Coluna de Pedra | JT_WIZARD | Target 79; Hit 147; PorGolpe 12 | não conferida |  |
| 91 | WZ_HEAVENDRIVE | Heaven's Drive | Fúria da Terra | JT_WIZARD | Target 142; Ground 142; Hit 147; PorGolpe 12 | não conferida |  |
| 92 | WZ_QUAGMIRE | Quagmire | Pântano dos Mortos | JT_WIZARD | Ground 95; Hit 0; PorGolpe 12 | não conferida |  |
| 93 | WZ_ESTIMATION | Sense | Sentido Sobrenatural | JT_WIZARD | sem efeito | não conferida |  |
| 1006 | WZ_SIGHTBLASTER | Sight Blaster | Explosão Protetora | JT_WIZARD | Target 601; Success 601; PorGolpe 12 | não conferida |  |
| 108 | BS_REPAIRWEAPON | Repair Weapon | Consertar Armas | JT_BLACKSMITH | Target 101; Hit 0; Success 101 | não conferida |  |
| 110 | BS_HAMMERFALL | Hammerfall | Martelo de Thor | JT_BLACKSMITH | Target 102; Ground 102; Casting 16; Hit 0 | não conferida |  |
| 111 | BS_ADRENALINE | Adrenaline Rush | Adrenalina Pura | JT_BLACKSMITH | Caster 98; Target 98; Ground 98; Casting 16; Hit 0 | não conferida |  |
| 112 | BS_WEAPONPERFECT | Weapon Perfection | Manejo Perfeito | JT_BLACKSMITH | Target 103; Casting 16; Hit 0; Success 103 | não conferida |  |
| 113 | BS_OVERTHRUST | Power Thrust | Força Violenta | JT_BLACKSMITH | Caster 128; Target 128; Casting 16; Hit 0 | não conferida |  |
| 114 | BS_MAXIMIZE | Maximize Power | Amplificar Poder | JT_BLACKSMITH | Caster 104; Target 104; Casting 16; Hit 0 | não conferida |  |
| 459 | BS_ADRENALINE2 | Advanced Adrenaline Rush | Adrenalina Concentrada | JT_BLACKSMITH | sem efeito | não conferida |  |
| 1013 | BS_GREED | Greed | Ganância | JT_BLACKSMITH | sem efeito | não conferida |  |
| 115 | HT_SKIDTRAP | Skid Trap | Armadilha Escorregadia | JT_HUNTER | Target 69; Ground 69; Casting 16; Hit 0; PorGolpe 16 | não conferida |  |
| 116 | HT_LANDMINE | Land Mine | Armadilha Atordoante | JT_HUNTER | sem efeito; PorGolpe 16 | não conferida |  |
| 117 | HT_ANKLESNARE | Anklesnare | Instalar Armadilha | JT_HUNTER | sem efeito; PorGolpe 16 | não conferida |  |
| 118 | HT_SHOCKWAVE | Shockwave Trap | Armadilha Extenuante | JT_HUNTER | Target 145; Casting 16; Hit 146; Success 145; PorGolpe 16 | não conferida |  |
| 119 | HT_SANDMAN | Sandman | Armadilha Sonífera | JT_HUNTER | Casting 16; Hit 139; PorGolpe 16 | não conferida |  |
| 120 | HT_FLASHER | Flasher | Armadilha Luminosa | JT_HUNTER | Casting 16; Hit 99; PorGolpe 16 | não conferida |  |
| 121 | HT_FREEZINGTRAP | Freezing Trap | Armadilha Congelante | JT_HUNTER | Casting 16; Hit 108; PorGolpe 16 | não conferida |  |
| 122 | HT_BLASTMINE | Blast Mine | Instalar Mina | JT_HUNTER | Casting 16; Hit 106; PorGolpe 16 | não conferida |  |
| 123 | HT_CLAYMORETRAP | Claymore Trap | Armadilha Explosiva | JT_HUNTER | Casting 16; Hit 107; PorGolpe 16 | não conferida |  |
| 125 | HT_TALKIEBOX | Talkie Box | Mensagem Secreta | JT_HUNTER | sem efeito; PorGolpe 16 | não conferida |  |
| 129 | HT_BLITZBEAT | Blitz Beat | Ataque Aéreo | JT_HUNTER | Target 115; Casting 16; Hit 115 | não conferida |  |
| 130 | HT_DETECTING | Detect | Alerta | JT_HUNTER | Target 119; Ground 119; Casting 16; Hit 0 | não conferida |  |
| 499 | HT_POWER | Beast Charge | Ataque da Fera | JT_HUNTER | sem efeito; PorGolpe 16 | não conferida |  |
| 1009 | HT_PHANTASMIC | Phantasmic Arrow | Flecha Ilusória | JT_HUNTER | Casting 16; Hit 1; PorGolpe 16 | não conferida |  |
| 135 | AS_CLOAKING | Cloaking | Furtividade | JT_ASSASSIN | Target 120; Casting 16; Hit 0; Success 120 | não conferida |  |
| 136 | AS_SONICBLOW | Sonic Blow | Lâminas Destruidoras | JT_ASSASSIN | Caster 121; Target 143; Hit 122 | não conferida |  |
| 137 | AS_GRIMTOOTH | Grimtooth | Tocaia | JT_ASSASSIN | Caster 123; Casting 16; Hit 132; Release 123 | não conferida |  |
| 138 | AS_ENCHANTPOISON | Enchant Poison | Envenenar Arma | JT_ASSASSIN | Target 20; Casting 16; Hit 0; Success 125 | não conferida |  |
| 139 | AS_POISONREACT | Poison React | Refletir Veneno | JT_ASSASSIN | Target 126; Casting 16; Hit 127; Success 126 | não conferida |  |
| 140 | AS_VENOMDUST | Venom Dust | Névoa Tóxica | JT_ASSASSIN | Target 124; Ground 171; Casting 16; Hit 0 | não conferida |  |
| 141 | AS_SPLASHER | Venom Splasher | Explosão Tóxica | JT_ASSASSIN | Target 129; Casting 59; Hit 0; Success 125 | não conferida |  |
| 1004 | AS_VENOMKNIFE | Venom Knife | Faca Envenenada | JT_ASSASSIN | Caster 600; BeforeHit 600 | não conferida |  |
| 249 | CR_AUTOGUARD | Guard | Bloqueio | JT_CRUSADER | Target 336; Hit 0; Success 336 | não conferida |  |
| 250 | CR_SHIELDCHARGE | Smite | Punição Divina | JT_CRUSADER | Target 246; Hit 0 | não conferida |  |
| 251 | CR_SHIELDBOOMERANG | Shield Boomerang | Escudo Bumerangue | JT_CRUSADER | Caster 249; Target 249; Hit 0 | não conferida |  |
| 252 | CR_REFLECTSHIELD | Shield Reflect | Escudo Refletor | JT_CRUSADER | Caster 252; Target 252; Hit 0 | não conferida |  |
| 253 | CR_HOLYCROSS | Holy Cross | Crux Divinum | JT_CRUSADER | Target 245; Hit 0 | não conferida |  |
| 254 | CR_GRANDCROSS | Grand Cross | Crux Magnum | JT_CRUSADER | Caster 226; Target 226; Hit 0; PorGolpe 16 | não conferida |  |
| 255 | CR_DEVOTION | Sacrifice | Redenção | JT_CRUSADER | Caster 251; Target 251; Hit 0; PorGolpe 16 | não conferida |  |
| 256 | CR_PROVIDENCE | Resistant Souls | Divina Providência | JT_CRUSADER | Target 248; Hit 0; Success 248; PorGolpe 16 | não conferida |  |
| 257 | CR_DEFENDER | Defending Aura | Aura Sagrada | JT_CRUSADER | Caster 222; Target 222; Hit 0 | não conferida |  |
| 258 | CR_SPEARQUICKEN | Spear Quicken | Rapidez com Lança | JT_CRUSADER | Caster 250; Target 250; Hit 0 | não conferida |  |
| 1002 | CR_SHRINK | Shrink | Submissão | JT_CRUSADER | Caster 599; Target 599; PorGolpe 16 | não conferida |  |
| 261 | MO_CALLSPIRITS | Summon Spirit Sphere | Invocar Esfera Espiritual | JT_MONK | sem efeito; PorGolpe 16 | não conferida |  |
| 262 | MO_ABSORBSPIRITS | Spiritual Sphere Absorption | Absorver Esferas Espirituais | JT_MONK | Caster 253; Hit 0; Success 253; PorGolpe 16 | não conferida |  |
| 264 | MO_BODYRELOCATION | Snap | Passo Etéreo | JT_MONK | Target 166; Hit 0; Success 166 | não conferida |  |
| 266 | MO_INVESTIGATE | Occult Impaction | Impacto Psíquico | JT_MONK | Caster 264, 267; Target 267; Hit 0 | não conferida |  |
| 267 | MO_FINGEROFFENSIVE | Throw Spirit Sphere | Disparo de Esferas Espirituais | JT_MONK | Caster 265; Target 265; Hit 1 | não conferida |  |
| 268 | MO_STEELBODY | Mental Strength | Corpo Fechado | JT_MONK | Caster 261; Target 254; Hit 0 | não conferida |  |
| 269 | MO_BLADESTOP | Root | Dilema | JT_MONK | sem efeito; PorGolpe 16 | não conferida |  |
| 270 | MO_EXPLOSIONSPIRITS | Fury | Fúria Interior | JT_MONK | Caster 261; Casting 12; Hit 0; PorGolpe 16 | não conferida |  |
| 271 | MO_EXTREMITYFIST | Guillotine Fist | Punho Supremo de Asura | JT_MONK | Target 328, 510; Casting 12; Hit 266 | não conferida |  |
| 272 | MO_CHAINCOMBO | Raging Quadruple Blow | Combo Quádruplo | JT_MONK | Caster 263; Target 262, 273; Hit 0 | não conferida |  |
| 273 | MO_COMBOFINISH | Raging Thrust | O Último Dragão | JT_MONK | Target 330; Hit 0 | não conferida |  |
| 1015 | MO_KITRANSLATION | Spiritual Bestowment | Concessão Espiritual | JT_MONK | sem efeito; PorGolpe 16 | não conferida |  |
| 1016 | MO_BALKYOUNG | Excruciating Palm | Punhos Intensos | JT_MONK | Target 514; Success 514 | não conferida |  |
| 275 | SA_CASTCANCEL | Cast Cancel | Cancelar magia | JT_SAGE | sem efeito; PorGolpe 16 | não conferida |  |
| 276 | SA_MAGICROD | Magic Rod | Espelho Mágico | JT_SAGE | Caster 244; Hit 0; PorGolpe 16 | não conferida |  |
| 277 | SA_SPELLBREAKER | Spell Breaker | Desconcentrar | JT_SAGE | Hit 0; Success 234; PorGolpe 16 | não conferida |  |
| 279 | SA_AUTOSPELL | Hindsight | Desejo Arcano | JT_SAGE | sem efeito; PorGolpe 16 | não conferida |  |
| 280 | SA_FLAMELAUNCHER | Endow Blaze | Encantar com Chama | JT_SAGE | Hit 0; Success 255; PorGolpe 16 | não conferida |  |
| 281 | SA_FROSTWEAPON | Endow Tsunami | Encantar com Geada | JT_SAGE | Hit 0; Success 256; PorGolpe 16 | não conferida |  |
| 282 | SA_LIGHTNINGLOADER | Endow Tornado | Encantar com Ventania | JT_SAGE | Hit 0; Success 257; PorGolpe 16 | não conferida |  |
| 283 | SA_SEISMICWEAPON | Endow Quake | Encantar com Terremoto | JT_SAGE | Hit 0; Success 258; PorGolpe 16 | não conferida |  |
| 285 | SA_VOLCANO | Volcano | Vulcão | JT_SAGE | Caster 225; Ground 239; Hit 0; PorGolpe 16 | não conferida |  |
| 286 | SA_DELUGE | Deluge | Dilúvio | JT_SAGE | Caster 236; Ground 240; Hit 0; PorGolpe 16 | não conferida |  |
| 287 | SA_VIOLENTGALE | Whirlwind | Furacão | JT_SAGE | Caster 237; Ground 241; Hit 0; PorGolpe 16 | não conferida |  |
| 288 | SA_LANDPROTECTOR | Land Protector | Proteger Terreno | JT_SAGE | Caster 238; Ground 242; Hit 0; PorGolpe 16 | não conferida |  |
| 289 | SA_DISPELL | Dispell | Desencantar | JT_SAGE | Hit 0; Success 235; PorGolpe 16 | não conferida |  |
| 290 | SA_ABRACADABRA | Hocus-pocus | Abracadabra | JT_SAGE | sem efeito; PorGolpe 16 | não conferida |  |
| 1007 | SA_CREATECON | Create Elemental Converter | Criar Conversor Elemental | JT_SAGE | sem efeito; PorGolpe 16 | não conferida |  |
| 1008 | SA_ELEMENTWATER | Elemental Change - Water | Mudança Elemental - Água | JT_SAGE | Target 256; Casting 54; Success 256; PorGolpe 16 | não conferida |  |
| 1017 | SA_ELEMENTGROUND | Elemental Change - Ground | Mudança Elemental - Terra | JT_SAGE | Target 258; Casting 56; Success 258; PorGolpe 16 | não conferida |  |
| 1018 | SA_ELEMENTFIRE | Elemental Change - Fire | Mudança Elemental - Fogo | JT_SAGE | Target 255; Casting 55; Success 255; PorGolpe 16 | não conferida |  |
| 1019 | SA_ELEMENTWIND | Elemental Change - Wind | Mudança Elemental - Vento | JT_SAGE | Target 257; Casting 57; Success 257; PorGolpe 16 | não conferida |  |
| 211 | RG_STEALCOIN | Mug | Afanar | JT_ROGUE | Hit 0; Success 268, 274; PorGolpe 16 | não conferida |  |
| 212 | RG_BACKSTAP | Back Stab | Apunhalar | JT_ROGUE | Caster 275; Hit 275 | não conferida |  |
| 214 | RG_RAID | Sightless Mind | Ataque Surpresa | JT_ROGUE | Caster 276; Hit 0 | não conferida |  |
| 215 | RG_STRIPWEAPON | Divest Weapon | Remover Arma | JT_ROGUE | Hit 0; Success 269; PorGolpe 16 | não conferida |  |
| 216 | RG_STRIPSHIELD | Divest Shield | Remover Escudo | JT_ROGUE | Hit 0; Success 270; PorGolpe 16 | não conferida |  |
| 217 | RG_STRIPARMOR | Divest Armor | Remover Armadura | JT_ROGUE | Hit 0; Success 271; PorGolpe 16 | não conferida |  |
| 218 | RG_STRIPHELM | Divest Helm | Remover Capacete | JT_ROGUE | Hit 0; Success 272; PorGolpe 16 | não conferida |  |
| 219 | RG_INTIMIDATE | Snatch | Rapto | JT_ROGUE | Caster 227; Target 227; Hit 0 | não conferida |  |
| 220 | RG_GRAFFITI | Scribble | Graffiti | JT_ROGUE | sem efeito; PorGolpe 16 | não conferida |  |
| 221 | RG_FLAGGRAFFITI | Piece | Pichar | JT_ROGUE | sem efeito; PorGolpe 16 | não conferida |  |
| 222 | RG_CLEANER | Remover | Faxina | JT_ROGUE | sem efeito; PorGolpe 16 | não conferida |  |
| 1005 | RG_CLOSECONFINE | Close Confine | Confinamento | JT_ROGUE | Target 602; Ground 604; Success 602 | não conferida |  |
| 228 | AM_PHARMACY | Prepare Potion | Preparar Poção | JT_ALCHEMIST | sem efeito; PorGolpe 16 | não conferida |  |
| 229 | AM_DEMONSTRATION | Bomb | Fogo Grego | JT_ALCHEMIST | Ground 302; Hit 0 | não conferida |  |
| 230 | AM_ACIDTERROR | Acid Terror | Terror Ácido | JT_ALCHEMIST | Caster 298; Hit 0; BeforeHit 298 | não conferida |  |
| 231 | AM_POTIONPITCHER | Aid Potion | Arremessar Poção | JT_ALCHEMIST | Target 299; Hit 0 | não conferida |  |
| 232 | AM_CANNIBALIZE | Summon Flora | Criar Monstro Planta | JT_ALCHEMIST | sem efeito | não conferida |  |
| 233 | AM_SPHEREMINE | Summon Marine Sphere | Criar Esfera Marinha | JT_ALCHEMIST | sem efeito; PorGolpe 16 | não conferida |  |
| 234 | AM_CP_WEAPON | Alchemical Weapon | Revestir Arma | JT_ALCHEMIST | Target 300; Hit 0; Success 300 | não conferida |  |
| 235 | AM_CP_SHIELD | Synthesized Shield | Revestir Escudo | JT_ALCHEMIST | Target 300; Hit 0; Success 300 | não conferida |  |
| 236 | AM_CP_ARMOR | Synthetic Armor | Revestir Armadura | JT_ALCHEMIST | Target 300; Hit 0; Success 300 | não conferida |  |
| 237 | AM_CP_HELM | Biochemical Helm | Revestir Capacete | JT_ALCHEMIST | Target 300; Hit 0; Success 300 | não conferida |  |
| 243 | AM_CALLHOMUN | Call Homunculus | Despertar Homunculus | JT_ALCHEMIST | sem efeito | não conferida |  |
| 244 | AM_REST | Vaporize | Vaporizar | JT_ALCHEMIST | sem efeito | não conferida |  |
| 247 | AM_RESURRECTHOMUN | Homunculus Resurrection | Ressuscitar Homunculus | JT_ALCHEMIST | sem efeito | não conferida |  |
| 446 | AM_BERSERKPITCHER | Aid Berserk Potion | Arremessar Poção da Fúria Selvagem | JT_ALCHEMIST | Target 220; BeforeHit 541; Success 220 | não conferida |  |
| 496 | AM_TWILIGHT1 | Spiritual Potion Creation 1 | Criação Espiritual de Poções I | JT_ALCHEMIST | Target 497; Casting 573; PorGolpe 16 | não conferida |  |
| 497 | AM_TWILIGHT2 | Spiritual Potion Creation 2 | Criação Espiritual de Poções II | JT_ALCHEMIST | Target 498; Casting 574; PorGolpe 16 | não conferida |  |
| 498 | AM_TWILIGHT3 | Spiritual Potion Creation 3 | Criação Espiritual de Poções III | JT_ALCHEMIST | Target 499; Casting 575; PorGolpe 16 | não conferida |  |
| 304 | BD_ADAPTATION | Amp | Aquecimento | JT_BARD | sem efeito | não conferida |  |
| 305 | BD_ENCORE | Encore | Bis | JT_BARD | sem efeito; PorGolpe 16 | não conferida |  |
| 306 | BD_LULLABY | Lullaby | Cantiga de Ninar | JT_BARD | Caster 845; Target 278; Casting 58; Hit 0 | não conferida |  |
| 307 | BD_RICHMANKIM | Mental Sensing | Banquete de Njord | JT_BARD | Caster 842; Target 279; Hit 0 | não conferida |  |
| 308 | BD_ETERNALCHAOS | Down Tempo | Ritmo Caótico | JT_BARD | Caster 844; Target 280; Casting 58; Hit 0 | não conferida |  |
| 309 | BD_DRUMBATTLEFIELD | Battle Theme | Rufar dos Tambores | JT_BARD | Caster 842; Target 281; Hit 0 | não conferida |  |
| 310 | BD_RINGNIBELUNGEN | Harmonic Lick | Anel dos Nibelungos | JT_BARD | Caster 842; Target 282; Hit 0 | não conferida |  |
| 311 | BD_ROKISWEIL | Classical Pluck | Lamento de Loki | JT_BARD | Caster 845; Target 283; Casting 58; Hit 0 | não conferida |  |
| 312 | BD_INTOABYSS | Power Cord | Canção Preciosa | JT_BARD | Caster 842; Target 284; Hit 0 | não conferida |  |
| 313 | BD_SIEGFRIED | Acoustic Rhythm | Ode a Siegfried | JT_BARD | Caster 842; Target 285; Hit 0 | não conferida |  |
| 316 | BA_MUSICALSTRIKE | Melody Strike | Flecha Melódica | JT_BARD | sem efeito | não conferida |  |
| 317 | BA_DISSONANCE | Unchained Serenade | Dissonância | JT_BARD | sem efeito | não conferida |  |
| 318 | BA_FROSTJOKER | Unbarring Octave | Piada Infame | JT_BARD | Caster 295; Casting 295; Hit 0; PorGolpe 16 | não conferida |  |
| 319 | BA_WHISTLE | Perfect Tablature | Assovio | JT_BARD | Caster 844; Target 286; Casting 441; Hit 0 | não conferida |  |
| 320 | BA_ASSASSINCROSS | Impressive Riff | Crepúsculo Sangrento | JT_BARD | Caster 840; Target 287; Casting 441; Hit 0 | não conferida |  |
| 321 | BA_POEMBRAGI | Magic Strings | Poema de Bragi | JT_BARD | Caster 843; Target 288; Casting 441; Hit 0 | não conferida |  |
| 322 | BA_APPLEIDUN | Song of Lutie | Maçãs de Idun | JT_BARD | Caster 841; Target 289; Casting 441; Hit 0 | não conferida |  |
| 1010 | BA_PANGVOICE | Pang Voice | Voz Dolorosa | JT_BARD | Caster 606; Casting 58; Success 606; PorGolpe 16 | não conferida |  |
| 324 | DC_THROWARROW | Slinging Arrow | Estilingue | JT_DANCER | sem efeito | não conferida |  |
| 325 | DC_UGLYDANCE | Hip Shaker | Dança do Ventre | JT_DANCER | sem efeito | não conferida |  |
| 326 | DC_SCREAM | Dazzler | Escândalo | JT_DANCER | Caster 296; Casting 296; Hit 0; PorGolpe 16 | não conferida |  |
| 327 | DC_HUMMING | Focus Ballet | Sibilo | JT_DANCER | Caster 844; Target 291; Casting 342; Hit 0 | não conferida |  |
| 328 | DC_DONTFORGETME | Slow Grace | Não Me Abandones | JT_DANCER | Caster 844; Target 292; Casting 342; Hit 0 | não conferida |  |
| 329 | DC_FORTUNEKISS | Lady Luck | Beijo da Sorte | JT_DANCER | Caster 840; Target 293; Casting 342; Hit 0 | não conferida |  |
| 330 | DC_SERVICEFORYOU | Gypsy's Kiss | Dança Cigana | JT_DANCER | Caster 840; Target 294; Casting 342; Hit 0 | não conferida |  |
| 1011 | DC_WINKCHARM | Charming Wink | Piscadela | JT_DANCER | Caster 607; Success 607 | não conferida |  |
| 355 | LK_AURABLADE | Aura Blade | Lâmina de Aura | JT_KNIGHT_H | Caster 367; Target 367; Hit 0; PorGolpe 16 | não conferida |  |
| 356 | LK_PARRYING | Parry | Aparar Golpe | JT_KNIGHT_H | Target 336; Hit 0; Success 336 | não conferida |  |
| 357 | LK_CONCENTRATION | Spear Dynamo | Dedicação | JT_KNIGHT_H | Caster 369; Target 369; Hit 0; PorGolpe 16 | não conferida |  |
| 358 | LK_TENSIONRELAX | Relax | Relaxar | JT_KNIGHT_H | sem efeito; PorGolpe 16 | não conferida |  |
| 359 | LK_BERSERK | Frenzy | Frenesi | JT_KNIGHT_H | Caster 368; Target 368; Hit 0; PorGolpe 16 | não conferida |  |
| 397 | LK_SPIRALPIERCE | Clashing Spiral | Perfurar em Espiral | JT_KNIGHT_H | Target 339; Casting 502 | não conferida |  |
| 398 | LK_HEADCRUSH | Traumatic Blow | Golpe Traumático | JT_KNIGHT_H | Caster 399; Casting 399; Hit 0 | não conferida |  |
| 399 | LK_JOINTBEAT | Vital Strike | Ataque Vital | JT_KNIGHT_H | Caster 400; Casting 400; Hit 0 | não conferida |  |
| 361 | HP_ASSUMPTIO | Assumptio | Assumptio | JT_PRIEST_H | Target 440; Casting 58; Hit 0; Success 375; PorGolpe 16 | não conferida |  |
| 362 | HP_BASILICA | Basilica | Basílica | JT_PRIEST_H | Ground 374; Casting 58; Hit 0; PorGolpe 16 | não conferida |  |
| 365 | HW_MAGICCRASHER | Stave Crasher | Esmagamento Mágico | JT_WIZARD_H | Target 380; Hit 0 | não conferida |  |
| 366 | HW_MAGICPOWER | Mystical Amplification | Amplificação Mística | JT_WIZARD_H | Casting 16; Hit 0; PorGolpe 16 | não conferida |  |
| 400 | HW_NAPALMVULCAN | Napalm Vulcan | Vulcão Napalm | JT_WIZARD_H | Target 401; Hit 0; PorGolpe 12 | não conferida |  |
| 483 | HW_GANBANTEIN | Ganbantein | Ganbantein | JT_WIZARD_H | Target 223; Ground 224; Casting 58; Hit 0; PorGolpe 12 | não conferida |  |
| 484 | HW_GRAVITATION | Gravitational Field | Campo Gravitacional | JT_WIZARD_H | sem efeito | não conferida |  |
| 384 | WS_MELTDOWN | Shattering Strike | Golpe Estilhaçante | JT_BLACKSMITH_H | Caster 390; Target 390; Hit 0 | não conferida |  |
| 387 | WS_CARTBOOST | Cart Boost | Impulso no Carrinho | JT_BLACKSMITH_H | Caster 391; Target 391; Hit 0 | não conferida |  |
| 477 | WS_WEAPONREFINE | Upgrade Weapon | Aprimorar Armamento | JT_BLACKSMITH_H | sem efeito; PorGolpe 16 | não conferida |  |
| 485 | WS_CARTTERMINATION | High Speed Cart Ram | Choque de Carrinho | JT_BLACKSMITH_H | Target 518; Hit 0 | não conferida |  |
| 486 | WS_OVERTHRUSTMAX | Maximum Power-Thrust | Força Violentíssima | JT_BLACKSMITH_H | Caster 128; Target 128; Casting 16; Hit 0 | não conferida |  |
| 380 | SN_SIGHT | Falcon Eyes | Visão Real | JT_HUNTER_H | Caster 386; Target 386; Hit 0 | não conferida |  |
| 381 | SN_FALCONASSAULT | Falcon Assault | Assalto do Falcão | JT_HUNTER_H | Target 387; Hit 0 | não conferida |  |
| 382 | SN_SHARPSHOOTING | Focused Arrow Strike | Tiro Preciso | JT_HUNTER_H | Caster 388; Casting 58; Hit 388 | não conferida |  |
| 383 | SN_WINDWALK | Wind Walker | Caminho do Vento | JT_HUNTER_H | Caster 389; Target 389; Casting 58; Hit 0 | não conferida |  |
| 378 | ASC_EDP | Enchant Deadly Poison | Encantar com Veneno Mortal | JT_ASSASSIN_H | Caster 493; Target 493; Hit 0; PorGolpe 16 | não conferida |  |
| 379 | ASC_BREAKER | Soul Destroyer | Destruidor de Almas | JT_ASSASSIN_H | Caster 361; Casting 59; Hit 0; BeforeHit 361 | não conferida |  |
| 406 | ASC_METEORASSAULT | Meteor Assault | Impacto Meteoro | JT_ASSASSIN_H | Caster 409; Casting 59; Hit 0 | não conferida |  |
| 407 | ASC_CDP | Create Deadly Poison | Criar Veneno Mortal | JT_ASSASSIN_H | sem efeito; PorGolpe 16 | não conferida |  |
| 367 | PA_PRESSURE | Gloria Domini | Gloria Domini | JT_CRUSADER_H | Target 365; Casting 58; Hit 0; BeforeHit 365 | não conferida |  |
| 368 | PA_SACRIFICE | Martyr's Reckoning | Sacrifício do Mártir | JT_CRUSADER_H | Caster 366; Target 366; Hit 0 | não conferida |  |
| 369 | PA_GOSPEL | Battle Chant | Canto de Batalha | JT_CRUSADER_H | Target 370; Hit 0; Success 370; PorGolpe 16 | não conferida |  |
| 480 | PA_SHIELDCHAIN | Rapid Smiting | Choque Rápido | JT_CRUSADER_H | sem efeito | não conferida |  |
| 370 | CH_PALMSTRIKE | Raging Palm Strike | Golpe da Palma em Fúria | JT_MONK_H | Hit 376 | não conferida |  |
| 371 | CH_TIGERFIST | Glacier Fist | Punho do Tigre | JT_MONK_H | Caster 263; Target 377; Hit 0 | não conferida |  |
| 372 | CH_CHAINCRUSH | Chain Crush Combo | Combo Esmagador | JT_MONK_H | Target 512; Hit 0 | não conferida |  |
| 401 | CH_SOULCOLLECT | Zen | Zen | JT_MONK_H | Casting 402, 12; Hit 0; PorGolpe 16 | não conferida |  |
| 373 | PF_HPCONVERSION | Indulge | Indulgir | JT_SAGE_H | Caster 378; Target 383; Hit 0; Success 379 | não conferida |  |
| 374 | PF_SOULCHANGE | Soul Exhale | Exalar Alma | JT_SAGE_H | Caster 384, 385; Target 384; Hit 0; Success 385 | não conferida |  |
| 375 | PF_SOULBURN | Soul Siphon | Sifão de Alma | JT_SAGE_H | Target 406; Hit 0; Success 406, 380 | não conferida |  |
| 402 | PF_MINDBREAKER | Mind Breaker | Enlouquecedor | JT_SAGE_H | Hit 0; Success 403 | não conferida |  |
| 403 | PF_MEMORIZE | Foresight | Presciência | JT_SAGE_H | Caster 505; Target 505; Hit 0 | não conferida |  |
| 404 | PF_FOGWALL | Blinding Mist | Bruma Ofuscante | JT_SAGE_H | sem efeito; PorGolpe 16 | não conferida |  |
| 405 | PF_SPIDERWEB | Fiber Lock | Prisão de Teia | JT_SAGE_H | Ground 404; Hit 0; PorGolpe 16 | não conferida |  |
| 482 | PF_DOUBLECASTING | Double Bolt | Lanças Duplas | JT_SAGE_H | Target 521; Hit 0; Success 521; PorGolpe 16 | não conferida |  |
| 389 | ST_CHASEWALK | Stealth | Espreitar | JT_ROGUE_H | Casting 501; Hit 0 | não conferida |  |
| 390 | ST_REJECTSWORD | Counter Instinct | Instinto de Defesa | JT_ROGUE_H | Caster 392; Target 392; Hit 0; PorGolpe 16 | não conferida |  |
| 475 | ST_PRESERVE | Preserve | Preservar | JT_ROGUE_H | Caster 496; Target 496; Casting 59; Hit 0; PorGolpe 16 | não conferida |  |
| 476 | ST_FULLSTRIP | Full Divestment | Remoção Total | JT_ROGUE_H | Hit 0; Success 495; PorGolpe 16 | não conferida |  |
| 478 | CR_SLIMPITCHER | Aid Condensed Potion | Arremessar Poção Compacta | JT_ALCHEMIST_H | sem efeito | não conferida |  |
| 479 | CR_FULLPROTECTION | Full Chemical Protection | Proteção Química Total | JT_ALCHEMIST_H | Target 300, 500; Hit 0; Success 300 | não conferida |  |
| 490 | CR_ACIDDEMONSTRATION | Acid Bomb | Bomba Ácida | JT_ALCHEMIST_H | Target 537; Hit 0; Success 537 | não conferida |  |
| 394 | CG_ARROWVULCAN | Arrow Vulcan | Vulcão de Flechas | JT_BARD_H | Caster 393; Target 393; Casting 58; Hit 0 | não conferida |  |
| 395 | CG_MOONLIT | Sheltering Bliss | Bênção Protetora | JT_BARD_H | Caster 394; Target 394; Hit 0 | não conferida |  |
| 396 | CG_MARIONETTE | Marionette Control | Controle de Marionete | JT_BARD_H | Caster 395; Target 395; Hit 396; Success 396 | não conferida |  |
| 488 | CG_HERMODE | Hermode's Rod | Bastão de Hermod | JT_BARD_H | Ground 517; Hit 0 | não conferida |  |
| 489 | CG_TAROTCARD | Tarot Card of Fate | Destino nas Cartas | JT_BARD_H | Casting 58; Hit 0; Success 500 | não conferida |  |
| 5068 | CG_SPECIALSINGER | Skilled Special Singer | Vocação Musical | JT_BARD_H | sem efeito; PorGolpe 16 | não conferida |  |
| 411 | TK_RUN | Sprint | Corrida | JT_TAEKWON | Caster 442; Target 443; Ground 442; Casting 441 | não conferida |  |
| 412 | TK_READYSTORM | Tornado Stance | Postura do Tornado | JT_TAEKWON | sem efeito | não conferida |  |
| 413 | TK_STORMKICK | Tornado Kick | Chute do Tornado | JT_TAEKWON | Caster 435; Target 435 | não conferida |  |
| 414 | TK_READYDOWN | Heel Drop Stance | Postura da Patada Voadora | JT_TAEKWON | sem efeito | não conferida |  |
| 415 | TK_DOWNKICK | Heel Drop | Patada Voadora | JT_TAEKWON | Target 413 | não conferida |  |
| 416 | TK_READYTURN | Roundhouse Stance | Postura da Rasteira | JT_TAEKWON | sem efeito | não conferida |  |
| 417 | TK_TURNKICK | Roundhouse | Rasteira | JT_TAEKWON | Target 414 | não conferida |  |
| 418 | TK_READYCOUNTER | Counter Kick Stance | Postura do Contrachute | JT_TAEKWON | sem efeito | não conferida |  |
| 419 | TK_COUNTER | Counter Kick | Contrachute | JT_TAEKWON | sem efeito | não conferida |  |
| 420 | TK_DODGE | Tumbling | Cambalhota | JT_TAEKWON | sem efeito | não conferida |  |
| 421 | TK_JUMPKICK | Flying Kick | Chute Aéreo | JT_TAEKWON | Caster 457, 439; Target 439; Hit 457 | não conferida |  |
| 425 | TK_SEVENWIND | Mild Wind | Brisa Leve | JT_TAEKWON | sem efeito | não conferida |  |
| 426 | TK_HIGHJUMP | Leap | Salto | JT_TAEKWON | Caster 445; Ground 411 | não conferida |  |
| 493 | TK_MISSION | Taekwon Mission | Missão Taekwon | JT_TAEKWON | sem efeito | não conferida |  |
| 427 | SG_FEEL | Solar, Lunar and Stellar Perception | Percepção Solar, Lunar e Estelar | JT_STAR | Target 432; Casting 441; Success 432 | não conferida |  |
| 428 | SG_SUN_WARM | Solar Heat | Calor Solar | JT_STAR | Caster 418, 572; Target 488 | não conferida |  |
| 429 | SG_MOON_WARM | Lunar Heat | Calor Lunar | JT_STAR | Caster 418, 572; Target 488 | não conferida |  |
| 430 | SG_STAR_WARM | Stellar Heat | Calor Estelar | JT_STAR | Caster 418, 572; Target 488 | não conferida |  |
| 431 | SG_SUN_COMFORT | Solar Protection | Proteção Solar | JT_STAR | Caster 488; Target 441 | não conferida |  |
| 432 | SG_MOON_COMFORT | Lunar Protection | Proteção Lunar | JT_STAR | Caster 488; Target 441 | não conferida |  |
| 433 | SG_STAR_COMFORT | Stellar Protection | Proteção Estelar | JT_STAR | Caster 488; Target 441 | não conferida |  |
| 434 | SG_HATE | Solar, Lunar and Stellar Opposition | Oposição Solar, Lunar e Estelar | JT_STAR | Ground 487; Casting 441; Success 543 | não conferida |  |
| 444 | SG_FUSION | Solar, Lunar and Stellar Union  | União Solar, Lunar e Estelar | JT_STAR | Target 433; Casting 441; Success 433 | não conferida |  |
| 445 | SL_ALCHEMIST | Alchemist Spirit | Espírito do Alquimista | JT_LINKER | Target 424, 503; Casting 441; Success 503, 424 | não conferida |  |
| 447 | SL_MONK | Monk Spirit | Espírito do Monge | JT_LINKER | Target 424, 503; Casting 441; Success 503, 424 | não conferida |  |
| 448 | SL_STAR | Taekwon Master Spirit | Espírito do Mestre Taekwon | JT_LINKER | Target 424, 503; Casting 441; Success 503, 424 | não conferida |  |
| 449 | SL_SAGE | Sage Spirit | Espírito do Sábio | JT_LINKER | Target 424, 503; Casting 441; Success 503, 424 | não conferida |  |
| 450 | SL_CRUSADER | Crusader Spirit | Espírito do Templário | JT_LINKER | Target 424, 503; Casting 441; Success 503, 424 | não conferida |  |
| 451 | SL_SUPERNOVICE | Super Novice Spirit | Espírito do Superaprendiz | JT_LINKER | Target 424, 503; Casting 441; Success 503, 424 | não conferida |  |
| 452 | SL_KNIGHT | Knight Spirit | Espírito do Cavaleiro | JT_LINKER | Target 424, 503; Casting 441 | não conferida |  |
| 453 | SL_WIZARD | Wizard Spirit | Espírito do Bruxo | JT_LINKER | Target 424, 503; Casting 441 | não conferida |  |
| 454 | SL_PRIEST | Priest Spirit | Espírito do Sacerdote | JT_LINKER | Target 424, 503; Casting 441 | não conferida |  |
| 455 | SL_BARDDANCER | Bard and Dancer Spirits | Espírito dos Artistas | JT_LINKER | Target 424, 503; Casting 441 | não conferida |  |
| 456 | SL_ROGUE | Rogue Spirit | Espírito do Arruaceiro | JT_LINKER | Target 424, 503; Casting 441 | não conferida |  |
| 457 | SL_ASSASIN | Assassin Spirit | Espírito do Mercenário | JT_LINKER | sem efeito | não conferida |  |
| 458 | SL_BLACKSMITH | Blacksmith Spirit | Espírito do Ferreiro | JT_LINKER | Target 424, 503; Casting 441 | não conferida |  |
| 460 | SL_HUNTER | Hunter Spirit | Espírito do Caçador | JT_LINKER | sem efeito | não conferida |  |
| 461 | SL_SOULLINKER | Soul Linker Spirit | Espírito do Espiritualista | JT_LINKER | Target 424, 503; Casting 441 | não conferida |  |
| 462 | SL_KAIZEL | Kaizel | Kaizel | JT_LINKER | Target 590; Casting 441; Success 543 | não conferida |  |
| 463 | SL_KAAHI | Kaahi | Kaahi | JT_LINKER | Target 543; Casting 441; Success 543 | não conferida |  |
| 464 | SL_KAUPE | Kaupe | Kaupe | JT_LINKER | Target 546; Casting 441; Success 542 | não conferida |  |
| 465 | SL_KAITE | Kaite | Kaite | JT_LINKER | Target 419; Casting 441; Success 419, 542 | não conferida |  |
| 467 | SL_STIN | Estin | Estin | JT_LINKER | Caster 547; Target 547; Casting 441; Hit 549 | não conferida |  |
| 468 | SL_STUN | Estun | Estun | JT_LINKER | Caster 555; Target 555; Casting 441; Hit 549 | não conferida |  |
| 469 | SL_SMA | Esma | Esma | JT_LINKER | Caster 553; Target 553; Casting 441; Success 425 | não conferida |  |
| 470 | SL_SWOO | Eswoo | Eswoo | JT_LINKER | Target 589; Casting 441; Success 420 | não conferida |  |
| 471 | SL_SKE | Eske | Eske | JT_LINKER | Target 427; Casting 441; Success 427 | não conferida |  |
| 472 | SL_SKA | Eska | Eska | JT_LINKER | Target 254, 261; Casting 441; Success 254, 261 | não conferida |  |
| 494 | SL_HIGH | 1st Transcendent Spirit | Espírito dos Transcendentais | JT_LINKER | Target 424, 503; Casting 441; Success 424, 503 | não conferida |  |
| 500 | GS_GLITTERING | Coin Flip | Cara ou Coroa | JT_GUNSLINGER | sem efeito | não conferida |  |
| 501 | GS_FLING | Coin Fling | Atirar Moedas | JT_GUNSLINGER | sem efeito | não conferida |  |
| 502 | GS_TRIPLEACTION | Triple Action | Ataque Triplo | JT_GUNSLINGER | Target 648 | não conferida |  |
| 503 | GS_BULLSEYE | Bull's Eye | Ataque Certeiro | JT_GUNSLINGER | Target 649; Casting 441 | não conferida |  |
| 504 | GS_MADNESSCANCEL | Last Stand | Resistência Final | JT_GUNSLINGER | Caster 625; Target 625; Casting 441 | não conferida |  |
| 505 | GS_ADJUSTMENT | Gunslinger's Panic | Pânico do Justiceiro | JT_GUNSLINGER | Caster 626; Target 626; Casting 441 | não conferida |  |
| 506 | GS_INCREASING | Increase Accuracy | Aumentar Precisão | JT_GUNSLINGER | Caster 456; Target 456 | não conferida |  |
| 507 | GS_MAGICALBULLET | Magical Bullet | Bala Mágica | JT_GUNSLINGER | Target 644; PorGolpe 16 | não conferida |  |
| 508 | GS_CRACKER | Cracker | Tiro Bombinha | JT_GUNSLINGER | sem efeito | não conferida |  |
| 512 | GS_TRACKING | Tracking | Rastrear o Alvo | JT_GUNSLINGER | Target 646; Casting 441; Hit 647 | não conferida |  |
| 513 | GS_DISARM | Disarm | Desarmar | JT_GUNSLINGER | Target 627; Casting 441; Success 627 | não conferida |  |
| 514 | GS_PIERCINGSHOT | Wounding Shot | Ferir Alvo | JT_GUNSLINGER | sem efeito | não conferida |  |
| 515 | GS_RAPIDSHOWER | Trigger Happy Shot | Rajada Certeira | JT_GUNSLINGER | Target 643; Casting 441 | não conferida |  |
| 516 | GS_DESPERADO | Desperado | Desperado | JT_GUNSLINGER | Caster 637; Target 637 | não conferida |  |
| 517 | GS_GATLINGFEVER | Gatling Fever | Ataque Gatling | JT_GUNSLINGER | Caster 626; Target 626; Casting 441 | não conferida |  |
| 518 | GS_DUST | Crowd Control Shot | Controle de Multidão | JT_GUNSLINGER | Target 628; Casting 441 | não conferida |  |
| 519 | GS_FULLBUSTER | Full Blast | Ataque Total | JT_GUNSLINGER | Caster 584; Target 584; Casting 441 | não conferida |  |
| 520 | GS_SPREADATTACK | Spread Attack | Disparo Espalhado | JT_GUNSLINGER | Caster 645; Target 645; Casting 441 | não conferida |  |
| 521 | GS_GROUNDDRIFT | Gunslinger Mine | Mina do Justiceiro | JT_GUNSLINGER | sem efeito | não conferida |  |
| 523 | NJ_SYURIKEN | Throw Shuriken | Arremessar Shuriken | JT_NINJA | Caster 613; BeforeHit 613 | não conferida |  |
| 524 | NJ_KUNAI | Throw Kunai | Arremessar Kunai | JT_NINJA | Caster 614; BeforeHit 614 | não conferida |  |
| 525 | NJ_HUUMA | Throw Huuma Shuriken | Arremessar Huuma | JT_NINJA | Caster 615; Casting 441; BeforeHit 615 | não conferida |  |
| 526 | NJ_ZENYNAGE | Throw Coins | Chuva de Moedas | JT_NINJA | Caster 616; BeforeHit 616 | não conferida |  |
| 527 | NJ_TATAMIGAESHI | Flip Tatami | Virar Tatami | JT_NINJA | Ground 631 | não conferida |  |
| 528 | NJ_KASUMIKIRI | Haze Slasher | Corte da Névoa | JT_NINJA | Target 632 | não conferida |  |
| 529 | NJ_SHADOWJUMP | Shadow Leap | Salto das Sombras | JT_NINJA | sem efeito | não conferida |  |
| 530 | NJ_KIRIKAGE | Shadow Slash | Corte das Sombras | JT_NINJA | Target 630 | não conferida |  |
| 531 | NJ_UTSUSEMI | Cicada Skin Shed | Troca de Pele | JT_NINJA | sem efeito | não conferida |  |
| 532 | NJ_BUNSINJYUTSU | Mirror Image | Imagem Falsa | JT_NINJA | Target 617; Casting 441; Success 617 | não conferida |  |
| 534 | NJ_KOUENKA | Flaming Petals | Pétalas Flamejantes | JT_NINJA | Target 618; Casting 55; Hit 49 | não conferida |  |
| 535 | NJ_KAENSIN | Blaze Shield | Escudo de Chamas | JT_NINJA | Ground 634; Casting 55 | não conferida |  |
| 536 | NJ_BAKUENRYU | Exploding Dragon | Dragão Explosivo | JT_NINJA | Target 635; Casting 55; Success 635 | não conferida |  |
| 537 | NJ_HYOUSENSOU | Freezing Spear | Lança Congelante | JT_NINJA | Target 619; Casting 54 | não conferida |  |
| 538 | NJ_SUITON | Watery Evasion | Evasão Aquática | JT_NINJA | Ground 620; Casting 54 | não conferida |  |
| 539 | NJ_HYOUSYOURAKU | Snow Flake Draft | Grande Floco de Neve | JT_NINJA | Caster 636; Target 636; Casting 54 | não conferida |  |
| 540 | NJ_HUUJIN | Wind Blade | Lâmina de Vento | JT_NINJA | Caster 621; Target 621; Casting 57 | não conferida |  |
| 541 | NJ_RAIGEKISAI | Lightning Jolt | Descarga Elétrica | JT_NINJA | Caster 622; Target 622; Casting 57 | não conferida |  |
| 542 | NJ_KAMAITACHI | First Wind | Brisa Cortante | JT_NINJA | sem efeito | não conferida |  |
| 543 | NJ_NEN | Ninja Aura | Aura Ninja | JT_NINJA | sem efeito | não conferida |  |
| 544 | NJ_ISSEN | Killing Strike | Ataque Mortal | JT_NINJA | Target 633 | não conferida |  |
