# PLAN-0004: Terreno GND

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0004) |
| **Status** | Implemented |
| **Público** | Arquitetos, desenvolvedores sêniores, agentes de IA |

> Este arquivo define **como**. Os IDs de requisito (`FR-n`) referem-se a `spec.md`. As regras compartilhadas (caminhos, unidades e eixos, texturas, materiais, ledger, resultados, lote) vêm do [PLAN-0002](../0002-ro-import-foundation/plan.md) e são usadas aqui, não repetidas. Os mapas de referência estão em [`../0003-rsm-models/reference-models.md`](../0003-rsm-models/reference-models.md) §4.

## 1. Restrições e premissas

- O código fica nos assemblies de editor do PLAN-0002 em `Core/Gnd/`, `Core/Formats/` (adaptador) e `Editor/Gnd/`; somente na thread principal.
- **Os arquivos GND são lidos pela biblioteca GRF** (a classe `Gnd` de `GRF.dll`) por um único adaptador, `RoGndReader`, em `Core/Formats/`. Nenhum código nosso faz parsing de bytes GND (PLAN-0002 §1). Depois do adaptador, tudo trabalha sobre nosso próprio tipo de dados `RoGnd` (§4.1), de modo que toda regra é testável sem a biblioteca e sem arquivos de dados.
- Os membros do GRF que o importador antigo usava são `Header.Width`, `Header.Height`, `Header.ProportionRatio`, `Textures`, `Tiles` (`TextureIndex`, `TexCoords[0..3]`) e `Cubes` (`BottomLeft`, `BottomRight`, `TopLeft`, `TopRight`, `TileUp`, `TileFront`, `TileSide`); o GRF também tem membros de lightmap e de cor de tile, que não são lidos (nada é baked, veja abaixo). O mapeamento de cada um para um campo do arquivo é verificado pela tarefa T0.2 antes de qualquer regra depender dele.
- Os fatos do formato usados aqui vêm do documento comunitário do GND (`rdw-archive/RagnarokFileFormats`, `GND.MD`, que o responsável nomeou como a referência para toda dúvida sobre GND) e do importador antigo: os cubos são armazenados começando pela linha de baixo (sul) e da esquerda (oeste) para a direita, como os pixels de um bitmap, então o índice é `row * width + column`; cada cubo tem quatro alturas de canto (inferior esquerdo, inferior direito, superior esquerdo, superior direito) e três ids de superfície, **topo**, **parede norte** e **parede leste**; os lados sul, oeste e inferior de um cubo vêm das superfícies de seus vizinhos; uma superfície é um tile com quatro pares de coordenadas de textura; um id de superfície `-1` significa nenhuma; cada superfície tem duas células GAT de largura. Os pontos que esse documento deixa em aberto (§4.3, §4.2) são verificados por T0.3.
- As regras compartilhadas do espaço do mapa (cubo para mundo, deslocamento do centro, direção das linhas) são definidas uma vez aqui, em `RoMapSpace` (§4.2), e usadas pelo PLAN-0005 (GAT) e pelo PLAN-0006 (RSW).
- As saídas são escritas por `RoAssetWriter`, no lugar, pertencentes à categoria de ledger `ground` (PLAN-0002 §4.7, §4.8). Os materiais vêm de `RoMaterialFactory` (PLAN-0002 §4.6).
- A OQ-2 da spec foi **respondida pelo responsável: nada é baked, usam-se a iluminação e as sombras em tempo real da Unity**. O FR-8 (a iluminação baked do terreno no arquivo) portanto não é implementado; os membros de lightmap do arquivo são ignorados.

## 2. Arquitetura

Atende FR-1, FR-2, FR-3, FR-6.

```
   x.gnd ──(IRoSource)──> bytes
                             │
                   RoGndReader (adaptador GRF)                     Core/Formats
                             │
                             ▼
                   RoGnd  (nossos dados: cabeçalho, tiles, cubos)  Core/Gnd
                             │
      ┌──────────────────────┼───────────────────────────────┐
      ▼                      ▼                               ▼
  RoMapSpace            RoGndSurfaces                   RoGndChunker
  (cubo ↔ mundo)        (topos, paredes: quads)         (16 x 16 cubos por chunk)
      └──────────────────────┴──────────────┬────────────────┘
                                            ▼
                         RoGndMeshBuilder  (vértices, uv, normais, submeshes)
                                            │  arrays simples
                                            ▼
                    RoGndConverter  (Editor/Gnd: ctx, materiais, malhas, prefab, ledger)
                    malhas ── prefab do terreno
```

Fluxo de dados para um pedido `RoImport.Ground("prontera")` (o terreno do mapa chamado `prontera`, origem `prontera.gnd`; os arquivos de mapa ficam diretamente na raiz de dados, como no cliente original, confirmado por T0.1, veja D11):

1. Verificação do ledger (hash da origem, versão das regras, dependências de textura): atual → `Skipped`.
2. Leitura pelo GRF para `RoGnd`; uma falha é um problema `CorruptFile` e nenhuma saída.
3. Construir a lista de quads de topo e de parede a partir da grade de cubos (§4.3), calcular normais soldadas em todo o mapa, cortar o mapa em chunks e construir uma malha por chunk (§4.4).
4. Resolver cada textura por `ctx.Texture` e seu material por `ctx.Material` (compartilhado por textura, FR-6).
5. Escrever as malhas de chunk, construir e salvar o prefab `Ground`, registrar saídas e dependências no ledger.

Como as normais e as posições de canto são calculadas no mapa inteiro e só depois cortadas em chunks, uma borda de chunk nunca pode abrir uma fresta nem uma emenda de iluminação (FR-3, FR-7).

## 3. Assemblies e layout de arquivos

Atende FR-6.

| Caminho (sob `Assets/Editor/RoImport/`) | Conteúdo | Assembly |
|---|---|---|
| `Core/Formats/RoGndReader.cs` | adaptador: GRF `Gnd` → `RoGnd` (o único código GND que toca tipos do GRF) | `Uninarok.RoImport.Core` |
| `Core/Gnd/Data/` | `RoGnd`, `RoGndTile`, `RoGndCube` | Core |
| `Core/Gnd/Space/` | `RoMapSpace` (compartilhado com PLAN-0005 e PLAN-0006) | Core |
| `Core/Gnd/Surfaces/` | `RoGndRules`, `RoGndSurfaces`, `RoGndQuad` | Core |
| `Core/Gnd/Mesh/` | `RoGndChunker`, `RoGndMeshBuilder`, `RoGndMeshData` | Core |
| `Editor/Gnd/` | `RoGndConverter` (`IRoConverter`), `RoGndPrefabBuilder`, `RoGndOutputPaths` | `Uninarok.RoImport.Editor` |
| `Assets/Tests/EditMode/RoImport/Gnd/` | testes; mapas sintéticos construídos em código | `Uninarok.RoImport.Tests` |

