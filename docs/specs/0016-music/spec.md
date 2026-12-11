# SPEC-0016: Música e som ambiente

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-11-30 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0006](../0006-rsw-map-scene/spec.md) (fontes de som no mapa), [SPEC-0010](../0010-world-session/spec.md) (entrada, troca de mapa, desconexão, comandos dev), [SPEC-0013](../0013-audio/spec.md) (reprodução de som e volume master) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Por quê

O mundo não tem música de fundo nem som ambiente. As faixas já estão no projeto e os mapas convertidos já guardam suas fontes de som. Falta tocá-las.

## 2. Objetivos

1. Cada mapa toca sua música, com transição suave entre mapas.
2. Os sons ambiente do mapa são ouvidos perto de onde estão.

## 3. Fora de escopo

- Música pedida por NPC ou pelo servidor (`playbgm`): BACKLOG.
- Interface de som, salvar volumes, playlists e crossfade.
- A tela de login e a escolha da sua faixa.
- Emissores de efeito do mapa.
- Sons de modelos e de sprites.

## 4. Requisitos

**M** = deve, **S** = deveria.

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Cada mapa toca em loop a faixa indicada pela tabela mapa→música do cliente (`data/mp3nametable.txt`). As faixas são os mp3 de `Assets/Audio/BGM`, carregados só quando necessários. Mapa sem faixa fica em silêncio, com um aviso. Na tabela, o caminho vale com uma ou duas barras, e o que está entre `/*` e `*/` é ignorado. | prontera toca `210.mp3` e prt_fild08 toca `12.mp3`, em loop. Ao iniciar o cliente, nenhuma faixa está carregada. moc_ruins toca `52.mp3` e 1@xm_d fica em silêncio. |
| FR-2 | M | Na troca de mapa, a música sai em fade out durante o carregamento. Com o mapa carregado, a nova faixa entra em fade in. Cada fade dura 0,5 s por padrão (configurável). Não há crossfade. Ao desconectar, a música sai em fade out e para. Um teleporte no mesmo mapa não faz fade. | Num warp, as duas faixas nunca soam juntas. Mudar a duração muda o fade. |
| FR-3 | M | Se o próximo mapa usa a mesma faixa, há o mesmo fade out e fade in. A faixa não reinicia nem pausa: continua tocando em silêncio. | Após o warp, a faixa volta em um ponto mais adiante, não do início. |
| FR-4 | M | A música pode tocar fora de um mapa (para a tela de login) e oferece controles de play e stop para uma interface futura. Depois de um stop, a música fica parada, mesmo trocando de mapa, até um play, que toca do início a faixa do mapa atual. | Sem mapa carregado, uma faixa pedida toca. Após stop, um warp continua em silêncio; play toca a faixa do mapa atual desde o início. |
| FR-5 | M | O volume da música é master × categoria música. | Master 0,5 e música 0,5 dão 0,25. Música 0 não afeta os outros sons. |
| FR-6 | S | Opção, desligada por padrão: silenciar a música quando a janela perde o foco. Ela não pausa: continua tocando muda. | Ligada, a música volta em um ponto mais adiante. Desligada, continua audível. |
| FR-7 | M | Cada fonte de som do mapa repete seu arquivo. O intervalo da fonte é a pausa entre o fim de uma repetição e o começo da seguinte. Ao entrar no mapa, cada fonte começa depois de um atraso aleatório, até um máximo configurável (4 s por padrão). As fontes param ao sair do mapa. | Um som de 13 s com intervalo de 4 s recomeça a cada 17 s. Após o warp, nada do mapa anterior é ouvido. |
| FR-8 | M | O som ambiente é mais alto perto da fonte e silencioso além do alcance dela, respeitando o volume da fonte. A distância é medida até o centro da fonte; a área (largura e altura) não é usada. Tem categoria de volume e mixer próprios, "ambiente", sob o master. | Andar para longe de uma fonte reduz o som até sumir. Ambiente 0 não afeta música nem efeitos. |
| FR-9 | S | Comandos dev, só no editor e em builds de desenvolvimento (ausentes do release): `/music <nome ou número>`, `/music stop` e `/volume music\|ambient <0..1>`. São listados em `docs/devtools-commands.md`. | Cada comando tem o efeito descrito. O build de release não os tem. |

## 5. Critérios de sucesso

- Num Hercules local, ir de prontera a prt_fild08 e voltar troca a música com fade, e os sons ambiente são ouvidos. O responsável confirma de ouvido.
- Os testes rodam sem dispositivo de áudio e sem erros.
- Música e som ambiente não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406 (Hercules).
- Cada fonte de som tem arquivo, posição, área, alcance, volume e intervalo. A SPEC-0006 (FR-9) já guarda esses dados no mapa convertido.
- Nos 4 mapas de trabalho (izlude, iz_int, prontera, prt_fild08) há 189 fontes, 51 delas em prt_fild08. São 10 wavs distintos, todos presentes, de 1,7 s a 12,9 s. Todas têm 4 s de pausa entre repetições.
- Modelos RSM não trazem som. Sons de sprites animados vêm de eventos ACT, já tratados nas unidades.
- Emissores de efeito são outro objeto do RSW e ainda não são exibidos.
- O rustnarok (`src/ambient.rs`) mede a distância a partir da área da fonte; aqui vale o centro. Ele e o roBrowserLegacy são só pistas.
- Esta é a "futura spec de som de mapa" citada na SPEC-0013.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
| 2026-12-08 | Atraso aleatório no início de cada fonte; teleporte no mesmo mapa sem fade. | FR-2, FR-7 |
| 2026-12-11 | Tabela aceita uma barra no caminho e ignora blocos `/* */`; fade padrão de 1 s para 0,5 s (dono). | FR-1, FR-2 |
