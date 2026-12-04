# SPEC-0007: Importação de sprites SPR, ACT e PAL (núcleo)

| | |
|---|---|
| **Status** | Implemented (2026-11-19; revisão 3 aprovada; FR-8 emendado pelo owner em 2026-11-21, revisão 4) |
| **Criado** | 2026-11-16 |
| **Revisado** | 2026-11-19: escopo reduzido à conversão de um sprite (imagens, animações, paletas); encontrar sprites pelo id do jogo e agrupá-los fica para uma spec posterior. 2026-11-21 (owner, SPEC-0008 T7.4): uma camada de ACT que indexa uma imagem que sua folha não tem não desenha nada, em vez de rejeitar o arquivo (FR-8). |
| **Owner** | _(preencher)_ |
| **Referência** | [act-reference.md](act-reference.md) (fatos do formato lidos via GRF), [SpriteAction](../../data/SpriteAction.md), [UninarokPosition](../../data/UninarokPosition.md) (direção) |
| **Plano** | [plan.md](plan.md) (Implemented, 2026-11-19) |
| **Tarefas** | [tasks.md](tasks.md) (Implemented, 2026-11-19) |

## 1. Por quê

Toda unidade, peça de equipamento, item no chão e efeito simples é um SPR (imagens) com um ACT (animações), às vezes recolorido por um PAL. Monstros, itens e equipamentos precisam da mesma conversão; só muda como os resultados são agrupados e encontrados. Uma conversão única, compartilhada e agnóstica aos dados mantém as regras (camadas, tempo, direções, transparência, deduplicação) em um só lugar, de modo que o agrupamento por objeto do jogo seja uma camada fina por cima. Os dados são muito repetitivos (metade de todas as ações se repete dentro do próprio arquivo; muitos arquivos SPR são cópias byte a byte), então a conversão deve compartilhar em vez de copiar.

## 2. Objetivos

1. Converter qualquer par SPR/ACT em imagens e dados de animação que o jogo possa reproduzir.
2. Nunca armazenar as mesmas imagens ou a mesma ação duas vezes.
3. Recolorir sprites indexados com uma paleta sem novas imagens.

## 3. Não objetivos

- Saber o que um sprite é (monstro, capa, …), buscá-lo por id, agrupar, menus de importação por categoria: uma spec posterior.
- Compor um personagem a partir de vários sprites; efeitos STR; reprodução de som; posicionar unidades em um mapa.

## 4. Requisitos