Caminhos de saída (por `RoOutputPaths.Mirror`, PLAN-0002 §4.5), para uma origem `<name>.gnd` na raiz de dados (a saída mantém a pasta `map/<name>/`, construída a partir do nome do mapa, D11):

| Saída | Caminho |
|---|---|
| Prefab do terreno | `Art/Imported/map/<name>/<name>_ground.prefab` (raiz com o nome do arquivo, `<name>_ground`, D14; um filho `Chunk_<cx>_<cz>` por chunk) |
| Malha de chunk | `Art/Imported/map/<name>/ground/chunk_<cx>_<cz>.asset` |

## 4. Contratos dos componentes

### 4.1 Leitura: `RoGndReader` e o tipo de dados `RoGnd`

Atende FR-4, FR-5.

```csharp
public sealed class RoGnd
{
    public int VersionMajor, VersionMinor;
    public int Width, Height;                      // cubos ao longo de x e ao longo das linhas; do cabeçalho, nunca assumidos iguais
    public float Zoom;                             // aresta do cubo em unidades Ragnarok (ProportionRatio; 10 para os mapas de referência)
    public IReadOnlyList<string> Textures;         // como armazenadas, relativas a texture/
    public IReadOnlyList<RoGndTile> Tiles;
    public IReadOnlyList<RoGndCube> Cubes;         // Width * Height entradas, índice = row * Width + column
}
public readonly struct RoGndTile { public Vector2 Uv00, Uv10, Uv01, Uv11; public int Texture; }
public readonly struct RoGndCube { public float H00, H10, H01, H11; public int TileUp, TileFront, TileSide; }   // -1 = nenhum
public static class RoGndReader { public static bool TryRead(RoPath path, byte[] bytes, RoReport report, out RoGnd gnd, out string reason); }   // report pode ser null (D13)
```

- Os nomes seguem a grade: `H00` é o canto na coluna baixa e linha baixa, `H10` a próxima coluna, `H01` a próxima linha, `H11` ambas. O documento do formato nomeia esses cantos inferior esquerdo (sudoeste), inferior direito, superior esquerdo e superior direito (nordeste), então `BottomLeft`, `BottomRight`, `TopLeft`, `TopRight` do GRF mapeiam para `H00`, `H10`, `H01`, `H11`; as coordenadas do tile são armazenadas na mesma ordem (todos os valores U, depois todos os valores V: inferior esquerdo, inferior direito, superior esquerdo, superior direito) e vão para `Uv00`, `Uv10`, `Uv01`, `Uv11`. T0.2 confirma ambos contra valores brutos de cabeçalho e de cubo. As alturas estão em unidades Ragnarok, **não convertidas** (Y aponta para baixo, então um terreno mais alto tem um número menor).
- `Width` e `Height` vêm do cabeçalho, e todo índice é `row * Width + column`. O importador antigo usava `rightCubeIndex + z * height` para o vizinho, o que só está correto em mapas quadrados; essa expressão não existe no código novo, e a contagem de linhas/colunas é coberta por testes em mapas não quadrados (FR-4).
- O id de tile `-1` significa nenhum; `0` é um tile válido. Toda comparação é `>= 0`.
- Um índice de tile ou de textura fora de sua tabela é reportado como `GndBadIndex` uma vez por mapa (com uma contagem) no `report` passado a `TryRead`, e tratado como nenhum: o id de tile do cubo vira `-1`, o índice de textura do tile vira `-1` (D13).
- O adaptador nunca lança exceção; uma leitura rejeitada retorna `false` com o motivo do GRF.
- **Versões.** O formato tem arquivos sem versão, 1.5, 1.7, 1.8 e 1.9; eles diferem nas partes de lightmap e de água, que este plano não usa, então as regras de geometria são as mesmas para todos. Uma versão que o GRF não consegue ler é reportada uma vez como `UnsupportedGndVersion` (§4.6). Os campos de cubo e de tile das versões que os dados usam são verificados em T0.1/T0.2. O eixo V das coordenadas de textura do arquivo aponta para baixo; a conversão para o espaço de textura da Unity é a do PLAN-0002 §4.4 e é verificada por T0.3.
- **Verificação do mapeamento (T0.2, concluída em 2026-11-18).** Um script descartável leu cada mapa de referência pelo GRF (`new Gnd((MultiType)bytes)`) e, separadamente, decodificou os bytes brutos do mesmo arquivo seguindo `GND.MD`. Todo valor de cabeçalho, nome de textura, tile (`TextureIndex`, os quatro pares de coordenadas) e cubo (quatro alturas, três ids de tile) é igual nos dois: prontera 30,576 cubos e 28,511 tiles, izlude 20,100 e 20,358, prt_fild08 40,000 e 39,596, zero diferenças. Os cubos estão na ordem do arquivo, então `Cubes[i]` é o cubo `i` do arquivo, e o próprio indexador do GRF `gnd[column, row]` é `Cubes[row * Width + column]` nos dois mapas não quadrados. Qual canto da grade e qual direção cada slot ocupa no terreno é uma questão de geometria, verificada por T0.3.

  | Campo de `RoGnd` | Membro do GRF | Campo bruto do arquivo (`GND.MD`) |
  |---|---|---|
  | `VersionMajor`, `VersionMinor` | `Header.MajorVersion`, `Header.MinorVersion` | bytes 4 e 5 após `GRGN` |
  | `Width`, `Height` | `Header.Width`, `Header.Height` | `int32` largura, `int32` altura |
  | `Zoom` | `Header.ProportionRatio` | `float` zoom |
  | `Textures[i]` | `Textures[i]` (strings; lidas com `EncodingService.DisplayEncoding = Korean`, como `RoRsmReader` faz, PLAN-0003 D9) | nomes de textura, `TexturePathSize` (80) bytes cada, CP949 |
  | `Tiles[i].Texture` | `Tiles[i].TextureIndex` (`short`) | `int16` id de textura |
  | `Tiles[i].Uv00`, `Uv10`, `Uv01`, `Uv11` | `Tiles[i].TexCoords[0]`, `[1]`, `[2]`, `[3]` (`X` = u, `Y` = v) | `u[0..3]` depois `v[0..3]`: inferior esquerdo, inferior direito, superior esquerdo, superior direito |
  | `Cubes[i].H00`, `H10`, `H01`, `H11` | `Cubes[i].BottomLeft`, `BottomRight`, `TopLeft`, `TopRight` | alturas `[0]`, `[1]`, `[2]`, `[3]` |
  | `Cubes[i].TileUp`, `TileFront`, `TileSide` | `Cubes[i].TileUp`, `TileFront`, `TileSide` | `int32` ids de superfície topo, norte, leste (versão 1.6 e posteriores; `int16` antes) |

  **Não usados** (derivados, só de layout ou de iluminação): `Header.Version`, `Header.Magic`, `Header.BuildNumber`, `Header.UnknownData`, `Header.HexVersionFormat`, `Header.TextureCount`, `Header.TexturePathSize`; `Gnd.TexturesPath` (a mesma lista que `Textures`), `Gnd[column, row]` e `Cube[k]` (indexadores sobre os mesmos dados), `Cube.Average` (calculado); `Gnd.LightmapWidth`, `LightmapHeight`, `LightmapSizeCell`, `PerCell`, `Lightmaps`, `Tile.LightmapIndex`, `Tile.TileColor` (iluminação baked, FR-8 não implementado); `Gnd.Water` (água é um não objetivo); `Gnd.LoadedPath`; os tipos `UnsafeGnd`, `UCube` e `UTile`.

  **Mapas de referência:**

  | Mapa | Versão | Largura × Altura | Zoom | Texturas | Tiles | Ids de tile `-1` / `0` / fora do intervalo |
  |---|---|---|---|---|---|---|
  | prontera | 1.7 | 156 × 196 | 10 | 12 | 28,511 | 63,217 / 1 / 0 |
  | izlude | 1.7 | 134 × 150 | 10 | 21 | 20,358 | 39,942 / 1 / 0 |
  | prt_fild08 | 1.7 | 200 × 200 | 10 | 21 | 39,596 | 80,404 / 1 / 0 |

  Os três são versão 1.7, então a primeira linha de `RoGndRules` é 1.7. O tile `0` é usado por cubos reais (por exemplo, o cubo 0 de prt_fild08 tem topo 0, norte 1, leste 2), o que confirma que `0` é um tile válido. O índice de textura de todo tile está dentro da tabela de texturas. Exemplos mantidos para os testes do leitor: o cubo 0 de izlude é `H = (59, 59, 59, 60.05)`, topo 0, e o cubo 132 (coluna 132, linha 0) é `H = (59, 59, 61.1, 60.05)`, topo 132, norte 133; o tile 20100 de prt_fild08 tem `u = (1, 0, 1, 0)`, `v = (1, 1, 0, 0)`, textura 0.

