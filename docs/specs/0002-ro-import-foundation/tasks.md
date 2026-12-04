# TASKS-0002: Fundação de Importação do Ragnarok

| | |
|---|---|
| **Implementa** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Como usar este arquivo**
- Faça as tarefas **em ordem**. Uma tarefa = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0002): T1.2 implement RoPath` (CLAUDE.md §1.4).
- Cada tarefa lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e sem relatar a evidência (comando e resultado).
- Os testes vêm antes da implementação (red → green). Uma tarefa de "testes" é commitada com seus testes marcados `[Ignore("pending Tn")]`; a tarefa de implementação remove o atributo e os testes devem passar.
- Comando de teste (batch): `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -quit` (CLAUDE.md §2). "Testes passam" abaixo significa que esse comando termina com zero falhas.
- Os passos que precisam do editor em execução (testes, refresh, verificações manuais) são executados pelo responsável, ou pelo Claude por uma conexão Unity MCP se o responsável habilitar uma.
- Os caminhos são relativos a `Uninarok-client/Assets/Editor/RoImport/`, a menos que escritos por inteiro. Nomes de classes e contratos estão em `plan.md` §4; não os redesenhe aqui.
- Se uma tarefa precisar de uma mudança não coberta pelo plano, pare e atualize o `plan.md` primeiro (CLAUDE.md §1.4 regra 6).
- Problemas não relacionados percebidos pelo caminho vão para `docs/specs/BACKLOG.md`, uma linha cada.

---

## Fase 0: Preparar

- [x] **T0.1** Adicionar `com.unity.test-framework` ao `Packages/manifest.json`. Criar as três assembly definitions (`Core`, `Editor` e a de testes em `Assets/Tests/EditMode/RoImport/`) como no plan §3 (`includePlatforms: ["Editor"]`, `Core` e `Editor` com `overrideReferences` e as quatro DLLs do GRF, `InternalsVisibleTo` para os testes) e um teste trivial que passa. (FR-13, FR-14)
  *Done when:* o projeto compila sem novos avisos e o comando de teste em batch executa um teste e passa.
- [x] **T0.2** Desabilitar o pipeline antigo e esconder a pasta de origem (plan §7, D15): envolver cada arquivo de importador antigo em `Assets/Editor/` (`BmpImporter.cs`, `AssetPostProcessor.cs`, `RsmImpoter.cs`, `RsmImpoter.bkp.cs`, `RswImporter.cs`, `GNDImporter.cs`, `GatImporter.cs`, `UtilExtensions.cs`) em `#if RO_LEGACY_IMPORTERS` … `#endif`, com o define definido em lugar nenhum. Depois, com o Unity fechado, renomear `Assets/Editor/GRF Resources` para `Assets/Editor/GRF Resources~`, apagar `GRF Resources.meta` e todo arquivo `.meta` dentro dela; reabrir o Unity. (`Assets/Res/` já foi removida pelo responsável.) (FR-3, FR-15)
  *Done when:* o projeto compila sem novos avisos e nenhum tipo dos importadores antigos existe nas assemblies carregadas; o Unity não mostra progresso de importação ao reabrir, a pasta não está na janela Project, `AssetDatabase.AssetPathToGUID("Assets/Editor/GRF Resources~/data/texture/...")` é vazio para um arquivo conhecido (verificado no console), e a pasta não contém nenhum arquivo `.meta`.
- [x] **T0.3** Adicionar uma pasta `Uninarok-client/Assets/Tests/EditMode/RoImport/Fixtures~/` com uma pequena raiz de dados de fixture: `data/texture/` contendo dois BMPs (8 bits com paleta e 24 bits, ambos com fundo magenta), um TGA (32 bits com alpha), um PNG, um arquivo `.dds` (não suportado) e uma subpasta de nome coreano `data/texture/나무잡초꽃/` com um BMP; mais um `.bmp` deliberadamente corrompido. As fixtures são geradas por um script documentado ou são pequenas o bastante para inspeção; listá-las em `Fixtures~/README.md`. (FR-1, FR-8, FR-10)
  *Done when:* os arquivos existem, a pasta não é importada pelo Unity (sem `.meta`), e o `README.md` diz para que serve cada arquivo.

