# SPEC-0003: RSM Models

| | |
|---|---|
| **Status** | Implemented |
| **Criado em** | 2026-11-16 |
| **Responsável** | _(preencher)_ |
| **Plano** | plan.md _(escrito após a aprovação)_ |
| **Tarefas** | tasks.md _(escrito após a aprovação do plano)_ |

## 1. Por quê

Os modelos RSM são os objetos e as construções de cada mapa. Os modelos devem ter a mesma aparência e ficar na mesma posição que no cliente original, e ser eficientes o bastante para serem posicionados aos milhares.

## 2. Objetivos

1. Cada RSM se torna um modelo reutilizável com sua estrutura de nós intacta.
2. Cada nó termina na posição, rotação e escala que o cliente original mostra, para todos os arranjos de nós encontrados nos dados.
3. As malhas são compactas e recebem iluminação correta.
4. Os modelos animados são animados como no original.

## 3. Não objetivos

- Posicionar modelos nos mapas (SPEC-0006).
- Mesclar nós em uma única malha (os nós continuam separados, decidido).
- Configurações de sombras e de bake de lightmap.

## 4. Requisitos

Prioridade: **M** = deve, **S** = deveria.

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Um modelo tem um objeto por nó RSM, com os mesmos nomes e a mesma estrutura pai/filho do arquivo, independentemente da ordem em que os nós aparecem no arquivo. Cada nó tem sua própria malha. | Um modelo cujo nó filho aparece antes do pai ainda tem a hierarquia correta. Os nomes dos nós correspondem à origem. |
| FR-2 | M | A posição, a rotação e a escala de cada nó correspondem ao cliente original para todos os arranjos presentes nos dados: nós com ou sem pai, com ou sem rotação, com deslocamento (offset) ou transformação global, escala espelhada (negativa) e nós animados (mostrados na pose de repouso). | Um conjunto de referência de modelos que cobre cada arranjo corresponde ao visualizador de referência em capturas de tela de frente, de lado e de cima. Zero modelos do conjunto de referência estão deslocados, rotacionados ou espelhados. |
| FR-3 | M | A origem do modelo é o ponto que o cliente original usa ao posicioná-lo em um mapa, de modo que um modelo posicionado em suas coordenadas de mapa fica onde o original o coloca. | Uma construção de referência posicionada em suas coordenadas de mapa toca o chão como no cliente de referência (verificado na SPEC-0006). |
| FR-4 | M | Vértices que compartilham posição e coordenada de textura são armazenados uma única vez. Um vértice é duplicado apenas onde a posição ou a coordenada de textura difere. | Para um modelo de referência em forma de caixa e um curvo, a contagem de vértices é igual ao número de pares distintos (posição, coordenada de textura), e o modelo tem aparência idêntica à da versão não mesclada. |
| FR-5 | M | A iluminação segue as informações de sombreamento do arquivo: onde ele define grupos de suavização (smoothing groups) ou um tipo de sombreamento (nenhum, flat, smooth), estes são usados; onde não define nenhum, o sombreamento é suave (smooth) como no cliente original. As normais são compartilhadas entre faces que se encontram em uma posição dentro de um grupo de suavização, inclusive através de costuras de textura. | Um modelo curvo iluminado (por exemplo um barril ou um tronco de árvore) não mostra facetas nem costuras de iluminação ao longo das bordas de textura. Um modelo cujo arquivo marca sombreamento flat, ou cujas faces estão em grupos de suavização diferentes, mantém arestas nítidas. Um modelo de uma versão sem dados de sombreamento corresponde ao cliente de referência. |
| FR-6 | M | As faces são agrupadas por textura. As faces marcadas como de dois lados (two-sided) são visíveis dos dois lados; as demais, apenas pela frente. A orientação dos triângulos está correta (sem superfícies invertidas). | Um plano de folha de dois lados é visível dos dois lados. Uma construção fechada não mostra paredes transparentes vista de fora. |
| FR-7 | M | Texturas e materiais vêm do pipeline compartilhado da SPEC-0002 (lit, cutout quando a textura usa a cor de transparência). | Modelos que compartilham uma textura compartilham um material. |
| FR-8 | M | Toda versão de RSM presente nos dados é importada. Uma versão que não pode ser lida gera um único aviso com o nome do arquivo, e nenhuma saída parcial. | Um lote sobre a pasta completa de modelos converte todos os arquivos ou lista cada não suportado uma única vez. |
| FR-9 | M | Os nós animados (posição, rotação, escala ao longo do tempo, o que a versão definir) são animados como no original: mesmo movimento, velocidade, direção e loop. Muitas instâncias animadas em um mapa continuam baratas. | O modelo de referência da torre do relógio (ver `reference-models.md`) se move na velocidade e direção originais. Um mapa com 200 instâncias animadas não adiciona lixo de memória por quadro e mantém a taxa de quadros dentro do orçamento acordado. |
| FR-10 | M | As malhas e os materiais de um modelo são assets separados e editáveis (SPEC-0002 FR-4). | Uma malha pode ser atribuída a um collider e um material pode ser alterado sem tocar na origem. |

## 5. Critérios de sucesso

- O conjunto de modelos de referência corresponde ao visualizador de referência, sem deslocamento, rotação ou espelhamento errados.
- As contagens de vértices diminuem em comparação com o importador atual nos mesmos modelos, com aparência idêntica.
- A pasta completa de modelos é convertida em um único lote.

## 6. Premissas e restrições

- Um visualizador de referência (o cliente original ou um visualizador confiável) está disponível para comparação.
- Presume-se que outras versões de RSM e modelos com escala espelhada (negativa) existam nos dados completos do jogo, embora os dados de referência não tenham nenhum (decidido).
- O significado da transformação pode diferir entre versões de RSM. O conjunto de regras por versão é estabelecido a partir da implementação de referência e registrado no plano.
- A animação é entregue como animation clips (decidido). Como os clips são reproduzidos, e como muitas instâncias animadas continuam baratas, é decidido no plano em relação ao FR-9.
- Os modelos e mapas de referência estão listados em `reference-models.md`, ao lado desta spec. Ele é normativo para as verificações de aceitação de FR-2, FR-3, FR-5 e FR-9.
- Os arquivos RSM podem carregar dados de sombreamento: grupos de suavização por face e, nas versões posteriores, um tipo de sombreamento por modelo (nenhum, flat, smooth). Quais versões carregam quais é registrado no plano a partir da referência do formato ([RagnarokFileFormats RSM](https://github.com/rdw-archive/RagnarokFileFormats/blob/master/RSM.MD)) e do conjunto de dados. As versões mais antigas não têm esses dados e são sombreadas de forma suave (smooth) pelo cliente original.

## 7. Perguntas em aberto

| # | Pergunta | Bloqueia |
|---|---|---|
| OQ-1 | Nenhuma em aberto. Presume-se que outras versões de RSM e modelos de escala espelhada existam nos dados completos (decidido); o plano deve tratá-los e pode pesquisar nos dados completos. |  |