### 4.2 Espaço do mapa: `RoMapSpace` (contrato compartilhado)

Atende FR-4, FR-5. Também usado pelo PLAN-0005 e pelo PLAN-0006.

```csharp
public readonly struct RoMapSpace
{
    public RoMapSpace(int width, int height, float zoom);
    public int Width { get; } public int Height { get; } public float Zoom { get; }          // cubos, cubos, unidades RO
    public Vector3 CornerRo(int column, int row, float roHeight);                            // posição no espaço RO do canto da grade (column, row)
    public Vector3 CornerUnity(int column, int row, float roHeight);                         // RoSpace.Point(CornerRo(...))
    public Vector3 CentreOffsetRo { get; }                                                   // (Width * Zoom / 2, 0, Height * Zoom / 2)
    public Vector3 FromRswRo(Vector3 rswPosition);                                           // posição RSW (relativa ao centro) → espaço de mapa RO
    public bool TryCubeAtUnity(Vector3 unityPosition, out int column, out int row);
    public static (int cubeColumn, int cubeRow) CubeOfGatCell(int gatColumn, int gatRow);   // GAT tem o dobro da resolução: célula / 2
}
```

- `CornerRo(column, row, h) = (column · Zoom, h, row · Zoom · RowSign)` onde `RowSign` é `+1` ou `-1` e é uma constante, `RoMapSpace.RowDirection`. O documento do formato diz apenas que a linha 0 é a borda sul e que as linhas crescem para o norte; qual eixo do Ragnarok é esse, ele não diz, então a constante é **verificada por T0.3** contra o visualizador de referência e contra o posicionamento de objetos RSW no PLAN-0006 (o importador antigo assumia um índice de linha simples; os dados decidem). Todo o resto (células GAT, posições RSW, gizmos, seleção) deriva dessa única função.
- A aresta do cubo é o `Zoom` tomado do cabeçalho, não uma constante (FR-5): um mapa sintético com `Zoom = 5` gera cubos de 0.5 unidade Unity; as alturas mantêm sua própria escala (`RoSpace.Point`), de modo que um cubo de terreno de zoom padrão tem exatamente 1 unidade de largura, como o FR-7 da SPEC-0002 exige.
- `CentreOffsetRo` é a translação a que as posições RSW são relativas; o PLAN-0006 usa `FromRswRo` e o verifica na amostra de contato com o terreno.
- `RoMapSpace` é puro e recebe apenas números, de modo que o PLAN-0005 e o PLAN-0006 testam diretamente contra ele.

### 4.3 Superfícies: `RoGndRules`, `RoGndSurfaces`

Atende FR-1, FR-2, FR-3.

```csharp
public enum RoGndFace { Top, FrontWall, SideWall }
public readonly struct RoGndQuad { public RoGndFace Face; public int Column, Row; public int Tile; public Vector3 P00, P10, P01, P11; /* espaço RO */ }
public static class RoGndSurfaces { public static IEnumerable<RoGndQuad> Enumerate(RoGnd gnd, RoGndRules rules, RoReport report); }
```

- **Topo (FR-1).** Um cubo com `TileUp >= 0` produz um quad cujos cantos são as quatro alturas do cubo nos quatro cantos da grade; as quatro coordenadas de textura do tile vão para os cantos correspondentes (`Uv00` para o canto `H00`, e assim por diante). Um cubo com `TileUp < 0` não produz nada: uma lacuna visível (FR-1).
- **Parede frontal (a parede norte do arquivo).** Um cubo com `TileFront >= 0` e um cubo na linha seguinte produz uma parede na aresta de linha compartilhada, de `H01`/`H11` deste cubo (sua aresta na linha seguinte) até `H00`/`H10` do cubo da linha seguinte (sua aresta nesta linha). A parede pertence ao cubo que carrega `TileFront` e usa esse tile (FR-2).
- **Parede lateral (a parede leste do arquivo).** Um cubo com `TileSide >= 0` e um cubo na coluna seguinte produz uma parede na aresta de coluna compartilhada, de `H10`/`H11` deste cubo até `H00`/`H01` do cubo da coluna seguinte, com o tile `TileSide` deste cubo.
- **Somente onde as alturas diferem (FR-2).** O documento do formato diz que o cliente desenha uma parede somente quando o vizinho é mais alto ou mais baixo e a superfície tem textura; então uma parede é emitida somente se as alturas diferirem na aresta compartilhada em mais de `Epsilon` (0.0001 unidades Ragnarok) em uma ponta ou em ambas. Quando são iguais em uma ponta, o quad degenera em um triângulo: o triângulo de área zero não é emitido. Nenhuma parede é emitida quando seu tile é `-1`.
- **Bordas (FR-2).** A última linha não tem vizinho frontal e a última coluna não tem vizinho lateral; essas paredes são puladas sem ler fora da grade e sem aviso (uma condição esperada).
- **A tabela de regras `RoGndRules`** guarda as escolhas que os dados devem confirmar (T0.3), cada uma como uma constante nomeada:
  1. a diagonal que divide um quad de topo em dois triângulos (o documento do formato diz que o cliente original conecta o canto inferior direito ao canto superior esquerdo, e que a outra diagonal dá defeitos em inclinações: então a candidata é `H10`–`H01`, **não** a `H00`–`H11` que o importador antigo usava; T0.3 confirma isso em uma área inclinada),
  2. para que lado uma parede aponta (candidata: para o lado cujo terreno é mais baixo, de modo que a face externa de um penhasco seja visível e a de trás seja descartada),
  3. a ordem dos cantos de UV do tile para paredes (candidata: como para topos),
  4. `RowDirection` (§4.2).
  Uma mudança de regras toca este único lugar e os testes que a fixam; nunca toca a estrutura do construtor.
