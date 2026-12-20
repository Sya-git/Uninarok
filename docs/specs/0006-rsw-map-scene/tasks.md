# TASKS-0006: RSW Map Scene

| | |
|---|---|
| **Implementa** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**Como usar este arquivo**
- Comece apenas quando as fases 0 a 6 do TASKS-0002, as fases 0 a 6 do TASKS-0003, as fases 0 a 5 do TASKS-0004 e as fases 0 a 4 do TASKS-0005 estiverem concluídas (fundação, prefabs de modelo, terreno e `RoMapSpace`, dados do mapa e `MapRoot`). As tarefas aqui usam esses contratos como escritos em seus planos.
- Faça as tarefas **em ordem**. Uma tarefa = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0006): T3.2 implement RoRswPlacement` (CLAUDE.md §1.4).
- Cada tarefa lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e reportar a evidência.
- Os testes vêm antes da implementação. Uma tarefa de "testes" é commitada com seus testes marcados com `[Ignore("pending Tn")]`; a tarefa de implementação remove o atributo e os testes devem passar.
- Comando de teste (lote): `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -quit`. Testes marcados com `NeedsData` precisam da pasta de dados de origem e são ignorados com uma mensagem quando ela está ausente.
- Os caminhos são relativos a `Uninarok-client/Assets/Editor/RoImport/`, a menos que escritos por completo. Os nomes de classe e contratos estão em `plan.md` §4; não os redesenhe aqui. Se um spike (fase 0) mostrar que uma regra do plano está errada, pare e atualize primeiro o `plan.md` com uma nota em Decisões.
- Scripts de spike são código descartável: exclua-os quando a tarefa terminar. O código de produção nunca faz parsing de bytes de RSW (PLAN-0002 §1).
- Passos que precisam do editor em execução (cenas descartáveis, capturas de tela, baking, Profiler) são feitos com o Unity MCP quando está conectado, caso contrário pelo owner.
- Problemas não relacionados vão para `docs/specs/BACKLOG.md`, uma linha cada.

---

## Fase 0: Verificar antes de construir

- [x] **T0.1** Verificar os dados e o código antigo: listar os três mapas de referência (`map/<name>.rsw`, `.gnd`, `.gat`) e contar todo `.rsw` em `map/`; listar cenas e prefabs do projeto que foram feitos por `RswImporter.cs` e o que se refere a eles. Registrar as contagens e a lista no PR. (FR-1, FR-12)
  *Done when:* todo arquivo de referência existe ou sua ausência foi acordada com o owner, e a lista de cenas antigas e usuários está no PR.
  *Resultado (2026-11-18):* os arquivos de mapa estão na raiz de dados `Assets/Editor/GRF Resources~/data/` (o padrão de `RoSourceLocation`, sem preferência definida), não em `map/` (como no PLAN-0004 D11 e PLAN-0005 D9); o converter enumera a raiz de dados em busca de `.rsw`, não `map/`. Todos os nove arquivos de referência presentes: prontera `.rsw` 417,262 B, `.gnd` 3,334,150 B, `.gat` 2,446,094 B; izlude 228,430 / 2,327,838 / 1,608,014 B; prt_fild08 219,402 / 5,272,734 / 3,200,014 B. O conjunto de dados tem 3 `.rsw` no total. Código antigo: `Assets/Editor/RswImporter.cs` (compilado fora por `RO_LEGACY_IMPORTERS`) não tem usuários; nenhuma cena, prefab ou asset em `Assets/` foi feito por ele nem se refere a ele (a única cena é `Assets/Scenes/Bootstrap.unity`, nenhum `.rsw` fora da pasta de dados oculta); `UtilExtensions.cs` já tinha sido excluído pelo TASKS-0004 T8.4, então a T8.5 exclui apenas `RswImporter.cs` e seu `.meta`.
- [x] **T0.2** Mapear o GRF para os campos do arquivo (plan §4.1). Em um script de editor descartável, carregar cada `.rsw` de referência pela classe `Rsw` do GRF e imprimir a versão, as referências de arquivo, a água, os valores de iluminação e o primeiro e o último objeto de cada tipo, tomando os valores do GRF como estão (sem comparação com os bytes do arquivo, plan D11). Conferir as contagens com `reference-models.md` §4. Escrever em `plan.md` §4.1 uma tabela: uma linha por campo de `RoRsw` com o membro do GRF que o fornece, e uma nota para cada membro derivado que não deva ser usado. Registrar as versões dos três mapas e de onde o plano de água é lido. (FR-1, FR-7)
  *Done when:* todo campo de `RoRsw` tem um membro do GRF (ou é declarado ausente para a versão), as versões estão registradas e a tabela está no `plan.md`.
  *Resultado (2026-11-18):* tabela de campos, membros a não usar e contagens observadas no plan §4.1 (código descartável executado no editor pelo Unity MCP, nenhum arquivo mantido). Os três mapas são RSW 2.1, água lida do RSW. Achados para tarefas posteriores: `NodeName` é não vazio em toda instância (a T0.3 decide), `BlockType` é memória não inicializada na 2.1, então `Collision` não é mantido (plan §4.3 atualizado), `AnimationSpeed` é 1 ou 0.01 (um multiplicador, não uma porcentagem; a T0.3 confirma nas torres do relógio), e 395 instâncias têm escala espelhada (os dados as têm, ao contrário dos modelos de `reference-models.md` §5). Os totais do GRF diferem de `reference-models.md` §4 (prt_fild08 570/23 vs 616/26, prontera 1303/62 vs 1367/67, izlude 552/90 vs 579/93) enquanto todo conteúdo notável coincide; quais números a T1.2 fixa é decisão do owner.
- [x] **T0.3** Verificar a tabela de regras (plan §4.3, §4.4). Em um script de editor descartável, posicionar os modelos do prt_fild08 usando os valores do GRF da T0.2 e as regras candidatas (offset do centro de `RoMapSpace`, escala de posição, ordem e sinais de rotação, sinal de Y da escala), sobre o terreno descartável do TASKS-0004, e comparar com o visualizador de referência por cima, de frente e em oblíquo. Fazer primeiro os quatro modelos reportados antes como mal posicionados, depois o grupo de controle de `reference-models.md`, depois as duas torres do relógio de prontera e a izlude. Para qualquer modelo que difira, mudar a regra (não o modelo) e repetir; conferir os modelos anteriores após cada mudança. Registrar também: valores não vazios de `NodeName` (contagem e se o nó é o nó principal), tipos e velocidades de animação vistos, valores de colisão vistos, uma verificação das cores de ambiente e sol contra o visualizador de referência, e a direção do sol contra a sombra de um modelo alto. Registrar as regras finais e o "resultado por modelo" em `plan.md` §4.3 e §4.4, e decidir com o owner sobre `NodeName`. (FR-3, FR-8)
  *Done when:* os quatro modelos reportados, o grupo de controle e ambas as torres do relógio coincidem nas três vistas, a tabela de regras e a regra de iluminação estão no `plan.md`, o owner viu as imagens de comparação e o script descartável foi excluído.
  *Resultado (2026-11-18):* as regras candidatas se sustentam exceto o sinal de Y da escala, que é +1 (plan §4.3, D13). O owner comparou capturas do prt_fild08 (mapa inteiro; cogumelos, vinha, arbustos, palmeiras), da izlude (mapa inteiro; o machado e o martelo espelhados sobre a bancada) e de prontera (mapa inteiro, ambas as torres do relógio, iluminação) com o visualizador de referência: todas coincidem. Regra de iluminação no plan §4.4. `NodeName` é ignorado (owner), o aviso apenas para um nó filho. Tipos e velocidades de animação registrados no §4.3; o `AnimSpeed` do RSW (0.01 nas torres do relógio) é aplicado como `Animator.speed` (owner, plan D14). O código do spike rodou como snippets de editor em cenas não salvas; nada foi mantido em disco.
- [x] **T0.4** Registrar as amostras de contato com o terreno (plan §4.3). Com o owner, escolher pelo menos 20 modelos entre os três mapas de referência (props de rua, prédios, fontes e pontes, árvores em encostas, as torres do relógio), medir para cada um no visualizador de referência a distância vertical entre o ponto mais baixo do modelo e o terreno sob ele, e escrever `Assets/Tests/EditMode/RoImport/Rsw/ground-contact.json` (mapa, índice da instância, arquivo do modelo, distância esperada, tolerância). (FR-4)
  *Done when:* o arquivo tem pelo menos 20 amostras com distâncias com as quais o owner concorda, e está commitado.
  *Resultado (2026-11-18):* 29 amostras (9 prt_fild08, 10 prontera, 10 izlude): props de rua, prédios, a fonte, ambas as torres do relógio, a ponte iz_bridge01, o dirigível, arbustos e vinhas em encostas. Distâncias medidas em uma cena descartável com as regras da T0.3 (vértice mais baixo até o terreno sob ele, unidades Unity), tolerância 0.05; o owner as conferiu com o visualizador de referência e concordou.

## Fase 1: Dados e reader

- [x] **T1.1** Adicionar os tipos de `Core/Rsw/` exatamente como no plan §4.1 (`RoRsw`, `RoRswWater`, `RoRswLight`, `RoRswModel`, `RoRswPointLight`, `RoRswSound`, `RoRswEffect`) e um construtor exclusivo de testes `RswTestMaps` em `Assets/Tests/EditMode/RoImport/Rsw/` (um mapa com um modelo no centro, um em cada canto, modelos rotacionados e espelhados, uma luz, um som, um efeito, uma referência a modelo ausente, um mapa não quadrado). Adicionar os códigos de issue `UnsupportedRswVersion`, `RswFileMismatch`, `RswNodeNameIgnored`, `RswUnknownAnimType`, `ModelMissing` a `RoIssueCode`. (FR-1, FR-3)
  *Done when:* o projeto compila e um teste constrói cada mapa de amostra e confere suas contagens.
- [x] **T1.2** Adicionar `RoRswReaderTests` (`NeedsData`, falhando, ignorados): os três mapas de referência lidos pelo GRF com as contagens de objetos de `reference-models.md` §4; as versões são as registradas na T0.2; uma cópia truncada e um array vazio retornam false com um motivo e nunca lançam exceção. (FR-1)
  *Done when:* os testes compilam e são ignorados com `pending T1.3`.
- [x] **T1.3** Implementar `Core/Formats/RoRswReader` usando os membros do GRF registrados pela T0.2. Nenhum código de parsing próprio. (FR-1)
  *Done when:* `[Ignore]` removido e `RoRswReaderTests` passam; uma busca textual não mostra uso de `BinaryReader` ou `BitConverter` adicionado.

## Fase 2: Valores do mapa inteiro e settings

- [x] **T2.1** Adicionar `RoMapSettingsTests` (falhando, ignorados): os settings são iguais ao RSW (nível da água convertido para unidades Unity, valores de iluminação, tamanho); um RSW ausente converte sem settings. (FR-7)
  *Done when:* os testes compilam e são ignorados com `pending T2.2`.
- [x] **T2.2** Estender `RoMapDataConverter` (PLAN-0005) para ler o RSW, preencher `MapData.settings`, definir `hasSettings` e registrar o hash do RSW como dependência. (FR-7)
  *Done when:* `[Ignore]` removido, os testes da T2.1 passam e os testes do PLAN-0005 ainda passam.

## Fase 3: Posicionamento e iluminação

- [x] **T3.1** Adicionar `RoRswPlacementTests` e `RoRswLightingTests` (falhando, ignorados): um modelo no centro do mapa, em um canto e no canto de um mapa não quadrado; uma rotação em torno de cada eixo (ordem e sinais fixados); escala espelhada em um e três eixos (a instância não fica do avesso); posições relativas ao centro iguais a `RoMapSpace.FromRswRo`; cores de ambiente e sol, intensidade da sombra e rotação do sol para uma tabela de valores de longitude e latitude. (FR-3, FR-8)
  *Done when:* os testes compilam e são ignorados com `pending T3.2`.
- [x] **T3.2** Implementar `Core/Rsw/RoRswRules` (valores da T0.3), `RoRswPlacement` (uma cadeia de matrizes no espaço Ragnarok, uma conversão) e `RoRswLighting` (plan §4.3, §4.4). (FR-3, FR-8)
  *Done when:* `[Ignore]` removido e os testes da T3.1 passam.

## Fase 4: Marcadores de runtime

- [x] **T4.1** Adicionar os componentes marcadores a `Uninarok.Map` (um arquivo cada, plan D15): `MapLightMarker`, `MapSoundMarker`, `MapEffectMarker`, `MapMissingModelMarker` (apenas dados, campos públicos, sem lógica, sem referências a editor ou importer) e estender `MapDataAssemblyTests` para cobri-los. (FR-9, FR-10)
  *Done when:* o projeto compila, o teste do assembly ainda passa e um teste cria cada marcador e confere seus campos.

## Fase 5: A cena

- [x] **T5.1** Adicionar `RoMapSceneTests`, `RoMapMissingModelTests`, `RoMapIdempotencyTests` e `RoMapAdditiveTests` (falhando, ignorados): um mapa sintético converte em uma cena com `Map_<name>` (com `MapRoot` e a referência a `MapData`), `Ground`, os quatro grupos com suas contagens e `Sun`; cada objeto de modelo é uma instância de prefab do prefab do modelo (mudar o material do prefab muda toda instância); nomes e ordem são a ordem do arquivo; luzes, sons e efeitos são marcadores com seus parâmetros; flags estáticas são definidas nos chunks do terreno e nas instâncias e não em instâncias animadas, marcadores e grupos; um modelo ausente gera um aviso nomeando modelo e mapa e um placeholder com o nome e a transformação da instância; a segunda conversão é `Skipped`; uma segunda conversão forçada dá uma cena idêntica por estrutura com GUIDs inalterados para a cena, os dados do mapa, o terreno e os modelos; a entrada nas build settings sobrevive; uma cena aditiva com um objeto personalizado é idêntica byte a byte após a reconversão e seu objeto ainda resolve sob os nomes estáveis. (FR-1, FR-2, FR-5, FR-6, FR-9, FR-10, FR-11)
  *Done when:* os testes compilam e são ignorados com `pending T5.3`.
- [x] **T5.2** Adicionar `RoMapNames` (`Group(kind)`, `FindGroup(root, kind)`, os nomes da raiz e dos filhos) e `RoMapOutputPaths` (plan §3). (FR-5, FR-11)
  *Done when:* um teste fixa os nomes e as buscas por prefixo.
- [x] **T5.3** Implementar `Editor/Map/RoMapConverter` e `RoMapSceneBuilder` (plan §4.6): dependências sob demanda (`ctx.Ground`, `ctx.MapData`, `ctx.Model` uma vez por arquivo distinto), instâncias de prefab com o posicionamento da T3.2, marcadores, `Sun` e configurações de ambiente, flags estáticas, salvamento com `SaveScene` no mesmo caminho, fechamento da cena temporária em `finally`, entradas e dependências do ledger. Adicionar `RoJobKind.Map`, a entrada em `RoConverterRegistry`, `RoImport.Map(string)` e `RoImportContext.Model(RoPath)` se ainda não existirem. (FR-1, FR-2, FR-5, FR-6, FR-9, FR-10, FR-11)
  *Done when:* `[Ignore]` removido e os testes da T5.1 passam.
- [x] **T5.4** Adicionar o tipo `Map` à janela e o menu `Tools/Ragnarok/Convert All Maps` (todo `.rsw` na raiz de dados, plan D16), e implementar `RoMapOpener` (`Tools/Ragnarok/Open Map`: cena gerada, depois a cena aditiva por cima quando presente). Adicionar `RoMapBatchTests`: três mapas sintéticos com um modelo compartilhado convertem o modelo uma vez, terminam com uma lista de resultados completa, um mapa com falha não impede os outros, um segundo lote não muda nada. (FR-11, FR-12)
  *Done when:* os testes de lote passam e um mapa sintético converte e abre pela janela e pelo menu com progresso e cancelamento funcionando.
  *Resultado (2026-11-18):* `RoMapBatchTests` passam (4/4: jobs do menu, lote com um modelo compartilhado e um mapa corrompido, segundo lote todo pulado, Open Map com a cena aditiva). No editor (Unity MCP) um mapa sintético gerou o job `Map demo.rsw` a partir da linha `/` da janela e da lista do menu (a janela lista o tipo `Map` a partir do registro); a execução com a barra de progresso o criou, a reexecução o pulou, `Open Map` o abriu. O cancelamento é do `RoBatch`, coberto pelos testes de lote do TASKS-0002; os diálogos de confirmação do menu não foram percorridos com cliques (modais). Uma execução reporta um modelo ausente uma vez, nomeando o primeiro mapa que o usa (SPEC-0002 FR-11).

## Fase 6: Gizmos

- [x] **T6.1** Implementar `RoMapGizmos` (`[DrawGizmo(GizmoType.Selected | GizmoType.InSelectionHierarchy, typeof(MapRoot))]`: retângulo do mapa a partir dos settings, origem, eixos rotulados) e o rótulo dos grupos se a hierarquia precisar de mais que o nome. (FR-13)
  *Done when:* em um mapa de referência convertido, selecionar o objeto do mapa mostra o retângulo, a origem e os eixos, e com nada selecionado o Profiler não mostra tempo de gizmo.
  *Resultado (2026-11-18):* prt_fild08 convertido no editor (Unity MCP); com `Map_prt_fild08` selecionado a Scene view mostra o retângulo amarelo do mapa rotulado `prt_fild08 200 x 200 cubes`, a origem com os eixos X (colunas), para cima e Z (linhas, norte), e o centro `centre (RSW 0, 0)`. O desenho carrega o marcador de profiler `RoMapGizmos.Draw`: em 5 repaints da Scene view levou 0.0 µs com nada selecionado e cerca de 1.2 ms com o mapa selecionado. Os nomes dos grupos já mostram as contagens, então nenhum gizmo de rótulo de grupo foi necessário.

## Fase 7: Conjunto de dados completo

- [x] **T7.1** Adicionar `RoMapGroundContactTests` e `RoMapReferenceTests` (`NeedsData`): as amostras de `ground-contact.json` ficam à distância registrada dentro da tolerância registrada; cada mapa de referência converte sem falha; a contagem de instâncias por grupo é igual às contagens do arquivo; todo modelo distinto convertido; um segundo lote pula tudo. (FR-1 a FR-12)
  *Done when:* os testes passam nos dados do owner.
  *Resultado (2026-11-18):* nos dados do owner `RoMapGroundContactTests` 4/4 (as 29 amostras dentro de 0.05 da distância registrada) e `RoMapReferenceTests` 1/1 em 1 min 43 s: o lote de izlude, prontera e prt_fild08 em uma raiz descartável deu `Created 3, Updated 0, Skipped 0, Failed 0, Warnings 0`, toda contagem de grupo é igual à do arquivo, nenhum placeholder, e o segundo lote `Skipped 3` sem mais nada. O teste de contato com o terreno posiciona as instâncias com `RoRswPlacement` (como o scene builder) sobre os prefabs convertidos do projeto.
- [x] **T7.2** Executar **Convert All Maps** no conjunto de dados completo. Registrar o número de mapas, os modelos e chunks de terreno convertidos sob demanda, avisos por código (especialmente `ModelMissing`, `RswNodeNameIgnored`, `RswUnknownAnimType`), falhas, tempo total, o tempo e o tamanho de cena do maior mapa e sua contagem de instâncias, e se as cenas precisam de uma regra de `.gitattributes`. (FR-12)
  *Done when:* todo mapa converte ou sua falha é um único issue listado, uma segunda execução pula tudo, e os números estão no PR.
  *Resultado (2026-11-18):* o conjunto de dados tem 3 mapas (`izlude`, `prontera`, `prt_fild08`); todos convertidos, 0 falhas, 0 avisos (nenhum `ModelMissing`, `RswNodeNameIgnored` ou `RswUnknownAnimType`). Sob demanda: 0 modelos e 0 terrenos (todos já atuais da SPEC-0003/0004), 3 assets de dados do mapa atualizados com seus settings (regras do converter 2). Tempos no editor: izlude 2.1 s, prontera 2.3 s, prt_fild08 1.8 s; uma segunda execução dos três: 0.2 s, `Skipped 3`. Maior mapa: prontera, 1303 instâncias (mais 25 sons, 152 efeitos), cena de 4.4 MB de YAML em texto (izlude 2.0 MB, prt_fild08 1.8 MB); o tamanho vem dos overrides de prefab por instância (nome, posição, rotação, flags estáticas). `.gitattributes`: nenhuma regra agora, as cenas permanecem em texto (comparáveis por diff, 8.2 MB no total); revisitar quando o conjunto de dados crescer (BACKLOG).

## Fase 8: Verificar e encerrar

- [x] **T8.1** Verificação de posicionamento: capturas de tela de câmera fixa (topo, frente e uma oblíqua) de prt_fild08, prontera e izlude contra o visualizador de referência, incluindo os quatro modelos reportados antes como mal posicionados, as duas torres do relógio e o grupo de controle; sem deslocamento, inclinação nem espelhamento. (FR-3)
  *Done when:* as capturas de tela estão no PR e cada caso está marcado como coincidente.
  *Resultado (2026-11-19):* 13 renders de câmera fixa das cenas geradas (prt_fild08: topo, frente, oblíqua, os cogumelos, os arbustos nos penhascos; prontera: topo, frente, oblíqua, ambas as torres do relógio; izlude: topo, frente, oblíqua) com o próprio sol e ambiente de cada cena. O owner as comparou com o visualizador de referência: sem deslocamento, inclinação nem espelhamento; todas coincidem. As comparações da T0.3 (os quatro modelos reportados, o grupo de controle, as ferramentas espelhadas da izlude) foram feitas com as mesmas regras.
- [x] **T8.2** Contato com o terreno: reportar os números das 20 ou mais amostras da T0.4 com a tolerância, e marcar cada uma como coincidente com o visualizador de referência. (FR-4)
  *Done when:* a tabela está no PR.
  *Resultado (2026-11-18):* distâncias (unidades Unity, vértice mais baixo até o terreno sob ele, tolerância 0.05) medidas com `RoRswPlacement` sobre os prefabs convertidos; toda amostra difere em 0.000 da distância que o owner conferiu com o visualizador de referência na T0.4.

  | Mapa | # | Modelo | Esperado | Medido | Coincide com o visualizador de referência |
  |---|---|---|---|---|---|
  | prt_fild08 | 420 | `나무잡초꽃\버섯01` | 0.112 | 0.112 | sim |
  | prt_fild08 | 419 | `나무잡초꽃\버섯02` | -0.023 | -0.023 | sim |
  | prt_fild08 | 430 | `나무잡초꽃\넝쿨01` | -0.527 | -0.527 | sim |
  | prt_fild08 | 239 | `나무잡초꽃\덤불02` | 0.535 | 0.535 | sim |
  | prt_fild08 | 244 | `나무잡초꽃\덤불02` | -0.723 | -0.723 | sim |
  | prt_fild08 | 44 | `나무잡초꽃\야자수01` | -0.383 | -0.383 | sim |
  | prt_fild08 | 0 | `프론테라\성_성벽` | 0.000 | 0.000 | sim |
  | prt_fild08 | 513 | `외부소품\이정표01` | -0.014 | -0.014 | sim |
  | prt_fild08 | 238 | `나무잡초꽃\덤불01` | 0.364 | 0.364 | sim |
  | prontera | 147 | `프론테라\시계탑` | 0.100 | 0.100 | sim |
  | prontera | 218 | `프론테라\시계탑` | 0.100 | 0.100 | sim |
  | prontera | 912 | `프론테라\분수대` | 0.100 | 0.100 | sim |
  | prontera | 1288 | `외부소품\게시판` | 0.000 | 0.000 | sim |
  | prontera | 162 | `프론테라\교역소` | 0.030 | 0.030 | sim |
  | prontera | 341 | `프론테라\도구점` | 0.030 | 0.030 | sim |
  | prontera | 0 | `프론테라\성_기둥` | 0.000 | 0.000 | sim |
  | prontera | 1046 | `프론테라\프론테라성입구` | 0.000 | 0.000 | sim |
  | prontera | 433 | `프론테라\휘장가로등` | 0.000 | 0.000 | sim |
  | prontera | 175 | `나무잡초꽃\나무01` | 0.000 | 0.000 | sim |
  | izlude | 340 | `izlude\iz_bridge01` | -1.649 | -1.649 | sim |
  | izlude | 345 | `izlude\iz_bridge01` | -1.261 | -1.261 | sim |
  | izlude | 404 | `izlude\iz_smelter` | -0.200 | -0.200 | sim |
  | izlude | 398 | `izlude\iz_enchant` | 0.000 | 0.000 | sim |
  | izlude | 278 | `아인브로크\비공정` | 2.200 | 2.200 | sim |
  | izlude | 469 | `아인브로크\벤치` | 0.000 | 0.000 | sim |
  | izlude | 3 | `나무잡초꽃\덤불02` | -0.202 | -0.202 | sim |
  | izlude | 290 | `나무잡초꽃\넝쿨01` | -0.378 | -0.378 | sim |
  | izlude | 1 | `외부소품\프론아레나` | -0.100 | -0.100 | sim |
  | izlude | 0 | `프론테라\검사길드` | 0.020 | 0.020 | sim |
- [x] **T8.3** Batching e iluminação: usar static batching no prt_fild08 sem mudança à mão (sem bake, plan D19); conferir que as instâncias animadas ainda animam e que a iluminação e as sombras em tempo real da cena funcionam; conferir a iluminação de cada mapa de referência ao lado do cliente de referência. (FR-6, FR-8)
  *Done when:* as capturas de tela e as estatísticas de batching estão no PR.
  *Resultado (2026-11-19):* sem bake (plan D19). Static batching: os Player Settings do projeto já o tinham ligado para Standalone (o owner concordou em ligá-lo; estava ligado); em Play Mode no prt_fild08 todos os 739 mesh renderers (chunks do terreno e instâncias imóveis) fazem parte de um static batch no carregamento da cena, suas malhas substituídas por `Combined Mesh (root: scene)`, sem mudança à mão (67 materiais distintos). Animação, em Play Mode em prontera: as 7 instâncias animadas rodam; na velocidade 1 um clipe de 16 s e um de 32 s avançam 3.75 e 1.875 ciclos em 60 s, as duas torres do relógio a 0.01 avançam 100 vezes mais devagar (`MapModelAnimation`, D17). Iluminação: o `Sun` tem sombras suaves, intensidade de sombra 0.5, a cor do RSW, e o ambiente é plano (0.55, 0.5, 0.5) em prontera; o owner comparou os renders iluminados dos três mapas com o visualizador de referência na T8.1. O `UnityStats` do editor não foi utilizável (a Game view não renderiza enquanto o editor está em segundo plano).
- [x] **T8.4** Camada aditiva e gizmos à mão: adicionar um objeto personalizado em uma cena aditiva, reconverter, abrir com `Tools/Ragnarok/Open Map` e ver o objeto ainda no lugar; selecionar o objeto do mapa e ver os gizmos. (FR-11, FR-13)
  *Done when:* as capturas de tela estão no PR.
  *Resultado (2026-11-19):* o owner verificou à mão. Um objeto adicionado à cena gerada `izlude.unity` desaparece em uma reconversão forçada, como projetado (o importer é dono dessa cena); o trabalho personalizado vai em `izlude.additive.unity`, que a reconversão nunca toca e que `Tools/Ragnarok/Open Map` abre por cima. O owner mantém esse pipeline. Gizmos: vistos com o mapa selecionado (T6.1).
- [x] **T8.5** Excluir `RswImporter.cs` (e seu `.meta`), as cenas e prefabs antigos listados pela T0.1 que as novas cenas substituem, e as partes de `UtilExtensions.cs` que só ele usava (e o arquivo inteiro se nada mais o usa; um resultado de busca é colado). Atualizar `plan.md` §7 se a lista de importers antigos restantes mudar. (FR-1)
  *Done when:* o projeto compila sem referência às classes excluídas e `RoArchitectureTests` (TASKS-0002 T7.2) ainda passam.
  *Resultado (2026-11-18, feito antes de T8.1 a T8.4, que precisam do owner):* `RswImporter.cs` e seu `.meta` excluídos. Uma busca em `Assets` (`*.cs`, `*.asmdef`, `*.unity`, `*.prefab`) por `RswImporter` não encontra mais nada; nenhuma cena ou prefab antigo existia (T0.1); `UtilExtensions.cs` já tinha sido excluído (TASKS-0004 T8.4). O projeto compila e `RoArchitectureTests` passam (11/11). O plan §7 registra os importers antigos restantes.
- [x] **T8.6** Encerrar: verificar cada FR da spec contra os testes e a evidência manual; fechar também o FR-3 da SPEC-0003 com o resultado do contato com o terreno e definir TASKS-0003/PLAN-0003/SPEC-0003 como `Implemented` se todo o resto de lá estiver concluído; definir o status desta spec, plano e tarefas como `Implemented`; mover o que sobrou para `docs/specs/BACKLOG.md`.
  *Done when:* a tabela de rastreabilidade do plano tem um teste aprovado ou evidência registrada para cada um de FR-1 a FR-13 e o que sobrou está em `BACKLOG.md`.
  *Resultado (2026-11-19):* o plan §10 lista um teste aprovado ou evidência registrada para cada um de FR-1 a FR-13; FR-3 da SPEC-0003 fechado pelo resultado do contato com o terreno (T8.2) e SPEC-0003, PLAN-0003 e TASKS-0003 definidos como `Implemented`; esta spec, plano e tarefas definidos como `Implemented`. BACKLOG: as três linhas da SPEC-0006 que esta spec resolveu (fontes em `map/`, baking do FR-6, a flag occludee; plan D16, D19, D18) removidas; adicionadas a tabela de regras apenas para RSW 2.1 e um aviso para objetos adicionados a uma cena gerada. Mudanças na ordem das tarefas registradas nos commits: T5.2 antes da T5.1, T8.5 antes de T8.1 a T8.4.

---

## Fase 9: Espaço de cor Gamma (FR-8; plano D20)

- [x] **T9.1** [core] Depois da T21.1 da TASKS-0012: comparar os mapas antes e depois (mesma câmera); ajustar `RoRswLighting` só se o mapa se afastar do original, reconvertendo as cenas; uma escolha de gosto vai ao owner. (FR-8)
  *Done when:* as comparações existem e o resultado (sem ajuste, ou o ajuste e seus testes) está na nota da tarefa.
  *Status (2026-12-10):* comparações feitas, sem ajuste commitado; a escolha fica com o owner. Mesma câmera em Linear e em Gamma (prontera, prt_fild08, iz_int; vista geral, de perto e de um modelo; luminância média). prt_fild08 (106 → 114) e iz_int (10 → 10) ficam próximos; as sombras do mapa clareiam um pouco, porque em Linear o ambiente 0,3 valia 0,07 e em Gamma vale 0,3, como no cliente. prontera clareia demais (185 → 214): o cliente limita a luz a 1 por canal, `min(1, ambiente + d·sol)` (a referência do rustnarok, `props.rs` `lit`, e o pipeline fixo do D3D), e o URP Lit não limita; no chão plano a soma dá 1,26 em prontera e 1,23 em izlude (int_land e prt_fild08 1,01; iz_int 0,39). Um experimento sem commit, o sol calibrado por mapa para que o chão plano receba exatamente 1 (prontera (0,64; 0,71; 0,71)), volta a 187; paredes viradas para o sol ainda passam de 1 e faces pouco iluminadas ficam mais escuras que no cliente. Opções para o owner: manter as cores do RSW (chão claro demais em prontera e izlude); calibrar o sol no `RoRswLighting` e reconverter as cenas; ou um Lit próprio que limite a soma (código de shader, a avaliar contra o ecossistema). O owner escolheu o Lit próprio (2026-12-10): fase 10, D21.

## Fase 10: Luz limitada como no cliente (FR-8; plano §4.4, D21)

- [x] **T10.1** [core] Testes primeiro: `RoLitShaderTests` (compila sem mensagens; um quad com soma de ambiente e sol abaixo de 1 dá `albedo · soma`, acima de 1 dá o albedo; passes `ShadowCaster`, `DepthOnly` e `DepthNormals` presentes) com `[Ignore("pending T10.2")]`; `RoMaterialTests` passa a esperar `Uninarok/RoLit` sem especular, com `[Ignore("pending T10.3")]` nesse teste. (FR-8)
  *Done when:* os testes compilam e os ignorados aparecem como ignorados.
  *Resultado (2026-12-10):* `RoLitShaderTests` (7 casos, ignorados até a T10.2) e `RoMaterialTests.EveryMaterial_IsRoLit_WithTheTextureAndNoSpecular` (ignorado até a T10.3) compilam sem aviso.
- [x] **T10.2** [core] O shader `Uninarok/RoLit` em `Assets/Shaders/Map/RoLit.shader` (§4.4): Simple Lit do URP reaproveitado, só o passe de frente próprio. Tira o `Ignore` dos testes do shader. (FR-8)
  *Done when:* `RoLitShaderTests` passam.
  *Resultado (2026-12-10):* `RoLitShaderTests` 7/7: compila sem mensagens; passes de sombra e profundidade presentes (UsePass do Simple Lit); 0,3 + 0,5 dá 204 sobre branco; 0,55 + 0,8 dá o albedo 128 (o URP Lit daria cerca de 173); o limite é por canal. O teste desliga as outras luzes da cena (a direcional da cena padrão somava como luz adicional).
- [x] **T10.3** [core] `RoMaterialFactory` usa `Uninarok/RoLit`, regras 2, `Setup` sem as propriedades só do Lit (PLAN-0002 §4.6); tira o `Ignore` de `RoMaterialTests`. Os materiais existentes são refeitos pelo importador: reconversão forçada de todos os modelos e terrenos, materiais gerados commitados. (FR-8)
  *Done when:* `RoMaterialTests`, `RoPlaceholdersTests` e `RoGndWriterTests` passam; todo material em `Art/Imported/_materials` de terreno e modelo usa `Uninarok/RoLit`.
  *Resultado (2026-12-10):* `RoMaterialTests` 20/20, `RoPlaceholdersTests` 7/7, `RoGndWriterTests` 13/13. Reconversão forçada pelo importador (`RoImport.Run` com `Force`): 5 terrenos em 11 s e 151 modelos em 68 s, 0 falhas. Os 414 materiais de terreno e modelo usam `Uninarok/RoLit` (o único outro em `_materials` é `sprite_default`, do `RoSprite`); prefabs, malhas e cenas não mudaram de conteúdo.
- [x] **T10.4** [core] Antes (Gamma com URP Lit) e depois, mesma câmera, em prontera, izlude, prt_fild08 e iz_int, com a luminância média do chão; a linha de iluminação em `docs/color-space.md`; FR-8 `Implementado`; spec, plano e tarefas `Implemented`. (FR-8)
  *Done when:* as comparações e os números estão na nota da tarefa e em `docs/color-space.md`.
  *Resultado (2026-12-10):* renders do editor com câmera fixa (inclinação 50°, FOV 30, para o norte; vista geral, de perto e só o chão com os modelos desligados), antes com URP Lit e depois com `Uninarok/RoLit`. Luminância média do chão só, antes → depois (textura pura, luz = 1): prontera 237,6 → 212,8 (212,8); izlude 213,6 → 189,0 (189,0); prt_fild08 120,9 → 122,8 (124,9); iz_int 36,3 → 36,2. Em prontera e izlude o chão é agora a cor da textura, como no cliente; prt_fild08 e iz_int quase não mudam (soma perto de 1 ou abaixo; o URP Lit ainda multiplicava por 0,96). Ainda difere: as sombras dos modelos no chão claro de prontera e izlude ficam fracas (na sombra a soma é cerca de 0,9), porque no cliente a sombra do chão vem do lightmap do GND, que o projeto não usa (memória do owner e FR-6); a luz é por pixel e não por vértice. Não comparado com o cliente original lado a lado; as capturas ficam com o owner.

## Fase 11: Água (FR-14, FR-31, FR-32; plano §4.10, D22 a D24)

Pré-requisito do owner: as texturas de `texture/워터` (`water{tipo}{NN}.jpg`, NN de 00 a 31, tipos 0 a 9, 320 arquivos) extraídas à mão. A T11.5 não começa sem elas; pare e avise o owner.

- [x] **T11.1** [core] Verificar antes de construir: as regras por versão da D22, o URP e as contagens. (FR-14)
  *Done when:* o resultado está no `plan.md` §4.10 e o owner confirmou o nível 0.
  *Resultado (2026-12-18):* (a) as regras por versão (< 1.3, 1.3 a 1.7, ≥ 2.6) são aplicadas pelo reader sobre `VersionMajor`/`VersionMinor` e **substituem** os valores do GRF; nenhum RSW anterior à 1.9 existe nos GRFs (994 mapas), então não há arquivo real para essas versões e `RoWaterRulesTests` usa `RoRsw` em memória, sem bytes sintéticos. Os dois RSW 1.9 (alb_ship, moc_pryd03) trazem todos os valores, inclusive o período. (b) O URP 17.7 (Unity 6000.7) não tem água (nenhum arquivo de água no pacote); `com.unity.shadergraph` está instalado, então a D23 se mantém. (c) O owner conferiu no cliente original (2026-12-18) que os 22 mapas com nível 0 e cubos sob ele têm água visível (D25). As contagens de cubos do relatório para izlude, iz_int, prontera e prt_fild08 são as alvo da T11.4.
- [x] **T11.2** [core] Testes primeiro, todos com `[Ignore("pending Tn")]`: `RoWaterMeshTests`, `RoWaterRulesTests`, `RoWaterAnimationTests` (plan §6); `RoMapSettingsTests` passa a esperar `WaterAnimPeriod`; `RoMapSceneTests` ganha os dois casos de `Water`. (FR-14, FR-31)
  *Done when:* os testes compilam e aparecem como ignorados.
  *Resultado (2026-12-20):* compilam sem erros nem avisos novos (Editor.log); `RoWaterMeshTests` e `RoWaterAnimationTests` com `[Ignore("pending T11.4")]`, `RoWaterRulesTests` e o teste de período em `RoMapSettingsTests` com `pending T11.3`, os dois casos de `Water` em `RoMapSceneTests` com `pending T11.7`.
- [x] **T11.3** [core] Dados: `RoRswWater.TextureCycling`, `RoRswReader` (membro `Water.TextureCycling`, sem parsing próprio), as regras por versão da D22 e `WaterSourceUnsupported` em `RoIssueCode`, `MapSettings.waterAnimPeriod` com `Assign` e `RoMapSettingsBuilder`; `RoMapDataConverter.RulesVersion` sobe. Tira o `Ignore` de `RoWaterRulesTests` e do teste de settings. (FR-14, FR-31)
  *Done when:* os testes da água de dados e os de `RoMapSettingsTests`, `RoMapDataWriterTests` e `RoRswReaderTests` passam.
  *Resultado (2026-12-20):* Unity-MCP tests-run: namespace `Uninarok.RoImport.Tests.Water` 13 passam (`RoWaterRulesTests`), 31 seguem ignorados (T11.4); `RoMapSettingsTests` + `RoMapDataWriterTests` + `RoRswReaderTests` 27 passam, 0 falhas; sem avisos CS novos no Editor.log. Convenção: `WaterAnimPeriod` 0 = mapa sem água; `RoMapDataConverter` reporta `WaterSourceUnsupported` (o GND com zonas ainda não é lido: passa `false`).
- [x] **T11.4** [core] `Core/Water/RoWaterMesh` (malha indexada, regra de cubo, UV `cubo / 5`), `RoWaterAnimation` e `RoWaterRules` (constantes de fase, opacidade e limiar). Tira o `Ignore` de `RoWaterMeshTests` e `RoWaterAnimationTests`. (FR-14, FR-31)
  *Done when:* os dois conjuntos passam e os mapas izlude, iz_int, prontera e prt_fild08 do cliente completo dão 13.775, 0, 477 e 2.504 quads.
  *Resultado (2026-12-20):* tests-run no namespace `Uninarok.RoImport.Tests.Water`: 48 passam, 0 ignorados (31 de malha e animação, 13 de regras, 4 do novo `RoWaterMeshClientDataTests` `NeedsData`, que lê `D:\Games\Ragnarok\data.grf` pela biblioteca GRF): izlude 13.775, iz_int 0, prontera 477, prt_fild08 2.504 quads. A regra compara em unidades Unity (`y < nível + altura`), equivalente à de Ragnarok. O asmdef dos testes ganhou GRF.dll, Encryption.dll e ErrorManager.dll; sem avisos CS novos no Editor.log.
- [x] **T11.5** [core] `RoWaterTextureConverter`: 32 quadros → um `Texture2DArray` por tipo, dependência por `ctx` memoizada, `WaterTextureMissing` em `RoIssueCode`, ledger. `RoWaterTextureTests` (`NeedsData`) primeiro, ignorados, depois sem `Ignore`. (FR-32)
  *Done when:* `RoWaterTextureTests` passam com os dados do owner: os tipos 0 a 9 geram 32 quadros cada, um quadro removido gera um aviso e o mapa converte.
  *Resultado (2026-12-20):* tests-run `RoWaterTextureTests` (Unity-MCP, EditMode): 12 passam, 0 falhas, 0 ignorados: os tipos 0 a 9 geram `Texture2DArray` de 32 quadros (Repeat, bilinear, mipmaps, RGBA32 sRGB); um quadro removido (`water007.jpg`, em raiz temporária) dá um único `WaterTextureMissing` por tipo, sem array e sem exceção; a segunda conversão é `Skipped` (ledger `watertexture`, hash dos 32 quadros como dependências). Saída em `Art/Water/_textures/water<tipo>.asset` (`RoOutputPaths.WaterTexture`), via `RoImportContext.WaterTexture(tipo)` memoizada. Nenhum asset gerado no commit (os testes gravam em `Assets/__RoImportTests`, removido); sem avisos CS novos no Editor.log.
- [x] **T11.6** [core] Shader Graph `Uninarok/RoWater` (plan §4.10): array de textura por quadro de `_Time`, onda de vértice, tipos 4 e 6 opacos, neblina, sem luz; `RoWaterShaderTests` primeiro, ignorados, depois ativos. (FR-31)
  *Done when:* `RoWaterShaderTests` passam e o shader compila sem mensagens.
  *Resultado (2026-12-20):* grafo `Assets/Shaders/Map/RoWater.shadergraph` (URP Unlit, `Uninarok/RoWater`), gerado por script C# com as APIs do Shader Graph (GraphData, nós Time, Position, Sine, SampleTexture2DArray) e gravado com `FileUtilities.WriteShaderGraphToDisk`; editável no editor do Shader Graph. Propriedades: `_FrameArray`, `_WaveHeight`, `_WaveSpeed`, `_WavePitch`, `_AnimPeriod`, `_Opacity`; Allow Material Override ligado (`_Surface`: o material de tipo 4 e 6 usa Opaque, os demais Transparent; o `RoWaterPrefabBuilder` da T11.7 chama `UnityEditor.BaseShaderGUI.SetupMaterialBlendMode(material)` depois de `_Surface`); Default SSAO desligado (sem isso o opaco saía 18% mais escuro); neblina do URP vem do passe Unlit. O passe ShadowCaster segue no shader e o material novo o deixa ativo: a T11.7 deve pôr `ShadowCastingMode.Off` e `receiveShadows = false` no renderer. tests-run `RoWaterShaderTests` 11 passam (compila com `GetShaderMessages` vazio; quadro igual a `RoWaterAnimation.Frame` do tempo da GPU lido por uma sonda na mesma renderização, períodos 1, 3, 7 e 45; onda vista de lado cobre a altura esperada e sem onda some; opaco sem mistura; translúcido com 0,6; sol não muda o resultado), namespace `Uninarok.RoImport.Tests.Water` 71 passam; sem avisos novos no Editor.log. Os testes usam a sonda `RoWaterTimeProbe.shader` (só testes) e a referência `Unity.RenderPipelines.Universal.Editor` no asmdef de testes.
  *Correção T11.6a:* `RoMapWaterSurvey` não usa mais tipos do GRF fora de `Core/Formats`: a leitura dos GRFs, `.rsw` e `.gnd` foi para o adaptador `RoGrfMapSurveyReader` (linhas `RoMapSurveyRow`); a ferramenta ficou só com menu, tarefa e Markdown. Relatório regenerado idêntico (izlude 13775, prontera 477, prt_fild08 2504, iz_int 0); `RoArchitectureTests` 32 passam, namespace `Water` 71 passam.
- [x] **T11.7** [core] `RoWaterPrefabBuilder` (malha, material por mapa, prefab por mapa), `RoMapNames.Water`, `RoMapSceneBuilder` cria `Water` entre `Effects` e `Sun` sem flags estáticas, saídas e dependências no ledger; `RoMapConverter.RulesVersion` sobe. Tira o `Ignore` dos casos de `Water` em `RoMapSceneTests`. (FR-14)
  *Done when:* `RoMapSceneTests`, `RoMapIdempotencyTests`, `RoMapAdditiveTests` e `RoMapBatchTests` passam e izlude, iz_int, prontera e prt_fild08 reconvertem sem falha, com `Water` nos três que têm cubo sob o nível e sem ele em iz_int.
  *Resultado (2026-12-20):* `RoWaterPrefabBuilder` (malha `<mapa>.mesh.asset`, material `water_<mapa>.mat`, prefab `<mapa>.prefab` em `Art/Imported/Water/`), `RoMapNames.Water`, `RoOutputPaths.WaterMesh/WaterMaterial/WaterPrefab`; `RoMapConverter` (`RulesVersion` 2) cria a água só com período > 0, cubo sob o nível e array do tipo, e registra malha, material e prefab como saídas e os 32 quadros como dependências; o builder da cena instancia `Water` entre `Effects` e `Sun` sem flags e sem overrides. O asmdef do Editor passou a referenciar `Unity.RenderPipelines.Universal.Editor` (para `BaseShaderGUI.SetupMaterialBlendMode`). Testes: `RoMapSceneTests` (12, com os 2 de água ativos), `RoMapIdempotencyTests`, `RoMapAdditiveTests`, `RoMapBatchTests`, `RoMapNamesTests` e `RoArchitectureTests`: 59 passam, 0 falham. Dados reais (conversão forçada, depois segundo lote): `Water` em izlude (13.839 quads na pasta de dados do owner; o levantamento do GRF deu 13.775), prontera (477) e prt_fild08 (2.504), ausente em iz_int; o segundo lote deu `Skipped 4`, sem avisos. `water0.asset` 5,4 MB; cenas atualizadas dos quatro mapas.
- [x] **T11.8** [core] Verificar e encerrar: prt_fild08, prontera e izlude lado a lado com o cliente original (margem, ritmo da troca de textura, amplitude e ritmo da onda, opacidade); ajustar as constantes de `RoWaterRules` pela comparação; Profiler parado no mapa com água, sem alocação por quadro, e custo de GPU de izlude; atualizar spec (FR-14, FR-31, FR-32 `Implementado`; FR-15 segue Pendente), plan §10 e a tabela abaixo; mover o que sobrar para `docs/specs/BACKLOG.md` (a linha da água de FR-14 e FR-15 em §201 é atualizada); status de spec, plano e tarefas conforme o que ficar pendente (FR-15 e FR-16 a FR-30). (FR-14, FR-31, FR-32)
  *Done when:* as capturas lado a lado e as medições estão na nota da tarefa e o owner aprovou as constantes finais.
  *Resultado (2026-12-20):* o owner comparou prt_fild08, prontera e izlude com o cliente original e aprovou margem, troca de textura, ondas e opacidade com as constantes atuais de `RoWaterRules` (nenhum ajuste). Medição (2026-12-20), `WaterIdleAllocationPlayTests` (detalhes em `evidence/water-profile.md`): GC Allocated In Frame, mediana por quadro, igual com e sem `Water` nos três mapas (24.677 B de fundo do editor nas duas condições), ou seja, a água parada não aloca; GPU registrado a 1920x1080 só como informação (amostras esparsas no editor); iz_dun02 não medido (mapa não convertido). o teste de alocação de mapa parado não cobre a água. Izlude: a malha da pasta de dados do projeto dá 13.839 quads e a do GRF 13.775 (arquivos `izlude.gnd` diferentes); prontera (477) e prt_fild08 (2.504) coincidem.

## Verificação de cobertura (FR → tarefas)

| FR | Tarefas |
|---|---|
| FR-1 | T0.1, T0.2, T1.1, T1.2, T1.3, T5.1, T5.3, T7.1, T8.5 |
| FR-2 | T5.1, T5.3, T7.1 |
| FR-3 | T0.3, T1.1, T3.1, T3.2, T8.1 |
| FR-4 | T0.4, T7.1, T8.2 |
| FR-5 | T5.1, T5.2, T5.3, T7.1 |
| FR-6 | T5.1, T5.3, T8.3 |
| FR-7 | T0.1, T0.2, T2.1, T2.2 |
| FR-8 | T0.3, T3.1, T3.2, T8.3, T9.1, T10.1, T10.2, T10.3, T10.4 |
| FR-9 | T4.1, T5.1, T5.3 |
| FR-10 | T4.1, T5.1, T5.3 |
| FR-11 | T5.1, T5.2, T5.3, T5.4, T8.4 |
| FR-12 | T0.1, T5.4, T7.1, T7.2 |
| FR-13 | T6.1, T8.4 |
| FR-14 | T11.1, T11.2, T11.3, T11.4, T11.7, T11.8 |
| FR-31 | T11.2, T11.3, T11.4, T11.6, T11.8 |
| FR-32 | T11.5, T11.8 |
