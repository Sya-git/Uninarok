# TASKS-0004: Terreno GND

| | |
|---|---|
| **Implementa** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Como usar este arquivo**
- Comece somente quando as fases 0 a 6 de TASKS-0002 estiverem concluídas (caminhos, `RoSpace`, writer, ledger, materiais, contexto, lote, conversor de texturas). As tarefas aqui usam esses contratos como escritos no PLAN-0002.
- Faça as tarefas **em ordem**. Uma tarefa = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0004): T2.1 implement RoMapSpace` (CLAUDE.md §1.4).
- Cada tarefa lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e relatar a evidência.
- Os testes vêm antes da implementação. Uma tarefa de "testes" é commitada com seus testes marcados `[Ignore("pending Tn")]`; a tarefa de implementação remove o atributo e os testes devem passar.
- Comando de teste (batch): `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -quit`. Testes marcados `NeedsData` precisam da pasta de dados de origem e são ignorados com uma mensagem quando ela está ausente.
- Os caminhos são relativos a `Uninarok-client/Assets/Editor/RoImport/`, salvo quando escritos por completo. Nomes de classes e contratos estão em `plan.md` §4; não os redesenhe aqui. Se um spike (fase 0) mostrar que uma regra do plano está errada, pare e atualize `plan.md` primeiro com uma nota em Decisions.
- Scripts de spike são código descartável: apague-os quando a tarefa terminar. São o único código que pode imprimir ou inspecionar valores brutos; o código de produção nunca faz parsing de bytes GND (PLAN-0002 §1).
- O FR-8 (iluminação baked do terreno) **não é implementado** (decisão do responsável sobre a OQ-2); não há tarefas para ele.
- O FR-9 (gizmos do terreno) foi **removido** (responsável, plan D16); os gizmos de caminhabilidade são o FR-7 da SPEC-0005.
- Passos que precisam do editor em execução (cenas descartáveis, capturas de tela, Profiler) são feitos com o Unity MCP quando conectado; caso contrário, pelo responsável.
- Problemas não relacionados vão para `docs/specs/BACKLOG.md`, uma linha cada.

---

## Fase 0: Verificar antes de construir

- [x] **T0.1** Verifique os dados: liste os três mapas de referência de `0003-rsm-models/reference-models.md` §4 na pasta de origem (`<name>.gnd`, mais `.gat` e `.rsw` para specs posteriores), conte todos os `.gnd` e registre as contagens e qualquer arquivo ausente no PR. Confirme qual pasta da raiz de dados contém os arquivos de mapa (plan §2). (FR-6)
  *Done when:* todo arquivo de mapa de referência existe ou sua ausência está listada e acordada com o responsável; as contagens e a pasta estão no PR.
  *Resultado (2026-11-18):* os arquivos de mapa estão na raiz de dados, não em `map/` (responsável concordou, plan D11). Todos os nove arquivos presentes: prontera `.gnd` 3,334,150 B, `.gat` 2,446,094 B, `.rsw` 417,262 B; izlude 2,327,838 / 1,608,014 / 228,430 B; prt_fild08 5,272,734 / 3,200,014 / 219,402 B. O conjunto de dados tem 3 `.gnd`, 3 `.gat`, 3 `.rsw` no total; o maior mapa é prt_fild08.
- [x] **T0.2** Mapeie o GRF para os campos do arquivo (plan §4.1). Em um script de editor descartável, carregue cada mapa de referência pela classe `Gnd` do GRF e imprima o cabeçalho (versão, largura, altura, zoom), a lista de texturas e o primeiro e o último cubos. Compare-os com os valores brutos dos mesmos arquivos (alguns cubos e tiles, incluindo um com id de tile `-1` e um com id de tile `0`). Confirme que `BottomLeft`, `BottomRight`, `TopLeft`, `TopRight` são os cantos `H00`, `H10`, `H01`, `H11`, que as coordenadas do tile mapeiam para `Uv00`, `Uv10`, `Uv01`, `Uv11`, que a ordem dos cubos é `row * Width + column` em um mapa não quadrado, e quais membros do GRF são derivados e não devem ser usados. Escreva o resultado em `plan.md` §4.1 como uma tabela: uma linha por campo de `RoGnd` com o membro do GRF que o fornece. Registre a versão e o zoom de cada mapa de referência. (FR-4, FR-5)
  *Done when:* todo campo de `RoGnd` tem um membro do GRF, os membros derivados estão listados como não usados, as versões e os zooms dos três mapas estão registrados e a tabela está em `plan.md`.
  *Resultado (2026-11-18):* tabela no plan §4.1. O GRF é igual aos bytes brutos em todo campo de cabeçalho, textura, tile e cubo dos três mapas (zero diferenças); todos são versão 1.7, zoom 10. O script descartável rodou como snippet de editor pelo Unity MCP e não deixou arquivo.
- [x] **T0.3** Verifique a tabela de regras do plan §4.3. Em um script de editor descartável, construa malhas descartáveis de cada mapa de referência a partir dos valores do GRF mapeados em T0.2, usando as regras candidatas (diagonal `H10`–`H01`, parede voltada para o lado mais baixo, ordem de UV da parede como nos topos, `RowDirection`, inversão do eixo V), e compare-as com o visualizador de referência de cima e de lado, em um penhasco, uma área inclinada, uma lacuna e a borda do mapa. Para qualquer regra que difira, mude a regra (não o mapa) e repita. Verifique que a direção das linhas também corresponde ao posicionamento de pelo menos dois objetos RSW sobre o terreno (um modelo na beira de um penhasco e um modelo no canto do mapa). Registre em `plan.md` §4.3: o valor final de cada regra, a linha da tabela `RoGndRules` para as versões encontradas e "resultado por mapa" (corresponde, ou a diferença com sua razão). (FR-1, FR-2, FR-4)
  *Done when:* os três mapas de referência correspondem ao visualizador de referência em ambas as vistas para as regras finais, o penhasco tem o mesmo lado visível nas duas direções que o visualizador de referência, a tabela está em `plan.md`, o responsável viu as imagens de comparação e o script descartável foi apagado.
  *Resultado (2026-11-18):* o responsável comparou 13 capturas (três mapas inteiros de cima, o penhasco de izlude dos quatro lados, uma inclinação, lacunas, duas bordas) com o visualizador de referência: todas correspondem com as regras candidatas inalteradas. Regras, verificação da direção das linhas com RSW e resultado por mapa estão no plan §4.3. O spike rodou como snippets de editor em uma cena não salva; a cena e as capturas foram apagadas.

## Fase 1: Dados e leitor

- [x] **T1.1** Adicione `Core/Gnd/Data/`: `RoGnd`, `RoGndTile`, `RoGndCube` exatamente como no plan §4.1, mais um construtor exclusivo de testes `GndTestMaps` em `Assets/Tests/EditMode/RoImport/Gnd/` que cria mapas pequenos em código (plano 4 × 4, um degrau, uma rampa, um penhasco com lacuna, um mapa 5 × 3 e um 3 × 5 com padrão de altura assimétrico, um mapa com `Zoom = 5`, um mapa 40 × 33). Adicione os códigos de problema `GndBadIndex` e `UnsupportedGndVersion` a `RoIssueCode`. (FR-1, FR-4, FR-5)
  *Done when:* o projeto compila e um teste constrói cada mapa de exemplo e verifica sua largura, altura, contagem de cubos e contagem de tiles.
- [x] **T1.2** Adicione `RoGndReaderTests` (`NeedsData`, falhando, ignorados): os três mapas de referência lidos pelo GRF com as larguras e alturas de `reference-models.md` §4 e o zoom registrado em T0.2; o comprimento da tabela de cubos é igual a `Width · Height`; um índice de tile ou textura fora de sua tabela é reportado uma vez como `GndBadIndex` e tratado como nenhum; uma cópia truncada e um array vazio retornam false com um motivo e nunca lançam exceção. (FR-4, FR-5)
  *Done when:* os testes compilam e são ignorados com `pending T1.3`.
- [x] **T1.3** Implemente `Core/Formats/RoGndReader` usando os membros do GRF registrados em T0.2. Nenhum código de parsing próprio. O id de tile `-1` é nenhum, `0` é válido. (FR-4, FR-5)
  *Done when:* `[Ignore]` removido e `RoGndReaderTests` passam; uma busca textual não mostra uso adicionado de `BinaryReader` ou `BitConverter`.

## Fase 2: Espaço do mapa

- [x] **T2.1** Adicione `RoMapSpaceTests` (falhando, ignorados): posições de canto para colunas, linhas e alturas conhecidas; `Zoom = 5` dá cubos de 0.5 unidade Unity e `Zoom = 10` exatamente 1 unidade; as alturas mantêm sua própria escala por `RoSpace.Point`; `CentreOffsetRo`; `TryCubeAtUnity` faz ida e volta em todo canto e centro de um mapa não quadrado e falha fora dele; `CubeOfGatCell` é `/ 2`; `RowDirection` tem o valor registrado por T0.3. (FR-4, FR-5)
  *Done when:* os testes compilam e são ignorados com `pending T2.2`.
- [x] **T2.2** Implemente `Core/Gnd/Space/RoMapSpace` (plan §4.2) com a constante `RowDirection` de T0.3. (FR-4, FR-5)
  *Done when:* `[Ignore]` removido e `RoMapSpaceTests` passam.

## Fase 3: Superfícies

- [x] **T3.1** Adicione `RoGndSurfacesTests` e `RoGndNonSquareTests` (falhando, ignorados): um mapa plano tem só topos e nenhuma parede; um degrau tem exatamente uma parede por aresta diferente, com o tile do cubo dono; uma parede cujo tile é `-1` não produz nada; alturas iguais em uma ponta dão um triângulo, não um quad; um cubo com `TileUp = -1` é uma lacuna; o id de tile `0` é um tile válido; cubos de borda não leem vizinho fora da grade e não dão aviso; `H00` a `H11` caem nos cantos corretos da grade; em mapas 5 × 3 e 3 × 5 o cubo na coluna 4, linha 2 e seus vizinhos saem na posição e no tile esperados, e o antigo índice `column + row * height` falharia (guarda de regressão). (FR-1, FR-2, FR-4)
  *Done when:* os testes compilam e são ignorados com `pending T3.2`.
- [x] **T3.2** Implemente `Core/Gnd/Surfaces/RoGndRules` (valores de T0.3), `RoGndQuad` e `RoGndSurfaces.Enumerate` (plan §4.3). (FR-1, FR-2, FR-3)
  *Done when:* `[Ignore]` removido e os testes de T3.1 passam.

## Fase 4: Malhas

- [x] **T4.1** Adicione `RoGndCrackTests` e `RoGndWindingTests` (falhando, ignorados): para todo par de cubos vizinhos cujas alturas de canto compartilhado são iguais, as posições convertidas são idênticas bit a bit; as paredes encontram as arestas dos topos exatamente; a contagem de triângulos é igual a um oráculo escrito separadamente do construtor (`2 · tops + 2 · walls − degenerate`); nenhum par de triângulos tem conjuntos de vértices idênticos; todo triângulo de topo aponta para cima e toda parede aponta para seu lado mais baixo. (FR-1, FR-2, FR-3)
  *Done when:* os testes compilam e são ignorados com `pending T4.3`.
- [x] **T4.2** Adicione `RoGndNormalsTests` e `RoGndChunkTests` (falhando, ignorados; `RoGndUv2Tests` descartado junto com o segundo conjunto de UV, plan D6): terreno plano dá `up` em todo vértice, inclusive através das bordas de chunk; uma rampa dá um campo de normais contínuo sem salto nas bordas de cubo; topos com texturas diferentes compartilham a normal em um canto comum; um canto de topo de penhasco não é suavizado para o terreno mais baixo; as normais de parede são planas e paredes coplanares compartilham seus cantos comuns; a contagem de vértices é igual aos pares (posição, uv) distintos mais os vértices de aresta dura (plan D12); um mapa 40 × 33 dá 3 × 3 chunks com as faixas de cubos corretas, um quad pertence ao chunk de seu cubo, uma parede na borda de um chunk está no chunk de seu dono e encontra o topo do vizinho exatamente, os índices são de 16 bits, os submeshes são um por textura em ordem crescente; uma segunda construção dá os mesmos arrays. (FR-3, FR-6, FR-7)
  *Done when:* os testes compilam e são ignorados com `pending T4.3`.
- [x] **T4.3** Implemente `Core/Gnd/Mesh/RoGndChunker`, `RoGndMeshData` e `RoGndMeshBuilder` (plan §4.4): soldagem com a chave de vértice do PLAN-0003, normais ponderadas por ângulo em todo o mapa, paredes planas pela normal da face, winding invertido uma vez, origem do chunk. (FR-1, FR-2, FR-3, FR-6, FR-7)
  *Done when:* `[Ignore]` removido e os testes de T4.1 e T4.2 passam.

## Fase 5: Lado do editor

- [x] **T5.1** Adicione `RoGndWriterTests` e `RoGndIdempotencyTests` (falhando, ignorados): um mapa sintético converte para o prefab e as malhas de chunk nos caminhos do plan §3; o prefab tem uma raiz com o nome de seu arquivo (plan D14) sem transform próprio e um `Chunk_<cx>_<cz>` por chunk, com flags estáticas e recebimento de sombra ligado e projeção ligada; os materiais são os compartilhados do contexto; uma textura ausente dá o placeholder e um aviso nomeando a textura e o mapa; uma segunda conversão é `Skipped`; uma segunda conversão forçada deixa toda malha idêntica byte a byte e todo GUID inalterado; o prefab e uma cena que referencia uma malha de chunk mantêm suas referências; uma falha não deixa saída parcial. (FR-1, FR-6; SPEC-0002 FR-5, FR-16)
  *Done when:* os testes compilam e são ignorados com `pending T5.2`.
- [x] **T5.2** Implemente `Editor/Gnd/RoGndConverter`, `RoGndPrefabBuilder` e `RoGndOutputPaths`; adicione `RoJobKind.Ground`, a entrada em `RoConverterRegistry`, `RoImport.Ground(string)` e `RoImportContext.Ground(RoPath)`; a categoria de ledger `ground` lista o prefab e as malhas como saídas e os hashes das texturas como dependências. (FR-1, FR-6)
  *Done when:* `[Ignore]` removido e os testes de T5.1 passam.
- [x] **T5.3** Adicione o tipo `Ground` à janela e o menu `Tools/Ragnarok/Convert All Grounds` (`Enumerate("")`, extensão `.gnd`, plan D11). (FR-6)
  *Done when:* um terreno sintético converte pela janela e pelo menu, com progresso e cancelamento funcionando, como na fundação.
  *Resultado (2026-11-18):* `/` sozinho na lista de caminhos da janela nomeia a raiz de dados, e o menu lista todo `.gnd` ali (`RoImportJobsTests`). No editor (Unity MCP), com uma pasta de dados temporária contendo uma cópia de izlude e uma raiz de saída descartável, a lista da janela e a do menu deram cada uma o único trabalho `Ground izlude.gnd`; a execução com a barra de progresso o criou (90 chunks, 6.5 s), uma nova execução o ignorou, uma execução cancelada antes do trabalho não converteu nada. Os diálogos de confirmação do menu não foram clicados (são modais).

## Fase 6: (removida)

T6.1 a T6.4 (gizmos e seleção do terreno, FR-9) foram removidas pelo responsável em 2026-11-18: gizmos pertencem aos dados de caminhabilidade, FR-7 da SPEC-0005 (plan D16).

## Fase 7: Conjunto de dados completo

- [x] **T7.1** Adicione `RoGndReferenceTests` (`NeedsData`): cada mapa de referência converte sem falha; as contagens de chunks e triângulos são iguais a um oráculo calculado a partir da tabela lida pelo GRF; o maior mapa converte dentro do lote; um segundo lote ignora tudo; todo `.gnd` na pasta de origem é lido, com as falhas listadas por nome. (FR-1 a FR-6)
  *Done when:* os testes passam nos dados do responsável.
- [x] **T7.2** Execute **Convert All Grounds** no conjunto de dados completo. Registre o número convertido, avisos por código, falhas, o tempo total e as contagens de chunks e vértices do maior mapa. (FR-6)
  *Done when:* todo mapa converte ou sua falha é um problema listado, uma segunda execução ignora todos e os números estão no PR.
  *Resultado (2026-11-18):* executado no editor sobre a raiz de dados (3 `.gnd`: izlude, prontera, prt_fild08). Primeira execução 20.7 s: criados 3, falhas 0, avisos 0. Segunda execução 0.1 s: ignorados 3. Por mapa (chunks, vértices, triângulos, vértices do maior chunk, materiais distintos): izlude 90, 48,281, 40,674, 763, 20; prontera 130, 51,142, 56,996, 608, 11; prt_fild08 (o maior) 169, 84,886, 79,110, 695, 21. As saídas do terreno somam 18 MB; as malhas de chunk são objetos LFS sob a regra existente `Art/Imported/**/*.asset`.
- [x] **T7.3** Adicione as linhas LFS necessárias para as malhas de chunk se a regra `Art/Imported/**/*.asset` do PLAN-0002 ainda não as cobrir (verifique com `git check-attr`). (FR-6)
  *Done when:* uma malha de chunk convertida é reportada como LFS por `git check-attr`.
  *Resultado (2026-11-18):* nenhuma linha nova necessária. `git check-attr filter -- Uninarok-client/Assets/Art/Imported/map/prt_fild08/ground/chunk_0_0.asset` dá `filter: lfs` pela regra existente do `.gitattributes` `Uninarok-client/Assets/Art/Imported/**/*.asset`; `git lfs ls-files` lista todas as 389 malhas de chunk commitadas, e o blob commitado é um ponteiro LFS.

## Fase 8: Verificar e encerrar

- [x] **T8.6** Dê ao terreno suas próprias texturas e materiais Clamp (plan §4.5, D17): `RoOutputPaths.GroundTexture`, `ctx.GroundTexture` com o ledger `groundtexture`, `RoMaterialKey.Ground`, a fábrica construindo materiais de terreno sobre texturas de terreno e recusando uma chave de terreno para um modelo, o conversor de terreno em chaves de terreno com versão de regras 2. Testes primeiro. (FR-6)
  *Done when:* os testes mostram um material de terreno chamado `__opaque_ground` sobre um `__ground.png` Clamp, um modelo e um terreno que compartilham uma textura recebem materiais e texturas diferentes (a do modelo ainda Repeat), uma chave de terreno pedida por um modelo falha, e os testes de GND, material, textura e RSM passam.
  *Resultado (2026-11-18):* os quatro novos testes falharam primeiro (sem textura Clamp, sem recusa), depois passam. EditMode: RoGndWriterTests 13/13, RoMaterialKey, RoMaterial, RoTextureConverter, RoPlaceholders, RoOutputPaths, RoArchitecture, RoImportJobs 91/91, RoImportContext, RsmWriter, RoBatch, RoImportSmoke 28/28, RoIdempotency, RoDeterminism, RsmIdempotency 10/10, RoGndIdempotency 3/3, os outros testes de GND 77/77. Nenhum aviso de compilador no Editor.log.
- [x] **T8.7** Reconverta os três terrenos de referência com T8.6, remova as saídas que T7.2 criou e que nada mais usa (`texture/*.png` e `*__opaque.mat` exclusivos do terreno e suas entradas de ledger), e refaça a captura da vista do penhasco de T8.2. (FR-6)
  *Done when:* o terreno de cada mapa usa só texturas `__ground` e materiais `_ground`, o modelo da torre do relógio ainda usa `pron-ctwr4__opaque.mat`, nenhum arquivo removido ainda é referenciado, e a vista do penhasco não mostra linhas de luz nas fileiras de tiles.
  *Resultado (2026-11-18):* `RoImport.Run` nos três terrenos: Updated 3, 0 avisos, 9.7 s; uma segunda execução Skipped 3 em 0.2 s. prontera usa 11, izlude 20 e prt_fild08 21 materiais, todos `_ground` sobre `__ground.png` Clamp. Os 35 materiais antigos e 35 texturas antigas (todos adicionados por T7.2, nenhum referenciado por mais nada) foram apagados com suas 35 + 35 entradas de ledger; nenhum prefab, cena, material ou asset referencia um GUID removido. `pron-ctwr4` nunca esteve entre eles: o arquivo de prontera o lista mas nenhum tile o desenha, então o modelo da torre do relógio mantém `pron-ctwr4__opaque.mat` intocado. Vistas do penhasco e rasante refeitas (`Screenshots/gnd-t8/t87_*`): sem linhas de luz nas fileiras de tiles.
- [x] **T8.1** Verificação visual dos três mapas de referência contra o visualizador de referência, de cima e de lado, incluindo um penhasco, uma lacuna, terreno inclinado e a borda; prontera e izlude não estão rotacionados nem espelhados. (FR-1, FR-2, FR-4)
  *Done when:* as capturas estão no PR e cada caso está marcado como correspondente.
  *Resultado (2026-11-18):* o responsável comparou as capturas com o GRF Editor e elas correspondem: mapas inteiros de cima, norte para cima (`t81_*_top`), o penhasco de izlude no cubo 99,102 dos quatro lados, a inclinação de izlude no cubo 23,76, a lacuna de prontera no cubo 45,89, e as bordas oeste e sul de prt_fild08. prontera e izlude não estão rotacionados nem espelhados. As capturas ficam locais, não commitadas (responsável, 2026-11-18; não há PR), em `Uninarok-client/Screenshots/gnd-t8/`.
- [x] **T8.2** Verificação de emendas e iluminação: vistas de cima e de lado não mostram vazamento de luz ao longo das bordas de cubo e de chunk; com uma luz direcional em tempo real e sombras, uma área plana é iluminada uniformemente, uma inclinação mostra um gradiente suave, e o terreno projeta e recebe sombras em tempo real. (FR-3, FR-7)
  *Done when:* as capturas estão no PR e cada caso está marcado como correspondente.
  *Resultado (2026-11-18):* sem frestas: o fundo magenta não aparece em lugar nenhum, inclusive no canto de chunk em izlude cubo 112,16 e em uma vista rasante (`t82_*`). O terreno projeta e recebe sombras em tempo real (`t82_izlude_shadow_probe_flat`, `t82_izlude_cliff_shadow`); as inclinações sombreiam suavemente com sol baixo (`t82_prt_fild08_slopes_low_sun`). As linhas de luz ao longo das fileiras de tiles vinham do wrap Repeat nas bordas do tile em v = 0 ou 1 (capturas A/B em `texfilter/`); corrigido por T8.6 e T8.7 (D17), refeito como `t87_*`. O GRF Editor mostra as mesmas linhas, mais fracas. As capturas ficam locais, não commitadas (responsável, 2026-11-18; não há PR), em `Uninarok-client/Screenshots/gnd-t8/`.
- [x] **T8.3** Verificação de culling: com a câmera da cena afastada de uma região do maior mapa, a janela de estatísticas mostra seus chunks não mais desenhados, e a contagem de materiais é igual às texturas distintas usadas. (FR-6)
  *Done when:* capturas de antes e depois com os números estão no PR.
  *Resultado (2026-11-18):* chunks dentro do frustum da câmera em prt_fild08 (teste de culling da Unity): mapa inteiro à vista 169/169, câmera dentro olhando para nordeste 75/169, câmera no canto olhando para fora 4/169 (`t83_*`). Os materiais são iguais às texturas distintas desenhadas: prontera 11 (12 no arquivo, `pron-ctwr4` não usada), izlude 20 (21 no arquivo), prt_fild08 21 (21), inalterados após T8.7. As capturas ficam locais, não commitadas (responsável, 2026-11-18; não há PR), em `Uninarok-client/Screenshots/gnd-t8/`.
- [x] **T8.4** Apague `GNDImporter.cs` (e seu `.meta`) e as partes de `UtilExtensions.cs` que só o importador GND usava, e o arquivo inteiro se mais nada o usa (um resultado de busca é colado, os usuários restantes nomeados para PLAN-0005 e PLAN-0006). Atualize `plan.md` §7 se a lista de importadores antigos restantes mudar. (FR-4)
  *Done when:* o projeto compila sem referência às classes apagadas e `RoArchitectureTests` (TASKS-0002 T7.2) ainda passam.
  *Resultado (2026-11-18):* `grep -rn "ToVector3NegativeY\|\.ToVector3()\|UtilExtensions" --include=*.cs Uninarok-client/Assets` encontra apenas três linhas comentadas em `RsmImpoter.cs` (120, 121, 159): `GNDImporter.cs` nunca usou os helpers e nenhum outro arquivo usa, então tanto `GNDImporter.cs` quanto `UtilExtensions.cs` (com seus `.meta`) são apagados. Usuários restantes para PLAN-0005 e PLAN-0006: nenhum. Nenhuma classe chamada `GNDImporter` ou `UtilExtensions` é carregada; `RoArchitectureTests` 11/11; nenhum aviso ou erro de compilador no Editor.log. O plan §7 lista os importadores antigos que ainda restam.
- [x] **T8.5** Encerramento: verifique cada FR da spec contra os testes e a evidência manual; defina o status de `spec.md`, `plan.md` e `tasks.md` como `Implemented`; mova as sobras para `docs/specs/BACKLOG.md`.
  *Done when:* a tabela de rastreabilidade do plano tem um teste aprovado ou evidência registrada para cada FR-1 a FR-7, o FR-8 está listado como não implementado e o FR-9 como removido por decisão do responsável, e as sobras estão em `BACKLOG.md`.
  *Resultado (2026-11-18):* o plan §10 lista os testes aprovados e a evidência manual para FR-1 a FR-7; FR-8 não implementado, FR-9 removido. Últimas execuções: testes GND 98/98 (`RoGndReferenceTests` 5/5 após T8.6), testes de material, textura, contexto, writer RSM e arquitetura passando, nenhum aviso de compilador. Spec, plan e tasks definidos como Implemented. Sobras em `BACKLOG.md`: versões de GND diferentes de 1.7 e a execução completa de Convert All Grounds, um mapa real com zoom não padrão; a linha do importador RSM antigo não espera mais por `UtilExtensions.cs`.

---

## Verificação de cobertura (FR → tarefas)

| FR | Tarefas |
|---|---|
| FR-1 | T0.3, T1.1, T3.1, T3.2, T4.1, T4.3, T5.1, T5.2, T7.1, T8.1 |
| FR-2 | T0.3, T3.1, T3.2, T4.1, T4.3, T7.1, T8.1 |
| FR-3 | T3.2, T4.1, T4.2, T4.3, T7.1, T8.2 |
| FR-4 | T0.2, T0.3, T1.1, T1.2, T1.3, T2.1, T2.2, T3.1, T7.1, T8.1, T8.4 |
| FR-5 | T0.2, T1.1, T1.2, T1.3, T2.1, T2.2, T7.1 |
| FR-6 | T0.1, T4.2, T4.3, T5.1, T5.2, T5.3, T7.1, T7.2, T7.3, T8.3, T8.6, T8.7 |
| FR-7 | T4.2, T4.3, T7.1, T8.2 |
| FR-8 | Não implementado (decisão do responsável, OQ-2) |
| FR-9 | Removido (responsável, plan D16; SPEC-0005 FR-7) |
