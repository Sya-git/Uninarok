# SPEC-0004: Terreno GND

| | |
|---|---|
| **Status** | Implemented |
| **Criado em** | 2026-11-16 |
| **Responsável** | _(preencher)_ |
| **Plano** | plan.md _(escrito após a aprovação)_ |
| **Tarefas** | tasks.md _(escrito após a aprovação do plano)_ |

## 1. Por quê

O terreno de cada mapa é armazenado como uma grade de cubos com alturas nos cantos e tiles de textura. O terreno deve ser reconstruído como uma malha limpa que corresponda exatamente ao original: sem buracos, sem paredes soltas e sem linhas e colunas trocadas em mapas não quadrados.

## 2. Objetivos

1. Converter o terreno de um mapa em uma malha que corresponda à do cliente original.

## 3. Não objetivos

- Superfícies de água (spec futura).
- Dados de caminhabilidade (SPEC-0005).
- Posicionamento de modelos (SPEC-0006).
- Gizmos do editor: os gizmos de caminhabilidade são o FR-7 da SPEC-0005 (o FR-9 abaixo foi removido pelo responsável em 2026-11-18).

## 4. Requisitos

Prioridade: **M** = obrigatório, **S** = desejável.

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Cada cubo produz sua superfície de topo a partir das quatro alturas de canto, com a textura e as coordenadas do tile. Um cubo sem tile de topo não desenha topo. | As superfícies de topo de um mapa de referência correspondem ao visualizador de referência. Um cubo deliberadamente vazio é uma lacuna visível. |
| FR-2 | M | Paredes verticais aparecem entre cubos vizinhos somente onde suas alturas diferem e existe um tile de parede, usando o tile do cubo dono da parede. Cubos na borda do mapa nunca leem fora do mapa. | Um penhasco tem uma parede com a textura correta. Áreas planas não têm faces de parede. Nenhum erro em cubos de borda. |
| FR-3 | M | O terreno não tem frestas entre cubos nem faces duplicadas sobrepostas. | Vistas de cima e de lado de um mapa de referência não mostram vazamento de luz. A contagem de faces é igual à contagem esperada de topos mais paredes. |
| FR-4 | M | Linhas e colunas estão corretas em mapas cuja largura difere da altura. | Em um mapa de referência não quadrado, o terreno corresponde ao visualizador de referência, não a uma cópia rotacionada ou espelhada. |
| FR-5 | M | O tamanho do cubo e a escala de altura seguem o FR-7 da SPEC-0002 (um cubo tem uma unidade de largura) e usam os valores do próprio mapa, não constantes fixas. | Um mapa com proporção de cubo diferente da padrão é renderizado no tamanho certo. |
| FR-6 | M | Mapas de qualquer tamanho do jogo são suportados (sem limite que quebre mapas grandes), o terreno é dividido para que partes fora de vista possam ser ignoradas, e um material é usado por textura. | O maior mapa dos dados é importado e renderizado. Afastar a câmera de uma região interrompe o desenho dela. |
| FR-7 | M | O sombreamento iluminado é suave entre cubos: nenhum padrão de grade visível em terreno plano ou inclinado. | Uma área plana de referência mostra iluminação uniforme. |
| FR-8 | S | _Não implementado (decisão do responsável, OQ-2)._ A iluminação baked do terreno do mapa (brilho e cor de sombra por tile) é aplicada. | Um mapa com sombras pintadas as mostra como no cliente de referência. |
| FR-9 | M | _Removido pelo responsável em 2026-11-18: gizmos pertencem aos dados de caminhabilidade, FR-7 da SPEC-0005._ Selecionar o terreno mostrava gizmos do editor. | |

## 5. Critérios de sucesso

- A comparação lado a lado com o visualizador de referência não mostra diferença em alturas, paredes ou texturas nos mapas de referência.

## 6. Premissas e restrições

- As regras compartilhadas (unidades e eixos, texturas, materiais, idempotência, lotes) estão na SPEC-0002 e se aplicam aqui.
- Os mapas de referência estão listados em `0003-rsm-models/reference-models.md`: prontera (156 x 196 cubos) e izlude (134 x 150) são não quadrados, prt_fild08 é 200 x 200.

## 7. Questões em aberto

| # | Questão | Bloqueia |
|---|---|---|
| OQ-1 | Nenhuma em aberto. |  |
| OQ-2 | Encerrada pelo responsável: nada é baked; usam-se a iluminação e as sombras em tempo real da Unity. O FR-8 não é implementado. | FR-8 |