- **Regras verificadas (T0.3, 2026-11-18).** Um script descartável construiu malhas descartáveis dos três mapas de referência a partir dos valores do GRF do §4.1 com as regras candidatas; o responsável as comparou com o visualizador de referência (mapas inteiros de cima, o penhasco de izlude no cubo 99,102 dos quatro lados, a inclinação de izlude no cubo 23,76, as lacunas de prontera no cubo 45,89, e as bordas oeste e sul de prt_fild08) e **todas correspondem**. Valores finais, linha `1.7` de `RoGndRules` (a única versão nos dados):

  | Regra | Valor |
  |---|---|
  | Diagonal do topo | `H10`–`H01`: triângulos `(00, 10, 01)` e `(10, 11, 01)` |
  | Face da parede | para o lado cuja aresta é mais baixa, comparando a soma das duas alturas das pontas da aresta deste cubo com a do vizinho (o Y do Ragnarok aponta para baixo, então a soma maior é a mais baixa); a de trás é descartada |
  | Ordem de UV da parede | como para topos, `Uv00` e `Uv10` na aresta deste cubo (coluna ou linha baixa primeiro), `Uv01` e `Uv11` na aresta do vizinho: parede frontal `Uv00`→ este `H01`, `Uv10`→ este `H11`, `Uv01`→ próximo `H00`, `Uv11`→ próximo `H10`; parede lateral `Uv00`→ este `H10`, `Uv10`→ este `H11`, `Uv01`→ próximo `H00`, `Uv11`→ próximo `H01` |
  | `RowDirection` | `+1`: `CornerRo(column, row, h) = (column · Zoom, h, row · Zoom)` |
  | Eixo V | o UV da Unity é `(u, 1 − v)`, como para RSM (PLAN-0003 §4.6), com as texturas armazenadas pela Unity começando pela linha de baixo |

  **Direção das linhas contra objetos RSW.** Todo modelo de cada RSW foi colocado sobre o terreno com cada uma das quatro escolhas de sinal para x e z, e a altura do terreno sob ele foi comparada com sua própria altura. Somente `column = (x + Width · Zoom / 2) / Zoom`, `row = (z + Height · Zoom / 2) / Zoom` (sem mudança de sinal, então `FromRswRo` soma `CentreOffsetRo`) coloca os modelos no terreno: prontera 87.6 % de 1,303 modelos dentro de 1 unidade (melhor outra escolha 84.7 %, a cidade é quase plana), prt_fild08 76.8 % de 570 (melhor outra 45.1 %), izlude 40.9 % de 552 (melhor outra 25.5 %; pontes, o dirigível e a arena não estão no terreno). O PLAN-0006 ainda verifica `FromRswRo` em suas próprias amostras.

  **Resultado por mapa:** prontera 28,498 topos, 0 paredes (o terreno é plano; suas paredes são modelos), 2 lacunas fechadas visíveis como buracos; izlude 20,100 topos, 244 paredes; prt_fild08 39,206 topos, 355 paredes, incluindo a saia escura `BACKSIDE` ao longo das bordas sul e oeste. Todos correspondem ao visualizador de referência.
- **Sem sobreposições e sem frestas (FR-3).** Todo quad toma as posições de seus cantos de uma só função (`RoMapSpace.CornerUnity` com a altura do cubo que é dono do canto), então o mesmo canto sempre gera o mesmo padrão de bits: dois quads que compartilham uma altura de canto compartilham a posição exata do vértice. As paredes tomam sua aresta superior do cubo dono e sua aresta inferior do vizinho, de modo que encontram ambos os topos exatamente. Existem apenas quads de topo e de parede; nenhuma outra face é criada, então nenhuma face é duplicada. A contagem esperada de triângulos é portanto `2 · (cubos com TileUp ≥ 0) + 2 · (paredes que passam no teste de altura)` menos os triângulos degenerados, e os testes a verificam contra um oráculo escrito separadamente do construtor.

### 4.4 Malhas: `RoGndChunker`, `RoGndMeshBuilder`

Atende FR-3, FR-6, FR-7.

```csharp
public sealed class RoGndMeshData
{
    public int ChunkColumn, ChunkRow;
    public Vector3[] Positions; public Vector3[] Normals; public Vector2[] Uvs;   // espaço Unity, origem local do chunk (sem segundo conjunto de UV, D6)
    public IReadOnlyList<RoGndSubmesh> Submeshes;                       // um por textura usada no chunk, índice de textura crescente
    public Vector3 Origin;                                              // posição do objeto do chunk, espaço Unity
}
public sealed class RoGndSubmesh { public int Texture; public int[] Triangles; }
public static class RoGndMeshBuilder
{
    public const int ChunkSize = 16;                                    // cubos por aresta de chunk
    public static IReadOnlyList<RoGndMeshData> Build(RoGnd gnd, RoGndRules rules, RoReport report);
}
```

- **Chunks (FR-6).** O mapa é cortado em blocos de `ChunkSize` × `ChunkSize` cubos; um quad pertence ao chunk de seu cubo (uma parede pertence ao chunk de seu cubo dono). Um mapa 200 × 200 tem no máximo 169 chunks. Cada chunk é uma malha, um renderer e um objeto, de modo que o frustum culling da Unity ignora chunks fora de vista (FR-6), e a contagem de vértices por chunk (no máximo 256 topos e 512 paredes, quatro vértices cada) fica abaixo de 65,536, então os índices são de 16 bits. O tamanho é uma constante; um mapa de qualquer tamanho apenas tem mais chunks (sem limite de tamanho de mapa).
- **Um material por textura (FR-6).** Os submeshes de um chunk são um por textura distinta em ordem crescente; os materiais são os compartilhados do PLAN-0002 (`RoMaterialKey(texture, surface, false)`), de modo que todo chunk de todo mapa que usa uma textura usa um material.
- **Deduplicação de vértices (mesmas regras do PLAN-0003 §4.6, decisão do responsável D12).**
  1. As posições são soldadas por valor: o `(x, y, z)` convertido como padrões de bits float exatos, com `-0` normalizado para `0`. Como todo canto vem de `RoMapSpace.CornerUnity` (§4.3), isso equivale a soldar por `(canto da grade, bits da altura)`.
  2. Uma **chave de vértice** é `(posição soldada, padrões de bits de u, v, chave do grupo de normal)`. Cada chave distinta em um chunk vira um vértice. A contagem de vértices de um chunk portanto é igual ao número de pares distintos (posição, coordenada de textura), mais vértices extras apenas onde a regra de sombreamento abaixo precisa de uma normal diferente na mesma posição e coordenada.
  3. Triângulos degenerados (área zero) não são emitidos (§4.3) e não contribuem para as normais.