- [x] **T0.4** Verificar a biblioteca GRF no editor: em um script de editor descartável (apagado depois), listar por reflexão os membros públicos das classes de imagem do GRF (`GrfImage`, `ImageProvider`, e o suporte a BMP e TGA que elas usam) sobre a `GRF.dll` distribuída, depois carregar por elas toda imagem de fixture da T0.3 e imprimir largura, altura, formato de pixel e alguns valores de pixel. Registrar no `plan.md` §4.4: os membros exatos que o adaptador vai chamar, se o PNG decodifica pelo GRF no Unity (senão vale o fallback `IRoPngCodec`), e qualquer variante que o GRF não consiga ler. Se uma fixture não puder ser carregada pelo GRF de jeito nenhum, parar e atualizar o plano com o responsável antes da T3.1. (FR-8)
  *Done when:* cada fixture carrega pelo GRF (ou sua falha está registrada com o fallback escolhido), a lista de membros e a decisão sobre PNG estão escritas no `plan.md` §4.4, e o script descartável foi removido.

## Fase 1: Resultados e caminhos

- [x] **T1.1** Adicionar `Core/Results/`: `RoStatus`, `RoResult<T>`, `RoIssueCode` (com `DependencyCycle`), `RoIssue`, `RoReport` (`Warn` desduplicado, `Fail`, contadores, `Summarize`), conforme plan §4.9. Os avisos vão para `Debug.LogWarning` uma vez por `(code, item)`; `RoReport` nunca chama `LogError`. (FR-10, FR-11)
  *Done when:* os `RoReportTests` passam: o mesmo aviso levantado três vezes é listado e registrado uma vez; `Summarize` lista cada item que falhou uma vez com seu motivo; nenhum log de erro é produzido (`LogAssert.NoUnexpectedReceived`).
- [x] **T1.2** Adicionar `RoPathTests` (falhando, ignorados): as três grafias de um mesmo caminho são iguais, as formas compostas e decompostas do coreano são iguais, um `data/` inicial é removido, a caixa é normalizada, `..`, `.`, letras de unidade, caracteres de controle e entrada vazia lançam `RoPathException`, e `TryParse` retorna false em vez disso. (FR-1)
  *Done when:* os testes compilam e são listados como ignorados com `pending T1.3`.
- [x] **T1.3** Implementar `Core/Paths/RoPath` e `RoPathException` conforme plan §4.1 (regras na ordem indicada). (FR-1)
  *Done when:* `[Ignore]` removido de `RoPathTests` e eles passam.
- [x] **T1.4** Adicionar `RoSpaceTests` (falhando, ignorados): `Matrix` de uma rotação tem determinante +1 e `Matrix(Matrix(m))` retorna `m` dentro da tolerância; `Point` de uma aresta de cubo de 10 unidades do Ragnarok é 1 unidade Unity; `Direction` não é escalado; `Scale` mantém os sinais; `ReverseWinding` troca o 2º e o 3º índice de cada trio e aplicado duas vezes é a identidade; uma tabela de entradas conhecidas de ponto/rotação do Ragnarok e suas saídas Unity esperadas (derivadas à mão no teste, com um comentário explicando cada linha). (FR-7)
  *Done when:* os testes compilam e estão ignorados com `pending T1.5`.
- [x] **T1.5** Implementar `Core/Space/RoUnits` e `RoSpace` conforme plan §4.3. (FR-7)
  *Done when:* `[Ignore]` removido e os `RoSpaceTests` passam; uma busca de texto encontra os números `0.1f`, `0.5f` e a inversão de Y somente nesses dois arquivos.

## Fase 2: Origem

- [x] **T2.1** Adicionar `RoFolderSourceTests` (falhando, ignorados) usando `Fixtures~/`: `texture/a.bmp` é encontrado por `data\texture\A.BMP`, `DATA/Texture/a.bmp` e `texture/a.bmp`, todos retornando o mesmo arquivo em disco; a fixture de nome coreano é encontrada; uma pasta temporária com dois arquivos que diferem apenas pela caixa gera um issue `SourceDuplicate` e um vencedor determinístico; `Enumerate("texture/")` retorna caminhos canônicos em ordem ordinal; um caminho ausente retorna false sem lançar exceção. (FR-1)
  *Done when:* os testes compilam e estão ignorados com `pending T2.2`.
