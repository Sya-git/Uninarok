# SPEC-0017: Ligação de Sons para Unidades e Combate

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-11-30 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0013](../0013-audio/spec.md) (sound cues, catálogo de nome do cliente para cue, pedidos de preload, pedidos de reprodução, conjunto de preload permanente nas configurações de som, dedupe por cue e cópias máximas, categorias, centro falso para testes), [SPEC-0007](../0007-spr-act-pal-sprites/spec.md) (importação de animações e seu relatório; eventos de frame do ACT, [act-reference.md](../0007-spr-act-pal-sprites/act-reference.md) §7), [SPEC-0008](../0008-sprite-catalog/spec.md) (importação do catálogo; a tabela de sons de acerto por arma do cliente, listada em [sprite-catalog.md](../0008-sprite-catalog/sprite-catalog.md) §1 como deixada para a spec de áudio), [SPEC-0009](../0009-unit-display/spec.md) (player de animação, o relógio do corpo, carregamento da unidade antes da exibição, modo de estresse do Entity Sandbox), [SPEC-0011](../0011-combat/spec.md) (golpes, momento do acerto, tipos de dano, tipo de arma das duas mãos), [SPEC-0010](../0010-world-session/spec.md) (unidades à vista, personagem próprio, troca de mapa) |
| **Extends** | SPEC-0007, SPEC-0008, SPEC-0009 e SPEC-0011 (todas Implemented, deixadas sem alteração). Suspende o não-objetivo "Eventos de som de animações" da SPEC-0009 e o não-objetivo "sons" da SPEC-0011 para sons de acerto. |
| **Plan** | plan.md (não escrito) |
| **Tasks** | tasks.md (não escrito) |

## 1. Por quê

A SPEC-0013 dá ao cliente uma importação de sons e um centro de áudio, mas por decisão do responsável (2026-11-30) ela não liga nenhuma funcionalidade: cada consumidor é dono de seu uso. Unidades e combate já estão implementados e silenciosos. Os arquivos ACT do cliente original nomeiam um som em alguns frames (o golpe de um novice, o pulo de um poring, o dano e a morte de um monstro), e sua tabela de acertos por arma nomeia o som de um golpe que acerta por tipo de arma. Sem eles, as lutas em prt_fild08 não têm retorno auditivo. Esta spec é a ligação dessas specs implementadas ao centro de áudio: nomes resolvidos para cues uma vez na importação, cues pré-carregados enquanto uma unidade carrega, tocados no frame e no momento de acerto certos, sem custo por frame.

## 2. Objetivos

1. Todo evento de frame do ACT que nomeia um wav mantido como sound cue nos dados de animação importados, e tocado na unidade quando sua animação entra nesse frame.
2. Os sons de uma unidade carregando enquanto a unidade carrega, de modo que estejam prontos quando ela aparecer.
3. Um golpe que acerta com dano toca o som de acerto da arma do atacante no alvo, a partir de uma tabela editável.
4. Nenhum lixo e nenhuma busca de nome por frame ou por reprodução; tudo testável offline com o centro falso da SPEC-0013.

## 3. Fora de escopo

- O centro de áudio, cues, catálogo, importação de wavs, regras espaciais, vozes e ferramentas de desenvolvimento: SPEC-0013. Esta spec não muda nenhuma de suas regras.
- Emissores de som do mapa, sons ambiente e de construções (marcadores de som do RSW): uma spec de mapa posterior (BACKLOG).
- Sons de partes de efeito: SPEC-0014 (as linhas mantêm um cue) e SPEC-0015 (os toca).
- Música: SPEC-0016.
- O pacote de som do servidor (`@sound`): ainda sem spec (BACKLOG).
- Sons de UI, e qual janela toca o quê.
- Mover o momento de acerto do número de dano para o evento `atk` do ACT (BACKLOG): o momento de acerto continua o do FR-4 da SPEC-0011; `atk` não é um som.
- Sons de skill, de cast e de level-up.

## 4. Requisitos

