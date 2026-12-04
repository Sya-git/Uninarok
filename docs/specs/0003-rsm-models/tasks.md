# TASKS-0003: RSM Models

| | |
|---|---|
| **Implementa** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Como usar este arquivo**
- Comece somente quando as fases 0 a 6 de TASKS-0002 estiverem concluídas (a base: paths, `RoSpace`, writer, ledger, materiais, contexto, lote, conversor de texturas). As tarefas aqui usam esses contratos como escritos em PLAN-0002.
- Faça as tarefas **em ordem**. Uma tarefa = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0003): T2.2 implement RsmHierarchy` (CLAUDE.md §1.4).
- Cada tarefa lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e relatar a evidência.
- Os testes vêm antes da implementação. Uma tarefa de "testes" é commitada com seus testes marcados `[Ignore("pending Tn")]`; a tarefa de implementação remove o atributo e os testes devem passar.
- Comando de teste (batch): `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -quit`. Os testes marcados `NeedsData` precisam da pasta de dados de origem e são ignorados com uma mensagem quando ela está ausente.
- Os caminhos são relativos a `Uninarok-client/Assets/Editor/RoImport/`, a menos que escritos por completo. Os nomes de classes e contratos estão em `plan.md` §4; não os redesenhe aqui. Se um spike (fase 0) mostrar que uma regra do plano está errada, pare e atualize primeiro o `plan.md` com uma nota em Decisions.
- Os scripts de spike são código descartável: apague-os quando a tarefa terminar. São o único código que pode imprimir ou inspecionar valores brutos; o código de produção nunca faz parsing de bytes RSM (PLAN-0002 §1).
- Problemas não relacionados vão para `docs/specs/BACKLOG.md`, uma linha cada.

---

## Fase 0: Verificar antes de construir

- [x] **T0.1** Verificar os dados: listar os modelos de referência de `reference-models.md` §1 a §3 e os três mapas de referência na pasta de origem, contar os arquivos `.rsm` e `.rsm2` sob `model/`, e registrar no PR as contagens e qualquer modelo de referência ausente. (FR-8)
  *Done when:* todo caminho de modelo de referência existe na pasta de origem ou sua ausência está listada e combinada com o responsável; as contagens estão no PR.
- [x] **T0.2** Mapear o GRF para os campos do arquivo (plano §4.1). Em um script de editor descartável, carregar cada modelo de referência de `reference-models.md` pela classe `Rsm` do GRF e imprimir, por nó, todo membro que possa corresponder a um campo do arquivo (os membros nomeados no plano §4.1, mais offset, slots de textura, tipo de sombreamento, duração da animação, keyframes, smoothing group, flag de dois lados, versão). Compará-los com os valores brutos dos quatro modelos reportados (um único nó, ângulo de rotação e posição diferentes de zero) tomados da varredura anterior de `reference-models.md`, e com um modelo com pai e filhos. Escrever o resultado no `plan.md` §4.1 como uma tabela: uma linha por campo de `RoRsm` com o membro do GRF que o fornece, e uma nota para cada membro do GRF que é derivado e não deve ser usado. Registrar se os arquivos `.rsm2` carregam pelo GRF no editor. (FR-2, FR-8)
  *Done when:* todo campo de `RoRsm` tem um membro do GRF (ou é declarado ausente para a versão), os membros derivados estão listados como não usados, o resultado de `.rsm2` está registrado, e a tabela está no `plan.md`.
- [x] **T0.3** Verificar o conjunto de regras R1 (plano §4.4). Em um script de editor descartável, aplicar R1 aos modelos das tabelas de referência usando os valores do GRF mapeados na T0.2 (pose de repouso a partir do primeiro keyframe, matriz local, matriz do modelo, offset do nó apenas nos seus próprios vértices, recentralização pelos limites), construir malhas descartáveis em uma cena descartável, e comparar cada uma com o visualizador de referência de frente, de lado e de cima. Fazer primeiro os quatro modelos reportados e o grupo de controle, depois um modelo de cada arranjo da §3. Para qualquer modelo que difira, mudar a regra (não o modelo) e repetir; verificar que o grupo de controle ainda corresponde após cada mudança. Também varrer a pasta `model/` completa extraída em busca de outras versões e de escala espelhada, se a pasta estiver disponível. Registrar no `plan.md` §4.4: a regra final, as linhas da tabela `RsmRules`, "resultado de R1 por modelo" (correspondência ou diferença com o motivo), e as versões e modelos espelhados encontrados. (FR-2, FR-3, FR-5, FR-8)
  *Done when:* os quatro modelos reportados e todos os modelos do grupo de controle correspondem ao visualizador de referência nas três vistas, a verificação do tipo de sombreamento do plano §4.6 (nenhum, flat, smooth, com `iz_enchant`, `이즈루드초소`, `넝쿨01`) está registrada, a tabela está no `plan.md`, e o responsável viu as imagens de comparação.
- [x] **T0.4** Verificar o timing da animação (plano §4.8). Em um script descartável, ler os keyframes da torre do relógio (`프론테라/시계탑`) e do modelo de estresse `라헬/분수` pelo GRF, acionar um objeto descartável com eles, e comparar velocidade, direção e loop com o visualizador de referência. Determinar a unidade dos tempos dos keyframes, se a última chave volta para a primeira, e se a pose de repouso é a primeira chave. Registrar a constante, qualquer diferença por versão e o comportamento do loop no `plan.md` §4.8. (FR-9)
  *Done when:* a torre do relógio corresponde ao visualizador de referência em velocidade, direção e loop, a constante de `RsmTiming` e a regra de loop estão escritas no `plan.md`, e o script descartável foi apagado.

## Fase 1: Dados e leitor

- [x] **T1.1** Adicionar `Core/Rsm/Data/`: `RoRsm`, `RoRsmNode`, `RoRsmFace`, `RoRsmTexCoord`, `RoRsmPosKey`, `RoRsmRotKey`, `RoRsmScaleKey`, `RsmShadeType` exatamente como no plano §4.1, mais um construtor apenas para testes `RsmTestModels` em `Assets/Tests/EditMode/RoImport/Rsm/` que cria pequenos modelos em código (um cubo, uma faixa de cilindro, um único nó com rotação e posição, um pai com um filho, um modelo animado de dois nós). Adicionar os novos códigos de problema `UnsupportedRsmVersion`, `RsmParentMissing`, `RsmCycle`, `RsmDuplicateName`, `RsmBadIndex` a `RoIssueCode`. (FR-1, FR-8)
  *Done when:* o projeto compila e um teste constrói cada modelo de amostra e verifica suas contagens (vértices, faces, nós, chaves).
- [x] **T1.2** Adicionar `RoRsmReaderTests` (`NeedsData`, falhando, ignorados): todo modelo de referência é lido, seus nomes de nós, nomes de pais, contagens de vértices e faces e contagens de keyframes são iguais à tabela de `reference-models.md`; as versões são as registradas na T0.3; uma cópia truncada de um modelo e um array vazio retornam false com um motivo e nunca lançam exceção. (FR-8)
  *Done when:* os testes compilam e são ignorados com `pending T1.3`.
- [x] **T1.3** Implementar `Core/Formats/RoRsmReader` usando os membros do GRF registrados pela T0.2 (os campos que o GRF não fornece mantêm seus valores padrão, `HasShadeType` é definido a partir da versão). Nenhum código de parsing nosso. (FR-8, FR-2)
  *Done when:* `[Ignore]` removido e `RoRsmReaderTests` passam; uma busca textual não mostra uso adicionado de `BinaryReader` ou `BitConverter`.

## Fase 2: Hierarquia

- [x] **T2.1** Adicionar `RsmHierarchyTests` (falhando, ignorados): um filho listado antes do pai dá a árvore e `Order` corretos; os nomes são mantidos; nomes duplicados recebem `_2`, `_3` e um aviso; um pai ausente cria uma raiz com um aviso; um ciclo falha com um problema; a ordem é estável para nós prontos ao mesmo tempo; um modelo com várias raízes lista todas. (FR-1)
  *Done when:* os testes compilam e são ignorados com `pending T2.2`.
- [x] **T2.2** Implementar `Core/Rsm/Tree/RsmHierarchy` e `RsmTree` (plano §4.2). (FR-1)
  *Done when:* `[Ignore]` removido e `RsmHierarchyTests` passam.

## Fase 3: Posicionamento

- [x] **T3.1** Adicionar `RsmPoseTests` e `RsmSpaceConversionTests` (falhando, ignorados), com os valores esperados calculados à mão em comentários: nó identidade; apenas rotação; apenas posição; posição e rotação (a classe dos modelos reportados, com os números de um deles); matriz de offset e vetor de offset aplicados aos vértices do próprio nó e não ao seu filho; a rotação do pai move o filho; a pose de repouso da primeira chave prevalece sobre os campos estáticos; uma escala espelhada e uma matriz de offset espelhada mantêm a face voltada para fora (volume com sinal positivo de um cubo unitário); `Recenter` coloca o centro da base dos limites na origem e adiciona a translação às chaves de posição de uma raiz; um teste que aplica a fórmula do importador antigo (transformação global apenas na raiz, subtração de `GlobalPosition`) à amostra do modelo reportado e falha, como guarda; para nós aleatórios, `localPosition`, `localRotation` e `localScale` do Unity compostos com os vértices convertidos são iguais a `RoSpace.Matrix(Model · A)` aplicada ao vértice do Ragnarok. (FR-2, FR-3)
  *Done when:* os testes compilam e são ignorados com `pending T3.2`.
- [x] **T3.2** Implementar `Core/Rsm/Pose/`: `RsmRules` (tabela da T0.3, uma linha por versão conhecida, nenhuma para desconhecida), `RsmPose.ComputeRest`, `RsmBounds`, e os auxiliares de conversão do plano §4.5 (transformação do nó para `localPosition`/`localRotation`/`localScale` por meio de `RoSpace`, conversão de vértices com a reversão extra do winding quando a matriz de offset espelha). (FR-2, FR-3)
  *Done when:* `[Ignore]` removido e os testes da T3.1 passam.
- [x] **T3.3** Adicionar `RsmReferenceTests` parte 1 (`NeedsData`): para os quatro modelos reportados e o grupo de controle, a transformação de repouso da raiz convertida e os limites são iguais aos valores registrados pela T0.3 dentro de 1e-4. (FR-2)
  *Done when:* os testes passam nos dados de referência.

## Fase 4: Malhas

- [x] **T4.1** Adicionar `RsmMeshBuilderTests` (falhando, ignorados): um cubo com UVs por face dá 24 vértices; um cubo com UVs contínuas dá 8; uma faixa de cilindro dá o número de pares (posição, uv) distintos; vértices de valores iguais em índices de arquivo diferentes são mesclados; faces duplicadas no arquivo são mantidas; índices de 16 bits abaixo de 65.536 vértices e de 32 bits acima (um nó grande gerado); a uv é `(u, 1 - v)`. (FR-4)
  *Done when:* os testes compilam e são ignorados com `pending T4.3`.
- [x] **T4.2** Adicionar `RsmShadingTests` e `RsmSubmeshTests` (falhando, ignorados): o sombreamento smooth dá normais iguais nos dois lados de uma costura de UV em uma posição; a ponderação por ângulo torna a normal independente de como um quad plano é triangulado; flat dá a cada face sua própria normal e aumenta a contagem de vértices apenas pelos cantos duplicados; dois smoothing groups mantêm uma aresta dura; nenhum dá uma normal constante; uma versão sem tipo de sombreamento é smooth; as faces são agrupadas por (textura, twoSided) em ordem crescente; uma face de dois lados não é duplicada; a chave de material de um grupo de dois lados tem `twoSided = true`; um slot de textura inválido descarta essa face com um aviso `RsmBadIndex` por nó. (FR-5, FR-6, FR-7)
  *Done when:* os testes compilam e são ignorados com `pending T4.3`.
- [x] **T4.3** Implementar `Core/Rsm/Mesh/`: `RsmMeshBuilder`, `RsmMeshData`, `RsmSubmesh`, `RsmShading` conforme o plano §4.6 (mesclagem por valor, chave de vértice de posição, uv e grupo de normal, normais ponderadas por ângulo, winding invertido uma vez por `RoSpace.ReverseWinding`, submalhas). (FR-4, FR-5, FR-6)
  *Done when:* `[Ignore]` removido e os testes da T4.1 e da T4.2 passam.
- [x] **T4.4** Adicionar `RsmReferenceTests` parte 2 (`NeedsData`): para todo modelo de referência a contagem de vértices é menor que três por face com uma contagem de triângulos igual; a soma sobre os nós de pares (posição, uv) distintos é igual à contagem de vértices para os modelos smooth do conjunto de referência; as amostras de tipo de sombreamento (nenhum, flat, smooth) produzem as regras de normal do plano §4.6. (FR-4, FR-5)
  *Done when:* os testes passam nos dados de referência.

## Fase 5: Dados de animação

- [x] **T5.1** Adicionar `RsmAnimationTests` (falhando, ignorados): as chaves de posição convertem por `RoSpace.Point` e as raízes incluem a translação de recentralização; as chaves de rotação `(x, y, z, w)` viram `(-x, y, -z, w)`; as chaves de escala não mudam; `RsmTiming` mapeia as unidades do arquivo para segundos com a constante da T0.4 (milissegundos); os nós são agrupados pelo tempo da sua última chave em grupos de loop em ordem crescente, e a duração de cada grupo é igual a esse tempo convertido; um nó cujo tempo da última chave é 0 mantém sua primeira chave; as chaves de quaternion mantêm o sinal do arquivo; apenas nós com chaves recebem curvas. (Alterado pela T0.4, plano D10: loop por nó, sem subdivisão de slerp.) (FR-9)
  *Done when:* os testes compilam e são ignorados com `pending T5.2`.
- [x] **T5.2** Implementar `Core/Rsm/Anim/`: `RsmAnimationData`, `RsmNodeCurves`, `RsmKey<T>`, `RsmLoopGroup`, `RsmTiming`, e a conversão de chaves e o agrupamento de loops do plano §4.8 (D10). (FR-9)
  *Done when:* `[Ignore]` removido e `RsmAnimationTests` passam.

## Fase 6: Lado do editor

- [x] **T6.1** Adicionar `RoJobKind.Model`, o wrapper `RoImport.Model(string)`, `RsmOutputPaths` (caminhos de prefab, malha, clip e controller do plano §3, nomes de nós seguros para arquivo com sufixos `_2`) e testes: os caminhos espelham o caminho do Ragnarok; dois nós com o mesmo nome dão dois arquivos de malha; um nome de nó com caracteres coreanos e caracteres de arquivo inválidos dá um caminho válido; dois modelos com o mesmo nome em pastas diferentes não colidem. (FR-1, FR-10)
  *Done when:* os testes passam.
- [x] **T6.2** Adicionar `RsmWriterTests` (falhando, ignorados) usando a raiz de saída descartável: converter um modelo feito à mão produz o prefab, um asset de malha por nó com faces, e materiais como assets separados nos caminhos do plano §3; a hierarquia do prefab é igual à árvore e os nomes dos objetos dos nós são os nomes únicos; um nó sem faces não tem renderer; os materiais são os compartilhados do PLAN-0002 (1000 nós com uma textura referenciam um material); atribuir uma malha a um `MeshCollider` e editar um material não toca o arquivo de origem. (FR-1, FR-7, FR-10)
  *Done when:* os testes compilam e são ignorados com `pending T6.4`.
- [x] **T6.3** Implementar `Editor/Rsm/RsmPrefabBuilder` conforme o plano §4.7: raiz e filhos em memória na ordem da árvore, upsert de malha por `RoAssetWriter.UpsertObject`, materiais de `ctx.Material` com a superfície da análise de textura, `PrefabUtility.SaveAsPrefabAsset` no caminho espelhado, objetos temporários destruídos. (FR-1, FR-7, FR-10)
  *Done when:* compila e os casos estáticos (não animados) de `RsmWriterTests` passam quando habilitados na T6.4.
- [x] **T6.4** Implementar `Editor/Rsm/RsmClipBuilder` e `RsmControllerBuilder` conforme o plano §4.8 (um clip por grupo de loop com curvas lineares no caminho de cada nó animado, loop ligado; um controller com uma layer por grupo de loop, cada uma com um estado `Play` em loop, sem transições nem parâmetros; o animator com `cullingMode = CullUpdateTransforms` e sem root motion), e `RoRsmConverter` (`RulesVersion = 1`, entrada de ledger na categoria `model` com saídas e os hashes de origem das texturas como dependências, escrita tudo-ou-nada, os novos códigos de problema), registrado em `RoConverterRegistry`, com `Convert All Models` no menu e o tipo `Model` na janela. (FR-8, FR-9, FR-10)
  *Done when:* `[Ignore]` removido e `RsmWriterTests` passam; um modelo animado feito à mão recebe um clip e um controller e o prefab tem um `Animator` que o referencia; um modelo com falha não deixa saída parcial e suas saídas anteriores permanecem inalteradas.
- [x] **T6.5** Adicionar `RsmIdempotencyTests`: a segunda conversão de um modelo é `Skipped`; uma segunda conversão forçada deixa toda malha, material, clip e controller idênticos byte a byte e todo GUID inalterado; apagar apenas o prefab e reexecutar o restaura com malhas inalteradas; um conteúdo de textura alterado (um fixture trocado entre opaco e com chave) torna o modelo obsoleto (stale) e atualiza o modo do seu material. (0002 FR-5, FR-16)
  *Done when:* os testes passam; se o novo salvamento forçado do prefab diferir textualmente, registrar a diferença no `plan.md` §9 e perguntar ao responsável antes de relaxar a verificação.

## Fase 7: Conjunto de dados completo

- [x] **T7.1** Adicionar `RsmReferenceTests` parte 3 (`NeedsData`): todo modelo das tabelas de referência converte por `RoImport.Model` sem falha; os quatro modelos reportados e o grupo de controle convertem e correspondem às transformações de repouso registradas; um lote sobre toda a pasta `model/` converte cada arquivo ou lista cada falha exatamente uma vez, sem `LogError`; qualquer arquivo com versão diferente de 1.4 é convertido ou reportado uma vez. (FR-2, FR-8)
  *Done when:* os testes passam nos dados de referência, e o resumo do lote está colado no PR.
- [x] **T7.2** Executar toda a pasta `model/` com a janela, e depois executá-la novamente. (FR-8, 0002 FR-5, FR-16)
  *Done when:* a primeira execução termina com uma lista de falhas vazia ou totalmente explicada (colada no PR, versões não suportadas nomeadas); a segunda execução reporta tudo como `Skipped` e `git status` não mostra arquivo alterado.

## Fase 8: Verificar e encerrar

> **Mudança na lista de tarefas (responsável, 2026-11-18).** T8.1 (comparação visual), T8.2 (capturas de iluminação), T8.3 (orçamento de animação em um build) e T8.4 (apagar o importador antigo) foram removidas por não serem necessárias. A evidência em que cada FR se apoia no lugar delas está na tabela de rastreabilidade do `plan.md` §10; o que elas teriam feito está em `BACKLOG.md`.

- [x] **T8.5** Encerrar: verificar cada FR da spec contra os testes e a evidência manual; o FR-3 é encerrado junto com a verificação de contato com o chão da SPEC-0006; definir o status de `spec.md`, `plan.md` e `tasks.md` como `Implemented` assim que o FR-3 for confirmado; mover as pendências restantes para `docs/specs/BACKLOG.md`.
  *Done when:* a tabela de rastreabilidade do plano tem um teste aprovado ou evidência registrada para cada um de FR-1 a FR-10 (o FR-3 pendente da SPEC-0006 é listado explicitamente se ainda não encerrado) e as pendências estão em `BACKLOG.md`.

---

## Verificação de cobertura (FR → tarefas)

| FR | Tarefas |
|---|---|
| FR-1 | T1.1, T2.1, T2.2, T6.1, T6.2, T6.3 |
| FR-2 | T0.2, T0.3, T1.1, T1.3, T3.1, T3.2, T3.3, T7.1 |
| FR-3 | T0.3, T3.1, T3.2, T8.5 (encerrado com a SPEC-0006) |
| FR-4 | T4.1, T4.3, T4.4 |
| FR-5 | T0.3, T4.2, T4.3, T4.4 |
| FR-6 | T3.1, T4.2, T4.3 |
| FR-7 | T4.2, T6.2, T6.3 |
| FR-8 | T0.1, T0.2, T0.3, T1.1, T1.2, T1.3, T6.4, T7.1, T7.2 |
| FR-9 | T0.4, T5.1, T5.2, T6.4 |
| FR-10 | T6.1, T6.2, T6.3, T6.4, T6.5 |