- [x] **T2.2** Implementar `Core/Source/`: `IRoSource`, `RoSourceFile` (com `ReadAllBytes` e `ContentHash`), `RoFolderSource` (enumeração única, índice por chave canônica, `Refresh`, tratamento de duplicatas) e `RoHashCache` (`Library/RoImport/hashcache.json`, indexado por caminho em disco, tamanho e ticks de última escrita). (FR-1, FR-16)
  *Done when:* `[Ignore]` removido e os `RoFolderSourceTests` passam; um teste do cache de hash mostra que a segunda chamada de `ContentHash` em um arquivo inalterado não lê o arquivo (contador em um test double).
- [x] **T2.3** Adicionar `Editor/Ui/RoSourceLocation` (`Resolve()` com a chave de `EditorPrefs` `Uninarok.RoImport.SourceRoot` e o padrão `Assets/Editor/GRF Resources~/data` resolvido contra a raiz do projeto) e um teste do valor padrão e da sobrescrita. (FR-1, FR-15)
  *Done when:* os testes passam, incluindo um que afirma que o nome da pasta padrão termina com `~` e que `AssetDatabase.AssetPathToGUID` de um caminho dentro dela é vazio.

## Fase 3: Imagens

- [x] **T3.1** Adicionar `Core/Imaging/RoImage` e `RoImageReaderTests` (falhando, ignorados) sobre as fixtures: o BMP de 8 bits com paleta e o de 24 bits, o TGA de 32 bits com alpha e o PNG decodificam para os valores de pixel esperados em coordenadas conhecidas (incluindo um pixel magenta e um valor de alpha), `SourceHadAlpha` é true apenas para o TGA/PNG com alpha; a fixture corrompida e uma cópia de cada fixture cortada na metade do tamanho retornam false com um motivo e nunca lançam exceção (o GRF não detecta arquivos sem apenas os últimos bytes, plan §4.4); uma extensão não suportada é reportada por `IsSupportedExtension`. (FR-8)
  *Done when:* os testes compilam e estão ignorados com `pending T3.2`.
- [x] **T3.2** Implementar `Core/Formats/RoImageReader` usando os membros do GRF registrados pela T0.4 (converter o resultado do GRF para `RoImage`; PNG pelo GRF ou por `IRoPngCodec`, conforme a T0.4 decidiu) e a interface `IRoPngCodec`. Nenhuma lógica de decodificação própria. (FR-8)
  *Done when:* `[Ignore]` removido e os `RoImageReaderTests` passam; toda fixture decodifica; uma busca de texto não mostra `BinaryReader` nem `BitConverter` em `Core/`.
- [x] **T3.3** Adicionar `RoColorKeyTests` (falhando, ignorados): pixels da cor-chave e dentro da tolerância recebem alpha 0, os demais mantêm alpha 255; uma imagem com alpha real não é submetida ao key e é classificada corretamente como `Partial` ou `None`; depois de `BleedTransparentColor` o RGB de nenhum pixel com alpha 0 está dentro da tolerância da chave; uma imagem 2 x 1 verde sobre magenta amostrada na metade depois do bleed não tem contribuição de magenta; a classificação retorna `Keyed`, `Partial` ou `None` como no plan §4.4. (FR-8)
  *Done when:* os testes compilam e estão ignorados com `pending T3.4`.
- [x] **T3.4** Implementar `RoColorKey` (`Apply`, `BleedTransparentColor`, constantes), `RoTextureAlpha` e `RoTextureUsage` com `RoTextureUsageRules.For` (a pasta de UI `texture/유저인터페이스/` é `Ui`, todo o resto é `World`). (FR-8)
  *Done when:* `[Ignore]` removido e os `RoColorKeyTests` passam, mais um teste de uso com um caminho World, um Ui e um que não é textura.

## Fase 4: Caminhos de saída, writer e ledger