Prioridade: **M** = deve, **S** = deveria. "Unidade" abrange jogadores, monstros, NPCs, homúnculos e mercenários (SPEC-0009).

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Cues de eventos de frame na importação de animações (SPEC-0007): quando uma animação é importada, cada evento de frame cujo nome termina em `.wav` é buscado uma vez no catálogo da SPEC-0013 e o cue encontrado é mantido nos dados da animação para aquele frame. `atk` e outros nomes que não são wavs (`a`, `atk.txt`) não são sons: sem busca, sem linha de relatório. Um nome de wav que o catálogo não tem não mantém cue e é listado uma vez por nome por execução no relatório de importação de animações, ao lado do(s) arquivo(s) que o nomeiam; a importação ainda termina. Reimportar depois que o responsável adiciona o wav preenche o cue. A reimportação permanece estável (SPEC-0007 FR-9): mesma entrada e mesmo catálogo dão os mesmos dados. | Importar `poring.act` mantém cues para `poring_move.wav` (andar), `poring_attack.wav` (ataque), `poring_damage.wav` (dano) e `poring_die.wav` (morte), visíveis nesses frames nos dados da animação; o Attack2 do corpo do novice mantém `attack_short_sword.wav` no frame 5 de 9; um frame `atk` não mantém cue e não é reportado; importar os sprites que nomeiam `spore_move.wav` (ausente dos dados) o lista uma vez no relatório e não mantém cue; depois que o responsável adiciona esse wav e reimporta, o frame mantém seu cue; importar duas vezes sem mudança não altera nenhum arquivo. |
| FR-2 | M | Sons de frame tocam (player de animação da SPEC-0009): quando a animação de uma unidade entra em um frame que mantém um cue, esse cue é pedido uma vez na unidade (o som a segue), categoria unidades. "Entra" significa: cada vez que a posição de frame da animação alcança esse frame, incluindo cada volta de um loop e uma reinicialização da animação; um frame pulado dentro de uma atualização (frames curtos, um ataque encurtado para `attackMT`) ainda toca uma vez; girar (SPEC-0009 FR-5, FR-6), uma mudança de visual no meio da animação (FR-9) e manter o último frame (FR-7) não o repetem. Quais partes têm seus cues de frame tocados é a OQ-1. Uma unidade sem nada desenhado não toca nada. Um som iniciado por uma unidade que depois some termina em seu último lugar (SPEC-0013 FR-5). | Com o centro falso: um novice tocando Attack2 uma vez pede `attack_short_sword.wav` uma vez, quando o frame 5 de 9 é alcançado, nessa unidade, categoria unidades; golpes repetidos o pedem uma vez por golpe; um poring andando por 3 ciclos pede `poring_move.wav` 3 vezes; um corpo de assassin tocando todas as animações não pede nada; uma animação cujo frame é pulado por um grande passo de tempo ainda pede seu cue uma vez; girar a câmera ou a unidade no meio do frame não pede nada a mais; um poring mantido morto pede `poring_die.wav` uma vez. No jogo, um poring morto é ouvido morrendo até o fim depois de removido. |
| FR-3 | M | Preload de unidade: enquanto os assets de uma unidade carregam antes de ela ser exibida (SPEC-0009), é feito um pedido de preload (SPEC-0013 FR-4) para os cues das animações sendo carregadas para ela (as partes conforme a OQ-1), de modo que estejam prontos quando ela aparecer. Exibir a unidade não espera por seus sons: um cue ainda não pronto quando pedido pela primeira vez segue o atraso de carregamento da SPEC-0013. Os pedidos pertencem ao mapa atual e são liberados na troca de mapa pelas regras da SPEC-0013; unidades que compartilham um visual compartilham os cues carregados (a SPEC-0013 conta por cue). Uma mudança de visual que carrega novas animações pede seus cues também. | Com o centro falso e o loader falso: carregar um poring registra um pedido de preload contendo seus quatro cues antes de a unidade ser exibida, e a unidade é exibida mesmo enquanto o loader ainda atrasa esses cues; 50 porings carregam cada cue uma vez; uma troca de arma pede os cues da nova arma; depois de uma troca de mapa todo pedido assim é liberado e a lista de debug da SPEC-0013 mostra apenas o conjunto de preload permanente carregado. No jogo, o primeiro `poring_move.wav` de um poring que entra à vista andando não conta nenhum carregamento descartado (contador do FR-4 da SPEC-0013). |
| FR-4 | M | Tabela de cues de acerto (SPEC-0008): a importação do catálogo lê a tabela de sons de acerto por arma do cliente (tipo de arma → nome de wav) para um asset de tabela editável, com o nome de wav de cada linha resolvido uma vez para um cue pelo catálogo da SPEC-0013 nessa importação; um nome não encontrado não mantém cue e é listado uma vez no relatório de importação do catálogo. A tabela também tem uma linha para atacantes que não são jogadores (monstros, homúnculos, mercenários), vazia por padrão. O responsável pode editar qualquer linha (mudar, limpar ou definir seu cue) e a mudança vale sem mudança de código; uma reimportação mantém as linhas que o responsável editou. Todo cue que a tabela mantém está no conjunto de preload permanente da SPEC-0013, mantido em sincronia com a tabela (uma regra desta spec), de modo que os sons de acerto ficam residentes durante a sessão. | O asset de tabela lista um cue por tipo de arma que a tabela do cliente nomeia, e o relatório lista qualquer nome não encontrado; definir o cue da linha da dagger para outro cue faz um acerto de dagger tocar esse cue, sem mudança de código, e sobrevive a uma reimportação; dar um cue à linha de não-jogador faz acertos de monstros o tocarem; no início (antes de qualquer mapa) todo cue da tabela está carregado, e depois de uma troca de mapa continuam carregados e não são carregados de novo. |
| FR-5 | M | Sons de acerto (SPEC-0011): no momento de acerto de um golpe, como o FR-4 da SPEC-0011 o define (chegada do projétil incluída), quando o dano do golpe é maior que zero, o cue de acerto do atacante é pedido no alvo, categoria unidades. O cue de um atacante jogador é a linha de seu tipo de arma, escolhido a partir das duas mãos como o FR-15 da SPEC-0011 o escolhe (mão nua é sua própria linha); o cue para golpes de múltiplos acertos e de dual-wield é a OQ-2. Um atacante não-jogador usa a linha de não-jogador (vazia: nada). Um miss, uma esquiva sortuda (lucky dodge) ou dano zero não toca nada; um golpe resistido (endured) com dano toca. Um tipo de arma sem linha ou com linha vazia não toca nada, com uma linha de info por tipo por sessão. Os golpes de toda unidade à vista são ouvidos, não só os do personagem próprio. | Com o centro falso alimentado pelas lutas gravadas da SPEC-0011 e por golpes de teste: um novice com uma dagger acertando um poring por 12 pede o cue da linha da dagger uma vez, no momento de acerto (`attackMT` após o início do golpe, ±1 frame), no poring, categoria unidades; o mesmo golpe como miss não pede nenhum, e uma esquiva sortuda nenhum; a flecha de um archer pede o cue da linha do arco quando chega, não no disparo; um poring mordendo o personagem próprio não pede nada com a linha de não-jogador vazia, e seu cue uma vez quando essa linha é definida; um novice de mãos nuas pede o cue da linha de mão nua. |
| FR-6 | M | Custo: a ligação dos FR-2, FR-3 e FR-5 não aloca nada por frame e nada por reprodução, e não faz busca de nome em tempo de execução (nomes são resolvidos apenas na importação, FR-1 e FR-4). Seu tempo de frame é medido e reportado, não uma meta de aprovação/reprovação. | Capturas do profiler do modo de estresse do Entity Sandbox da SPEC-0009 (300 unidades animando) e da carga do FR-12 da SPEC-0011 mostram 0 B de alocação GC por frame vinda do código de sons de frame e de sons de acerto; o tempo é registrado com a evidência; nenhuma busca no catálogo é contada durante a reprodução. |
| FR-7 | M | Teste offline: FR-1 (com um catálogo dado pelo teste), FR-2, FR-3 e FR-5 são testados com o centro falso da SPEC-0013, sem servidor, cena, hardware de áudio ou clipe carregado, no test runner do editor. | Os testes cobrem todo caso de aceitação acima que nomeia o centro falso e passam com o áudio desabilitado e nenhum erro registrado. |

