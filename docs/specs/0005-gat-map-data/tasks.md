# TASKS-0005: GAT Map Data

| | |
|---|---|
| **Implementa** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Como usar este arquivo**
- Comece apenas quando as fases 0 a 6 da TASKS-0002 e as fases 0 a 3 da TASKS-0004 estiverem concluídas (a fundação, `RoMapSpace`, as regras do terreno). As tarefas aqui usam esses contratos como escritos no PLAN-0002 e no PLAN-0004.
- Faça as tarefas **em ordem**. Uma tarefa = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0005): T3.2 implement RoGatRules` (CLAUDE.md §1.4).
- Cada tarefa lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e reportar a evidência.
- Os testes vêm antes da implementação. Uma tarefa de "testes" é commitada com seus testes marcados `[Ignore("pending Tn")]`; a tarefa de implementação remove o atributo e os testes devem passar.
- Comando de teste (batch): `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -quit`. Testes marcados `NeedsData` precisam da pasta de dados de origem e são ignorados com uma mensagem quando ela está ausente.
- Os caminhos são relativos a `Uninarok-client/Assets/Editor/RoImport/` salvo quando escritos por completo. Nomes de classes e contratos estão em `plan.md` §4; não os redesenhe aqui. Se um spike (fase 0) mostrar que uma regra do plano está errada, pare e atualize `plan.md` primeiro com uma nota em Decisões.
- Scripts de spike são código descartável: exclua-os quando a tarefa terminar. O código de produção nunca faz parsing de bytes de GAT (PLAN-0002 §1).
- Passos que precisam do editor em execução (cenas descartáveis, capturas de tela, Profiler) são feitos com o Unity MCP quando conectado, caso contrário pelo owner.
- Problemas não relacionados vão para `docs/specs/BACKLOG.md`, uma linha cada.

---

## Fase 0: Verificar antes de construir

- [x] **T0.1** Verificar os dados e o código antigo: listar os arquivos `.gat` dos três mapas de referência e contar todo `.gat` em `map/`; encontrar todo usuário de `Assets/Scripts/MapData.cs` (`TileType`, `SetMapData`) e da textura de depuração de `GatImporter.cs` com uma busca em todo o projeto, e listá-los com o que cada um precisa do novo asset. Registrar tudo no PR. (FR-1, FR-4)
  *Done when:* todo `.gat` de referência existe ou sua ausência é acordada com o owner, e a lista de usuários antigos está no PR.
  *Resultado (2026-11-18):* os arquivos `.gat` estão na raiz de dados, não em `map/` (como o PLAN-0004 D11; plan D9). O conjunto de dados tem 3 `.gat`: prontera 2.446.094 B (312 × 392 células), izlude 1.608.014 B (268 × 300), prt_fild08 3.200.014 B (400 × 400); cada tamanho é `14 + cells × 20`, e cada grade é 2 × seu GND. Usuários antigos: `Assets/Scripts/MapData.cs` (`Uninarok.Data.MapData`, `TileType`, `SetMapData`) é usado apenas por `Assets/Editor/GatImporter.cs` (excluído da compilação por `RO_LEGACY_IMPORTERS`; precisava de dados de tile, tamanho e da textura de depuração, tudo substituído pelo novo asset e pela imagem opcional) e por seis assets vazios `Assets/Data/Map/{1@4igd,izlude,prontera,prt_fild01,prt_fild02,prt_fild08}.asset` (tamanho 0, sem textura; nada os referencia: nenhuma cena, prefab ou script). T6.1 exclui os seis assets junto com a classe (plan D9).
- [x] **T0.2** Mapear o GRF para os campos do arquivo e fixar a tabela de tipos (plan §4.1, §4.2). Em um script de editor descartável, carregar cada `.gat` de referência pela classe `Gat` do GRF e imprimir o cabeçalho e algumas células; comparar com os bytes brutos (incluir uma célula de água e uma de penhasco). Registrar como o GRF expõe o flag de água do 1.3 e o antigo prefixo do 1.2, a versão de cada mapa de referência e o conjunto de tipos brutos realmente presentes. Imprimir o enum `GatType` do `GRF.dll` fornecido e compará-lo com `docs/data/GatCellType.md`; para cada tipo bruto que ocorre nos mapas de referência, verificar sua leitura de caminhável e atirável no visualizador de referência (uma célula de cada tipo na tela) e atualizar `docs/data/GatCellType.md` e `plan.md` §4.2 juntos se alguma diferir. Escrever a tabela campo-de-`RoGat`-para-membro-do-GRF no §4.1. (FR-1)
  *Done when:* todo campo de `RoGat` tem um membro do GRF, `docs/data/GatCellType.md` e a tabela de tipos do plano concordam com o enum do GRF e com o visualizador de referência, e os tipos brutos observados estão listados.
  *Resultado (2026-11-18):* o GRF e os bytes brutos concordam em toda célula dos três mapas (tabela de campos, amostras e membros não usados no plan §4.1). Os três mapas são GAT 1.2, tipos brutos 0, 1 e 5 apenas, sem bit 31, sem prefixo; o GRF não expõe a versão (o adaptador lê os bytes 4 e 5, D10) e lança exceção em um array truncado (o adaptador verifica o comprimento primeiro). A tabela de tipos foi comparada com o servidor de mapas Hercules em vez de um visualizador: `map_gat2cell` trata 2 e 4 como caminháveis, 3 como água caminhável e o bit 31 como não reconhecido, diferente do primeiro rascunho que lia os nomes do GRF. O owner escolheu as regras e nomes do servidor (D2): `docs/data/GatCellType.md` e plan §4.2 agora contêm essa tabela (tipos `Walkable`, `Wall`, `Type2`, `Water`, `Type4`, `Cliff`, `Type6`, `Other`; flags `Walkable`, `Shootable`, `Water`). Para os tipos dos mapas de referência (0, 1, 5) os nomes do GRF, o rascunho e o servidor concordam.
- [x] **T0.3** Medir o GAT contra o terreno (plan §4.4). Em um script de editor descartável, ler o GAT e o GND de cada mapa de referência pelo GRF, tomar os quatro cantos, o centro e 100 células aleatórias (semente fixa), calcular a altura do terreno em cada centro de célula com as regras candidatas do PLAN-0004 e comparar com a média dos cantos do GAT. Registrar a diferença máxima e média por mapa, qualquer deslocamento sistemático e a verificação de posição das células (uma célula fica no cubo `cell / 2` em prontera e izlude, que não são quadrados). Escrever `GroundTolerance` e o achado em `plan.md` §4.4. (FR-3)
  *Done when:* os números estão no plano, a tolerância é acordada com o owner, e o script descartável foi excluído.
  *Resultado (2026-11-18):* números no plan §4.4. Mesmo sinal e escala, sem deslocamento, célula `(x, z)` no cubo `(x / 2, z / 2)` nos mapas não quadrados (99,7% das células caminháveis de prontera sobre o terreno, 69,6% com linhas espelhadas). Superfícies de modelos caminháveis (pontes, decks) ficam acima do terreno: 21% de izlude. O owner aprovou uma verificação de FR-3 em duas partes (aceitação de FR-3 da spec atualizada, plan D11): nunca mais de `GroundTolerance = 0.3` unidades Unity abaixo do terreno, e pelo menos 98% dentro de 0,05 unidades em prontera e prt_fild08; `CellCenter` usa a regra da diagonal. O código descartável rodou pelo Unity MCP e nunca foi salvo no projeto.

## Fase 1: Assembly de runtime e asset de dados

- [x] **T1.1** Criar `Assets/Scripts/Map/Uninarok.Map.asmdef` (sem referências de editor, sem referências do importador), `MapCellType`, os campos serializados de `MapData` (plan §4.3) e `MapRoot`. Adicionar `Assets/Tests/EditMode/Map/` com um assembly para testes de consulta de runtime que referencia apenas `Uninarok.Map`. (FR-4, FR-5)
  *Done when:* o projeto compila, um teste cria um `MapData` em memória com arrays sintéticos, e `MapDataAssemblyTests` (escritos falhando, ignorados `pending T1.2`) são adicionados.
- [x] **T1.2** Adicionar `MapDataQueryTests` e `MapDataStorageTests` (falhando, ignorados): célula (0, 0), a última célula, a borda de uma célula, ambos os triângulos de uma célula, posições fora nos quatro lados; alturas, flags e tipos por célula; armazenamento de 19 bytes de dados por célula e crescimento linear; sem alocação em 10.000 chamadas; mapas não quadrados e ambos os sinais de linha. (FR-2, FR-5)
  *Done when:* os testes compilam e são ignorados com `pending T1.3`.
- [x] **T1.3** Implementar os métodos de consulta de `MapData` (`TryGetCell`, `InBounds`, `IsWalkable` ×2, `TypeAt`, `TryGetHeight` com a regra da diagonal, `CellCenter`, `CornerHeights`). (FR-2, FR-5)
  *Done when:* `[Ignore]` removido e os testes de T1.2 e `MapDataAssemblyTests` passam.

## Fase 2: Tipo de dados e leitor

- [x] **T2.1** Adicionar `Core/Gat/RoGat` exatamente como no plan §4.1 e os códigos de problema `GatGndMismatch`, `GatUnknownType`, `GatBadHeader`; adicionar um construtor apenas de testes `GatTestMaps` em `Assets/Tests/EditMode/RoImport/Gat/` (um mapa plano de 4 × 4 células, uma rampa, uma célula de penhasco, um mapa 8 × 6 e um 6 × 8 com padrão assimétrico, uma célula de água). (FR-1)
  *Done when:* o projeto compila e um teste constrói cada mapa de amostra e verifica suas contagens.
- [x] **T2.2** Adicionar `RoGatReaderTests` (`NeedsData`, falhando, ignorados): os três mapas de referência lidos pelo GRF com `Width = 2 × GND width` e `Height = 2 × GND height`; células de amostra iguais aos valores brutos registrados por T0.2; uma cópia truncada e um array vazio retornam false com um motivo e nunca lançam exceção. (FR-1)
  *Done when:* os testes compilam e são ignorados com `pending T2.3`.
- [x] **T2.3** Implementar `Core/Formats/RoGatReader` usando os membros do GRF registrados por T0.2. Sem código de parsing próprio. (FR-1)
  *Done when:* `[Ignore]` removido e `RoGatReaderTests` passam; uma busca textual não mostra uso adicionado de `BinaryReader` ou `BitConverter`.

## Fase 3: Regras e construtor

- [x] **T3.1** Adicionar `RoGatRulesTests` e `RoGatBuilderTests` (falhando, ignorados): a tabela de tipos do plan §4.2 e de `docs/data/GatCellType.md` (bruto de 0 a 7, a célula ausente -1, um valor alto, bit 31 com cada tipo), walkable, shootable e water por tipo, `GatUnknownType` uma vez por mapa com uma contagem; um mapa sintético de 4 × 3 cubos (8 × 6 células) gera as alturas, tipos e flags esperados; um canto conhecido cai na posição de `RoMapSpace`; mapas não quadrados não são trocados; uma grade que não é `2 × GND` gera `GatGndMismatch` e nenhuma saída; as alturas são convertidas para o up do Unity. (FR-1, FR-3)
  *Done when:* os testes compilam e são ignorados com `pending T3.2`.
- [x] **T3.2** Implementar `Core/Gat/RoGatRules` (a tabela do plan §4.2) e `RoGatBuilder` (arrays para `MapData`, campos de geometria de `RoMapSpace`, `diagonalFlip` de `RoGndRules`, `rowSign` de `RoMapSpace.RowDirection`). (FR-1, FR-3, FR-5)
  *Done when:* `[Ignore]` removido e os testes de T3.1 passam.
- [x] **T3.3** Adicionar `RoGroundSamplerTests` (falhando, ignorados) e implementar `Core/Gnd/Space/RoGroundSampler` (plan §4.4): terrenos sintéticos plano, em rampa e com penhasco dão as alturas esperadas, um vão retorna false, a diagonal é a de `RoGndRules`. (FR-3)
  *Done when:* `[Ignore]` removido e os testes passam.

## Fase 4: Lado do editor

- [x] **T4.1** Adicionar `RoMapDataWriterTests` e `RoGatImageTests` (falhando, ignorados): um mapa sintético converte em um asset em `Assets/Data/map/<name>.asset` com os campos certos; a segunda conversão é `Skipped`; uma conversão forçada deixa o asset idêntico byte a byte e seu GUID inalterado; um `MapRoot` em uma cena mantém sua referência após a reconversão; sem saída parcial em caso de falha; a imagem só existe quando solicitada, tem um pixel por célula, uma cor por tipo, a direção de linha correta, e é determinística. (FR-6, FR-8; SPEC-0002 FR-5, FR-16)
  *Done when:* os testes compilam e são ignorados com `pending T4.2`.
- [x] **T4.2** Implementar `Editor/Gat/RoMapDataConverter`, `RoMapDataOutputPaths`, `Core/Gat/RoGatImage` e `Editor/Gat/RoGatImageWriter`; adicionar `RoJobKind.MapData`, a entrada em `RoConverterRegistry`, `RoImport.MapData(string)` e `RoImportContext.MapData(RoPath)`; a categoria de ledger `mapdata` lista o asset (e a imagem) como saídas e os hashes de cabeçalho do GAT e do GND como dependências. (FR-1, FR-3, FR-6, FR-8)
  *Done when:* `[Ignore]` removido e os testes de T4.1 passam.
- [x] **T4.3** Adicionar o tipo `MapData` e o toggle `WithImage` à janela e ao menu `Tools/Ragnarok/Convert All Map Data` (`Enumerate("")`, extensão `.gat`, plan D9). (FR-6, FR-8)
  *Done when:* um mapa sintético converte a partir da janela e do menu com progresso e cancelamento funcionando, com e sem a imagem.
  *Resultado (2026-11-18):* `RoMapDataBatchTests` executa a lista de jobs do menu (`RoImportMenu.MapDataJobs`: todo `.gat` da raiz de dados) por `RoImport.Run`, a mesma chamada que a janela e o menu fazem: dois mapas sintéticos convertem com e sem imagens, um cancelamento antes do segundo mapa interrompe o lote, e uma reexecução ignora ambos. A janela mostra um toggle **With Image** para o tipo `MapData`, e o menu pergunta Convert / Convert with images / Cancel. Seus diálogos modais não foram clicados pelo MCP; o owner pode verificá-los manualmente.

## Fase 5: Gizmos

- [x] **T5.1** Adicionar `RoMapDataGizmoSelectorTests` (falhando, ignorados): seleção por região e raio, o teto, ocultação por tipo, o flag de aviso quando o teto corta. (FR-7)
  *Done when:* os testes compilam e são ignorados com `pending T5.2`.
- [x] **T5.2** Implementar `RoMapDataGizmoSelector` (puro, em Core) e `RoMapDataGizmoSettings` (raio, teto, flags de camada e tipo em `EditorPrefs`). (FR-7)
  *Done when:* `[Ignore]` removido e os testes passam.
- [x] **T5.3** Implementar `RoMapDataGizmos` (`[DrawGizmo(GizmoType.Selected | GizmoType.InSelectionHierarchy, typeof(MapRoot))]`: células coloridas por tipo, grade, alturas dos cantos), `RoMapDataOverlay` (toggles de tipo, camadas, legenda, ferramenta de região, aviso do teto) e o inspector personalizado de `MapData` com a legenda e as contagens. (FR-7)
  *Done when:* em um mapa de referência convertido, selecionar um `MapRoot` mostra células caminháveis e bloqueadas em cores diferentes, um toggle oculta um tipo, a ferramenta de região limita o desenho, prt_fild08 continua responsivo, e com nada selecionado o Profiler não mostra tempo de gizmo.
  *Resultado (2026-11-18):* prt_fild08 convertido em uma pasta descartável, mostrado com seu prefab de terreno e um `MapRoot` selecionado (capturas de tela em `Uninarok-client/Screenshots/gat-t5/`, não commitadas, como `gnd-t8`): células caminháveis verdes no piso do vale, paredes cinza-escuras nas encostas, células de penhasco laranja na célula (107, 34), todas sobre o terreno; o toggle Wall do overlay oculta as paredes (5.621 células desenhadas, depois 1.304); a ferramenta de região limita o desenho às 20 × 12 células escolhidas (240 desenhadas). Responsividade: selecionar a vista padrão de 77 × 77 custa 0,054 ms em prt_fild08, o desenho é um lote GL por camada, e o teto (6.000) o limita. Com nada selecionado nada roda: o desenhista é um método `[DrawGizmo(Selected | InSelectionHierarchy)]`, que o Unity chama apenas para um map root selecionado, e o overlay é transitório (oculto sem um). O Profiler em si não foi aberto pelo MCP. Notas de implementação: o desenho usa um material `Hidden/Internal-Colored` criado a cada desenho (`HandleUtility.ApplyWireMaterial` não é público no Unity 6.7), e o overlay recalcula a seleção para sua contagem e aviso, de modo que o desenhista não mantém estado estático (UAL0010).

## Fase 6: Migração

- [x] **T6.1** Migrar todo usuário do antigo `MapData` listado por T0.1 para o novo asset (ou registrar que é substituído pela cena de mapa da SPEC-0006), depois excluir `Assets/Scripts/MapData.cs` e seu `.meta`. (FR-4)
  *Done when:* o projeto compila sem referência à classe excluída e a lista de usuários migrados está no PR.
  *Resultado (2026-11-18):* usuários de T0.1: `Assets/Editor/GatImporter.cs` (excluído da compilação por `RO_LEGACY_IMPORTERS`, excluído por T6.2, substituído por `RoMapDataConverter`) e os seis assets vazios de `Assets/Data/Map/` (`1@4igd`, `izlude`, `prontera`, `prt_fild01`, `prt_fild02`, `prt_fild08`; nenhuma cena, prefab ou script os referenciava; substituídos pelos `Assets/Data/map/<name>.asset` convertidos de T7.2). Excluídos junto com a classe; a pasta `Assets/Data` ficou vazia e foi removida com seu `.meta` (o conversor recria `Assets/Data/map`, em minúsculas, plan D9). O projeto compila; `Uninarok.Map.Tests` 36/36.
- [x] **T6.2** Excluir `Assets/Editor/GatImporter.cs` (e seu `.meta`) e qualquer geração de textura de depuração; atualizar `plan.md` §7 se a lista de importadores antigos restantes mudar. (FR-4)
  *Done when:* o projeto compila, nada no projeto se refere a uma textura de depuração de GAT gerada, e `RoArchitectureTests` (TASKS-0002 T7.2) continuam passando.

## Fase 7: Conjunto de dados completo

Sem build de player (owner, 2026-11-18, plan D15): o T7.3 do primeiro rascunho foi removido; FR-4 é coberto por `MapDataAssemblyTests` (T1.3).

- [x] **T7.1** Adicionar `RoMapDataReferenceTests` (`NeedsData`): consultas de amostra em todo mapa de referência iguais às células da origem; a verificação de FR-3 em duas partes do plan §4.4 (nenhuma mais de `GroundTolerance` abaixo do terreno, pelo menos `OnGroundShare` dentro de `OnGroundTolerance` em prontera e prt_fild08); todo `.gat` da raiz de dados é lido, com falhas listadas por nome; um segundo lote ignora tudo. (FR-1, FR-2, FR-3)
  *Done when:* os testes passam nos dados do owner.
  *Resultado (2026-11-18):* `RoMapDataReferenceTests` 8/8 nos dados do owner (prontera, izlude, prt_fild08): 105 células de amostra por mapa iguais à origem (tipo, flags, quatro alturas, busca por posição); FR-3 (a) vale nos três mapas e (b) em prontera e prt_fild08; os três `.gat` da raiz de dados convertem (`Created 3`) e um segundo lote ignora todos (`Skipped 3`); prt_fild08 armazena 19 bytes de dados por célula.
- [x] **T7.2** Executar **Convert All Map Data** no conjunto de dados completo. Registrar o número convertido, avisos por código (especialmente valores de `GatUnknownType` e `GatGndMismatch`), falhas, tempo total, o tamanho de cada asset e seus bytes por célula, e o modo de serialização. Sem compressão, otimização de tamanho ou linha de LFS (plan D14). (FR-5, FR-6)
  *Done when:* todo mapa converte ou sua falha é um problema listado, uma segunda execução ignora todos, e os números estão no PR.
  *Resultado (2026-11-18):* a raiz de dados tem 3 `.gat` (prontera, izlude, prt_fild08). Primeira execução `Created 3, Updated 0, Skipped 0, Failed 0, Warnings 0` em 875 ms (sem `GatUnknownType`, sem `GatGndMismatch`); segunda execução `Skipped 3` em 63 ms. Serialização `ForceText`. Arquivos: prontera 4.369.760 B (122.304 células, 35,7 B por célula), izlude 3.513.989 B (80.400 células, 43,7 B por célula), prt_fild08 6.530.519 B (160.000 células, 40,8 B por célula); os dados são 19 B por célula, o arquivo de texto escreve os arrays em hexadecimal. Sem compressão e sem linha de LFS (owner, plan D14). As saídas `Assets/Data/map/<name>.asset` e o ledger `Ledger/mapdata.json` são commitados com esta tarefa.

## Fase 8: Verificar e fechar

- [x] **T8.1** Verificação visual: em cada mapa de referência, comparar as cores dos gizmos com o layout caminhável do visualizador de referência (ou o mapa de células do servidor) para um penhasco, uma área de água, um prédio e a borda do mapa; prontera e izlude não estão rotacionados nem espelhados; comparar a imagem opcional com os gizmos. (FR-3, FR-7, FR-8)
  *Done when:* as capturas de tela estão no PR e cada caso está marcado como coincidente.
  *Resultado (2026-11-18):* comparado com o mapa de células do servidor (os caches de mapa do Hercules `maps/<db>/<name>.mcache`, um tipo GAT por célula na ordem `x + y * xs` do servidor, lido por `map_gat2cell`) em vez de um visualizador, célula a célula no mapa inteiro:
  | Mapa | Células | Cache pre-renewal (`maps/pre-re`) | Cache renewal (`maps/re`, a build do servidor) |
  |---|---|---|---|
  | prontera | 122.304 | idêntico (0 diferenças) | 18.109 diferem: 18 água (0 → 3) e 18.091 células de layout (0 ↔ 1) |
  | izlude | 80.400 | 382 diferem, todas água (0 → 3) | 461 diferem, todas água (0 → 3) |
  | prt_fild08 | 160.000 | 2 diferem, ambas água (0 → 3) | 251 diferem: 2 água, 249 células de layout |

  Coincidência: penhascos (tipo 5, 7.899 células em prt_fild08), prédios e paredes (tipo 1) e a borda do mapa são idênticos célula a célula onde os arquivos GAT são os mesmos, então nenhum mapa está rotacionado, espelhado ou deslocado (prontera e izlude não são quadrados). Água: as únicas diferenças contra o cache pre-renewal são células de tipo 0 que o servidor transforma em água a partir do nível de água do RSW (`map_readgat`), que o plan §4.2 deixa para a SPEC-0006. As diferenças do renewal vêm dos dados, não do conversor: o cache renewal fornecido com o servidor foi feito a partir de dados diferentes dos do cliente (o GRF do cliente tem um único prontera, o da pasta de dados). Imagem: `Uninarok-client/Screenshots/gat-t8/<map>_cells.png` (não commitadas, como `gat-t5`) mostram cada mapa com o norte para cima (o castelo de prontera no topo, os decks e a ponte de izlude); a imagem e os gizmos desenham o mesmo `RoGatImage.ColorOf(TypeAt(x, z))` do mesmo asset, e `RoGatImageTests` fixa a direção de linha da imagem; as capturas de gizmos no mapa real são as de T5.3. Uma captura adicional de gizmos em prontera não foi feita: o método de captura de tela lê qualquer janela que esteja na frente, então foi descartada.
  *Adendo (2026-11-18, owner):* os mapas de células do servidor agora são construídos a partir dos dados do cliente: `conf/grf-files.txt` tem `data_dir: ../Uninarok-client/Assets/Editor/GRF Resources~/` e `bin/map-server.exe --load-plugin mapcache --map <name>` reconstruiu `maps/re/` para os três mapas de referência (apenas esses, então os caches fornecidos dos outros mapas permanecem). Contra o cache renewal reconstruído: caminhabilidade idêntica em toda célula dos três mapas; as únicas diferenças de tipo são células de água do RSW (izlude 461, prt_fild08 2), caminháveis de qualquer forma e deixadas para a SPEC-0006. Os outros mapas estão em `BACKLOG.md`.
- [x] **T8.2** Fechar: verificar cada FR da spec contra os testes e a evidência manual; definir o status de `spec.md`, `plan.md` e `tasks.md` como `Implemented`; mover as sobras para `docs/specs/BACKLOG.md`.
  *Done when:* a tabela de rastreabilidade do plano tem um teste aprovado ou evidência registrada para cada um de FR-1 a FR-8 e as sobras estão em `BACKLOG.md`.
  *Resultado (2026-11-18):* plan §10 lista a evidência de cada FR. Testes executados no editor: `Uninarok.Map.Tests` 36/36; `Uninarok.RoImport.Tests.Gat` 68/68 (com os mapas de referência); `RoGroundSamplerTests` 7/7; o resto da suíte do importador inalterado e passando (Gnd 105/105, Rsm 243/243 sem `RsmReferenceConversionTests`, as classes de nível superior 321/321). `RsmReferenceConversionTests` (todo modelo de referência, intocado por esta spec) passou do limite de tempo do MCP duas vezes, então seu resultado não foi visto. Sobras em `BACKLOG.md`: compressão dos dados do mapa ou LFS (D14), os dados de cliente pre-renewal contra o servidor renewal (T8.1); passados à SPEC-0006: a regra do nível de água do RSW (plan §4.2) e as configurações do mapa do asset (§4.3).

---

## Verificação de cobertura (FR → tarefas)

| FR | Tarefas |
|---|---|
| FR-1 | T0.1, T0.2, T2.1, T2.2, T2.3, T3.1, T3.2, T4.2, T7.1 |
| FR-2 | T1.2, T1.3, T7.1 |
| FR-3 | T0.3, T3.1, T3.2, T3.3, T4.2, T7.1, T8.1 |
| FR-4 | T0.1, T1.1, T1.3, T6.1, T6.2 |
| FR-5 | T1.1, T1.2, T1.3, T3.2, T7.2 |
| FR-6 | T4.1, T4.2, T4.3, T7.1, T7.2 |
| FR-7 | T5.1, T5.2, T5.3, T8.1 |
| FR-8 | T4.1, T4.2, T4.3, T8.1 |
