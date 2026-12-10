# SPEC-0006: RSW Map Scene

| | |
|---|---|
| **Status** | Implementing |
| **Criado em** | 2026-11-16 |
| **Owner** | _(preencher)_ |
| **Plano** | [plan.md](plan.md) |
| **Tarefas** | [tasks.md](tasks.md) |

## 1. Por quê

Um mapa é o terreno (GND), a caminhabilidade (GAT) e uma lista de objetos posicionados (RSW). O cliente precisa de um mapa jogável no formato de cena do Unity, de modo que tenha lightmapping, batching e culling, com os dados do mapa inteiro mantidos separadamente. Erros de posicionamento (offset errado, rotação errada, modelos flutuando ou afundados) são os defeitos de importação mais visíveis.

## 2. Objetivos

1. Uma conversão produz um mapa completo: cena, terreno, modelos posicionados e dados do mapa.
2. Todo modelo posicionado fica onde fica no cliente original.
3. O resultado suporta lightmaps, batching e culling, e reconversão.

## 3. Não objetivos

- Lógica de mapa do lado do servidor (warps, spawns, NPCs).
- Água, efeitos e reprodução de som (apenas placeholders).
- Streaming de mapas em runtime.

## 4. Requisitos

Prioridade: **M** = deve (must), **S** = deveria (should).

| ID | Pri | Status | Requisito | Aceitação (observável) |
|---|---|---|---|---|
| FR-1 | M | Implementado | Converter um mapa pelo nome produz uma cena contendo o terreno (SPEC-0004), todos os modelos posicionados e um vínculo com o asset de dados do mapa (SPEC-0005). | Abrir a cena gerada mostra um mapa completo, e o asset de dados do mapa é alcançável a partir dela. |
| FR-2 | M | Implementado | Cada modelo posicionado é uma instância do modelo convertido (SPEC-0003), não uma cópia, de modo que editar o modelo atualiza todas as instâncias. As instâncias mantêm o nome dado no arquivo do mapa. | Mudar o material de um modelo muda todas as suas instâncias. |
| FR-3 | M | Implementado | Posição, rotação e escala de cada instância coincidem com o cliente original, incluindo posições relativas ao centro do mapa, qualquer rotação e escala espelhada (negativa). | No mapa de referência, capturas de tela de câmeras fixas coincidem com o visualizador de referência. Os modelos do conjunto de referência não mostram deslocamento, inclinação nem espelhamento. |
| FR-4 | M | Implementado | As instâncias ficam sobre o terreno como no original: uma amostra de pelo menos 20 modelos no mapa de referência toca o terreno dentro de uma tolerância pequena, e nenhum está enterrado ou flutuando além do que o original mostra. | A verificação passa na amostra. |
| FR-5 | M | Implementado | As instâncias são organizadas em grupos por categoria (modelos, luzes, sons, efeitos) para que a cena seja fácil de ler. | A hierarquia mostra grupos com contagens. |
| FR-6 | M | Implementado | As instâncias e o terreno são configurados para static batching, e o mapa é iluminado em tempo real (sem iluminação baked; decisão do owner, 2026-11-19). | O static batching funciona no mapa sem nenhuma mudança do usuário, e a luz e as sombras em tempo real funcionam. |
| FR-7 | M | Implementado | Os valores do mapa inteiro (tamanho, nível da água, valores de iluminação) são armazenados no asset de dados do mapa. | Os valores de um mapa de referência são iguais aos da fonte. |
| FR-8 | S | Implementando | Os valores de iluminação do mapa criam luzes de cena correspondentes (ambiente e direcional principal). A luz que chega ao terreno e aos modelos é limitada como no cliente original: `min(1, ambiente + difusa · sol)` por canal, com as sombras em tempo real reduzindo só a parte do sol (decisão do owner, 2026-12-10). | A iluminação de um mapa de referência se assemelha à do cliente de referência. No chão plano de prontera e izlude, onde a soma passa de 1, o chão mostra a cor da textura, sem clarear além dela. |
| FR-9 | S | Implementado | Luzes, fontes de som e emissores de efeito do mapa viram objetos placeholder nomeados que guardam seus parâmetros. | Um mapa com tochas lista um objeto de luz por tocha, com sua cor e alcance. |
| FR-10 | M | Implementado | Um modelo ausente gera um único aviso nomeando o modelo e o mapa, e o mapa ainda converte. | Um mapa que referencia um modelo ausente converte e o aviso aparece uma vez. |
| FR-11 | M | Implementado | Reconverter um mapa regenera a cena gerada sem quebrar os vínculos para ela, e as mudanças personalizadas mantidas em uma cena aditiva separada sobrevivem (decidido). | Um objeto personalizado em uma cena aditiva permanece após a reconversão. |
| FR-12 | M | Implementado | Todo mapa da pasta de origem converte em lote (SPEC-0002 FR-10). | O lote termina com uma lista completa de resultados. |
| FR-13 | S | Implementado | Selecionar o objeto do mapa mostra seus limites e os eixos do mapa como gizmos. | Os gizmos mostram o retângulo do mapa e a origem. |

## 5. Critérios de sucesso

- Os mapas de referência coincidem com o visualizador de referência em capturas de tela de câmera fixa.
- Todos os mapas convertem em um lote; um segundo lote não muda nada.

## 6. Premissas e restrições

- As regras compartilhadas (unidades e eixos, texturas, materiais, idempotência, lotes) estão na SPEC-0002 e valem aqui.
- Os modelos são convertidos primeiro ou sob demanda (SPEC-0002 FR-6).
- Objetos do mapa que não sejam modelos são placeholders nesta spec; seu comportamento fica para uma spec posterior.
- A iluminação é em tempo real: nenhum lightmap é baked, nem pelo Ragnarok nem pelo Unity (decisão do owner, 2026-11-19; um lightmap baked exigiria um segundo conjunto de UV que divide os vértices da malha).
- A música de fundo está fora de escopo: ainda não há dados de música disponíveis, então o nome da música do mapa não é consultado nem armazenado (decisão do owner, 2026-11-18).

## 7. Questões em aberto

| # | Questão | Bloqueia |
|---|---|---|
| OQ-1 | São necessárias sobrescritas de iluminação por objeto posicionado (flags de sombra por modelo)? | FR-6 |
| OQ-2 | Onde a cena é armazenada em relação às cenas existentes do projeto (convenção de localização)? | FR-1 |