- **Normais (FR-7), calculadas no mapa inteiro antes do corte.** A chave de grupo de normal de um canto depende do tipo de face, como os tipos de sombreamento do PLAN-0003 §4.6:

  | Face | Chave de grupo de normal | Resultado |
  |---|---|---|
  | Topo | `(posição soldada, 0)`: um grupo de suavização para o terreno inteiro | os topos que se encontram em uma posição compartilham uma normal, **inclusive através de emendas de textura**, porque a posição é soldada por valor e não por (posição, uv); terreno plano dá exatamente `up` em todo lugar (sem padrão de grade) e uma inclinação um gradiente contínuo; em um penhasco as alturas dos cantos diferem, então os cantos são posições diferentes e permanecem separados |
  | Parede frontal ou lateral | a normal da face, arredondada para 1e-4 (PLAN-0003 D11) | cada parede é sombreada plana; paredes coplanares (um penhasco reto ao longo de vários cubos) compartilham seus cantos, e a aresta entre uma parede e um topo, ou entre paredes de normais diferentes, permanece dura |

  - Uma normal compartilhada é a soma das normais das faces naquela posição e grupo, **ponderada pelo ângulo do canto** de cada triângulo naquela posição, depois normalizada; a ponderação por ângulo torna o resultado independente da diagonal.
  - As normais das faces vêm do triângulo convertido após a correção do winding, então apontam para fora por construção.
  - As bordas de chunk usam as mesmas normais, porque são calculadas antes do corte: um vértice em uma borda de chunk tem a mesma normal nos dois chunks.
  - `Mesh.RecalculateNormals` nunca é usado (ele divide em toda emenda de UV, que é o bug de iluminação dos importadores antigos).
- **Winding.** Os quads são construídos no espaço Ragnarok e convertidos com `RoSpace.Point`; o winding é invertido uma vez com `RoSpace.ReverseWinding` (PLAN-0002 §4.3) e os testes verificam que as faces de topo apontam para cima e cada parede para seu lado mais baixo.
- **Sem segundo conjunto de UV (D6).** O terreno não tem conjunto de UV próprio para lightmaps: a iluminação é a em tempo real da Unity (OQ-2), e se uma pessoa escolher depois fazer o bake do terreno ou de modelos estáticos, usa-se o sistema de baking embutido da Unity (decisão do responsável, 2026-11-18). Um segundo conjunto de UV feito por quad também quebraria a fusão de vértices acima, já que um canto fundido só pode ter um valor por conjunto de UV.
- **Origem do chunk.** Cada objeto de chunk é posicionado na posição Unity de seu primeiro canto da grade na altura 0 (`CornerUnity(cx · ChunkSize, cz · ChunkSize, 0)`) e seus vértices são relativos a ela, de modo que as malhas mantêm coordenadas pequenas e um chunk pode ser movido ou agrupado em batch.
- Tudo isso é puro: arrays entram, arrays saem.

### 4.5 Materiais e texturas

Atende FR-6.

- Os índices `Texture` dos tiles referem-se a `RoGnd.Textures`; cada um é interpretado como `RoPath.Parse("texture").Combine(name)` e pedido com `ctx.GroundTexture` e depois `ctx.Material(new RoMaterialKey(texture, RoMaterialFactory.SurfaceFor(analysis), false, ground: true))` (D17) (PLAN-0002 §4.4, §4.6). As faces do terreno têm um lado só; uma textura ausente dá o placeholder e um aviso nomeando a textura e o mapa.
- Os materiais iluminados não carregam sombra baked do terreno: a iluminação e as sombras são as em tempo real da Unity (decisão do responsável sobre a OQ-2).
- **Texturas e materiais do terreno próprios, com wrap Clamp (D17).** Cerca de dois terços dos tiles de topo de um mapa terminam exatamente na borda de uma textura (izlude: 13,398 de 20,100 alcançam v = 0 ou 1). Com wrap Repeat, a filtragem bilinear ali mistura a borda oposta da textura, o que desenha uma linha clara fina ao longo das fileiras de tiles; Clamp a remove. O modo de wrap pertence ao asset de textura, e um modelo pode usar uma textura de terreno (`model/프론테라/시계탑벽.rsm` usa `프론테라/pron-ctwr4.bmp`), então o terreno não compartilha a textura nem o material do modelo:
  - `ctx.GroundTexture(path, referrer)` converte a origem como `ctx.Texture` (mesma decodificação, chaveamento e configurações de importação, PLAN-0002 §4.4) mas escreve `RoOutputPaths.GroundTexture` = `Art/<texture path without extension>__ground.png` com wrap Clamp, registrada em sua própria categoria de ledger `groundtexture`. A origem continua sendo a dependência do terreno.
  - `RoMaterialKey` ganha `Ground` (padrão false; sufixo `<mode>_ground`, por exemplo `Art/_materials/texture/a__opaque_ground.mat`). A fábrica constrói o material de uma chave de terreno sobre a textura de terreno, e recusa uma chave de terreno cujo referrer é um modelo (`.rsm`, `.rsm2`): um modelo nunca recebe um material de terreno.
  - O conversor de terreno pede apenas chaves de terreno; sua versão de regras passa a ser 2.

### 4.6 Conversor e prefab: `RoGndConverter`, `RoGndPrefabBuilder`

Atende FR-1, FR-6 (usa SPEC-0002 FR-5, FR-6, FR-10, FR-16).

```csharp
public sealed class RoGndConverter : IRoConverter        // registra RoJobKind.Ground
{
    public const int RulesVersion = 1;
    public RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath path);   // retorna o prefab do terreno
    internal static RoResult<GameObject> Write(RoImportContext ctx, RoPath path, RoGnd gnd, string sourceHash);   // D14
}
public sealed class RoGndOutputPaths { public string Prefab, Folder; public string Chunk(int cx, int cz); public static RoGndOutputPaths For(RoOutputRoots roots, RoPath source); }
```