Prioridade: **M** = deve (must), **S** = deveria (should).

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Imagens: os frames de um SPR (indexados e true-colour) viram uma folha de sprites Unity: uma textura contendo todos os frames, fatiada em um sprite por frame, exata ao pixel, fundo transparente (índice de paleta 0), nítida em qualquer zoom. | Um monstro de várias camadas e um efeito true-colour não mostram fundo nem franja em 1× e 4×; um SPR de 100 frames é uma textura com 100 sprites. Um monstro que mistura frames indexados e true-colour mostra os dois tipos a partir de uma folha. |
| FR-2 | M | Imagens compartilhadas: um conjunto de imagens é identificado pelo seu conteúdo; converter um segundo sprite com as mesmas imagens reaproveita o primeiro resultado. Um ACT pode ser convertido contra um conjunto de imagens de outro arquivo. | Converter dois arquivos SPR idênticos byte a byte produz um conjunto de imagens; um ACT de capa sem SPR próprio converte contra a folha da sua pasta. |
| FR-3 | M | Animações: cada ACT vira um asset de dados; cada ação mantém seus frames, tempo do frame em ms, cada camada de cada frame (qual sprite da folha: tipo de imagem indexada ou true-colour mais índice, ou vazio −1; offset X/Y; espelhamento; escala X/Y; rotação; tonalização RGBA) em ordem de desenho, âncoras e eventos (`atk`, nomes de som). Largura e altura da camada não são mantidas: sempre são iguais ao tamanho do sprite. As ações são endereçadas por animação e direção (ação = animação × 8 + direção; arquivos cuja contagem de ações não é múltiplo de 8 são não direcionais). | Um monstro, um corpo de jogador e uma arma executam idle, walk e attack nas 8 direções com o layout e a velocidade do visualizador de referência. |
| FR-4 | M | Ações compartilhadas: ações idênticas dentro de um arquivo são armazenadas uma vez e referenciadas por toda direção que as usa. | Um monstro cujas direções se repetem em pares armazena no máximo metade das suas ações. |
| FR-5 | M | Vazio não é ausente. Uma ação ou frame cujas camadas são todas vazias (−1) é dado real e **não desenha nada**; nunca é substituída. Equipamentos dependem disso: armas e escudos têm todas as 104 ações, mas aquelas em que o item está oculto (idle, walk, sit, …) são vazias, e alguns frames de ataque são vazios. Apenas uma ação que o arquivo **não tem** (índice além da sua contagem de ações) está ausente; para uma ação ausente o chamador escolhe "não desenhar nada" ou "alternativa" (mesma animação na direção armazenada mais próxima, senão idle, senão a primeira ação). Nunca um erro. | Uma espada não desenha nada enquanto seu dono anda e aparece apenas nos frames de ataque; um NPC de uma animação pedido para "walk, direção 3" com alternativa mostra seu idle, com não desenhar nada não mostra nada. |
| FR-6 | M | Origem nos pés: a posição do sprite é o ponto de chão da unidade; as âncoras estão disponíveis por frame. | Um sprite convertido colocado em uma célula do mapa fica de pé nela; a âncora de cabeça de um corpo acompanha o corpo em todo frame. |
| FR-7 | M | Paletas: um sprite indexado pode ser exibido com uma paleta alternativa sem novas imagens; sua própria paleta é a padrão. | Um corpo é exibido com duas paletas de roupa a partir de um conjunto de imagens. |
| FR-8 | M | Entrada inválida: um arquivo malformado ou uma versão não suportada gera um aviso e nenhuma saída parcial. Uma camada de ACT que indexa uma imagem que sua folha não tem **não desenha nada** (como faz o cliente): o arquivo converte e gera um aviso informando quantas camadas e a primeira (revisão 4). | Cada arquivo ruim em um lote é listado uma vez; o lote continua; uma camada fora do intervalo é uma camada vazia na saída. |
| FR-9 | M | A reimportação é estável: converter a mesma entrada de novo não muda nada e mantém válida toda referência à saída. | Uma segunda conversão informa "skipped"; uma cena que usa um sprite convertido continua funcionando após uma reconversão forçada. |
| FR-10 | S | Pré-visualização: qualquer sprite convertido pode ser reproduzido no editor com um seletor de animação e direção e suas âncoras exibidas. | Selecionar um sprite convertido o reproduz; trocar a direção o atualiza. |
| FR-11 | M | Sprites estáticos: um SPR/ACT cujo ACT tem uma ação de um frame (itens no chão, ícones de skill) vira apenas o seu sprite (FR-1), com seu offset; sem asset de animação e sem player. | Um item no chão e um ícone de skill são importados como sprite e aparecem sem nenhum componente de animação. |

## 5. Critérios de sucesso

- Sprites de referência (um monstro de várias camadas, um NPC, um corpo, uma cabeça, um headgear, uma capa, uma arma com rastro, um escudo, um item no chão, um emote) coincidem com o visualizador de referência em layout, tempo e direção.
- A deduplicação funciona nos dois níveis: conteúdo SPR idêntico gera um conjunto de imagens, ações repetidas são armazenadas uma vez.

## 6. Premissas e restrições

- As regras de importação compartilhadas (caminhos, unidades, idempotência, ledger) vêm da SPEC-0002. Os arquivos são lidos somente pela biblioteca GRF.
- Os sprites são imagens planas, voltadas para a câmera, sobre o mundo 3D (decidido antes, mantido).
- A direção do sprite **é** a direção de rede (`UninarokDirection`, decisão do owner 2026-11-19); a rotação da câmera é aplicada pela exibição, não por esta spec.
- Tempo do frame = `AnimationSpeed` × 25 ms (act-reference §4); maior é mais lento.
- O significado de cada número de animação (walk, attack, …) é documentação de dados ([SpriteAction](../../data/SpriteAction.md)); esta spec apenas endereça animações por número.
- **Decidido (OQ-1, owner, 2026-11-19): imagens como folhas de sprites Unity, animações como assets de dados, reproduzidas por um sistema de runtime; sem AnimationClips nem Animators.** Motivos: um ACT como clips significa milhões de assets (cerca de 108.000 ACT × até 104 ações); as 9 partes de um jogador (corpo, cabeça, três headgears, capa, arma, rastro, escudo) devem permanecer em um relógio de frames compartilhado; um laço para todas as unidades custa menos que um Animator por parte; as regras do RO (troca de direção mantendo o frame, escala da velocidade de andar e de ataque, FR-5) são simples em dados e incômodas em uma máquina de estados. Exportar um sprite para AnimationClip sob demanda (para Timeline) é uma possível ferramenta futura, fora do escopo.
- Um SPR armazena cada frame como seu próprio bitmap (não como retângulos de uma imagem); empacotá-los em uma textura é trabalho da conversão. Os frames indexados mantêm seus índices de paleta para que o FR-7 não precise de uma segunda cópia dos frames.

## 7. Perguntas em aberto

Nenhuma em aberto. A OQ-1 (como as animações são armazenadas) está decidida em §6.