- [x] **T4.1** Adicionar testes de `Core/Output/` (falhando, ignorados) e depois o código: `RoOutputRoots` (`Art`, `Data`, `Scenes`), `RoOutputPaths` (`Mirror`, `Texture`, `Material`, `Placeholder`, `Data`, `Scene`, `AdditiveScene`) conforme plan §4.5. Testes: o mesmo nome de arquivo em duas pastas do Ragnarok gera dois caminhos de saída diferentes; um caminho é em minúsculas com `/`; o caminho do material é `<root>/_materials/<texture path without extension>__<suffix>.mat`. (FR-4)
  *Done when:* os testes são habilitados pela implementação no mesmo commit e passam.
- [x] **T4.2** Adicionar `Editor/Writing/RoPngCodec` (`IRoPngCodec` por meio de `ImageConversion`). (FR-8)
  *Done when:* um teste de ida e volta (codificar e depois decodificar uma imagem pequena com e sem alpha) retorna pixels idênticos.
- [x] **T4.3** Adicionar `RoAssetWriterTests` (falhando, ignorados) usando uma raiz descartável `Assets/__RoImportTests/`: `WriteBytes` de bytes novos retorna `Created`, bytes idênticos retornam `Skipped` e não alteram o horário de modificação do arquivo, bytes diferentes retornam `Updated` e o GUID permanece o mesmo; `UpsertObject` de um material ou mesh em um caminho existente mantém o GUID do asset e a identidade das referências a ele; um caminho fora das raízes permitidas lança exceção; `BeginBatch`/`EndBatch` aninham. (FR-4, FR-5, FR-16)
  *Done when:* os testes compilam e estão ignorados com `pending T4.4`.
- [x] **T4.4** Implementar `RoAssetWriter` conforme plan §4.7, com o callback `configure` do importador aplicado somente quando as configurações diferem, e batching reentrante. (FR-4, FR-5, FR-16)
  *Done when:* `[Ignore]` removido e os `RoAssetWriterTests` passam; a pasta de teste é removida no `TearDown` e o `git status` não mostra arquivos remanescentes.
- [x] **T4.5** Adicionar `RoLedgerTests` (falhando, ignorados): salvar e recarregar gera um arquivo idêntico byte a byte (entradas ordenadas, ordem de chaves fixa, quebras de linha `\n`, sem timestamps); `IsCurrent` é false quando o hash da origem, a versão das regras, um arquivo de saída ou o hash de uma dependência difere; `Record` de uma saída já pertencente a outra origem reporta `OutputCollision`; `OwnerOf` e a regra "somente caminhos pertencentes ao ledger são tocados" (um asset feito à mão na raiz de saída e um arquivo em `Assets/Scenes/Maps/` sobrevivem a uma execução que reescreve tudo). (FR-5, FR-12, FR-16)
  *Done when:* os testes compilam e estão ignorados com `pending T4.6`.
- [x] **T4.6** Implementar `Editor/Ledger/RoLedger` e `RoLedgerEntry` conforme plan §4.8 (`JsonUtility` sobre listas ordenadas, arquivos por categoria em `Assets/Editor/RoImport/Ledger/`). (FR-5, FR-12, FR-16)
  *Done when:* `[Ignore]` removido e os `RoLedgerTests` passam.

## Fase 5: Materiais e placeholders

- [x] **T5.1** Adicionar `Core/Materials/` (`RoSurface`, `RoMaterialKey` com `Equals`, `GetHashCode`, `Suffix`) e `RoMaterialTests` (falhando, ignorados): uma chave solicitada 1000 vezes gera um asset de material; chaves que diferem em textura, superfície ou dupla face geram materiais diferentes; cada modo corresponde à tabela de propriedades do plan §4.6 (`_Surface`, `_AlphaClip`, `_Cutoff`, `_Cull`, `_ZWrite`, fatores de blend, queue, keywords, `_Metallic`, `_Smoothness`); um material de dupla face tem `_Cull` = 0. (FR-9)
  *Done when:* os testes compilam e estão ignorados com `pending T5.3`.