- `RoJobKind.Ground` é adicionado ao enum e a `RoConverterRegistry`, com o wrapper `RoImport.Ground(string mapName)` e `RoImportContext.Ground(RoPath)` para que o conversor de mapa do PLAN-0006 peça o terreno sob demanda (SPEC-0002 FR-6).
- O prefab tem uma raiz (com o nome de seu arquivo, D14) e um filho `Chunk_<cx>_<cz>` por chunk, cada um com `MeshFilter`, `MeshRenderer` (materiais na ordem dos submeshes, recebimento de sombra ligado, light probes desligadas) e flags estáticas de editor para contribuição ao lightmap e batching (SPEC-0006 FR-6); sem flag de oclusão (D15). A raiz não tem transform próprio: os chunks são posicionados no espaço do mapa, então a cena do mapa (PLAN-0006) coloca o prefab na origem.
- A entrada do ledger (categoria `ground`) lista como saídas o prefab e toda malha de chunk; como dependências, o hash de origem de toda textura que o terreno usa. Todas as saídas são escritas somente depois que o terreno inteiro está construído em memória (sem saída parcial em caso de falha); as malhas são atualizadas no lugar (upsert), então as referências de uma cena de mapa commitada sobrevivem a uma reconversão.
- As condições esperadas são avisos (PLAN-0002 §4.9), com novos valores de `RoIssueCode` `GndBadIndex` e `UnsupportedGndVersion` (uma versão que o GRF lê mas para a qual este plano não tem linha de regras é reportada uma vez e não dá saída). Nenhuma versão é adivinhada; os três mapas de referência fixam a primeira linha da tabela.
- O menu e a janela ganham o tipo `Ground` e `Tools/Ragnarok/Convert All Grounds` (`Enumerate("")`, a raiz de dados inteira, extensão `.gnd`; D11).

### 4.7 (removida)

Os gizmos e a seleção do primeiro rascunho (FR-9) foram removidos pelo responsável em 2026-11-18: gizmos pertencem aos dados de caminhabilidade, FR-7 da SPEC-0005 (D16).

## 5. Threading e ciclo de vida

Atende FR-6.

- Thread principal, síncrono, dentro do lote do PLAN-0002 §4.10. `Core/Gnd` são arrays e structs; `RoGnd` guarda a tabela de cubos como arrays (um mapa 200 × 200 tem 40,000 cubos, alguns MB) e é liberado após cada mapa.
- Os dados de malha do terreno de um mapa inteiro são construídos primeiro em memória (para que as normais sejam em todo o mapa), depois escritos chunk a chunk e liberados.
- Em tempo de execução nada deste plano roda: o player tem apenas o prefab, as malhas e os materiais.

## 6. Plano de testes

Atende todo FR da spec. Testes NUnit EditMode em `Uninarok.RoImport.Tests` (comando em `CLAUDE.md` §2). Testes que precisam do conjunto de dados real são marcados `[Category("NeedsData")]` e ignorados com uma mensagem quando a pasta de origem está ausente; testes puros constroem objetos `RoGnd` em código.

| Classe de teste | FR | Verificações |
|---|---|---|
| `RoMapSpaceTests` | 4, 5 | posições de canto; `Zoom = 5` dá cubos de 0.5 unidade e `Zoom = 10` exatamente 1 unidade; o deslocamento do centro; ida e volta da busca de cubo; célula GAT para cubo é `/ 2`; `RowDirection` fixado |
| `RoGndSurfacesTests` | 1, 2 | um mapa plano tem só topos e nenhuma parede; um degrau tem exatamente uma parede por aresta diferente, com o tile do cubo dono; uma parede com `-1` não produz nada; alturas iguais em uma ponta produzem um triângulo, não um quad; um cubo com `TileUp = -1` é uma lacuna; o id de tile `0` é um tile válido; cubos de borda não leem vizinho fora da grade e não dão aviso; `H00..H11` caem nos cantos corretos da grade |
| `RoGndNonSquareTests` | 4 | um mapa 5 × 3 e um mapa 3 × 5: o cubo na coluna 4 linha 2 (e seus vizinhos) sai na posição esperada e usa o tile esperado; o antigo índice `column + row * height` falharia (guarda de regressão) |
| `RoGndCrackTests` | 3 | para todo par de cubos vizinhos cujas alturas de canto compartilhado são iguais, as posições convertidas são idênticas bit a bit; as paredes encontram as arestas dos topos exatamente; a contagem de triângulos é igual ao oráculo independente `2 · tops + 2 · walls − degenerate`; nenhum par de triângulos tem conjuntos de vértices idênticos |
| `RoGndNormalsTests` | 3, 7 | terreno plano dá `up` em todo vértice, inclusive através das bordas de chunk; uma rampa dá um campo de normais contínuo sem salto nas bordas de cubo; dois topos com texturas diferentes compartilham a normal em seu canto comum; um canto de topo de penhasco não é suavizado para o terreno mais baixo; as normais de parede são planas; duas paredes coplanares lado a lado compartilham seus cantos comuns; a contagem de vértices é igual aos pares (posição, uv) distintos mais os vértices de aresta dura (D12) |
| `RoGndWindingTests` | 1, 2, 3 | todo triângulo de topo aponta para cima; toda parede aponta para seu lado mais baixo; a malha não tem faces invertidas |
| `RoGndChunkTests` | 6 | um mapa 40 × 33 dá 3 × 3 chunks com as faixas de cubos corretas; um quad pertence ao chunk de seu cubo; uma parede na borda de um chunk está no chunk de seu dono e encontra o topo do vizinho exatamente; os índices são de 16 bits; os submeshes são um por textura em ordem crescente; os dois chunks que usam uma textura referenciam o mesmo material (pelo contexto) |
| `RoGndWriterTests` | 6 | um mapa sintético converte para o prefab e as malhas de chunk nos caminhos do §3; o prefab tem um chunk por chunk com flags estáticas; os materiais são os compartilhados; uma textura ausente dá o placeholder e um aviso |
| `RoGndIdempotencyTests` | (0002 FR-5, FR-16) | a segunda conversão é `Skipped`; uma segunda conversão forçada deixa toda malha idêntica byte a byte e todo GUID inalterado; o prefab e uma cena que referencia uma malha de chunk mantêm suas referências |
| `RoGndReaderTests` (`NeedsData`) | 4, 5 | os três mapas de referência lidos pelo GRF com larguras e alturas 156 × 196, 134 × 150, 200 × 200 e o zoom esperado; o comprimento da tabela de cubos é igual a `Width · Height`; uma cópia truncada retorna false com um motivo e nunca lança exceção |
| `RoGndReferenceTests` (`NeedsData`) | 1–6 | cada mapa de referência converte sem falha; as contagens de chunks e triângulos são iguais ao oráculo calculado a partir da tabela bruta; o maior mapa converte dentro do lote; um segundo lote ignora tudo |

**Verificações manuais** (registradas no PR com capturas de tela):

