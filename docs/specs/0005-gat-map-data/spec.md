# SPEC-0005: GAT Map Data

| | |
|---|---|
| **Status** | Implemented |
| **Criado em** | 2026-11-16 |
| **Responsável** | _(preencher)_ |
| **Plano** | [plan.md](plan.md) |
| **Tarefas** | [tasks.md](tasks.md) |

## 1. Por quê

Movimentação, pathfinding e click-to-walk precisam saber quais células de um mapa são caminháveis e qual a altura delas. Essa informação está no arquivo GAT. A jogabilidade deve usar um único asset de dados do mapa criado em tempo de importação, nunca ler o arquivo de origem nem depender de uma textura de depuração.

## 2. Objetivos

1. Cada mapa tem um asset de dados que guarda sua grade de células.
2. A jogabilidade pode perguntar se uma célula é caminhável e qual a altura de um ponto.
3. Os dados podem ser conferidos visualmente no editor.

## 3. Não objetivos

- Algoritmos de pathfinding e regras de movimentação.
- Validação no servidor.
- Configurações no nível do mapa, como iluminação e música (SPEC-0006).

## 4. Requisitos

Prioridade: **M** = deve (must), **S** = deveria (should).

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | O asset de dados do mapa guarda, para cada célula: seu tipo (caminhável, bloqueada, atirável e assim por diante, mapeado para o conjunto de valores próprio do projeto) e as alturas de seus quatro cantos. | Para células de amostra de um mapa de referência, o tipo e as alturas armazenados são iguais aos da origem. |
| FR-2 | M | A caminhabilidade e a altura podem ser consultadas por célula e por posição no mundo. Posições fora do mapa são não caminháveis e nunca lançam exceção. | Consultar a célula (0,0), a última célula e uma fora do mapa dá resultados corretos. |
| FR-3 | M | As posições das células são consistentes com o terreno da SPEC-0004: uma célula fica onde o cliente original a mostra, inclusive em mapas não quadrados. | Nenhum centro de célula caminhável fica mais do que uma pequena tolerância abaixo da superfície do terreno; células acima dela são superfícies de modelos caminháveis (pontes, decks) e são contadas. Nos mapas de referência sem grandes pisos de modelos (prontera, prt_fild08), pelo menos 98% das células caminháveis ficam sobre o terreno dentro de uma tolerância estreita, o que uma grade espelhada ou trocada não atinge. (Owner, 2026-11-18, a partir das medições da TASKS-0005 T0.3.) |
| FR-4 | M | O asset está disponível em builds de player e não exige o arquivo de origem. | O asset e suas consultas ficam em código de runtime que não referencia código de editor nem de importador, e uma consulta precisa apenas do asset. Verificado no editor; nenhuma build de player é feita para esta spec (owner, 2026-11-18). |
| FR-5 | M | O armazenamento é plano: arrays em ordem de célula, sem objetos por célula, crescendo linearmente com o número de células. Sem compressão nem otimização de tamanho nesta spec (owner, 2026-11-18); podem ser adicionadas depois. | O asset guarda apenas arrays planos, e seu tamanho cresce linearmente com o número de células. O tamanho do asset do maior mapa é registrado. |
| FR-6 | M | Existe exatamente um asset de dados por mapa, criado ou atualizado em um local previsível. A reconversão o atualiza no lugar sem mudar as referências a ele (SPEC-0002 FR-5). | Converter duas vezes deixa um único asset com a mesma identidade. |
| FR-7 | M | Selecionar o mapa do asset de dados mostra gizmos: células coloridas por tipo, alturas dos cantos, grade e uma legenda. Tipos e camadas podem ser alternados, e o desenho é limitado a uma região ao redor da seleção ou a uma área escolhida em mapas grandes. | Células caminháveis e bloqueadas aparecem em cores diferentes. Um toggle oculta um tipo. Um mapa grande continua responsivo. |
| FR-8 | S | Uma imagem plana dos tipos de célula pode ser gerada para inspeção rápida, como um asset opcional separado. | A imagem de um mapa de referência mostra o mesmo layout dos gizmos. |

## 5. Critérios de sucesso

- Consultas de amostra coincidem com a origem em todos os mapas de referência.
- O código de jogabilidade que precisa de caminhabilidade usa apenas o asset de dados do mapa.

## 6. Premissas e restrições

- As regras compartilhadas (unidades e eixos, texturas, materiais, idempotência, lotes) estão na SPEC-0002 e valem aqui.
- As células são mais finas que os cubos do terreno (2 por 2 células por cubo), como no formato.
- O conjunto de tipos de célula e seu significado é confirmado a partir da referência do formato durante o planejamento.

## 7. Questões em aberto

| # | Questão | Bloqueia |
|---|---|---|
| OQ-1 | A jogabilidade precisa das alturas por canto, ou de uma altura por célula? (Tamanho de armazenamento.) | FR-1, FR-5 |
| OQ-2 | Quais tipos de célula o servidor trata como caminháveis para este cliente? | FR-1 |