- [x] **T5.2** Adicionar `Editor/Pipeline/RoImportContext` (origem, writer, report, raízes, codec PNG, `Force`, ledgers por categoria, memo por execução e conjunto em andamento) como uma classe simples com os membros do plan §4.10 que existem até agora (`Texture` e `Material` são adicionados na T6.2 e na T5.3). (FR-2, FR-6)
  *Done when:* o projeto compila; um teste constrói um contexto sobre a origem de fixtures e a raiz descartável.
- [x] **T5.3** Implementar `Editor/Materials/RoMaterialFactory` (`GetOrCreate`, `SurfaceFor`, configuração explícita de propriedades em um único método, tratamento de `ShaderMissing`) e ligar `RoImportContext.Material`. (FR-9, FR-6)
  *Done when:* `[Ignore]` removido e os `RoMaterialTests` passam.
- [x] **T5.4** Implementar `Editor/Pipeline/RoPlaceholders` (PNG procedural de xadrez 16 x 16 em `_placeholders/missing_texture.png`, criado na primeira necessidade, com seu próprio material) e um teste de que duas solicitações criam um asset com bytes idênticos em uma reexecução. (FR-8, FR-10, FR-16)
  *Done when:* o teste passa.

## Fase 6: Conversor de texturas e pipeline

- [x] **T6.1** Adicionar `RoTextureConverterTests` (falhando, ignorados) sobre as fixtures: o BMP, o TGA e o PNG convertem cada um para um PNG no caminho espelhado com as configurações de importador do plan §4.4 para o seu uso (World e Ui, verificadas por `TextureImporter`); a área magenta do BMP é transparente e recebeu bleed; a segunda execução de cada um retorna `Skipped`; o `.dds` gera exatamente um aviso `UnsupportedTextureFormat` nomeando arquivo e quem o referencia e retorna o placeholder; uma textura ausente gera um aviso `TextureMissing` nomeando quem a referencia; o BMP corrompido gera um aviso `CorruptFile` e o placeholder; duas origens com o mesmo nome e extensão em pastas diferentes não colidem. (FR-8, FR-10, FR-4)
  *Done when:* os testes compilam e estão ignorados com `pending T6.2`.
- [x] **T6.2** Implementar `Editor/Pipeline/RoTextureConverter` (decodificar, key, bleed, codificar, escrever com configurações de importador por uso, registro no ledger com a constante de versão das regras, registro de dependências) e `RoImportContext.Texture`. Adicionar `RoJob`, `RoJobKind` (`Texture`), `IRoConverter` e `RoConverterRegistry`. (FR-8, FR-5, FR-6, FR-10)
  *Done when:* `[Ignore]` removido e os `RoTextureConverterTests` passam.
- [x] **T6.3** Adicionar `RoIdempotencyTests` e `RoDeterminismTests` (falhando, ignorados): converter uma textura de fixture duas vezes deixa o mesmo conjunto de assets, GUIDs e referências e reporta a segunda execução como `Skipped`; apagar uma saída e reexecutar a recria com o mesmo conteúdo; solicitar um material em uma raiz de saída vazia converte sua textura primeiro (FR-6); converter, tirar um snapshot do SHA-256 de cada arquivo na raiz de saída exceto `.meta`, apagar a raiz, converter de novo e comparar os snapshots: idênticos; uma segunda execução in loco deixa todo `.meta` inalterado. (FR-5, FR-6, FR-16)
  *Done when:* os testes compilam e estão ignorados com `pending T6.4`.
- [x] **T6.4** Implementar `Editor/Pipeline/RoImport` (`Texture(string)`, `Material(...)`, `Run`) e `RoBatch` conforme plan §4.10: ordem determinística de jobs, `LockReloadAssemblies` em `try/finally` (sem `StartAssetEditing` para o lote inteiro, D18), barra de progresso cancelável, blocos de 200 com `SaveAssets`, salvamento e descarregamento do ledger e do cache de hash, captura de exceção por job (registrada uma vez com `LogError` como `Unexpected`), log de resumo. (FR-2, FR-5, FR-10, FR-11)
  *Done when:* `[Ignore]` removido e os `RoIdempotencyTests` e `RoDeterminismTests` passam.