- FR-1, FR-2, FR-4: cada mapa de referência, de cima e de lado, contra o visualizador de referência, incluindo um penhasco, uma lacuna e terreno inclinado; os mapas não quadrados (prontera, izlude) não estão rotacionados nem espelhados.
- FR-3: vistas de cima e de lado não mostram vazamento de luz ao longo das bordas de cubo e de chunk.
- FR-6: com a câmera da cena afastada de uma região, a janela de estatísticas mostra seus chunks não mais desenhados.
- FR-7: uma área plana mostra iluminação uniforme, uma inclinação um gradiente suave.
- Iluminação: o terreno reage a uma luz em tempo real e projeta e recebe sombras em tempo real (nenhum dado baked envolvido).

## 7. Migração e compatibilidade

- `GNDImporter.cs` (um `ScriptedImporter` em `.gnd`) é apagado pela última tarefa deste plano. Quando a pasta de origem for escondida da Unity (PLAN-0002 §7), ele deixa de disparar e fica inerte. Sua lógica não é aproveitada: os bugs antigos de índice, id de tile, parede e shader são substituídos por §4.1 a §4.5.
- Os helpers compartilhados de `UtilExtensions.cs` que só o importador GND usava são apagados com ele; o próprio arquivo é apagado quando nenhum importador o usa (PLAN-0003 §7 lista a ordem). T8.4 não encontrou nenhum usuário (os importadores GND, GAT e RSW nunca o chamaram; `RsmImpoter.cs` apenas em linhas comentadas), então o arquivo inteiro foi apagado com `GNDImporter.cs`. Os importadores antigos que restam, todos excluídos da compilação: `GatImporter.cs` (PLAN-0005), `RswImporter.cs` (PLAN-0006), `RsmImpoter.cs` e `RsmImpoter.bkp.cs` (BACKLOG).
- `Assets/Scripts/MapData.cs` não é usado aqui; o PLAN-0005 decide sua substituição.
- O PLAN-0006 pede o terreno por `ctx.Ground(...)`, instancia o prefab na origem do mapa e usa `RoMapSpace`. O contrato entre os planos: o caminho do prefab do §3, uma raiz sem transform próprio, e o `RoMapSpace` do §4.2.
- As malhas de chunk são cobertas pela regra LFS `Art/Imported/**/*.asset` do PLAN-0002 §7.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | O GRF lê o GND; nosso próprio `RoGnd` é a entrada de toda regra; as regras são testadas em mapas sintéticos | Fazer o parsing do GND nós mesmos (decisão do responsável: ler pelo GRF); construir malhas diretamente de tipos do GRF (intestável sem dados) |
| D2 | Um único `RoMapSpace` para as regras de cubo, mundo e centro, compartilhado por GND, GAT e RSW; a direção das linhas é uma constante verificada | Cada importador carregando sua própria convenção (a causa de divergências entre terreno, caminhabilidade e modelos) |
| D3 | Posições de canto de uma só função e uma altura por cubo dono, de modo que cantos compartilhados sejam idênticos bit a bit; as paredes tomam as duas arestas dos donos | Calcular os cantos de parede a partir de médias dos vizinhos ou rederivar posições por face (frestas finas como um fio de cabelo) |
| D4 | Normais soldadas por (canto da grade, altura) no mapa inteiro, ponderadas por ângulo, paredes planas (tornado preciso por D12) | `Mesh.RecalculateNormals` por chunk (divide em todo vértice que não é compartilhado, que é o antigo padrão de grade e emendas nas bordas de chunk) |
| D5 | Chunks de 16 × 16 cubos, uma malha e um renderer por chunk, um material por textura | Uma malha para o mapa inteiro (sem culling, índices de 32 bits); uma malha por cubo (contagem de draw calls) |
| D6 | (responsável, 2026-11-18) Sem segundo conjunto de UV no terreno: a iluminação é em tempo real, e qualquer baking que uma pessoa escolha depois usa o sistema embutido da Unity. Os vértices se fundem em (posição, uv, grupo de normal) como diz D12, o que a iluminação suave exige | Um segundo conjunto de UV a partir de uma grade regular de células por quad, calculado por nós (primeiro rascunho do §4.4): um canto fundido não pode estar nas células de dois quads, então forçaria um vértice por canto de quad, vértices duplicados e emendas iluminadas; `Unwrapping.GenerateSecondaryUVSet` na conversão (não estável entre versões do editor, quebra a saída idêntica byte a byte) |
| D7 | _Retirada junto com o FR-9 (D16)._ | |
| D8 | _Retirada junto com o FR-9 (D16)._ | |
| D9 | A tabela de regras do §4.3 (diagonal, face da parede, ordem dos cantos de UV, direção das linhas) é verificada por T0.3 contra o visualizador de referência antes de qualquer código do construtor | Escolher de memória de outros loaders sem verificar |
| D10 | O FR-8 não é implementado: o responsável respondeu a OQ-2 com iluminação somente em tempo real | Um shader de sombra baked e um atlas de lightmap |
| D11 | As origens dos mapas são `<name>.gnd` na raiz de dados (T0.1 não encontrou pasta `map/`; o cliente original também guarda os mapas ali). A enumeração em lote cobre a raiz inteira e filtra por extensão; os caminhos de saída mantêm `Art/Imported/map/<name>/` (decisão do responsável, 2026-11-18) | Mover os arquivos de origem para uma pasta `map/` (difere do layout do cliente) |
| D12 | (responsável, 2026-11-18) A deduplicação de vértices e a suavização seguem o PLAN-0003 §4.6 (D3, D11): chave de vértice `(posição soldada, uv, grupo de normal)`; os topos são um grupo de suavização através das emendas de textura; as paredes são planas com a normal da face (arredondada para 1e-4) como seu grupo, de modo que paredes coplanares compartilham cantos; somas ponderadas por ângulo; nunca `RecalculateNormals` | Uma chave só do terreno `(posição, uv, normal)` e uma normal por face para toda parede (primeiro rascunho do §4.4): paredes coplanares ao longo de um penhasco mantinham cantos duplicados, e os dois importadores soldariam e sombreariam por regras diferentes |
| D13 | (T1.2, 2026-11-18) `RoGndReader.TryRead` recebe um `RoReport` opcional, no qual reporta `GndBadIndex` uma vez por mapa com uma contagem; o id inválido é substituído por `-1` em `RoGnd`, de modo que nenhuma etapa posterior o vê | Manter a assinatura do primeiro rascunho do §4.1 sem report (a regra "reportado uma vez" não tinha onde ir); deixar ids inválidos em `RoGnd` para o construtor de superfícies reportar (toda etapa depois do leitor teria de verificá-los de novo) |
| D14 | (T5.1, 2026-11-18) A raiz do prefab do terreno tem o nome de seu arquivo (`<name>_ground`), porque a Unity nomeia a raiz de um asset de prefab conforme o arquivo; a cena do mapa (PLAN-0006) pode nomear sua instância `Ground`. `RoGndConverter.Write(ctx, path, gnd, sourceHash)` converte um terreno já lido, como `RoRsmConverter.Write` faz, de modo que os testes do writer usam mapas construídos em código | Uma raiz chamada `Ground` em um arquivo chamado `<name>_ground.prefab` (a Unity a renomeia ao salvar); testes do writer apenas em dados reais (precisariam da pasta de dados e de um writer GND nosso) |
| D15 | (T5.1, 2026-11-18) Os chunks recebem apenas as flags estáticas `ContributeGI` e `BatchingStatic`. A Unity 6.7 marca `StaticEditorFlags.OccludeeStatic` como obsoleta (CS0618, "migrate to GPU Occlusion Culling"), o que dispensa flag por objeto | Definir a flag de occludee como o §4.6 dizia no primeiro rascunho: um novo aviso de compilador no conversor, para um recurso que a Unity está removendo |
| D16 | (responsável, 2026-11-18) Sem gizmos nem seleção para o terreno: o FR-9 é removido. Os gizmos desejados são para células caminháveis versus não caminháveis, que o FR-7 da SPEC-0005 já cobre nos dados do mapa | Gizmos do terreno lendo a origem (primeiro rascunho do §4.7) ou as malhas de chunk (primeiro rascunho de TASKS): nenhum foi desejado |
| D17 | (responsável, T8.2, 2026-11-18) O terreno usa sua própria cópia Clamp de cada textura (`__ground.png`) e seus próprios materiais (`Ground` em `RoMaterialKey`); a fábrica de materiais nunca dá um material de terreno a um modelo. Testado em izlude: Repeat mostra uma linha clara nas fileiras de tiles independentemente de compressão, mipmaps ou luz; Clamp não tem nenhuma | Aplicar Clamp na textura compartilhada (o modelo da torre do relógio usa uma textura de terreno e perderia seu repeat); materiais separados sobre uma textura compartilhada (o wrap é uma configuração da textura, então o modelo continuaria com Clamp); recuar os UVs em meio texel (muda a malha e ainda amostra o texel vizinho em mipmaps menores); manter as linhas (o GRF Editor também as mostra, mas mais fracas) |