## 5. Critérios de sucesso

- A partir do Bootstrap, em um Hercules local, em prt_fild08 (o responsável confirma de ouvido; a evidência são nossas próprias capturas, não uma comparação com o cliente original):
  - Um poring andando é ouvido pulando a cada ciclo, de seu lado quando fora do centro.
  - Um novice com uma dagger atacando um poring é ouvido golpeando no frame 5 de Attack2 e acertando no momento de acerto no poring; o poring é ouvido ferido e, na morte, morrendo.
  - Um miss é silencioso, salvo o golpe.
  - Um monstro mordendo o personagem próprio é ouvido (seu ataque do ACT e o dano), sem som de acerto enquanto a linha de não-jogador está vazia.
- Depois de um warp para outro mapa, a lista de debug da SPEC-0013 mostra apenas o conjunto de preload permanente carregado, os cues de acerto incluídos.
- O relatório de importação de animações (com `spore_move.wav` listado) e o relatório de importação do catálogo são salvos com a evidência.
- FR-6: 0 B por frame sob as duas cargas, com o tempo registrado.
- Os testes do FR-7 passam.

## 6. Premissas e restrições

- SPEC-0007, SPEC-0008, SPEC-0009 e SPEC-0011 são Implemented e seus arquivos de spec permanecem como estão; esta spec adiciona comportamento a seus importadores, player de animação e combate. Onde ela contradiz um não-objetivo delas (SPEC-0009 "Eventos de som de animações", SPEC-0011 "sons"), esta spec prevalece para os sons que nomeia.
- Os nomes de eventos do ACT são relativos à raiz de sons, sem subpasta (act-reference §7: 1.849 nomes distintos, 1.845 presentes; `spore_move.wav` ausente; `a` e `atk.txt` são erros de digitação). Os nomes são resolvidos pelo catálogo da SPEC-0013, que reporta os nomes pedidos e ausentes também em seu próprio relatório.
- O importador de animações roda onde a busca no catálogo da SPEC-0013 funciona em tempo de importação no editor (SPEC-0013 FR-3); as animações devem ser reimportadas uma vez depois que os wavs e cues existirem.
- Homúnculos e mercenários atacam sem visual de arma; usam a linha de não-jogador. Qual som de dano ou de morte de uma unidade toca é o do próprio ACT da unidade (FR-2); o som de acerto é o do atacante (FR-5).
- A prioridade de cada som (personagem próprio elevado, SPEC-0013 FR-6), o dedupe do mesmo frame e as cópias máximas são da SPEC-0013; duas unidades de um mesmo visual golpeando no mesmo frame são ouvidas como uma.
- Ferramentas de desenvolvimento: nenhuma é adicionada. A lista de debug, o `/sound` e os contadores de descarte da SPEC-0013, o Entity Sandbox da SPEC-0009 e o HUD de combate da SPEC-0011 bastam para verificar esta spec. Qualquer gancho de desenvolvimento posterior seria apenas para editor e builds de desenvolvimento, atrás de `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- `PACKETVER` 20220406 (Hercules): nenhum pacote novo; golpes, tipos de dano e mãos vêm dos pacotes da SPEC-0011.

## 7. Perguntas em aberto

| # | Question | Blocks |
|---|---|---|
| OQ-1 | Os eventos de frame de quais partes tocam e são pré-carregados: só o corpo, ou toda parte desenhada (cabeça, arma, escudo, headgears, garment) cujo ACT nomeia um wav? ACTs de arma podem nomear eventos (BACKLOG: os 76 sprites de arma do assassin não têm nenhum, outros podem ter). Sugerido: toda parte desenhada, com o dedupe de mesmo frame da SPEC-0013 unindo um cue nomeado pelo corpo e pela arma. | FR-2, FR-3 |
| OQ-2 | Para um golpe de múltiplos acertos e um golpe de dual-wield (número da segunda mão): um cue de acerto por golpe no momento de acerto, ou um por número de dano conforme cada um aparece? E qual tipo de arma dá o cue da segunda mão (o tipo próprio da arma esquerda, ou o tipo combinado 25 a 30, que a tabela do cliente pode não listar)? Sugerido: um cue por número conforme aparece; os números da primeira mão usam o tipo da arma direita, o número da segunda mão o tipo próprio da arma esquerda. | FR-5 |

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