- [x] **T6.5** Adicionar `RoBatchTests`: um lote sobre a pasta de fixtures com o arquivo corrompido, o arquivo não suportado e um arquivo ausente termina o resto, lista cada falha exatamente uma vez no resumo e não produz nenhum `LogError` (`LogAssert.NoUnexpectedReceived`); uma exceção forçada em um conversor de teste gera uma falha `Unexpected` e um log de erro e não interrompe o lote; cancelar após o primeiro item salva o ledger e uma reexecução converte os itens restantes e ignora o primeiro. (FR-10, FR-11, FR-5)
  *Done when:* os testes passam.

## Fase 7: Pontos de entrada do editor

- [x] **T7.1** Implementar `Editor/Ui/RoImportMenu` e `RoImportWindow` conforme plan §4.11: `Tools/Ragnarok/Import Window`, `Tools/Ragnarok/Convert All Textures`; a janela mostra a raiz de origem com Browse, um popup de tipo vindo do registro, uma área de texto com a lista de caminhos (prefixos de pasta terminam com `/`), Scan, Force e Convert, e mostra e registra no log o resumo do lote. Ambos chamam apenas `RoImport.Run`. (FR-2)
  *Done when:* verificação manual registrada com uma captura de tela: converter `texture/` dos dados de referência pela janela produz as saídas e um resumo; converter um caminho por um script de teste (`RoImport.Texture("data\\texture\\...")`) com a janela fechada gera o mesmo asset.
- [x] **T7.2** Adicionar `RoArchitectureTests`: nenhum tipo nas assemblies do importador deriva de `AssetPostprocessor` ou `ScriptedImporter` nem carrega `InitializeOnLoad`; as assemblies referenciadas pela assembly `Core` não incluem nenhum `UnityEditor.*`; os arquivos `.asmdef` de `Core`, `Editor` e dos testes têm `includePlatforms` igual a `["Editor"]` (lido como JSON). Nenhum arquivo C# das assemblies do importador fora de `Core/Formats/` usa `BinaryReader`, `BitConverter` ou um tipo do GRF (busca de texto nos arquivos de código). (FR-3, FR-13, FR-14)
  *Done when:* os testes passam.

## Fase 8: Migração

- [x] **T8.1** Apagar `Assets/Editor/BmpImporter.cs` e `Assets/Editor/AssetPostProcessor.cs` (ambos excluídos da compilação desde a T0.2) com seus arquivos `.meta`; se algo em `AssetPostProcessor.cs` servir a mais do que o pipeline antigo, listá-lo em `docs/specs/BACKLOG.md`. (FR-3, FR-8)
  *Done when:* o projeto compila; importar um `.bmp` colocado em qualquer lugar de `Assets/` não é mais tocado por código de importador (verificado pelos `RoArchitectureTests`); não resta nenhuma referência às classes apagadas (resultado da busca colado).
- [x] **T8.2** Adicionar a regra Git LFS `Uninarok-client/Assets/Art/Imported/**/*.asset filter=lfs diff=lfs merge=lfs -text` ao `.gitattributes` e confirmar que as regras existentes cobrem `*.png`. (FR-4)
  *Done when:* `git check-attr filter` retorna `lfs` para um caminho de exemplo sob `Assets/Art/Imported/_placeholders/` para um `.png` e sob um caminho de exemplo `Meshes/` para um `.asset`, e `lfs` não é retornado para um `.mat`.
- [x] **T8.3** Registrar no `plan.md` §7 quais importadores antigos permanecem, excluídos da compilação sob `RO_LEGACY_IMPORTERS` (`RsmImpoter.cs`, `RswImporter.cs`, `GNDImporter.cs`, `GatImporter.cs`, `RsmImpoter.bkp.cs`, `UtilExtensions.cs`), e qual dos PLAN-0003 a PLAN-0006 apaga cada um, para que os planos seguintes partam de um estado conhecido. (FR-3)
  *Done when:* o plano lista cada arquivo com o plano que o remove.

## Fase 9: Suporte a JPG e encerramento

A execução de texturas do jogo inteiro, as verificações visuais e as verificações de build (antes T9.1 a T9.3) foram removidas desta lista em 2026-11-18. O responsável as executa (plan §6, verificações manuais).