Itens para o responsável: nenhum em aberto.

## 9. Riscos

| Risco | Mitigação |
|---|---|
| A direção das linhas, a diagonal, a face da parede ou a ordem de UV diferem das candidatas | T0.3 compara cada regra com o visualizador de referência nos três mapas de referência antes da implementação; cada regra é uma constante com um teste que a fixa |
| A nomenclatura `BottomLeft`/`TopLeft` do GRF não é a ordem da grade assumida | T0.2 verifica o mapeamento contra valores brutos de cubos reais |
| Um mapa maior que 200 × 200 aparece nos dados completos | O chunking não tem limite de tamanho; o lote converte todo mapa e reporta cada falha uma vez |
| Alguns mapas usam zoom não padrão | `Zoom` vem do cabeçalho; teste sintético com `Zoom = 5`; T0.2 lista o zoom de todo mapa de referência |
| Uma regra de face de parede está errada para paredes vistas pelo lado alto no cliente original | T0.3 verifica penhascos dos dois lados; a alternativa é submeshes de parede de duas faces, decidida pelo responsável |

## 10. Rastreabilidade

| FR | Seções do plano | Evidência (TASKS-0004 T8.5, 2026-11-18) |
|---|---|---|
| FR-1 | 4.1, 4.3, 6 | `RoGndSurfacesTests` (topos a partir dos quatro cantos, `TileUp = -1` é uma lacuna, tile 0 válido, cantos nos pontos corretos da grade); `RoGndWindingTests`; `RoGndReferenceTests` (cada mapa de referência: contagens de chunks e triângulos iguais ao oráculo da tabela de cubos bruta); T0.3 e T8.1: o responsável comparou com o GRF Editor, correspondendo |
| FR-2 | 4.3, 6 | `RoGndSurfacesTests` (uma parede por aresta diferente com o tile do dono, nenhuma em terreno plano, `-1` não desenha nada, diferença em uma ponta é um triângulo, cubos de borda não leem vizinho e não avisam nada); `RoGndWindingTests` (paredes apontam para o lado mais baixo); T0.3 e T8.1: o penhasco de izlude dos quatro lados corresponde ao visualizador |
| FR-3 | 4.3, 4.4, 6 | `RoGndCrackTests` (cantos compartilhados idênticos bit a bit, paredes encontram topos, contagem de triângulos igual ao oráculo, sem triângulos duplicados); `RoGndChunkTests` (paredes de borda encontram o chunk vizinho exatamente); contagens de `RoGndReferenceTests`; T8.2: sem magenta através de nenhuma fresta, inclusive um canto de chunk e uma vista rasante |
| FR-4 | 4.1, 4.2, 6 | `RoGndNonSquareTests` (5 x 3 e 3 x 5, fórmula de índice antiga com guarda); `RoMapSpaceTests` (`RowDirection` fixado); `RoGndReaderTests` (156 x 196, 134 x 150, 200 x 200); T0.3 e T8.1: prontera e izlude nem rotacionados nem espelhados |
| FR-5 | 4.1, 4.2, 6 | `RoMapSpaceTests` (`Zoom = 5` dá cubos de 0.5 unidade, `Zoom = 10` exatamente 1 unidade, zoom lido do cabeçalho); `GndTestMaps.Zoom5`. Todo terreno dos dados de trabalho tem zoom 10 (3 de 3), então um zoom não padrão é verificado apenas em um mapa construído em código |
| FR-6 | 4.4, 4.5, 4.6, 6 | `RoGndChunkTests` (chunks de 16 x 16, índices de 16 bits, um submesh por textura, materiais compartilhados); `RoGndWriterTests` (13, incl. materiais de terreno em texturas Clamp, D17); `RoGndIdempotencyTests`; `RoGndReferenceTests` (prt_fild08, 200 x 200, o maior mapa dos dados, converte em lote; um segundo lote ignora tudo); T7.2/T8.7: os três mapas convertidos no projeto; T8.3: 169, 75 e 4 de 169 chunks à vista conforme a câmera se afasta, materiais iguais às texturas desenhadas (11, 20, 21) |
| FR-7 | 4.4, 6 | `RoGndNormalsTests` (plano é `up` através das bordas de chunk, rampas contínuas, emendas de textura compartilhadas, topos de penhasco não suavizados para o terreno baixo, paredes planas, somas ponderadas por ângulo); T8.2: luz uniforme em terreno plano, inclinações suaves com sol baixo, sombras em tempo real projetadas e recebidas, sem linhas de fileira de tile após D17 |
| FR-8 | Não implementado (decisão do responsável, §1) | Não implementado: a iluminação é a em tempo real da Unity (OQ-2, D6) |
| FR-9 | Removido (D16): gizmos são o FR-7 da SPEC-0005 | Removido pelo responsável |