- [x] **T9.1** Adicionar JPG aos testes do leitor e aos testes do conversor (falhando, ignorados): um JPG construído no teste com o codificador do Unity decodifica por `IRoPngCodec` com `SourceHadAlpha` false; seu magenta (dentro da tolerância, apesar do ruído de compressão) recebe o key; `IsSupportedExtension` aceita `.jpg` e `.jpeg`; uma origem JPG converte para um PNG no caminho espelhado com configurações World; um JPG de metade do tamanho falha com um motivo. (FR-8)
  *Done when:* os testes compilam e estão ignorados com `pending T9.2`.
- [x] **T9.2** Implementar o suporte a JPG em `RoImageReader` conforme plan §4.4 (decodificar por `IRoPngCodec`, sem alpha, key como o BMP). (FR-8)
  *Done when:* `[Ignore]` removido e os testes passam, junto com o resto dos testes do importador.
- [x] **T9.3** Manter o tamanho original das texturas World de dimensões não potência de dois (tabela do plan §4.4, D20): `npotScale` none nas configurações World, versão das regras do conversor de texturas 2; um teste converte uma textura 6 x 4 e verifica o tamanho importado e a configuração do importador, e uma saída existente convertida sob as regras 1 é reconvertida. (FR-8)
  *Done when:* o teste passa, junto com o resto dos testes do importador.
- [x] **T9.4** Linhas de pasta expandem apenas para arquivos que o conversor trata (plan §4.11, D21): `IRoConverter.Handles(RoPath)`, usado por `RoImportJobs.Expand` apenas para linhas de pasta. (FR-2, FR-8)
  *Done when:* um teste mostra que `texture/` sobre as fixtures expande para as 7 imagens sem `unsupported.dds`, enquanto uma linha `.dds` avulsa ainda vira um job.
- [x] **T9.5** Encerramento: verificar cada FR da spec contra a lista de testes e a evidência manual; definir o status de `spec.md`, `plan.md` e `tasks.md` como `Implemented` (o responsável define os estados `Approved`; `Implemented` segue o ciclo de vida do CLAUDE.md §1.3); mover as sobras para `docs/specs/BACKLOG.md`.
  *Done when:* a tabela de rastreabilidade do plano tem um teste que passa ou uma evidência registrada para cada um de FR-1 a FR-16, ou nomeia a verificação manual do responsável que a cobre, e as sobras estão no `BACKLOG.md`.

---

## Verificação de cobertura (FR → tarefas)

| FR | Tarefas |
|---|---|
| FR-1 | T1.2, T1.3, T2.1, T2.2, T2.3, T0.3 |
| FR-2 | T5.2, T6.2, T6.4, T7.1, T9.4 |
| FR-3 | T0.2, T7.2, T8.1, T8.3 |
| FR-4 | T4.1, T4.3, T4.4, T6.1, T8.2 |
| FR-5 | T4.3, T4.4, T4.5, T4.6, T6.2, T6.3, T6.4, T6.5 |
| FR-6 | T5.2, T5.3, T6.2, T6.3 |
| FR-7 | T1.4, T1.5 |
| FR-8 | T0.3, T0.4, T3.1–T3.4, T4.2, T5.4, T6.1, T6.2, T8.1, T9.1, T9.2, T9.3, T9.4 |
| FR-9 | T5.1, T5.3 |
| FR-10 | T1.1, T5.4, T6.1, T6.2, T6.4, T6.5 |
| FR-11 | T1.1, T6.4, T6.5 |
| FR-12 | T4.5, T4.6 |
| FR-13 | T0.1, T7.2 |
| FR-14 | T0.1, T7.2 |
| FR-15 | T0.2, T2.3 |
| FR-16 | T2.2, T4.1, T4.3, T4.4, T4.5, T4.6, T5.4, T6.3 |

Verificações manuais do responsável fora desta lista (plan §6): a execução do jogo inteiro e sua reexecução (FR-5, FR-8, FR-10, FR-16), as verificações visuais (FR-7, FR-8) e o development build (FR-14, FR-15).
