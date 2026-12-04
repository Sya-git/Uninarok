# PLAN-0005: GAT Map Data

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0005) |
| **Status** | Implemented |
| **Público** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define **como**. Os IDs de requisito (`FR-n`) referem-se a `spec.md`. As regras compartilhadas (caminhos, unidades e eixos, resultados, writer, ledger, lote) vêm do [PLAN-0002](../0002-ro-import-foundation/plan.md); o espaço do mapa (`RoMapSpace`), as regras do terreno e o amostrador puro de altura do terreno vêm do [PLAN-0004](../0004-gnd-ground/plan.md). Os mapas de referência estão em [`../0003-rsm-models/reference-models.md`](../0003-rsm-models/reference-models.md) §4.

## 1. Restrições e premissas

- O código fica nos assemblies de editor do PLAN-0002 em `Core/Gat/`, `Core/Formats/` (adaptador) e `Editor/Gat/`; o **asset de dados e sua API de consulta são código de runtime** em um novo assembly de runtime `Uninarok.Map` (`Assets/Scripts/Map/`), porque o asset deve existir em builds de player sem o arquivo de origem (FR-4). O assembly de runtime não referencia nada do importador; o importador o referencia.
- **Os arquivos GAT são lidos pela biblioteca GRF** (a classe `Gat` de `GRF.dll`) por um único adaptador, `RoGatReader`, em `Core/Formats/` (PLAN-0002 §1). Depois do adaptador, tudo trabalha sobre nosso próprio tipo `RoGat`.
- Fatos do formato usados aqui, do documento da comunidade sobre GAT: um cabeçalho de 14 bytes (`GRAT`, versão, largura e altura em células), depois `Width × Height` células de 20 bytes: quatro altitudes de canto (sudoeste, sudeste, noroeste, nordeste) e um tipo de terreno de 32 bits; a versão 1.2 conhece os tipos 0 (caminhável), 1 (obstruído) e 5 (obstruído mas atirável); a versão 1.3 embute um flag de água no campo de tipo; existem outros tipos e seu significado no cliente não é claro. O documento não informa a ordem das células, a relação com os cubos do terreno, a direção das linhas nem o sinal da altura; isso vem do PLAN-0004 (os cubos são armazenados com a linha sul primeiro, `row * width + column`, e um cubo tem 2 × 2 células) e é verificado por T0.2/T0.3 deste plano.
- OQ-1 (altura por canto ou por célula) é **decidida neste plano** (§8, D1). OQ-2 (quais tipos são caminháveis) foi **respondida pelo owner** (após T0.2, 2026-11-18): os tipos de célula e seu significado seguem o servidor de mapas Hercules (`map_gat2cell`, `src/map/map.cpp`) e usam seus nomes; a definição é mantida em `docs/data/GatCellType.md` (§4.2, D2).
- O antigo `Assets/Scripts/MapData.cs` de runtime (um ScriptableObject com `TileType` e `SetMapData`) é substituído; seus usuários são encontrados e migrados por T0.1 e T6.1.

## 2. Arquitetura

Satisfaz FR-1 a FR-6.

```
 x.gat ──(IRoSource)──> bytes                x.gnd (header only: width, height, zoom)
                  │                                   │
        RoGatReader (GRF adapter)               RoGndReader (PLAN-0004)
                  │                                   │
                  ▼                                   ▼
        RoGat (cells, raw types)             RoMapSpace(width/…, zoom)            Core/Gat, Core/Gnd
                  └──────────────┬─────────────────────┘
                                 ▼
                    RoGatRules (GRF GatType → flags; docs/data/GatCellType.md)      RoGatBuilder (pure: RoMapDataImage)
                                 │ plain arrays
                                 ▼
            RoMapDataConverter (Editor/Gat: ctx, MapData asset, ledger, optional image)
                                 │
              MapData (ScriptableObject, runtime, Uninarok.Map)  ── queries ── gameplay
                                 │
              MapRoot (runtime component, links the scene to the data) ── gizmos (editor)
```

Fluxo de dados de `RoImport.MapData("prontera")` (origem `prontera.gat` na raiz de dados, D9):

1. Verificação do ledger (hash do GAT, hash do arquivo GND, versão das regras): atual → `Skipped`.
2. Ler o GAT pelo GRF para `RoGat`; ler o GND por `RoGndReader` apenas para sua largura, altura e zoom. Uma grade de células que não seja exatamente `2 × GND width` por `2 × GND height` gera um problema `GatGndMismatch` e nenhuma saída.
3. Converter cada célula para a forma armazenada (§4.3) com `RoMapSpace`, montar os arrays em memória.
4. Fazer upsert de `Assets/Data/map/<name>.asset` no lugar (FR-6) e, se solicitado, da imagem opcional de tipos (FR-8). Registrar saídas e dependências no ledger (categoria `mapdata`): o hash de origem é o do GAT, a dependência é o hash do arquivo GND inteiro (D12).

## 3. Assemblies e layout de arquivos

Satisfaz FR-4, FR-6.

| Caminho | Conteúdo | Assembly |
|---|---|---|
| `Assets/Scripts/Map/Uninarok.Map.asmdef` | assembly de runtime, sem referências de editor, sem referências do importador | `Uninarok.Map` (todas as plataformas) |
| `Assets/Scripts/Map/MapData.cs` | `MapData` (ScriptableObject), `MapCellType`, `MapCell` (valor retornado pelas consultas) | `Uninarok.Map` |
| `Assets/Scripts/Map/MapRoot.cs` | `MapRoot` (MonoBehaviour: nome do mapa e uma referência a `MapData`; usado pela SPEC-0006 e pelos gizmos) | `Uninarok.Map` |
| `Assets/Editor/RoImport/Core/Formats/RoGatReader.cs` | adaptador GRF `Gat` → `RoGat` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Core/Gat/` | `RoGat`, `RoGatRules`, `RoGatBuilder`, `RoGatImage` | Core |
| `Assets/Editor/RoImport/Core/Gnd/Space/RoGroundSampler.cs` | altura pura do terreno em um ponto, a partir de `RoGnd` (usado pelo teste de FR-3 e pelo PLAN-0006) | Core |
| `Assets/Editor/RoImport/Editor/Gat/` | `RoMapDataConverter`, `RoMapDataOutputPaths`, `RoGatImageWriter` | `Uninarok.RoImport.Editor` |
| `Assets/Editor/RoImport/Editor/Gat/Gizmos/` | `RoMapDataGizmos`, `RoMapDataOverlay`, `RoMapDataGizmoSettings` | Editor |
| `Assets/Tests/EditMode/RoImport/Gat/` | testes do importador; `Assets/Tests/EditMode/Map/` testes de consulta de runtime | `Uninarok.RoImport.Tests`, `Uninarok.Map.Tests` |

Os testes do importador e de runtime podem compartilhar um assembly se o owner preferir; os testes de runtime não devem referenciar o importador.

Saídas:

| Saída | Caminho |
|---|---|
| Dados do mapa | `Assets/Data/map/<name>.asset` (`RoOutputPaths.Data(roots, "map", name, ".asset")`) |
| Imagem de tipos (opcional, FR-8) | `Art/Imported/map/<name>/<name>_cells.png` |

## 4. Contratos dos componentes

### 4.1 Leitura: `RoGatReader`, `RoGat`

Satisfaz FR-1, FR-3.

```csharp
public sealed class RoGat
{
    public int VersionMajor, VersionMinor;
    public int Width, Height;                 // cells, from the header
    public float[] Heights;                   // 4 per cell: H00, H10, H01, H11 (south-west, south-east, north-west, north-east), Ragnarok units, unconverted
    public uint[] Types;                      // raw 32-bit terrain type per cell, unchanged (the rules of §4.2 read it, D2)
}
public static class RoGatReader { public static bool TryRead(RoPath path, byte[] bytes, out RoGat gat, out string reason); }
```

- Índice da célula `row * Width + column`, `Width` do cabeçalho; as alturas seguem a nomenclatura de cantos da grade do PLAN-0004 §4.1 (`H00` coluna baixa e linha baixa).
- O adaptador nunca lança exceção; uma leitura rejeitada retorna `false` com o motivo do GRF (`CorruptFile`).
- **Verificação do mapeamento (T0.2, concluída em 2026-11-18).** Um script descartável leu cada mapa de referência pelo GRF (`new Gat((MultiType)bytes)`) e comparou cada célula com os bytes brutos (quatro alturas `float` nos offsets 0 a 12 e o `uint32` de tipo em 16 de cada célula de 20 bytes após o cabeçalho de 14 bytes): prontera 122.304 células, izlude 80.400, prt_fild08 160.000, zero diferenças. `Cells[i]` é a célula `i` do arquivo, e o indexador do GRF `gat[column, row]` é `Cells[row * Width + column]` nos dois mapas não quadrados. Em qual canto do terreno fica cada altura é verificado por T0.3.

  | Campo de `RoGat` | Membro do GRF | Campo bruto do arquivo |
  |---|---|---|
  | `VersionMajor`, `VersionMinor` | nenhum: `GatHeader` expõe apenas `Width` e `Height`; o adaptador lê ele mesmo os bytes 4 e 5, junto à sua verificação do magic `GRAT` (D10) | bytes 4 e 5 após `GRAT` |
  | `Width`, `Height` | `Header.Width`, `Header.Height` (iguais a `Gat.Width`, `Gat.Height`) | `int32` em 6, `int32` em 10 |
  | `Heights[4i]` a `[4i+3]` (`H00`, `H10`, `H01`, `H11`) | `Cells[i].H0`, `H1`, `H2`, `H3` | alturas `[0]` a `[3]`: sudoeste, sudeste, noroeste, nordeste |
  | `Types[i]` | `(uint)(int)Cells[i].Type` (`GatType` guarda o `int32` bruto; nada é alterado enquanto `Gat.AutomaticallyFixNegativeGatTypes` for `false`, seu padrão, que o adaptador nunca altera) | `uint32` de tipo |

  **Não usados:** `Cell.Average`, `Cell[k]`, `Cell.CalcNormal`, `Gat[i]`, `Gat[column, row]` (indexadores sobre os mesmos dados), `Gat.Image`, `LoadImage`, `IdentifyCells`, `SpecialCells` (auxiliares de pré-visualização e análise), `Gat.LoadedPath`, `GatPreviewImageMaker`.

  **Bit 31 e o prefixo antigo.** O GRF mantém o bit 31 em `Type` (seus valores `Weird0` a `Weird9`); nenhum dos mapas de referência o usa. Nenhum arquivo de referência tem prefixo antes de `GRAT`: cada um tem exatamente `14 + cells × 20` bytes. O GRF lança `IndexOutOfRangeException` em um array truncado ou vazio, então o adaptador verifica o magic antes de chamar o GRF, captura qualquer coisa que o GRF lance e então verifica o comprimento contra o cabeçalho do GRF (`14 + Width × Height × 20`), sem parsing de bytes próprio (T2.3).

  **Mapas de referência** (valores de amostra mantidos para os testes do leitor, `H` em unidades do Ragnarok):

  | Mapa | Versão | Células | Tipos brutos (contagem) | Alturas | Amostras |
  |---|---|---|---|---|---|
  | prontera | 1.2 | 312 × 392 | 0: 61.516; 1: 60.788 | -11 a 33,5 | célula 0 `(0, 0, 0, 0)` tipo 1; célula 311 (col 311, row 0) `(0, 0, 0, 0)` tipo 0; célula 120531 (col 99, row 386) `(15, 30, 7.5, 15)` tipo 1 |
  | izlude | 1.2 | 268 × 300 | 0: 14.529; 1: 65.871 | -9,83 a 85 | célula 0 `(59, 59, 59, 59.2625)` tipo 1; célula 401 (col 133, row 1) `(60.75, 60.75, 62.5, 62.5)` tipo 1; célula 80399 (última) `(59.32813, 0, 0, 0)` tipo 0 |
  | prt_fild08 | 1.2 | 400 × 400 | 0: 90.798; 1: 61.303; 5: 7.899 | -97 a 60 | célula 401 (col 1, row 1) `(0, 0, 0, -40)` tipo 1; célula 13707 (col 107, row 34) `(-1.5, -3, -1, -1.5)` tipo 5; célula 80200 (col 200, row 200) `(3, 4.5, 3, 4.5)` tipo 0 |

  Cada grade tem exatamente o dobro do seu GND (156 × 196, 134 × 150, 200 × 200 cubos).

### 4.2 Tipos de célula: `RoGatRules`

Satisfaz FR-1 (e OQ-2).

```csharp
public enum MapCellType : byte { Walkable = 0, Wall = 1, Type2 = 2, Water = 3, Type4 = 4, Cliff = 5, Type6 = 6, Other = 255 }   // runtime, Uninarok.Map
[Flags] public enum MapCellFlags : byte { None = 0, Walkable = 1, Shootable = 2, Water = 4 }                                      // runtime, Uninarok.Map
public static class RoGatRules
{
    public const int RulesVersion = 1;
    public static MapCellType TypeOf(uint rawType);       // 0 to 6 as themselves; anything else (bit 31 set, -1, above 6) is Other
    public static MapCellFlags FlagsOf(MapCellType type); // the table below
}
```

- **O servidor decide (owner, 2026-11-18).** A movimentação é verificada pelo servidor de mapas Hercules, então o cliente lê as células como o servidor lê: `map_gat2cell` (`src/map/map.cpp` da árvore Hercules neste repositório) transforma o tipo bruto em três flags, `walkable`, `shootable` e `water`, e o cliente armazena as mesmas três flags com os mesmos nomes. Os nomes dos tipos são os do servidor onde ele tem um (`cell_chk` e os comentários de `map_gat2cell`: terreno caminhável, parede, água caminhável, penhasco); os tipos 2, 4 e 6 não têm nome lá ("???") e são `Type2`, `Type4`, `Type6`. **`docs/data/GatCellType.md` é a definição do projeto para o enum e as flags** e é a fonte que os enums de runtime, a tabela de regras e os testes seguem.
- **Tabela** (fixada por `RoGatRulesTests`, igual a `map_gat2cell`):

  | Bruto | `MapCellType` | Walkable | Shootable | Water |
  |---:|---|:-:|:-:|:-:|
  | 0 | `Walkable` | sim | sim | não |
  | 1 | `Wall` | não | não | não |
  | 2 | `Type2` | sim | sim | não |
  | 3 | `Water` | sim | sim | sim |
  | 4 | `Type4` | sim | sim | não |
  | 5 | `Cliff` | não | sim | não |
  | 6 | `Type6` | sim | sim | não |
  | outro | `Other` | não | não | não |

- **O bit 31 não é água aqui.** O GRF nomeia os valores brutos com o bit 31 ligado como `Weird0` a `Weird9`, e o documento do formato chama o bit de flag de água do GAT 1.3, mas o servidor não o mascara: tal valor é "não reconhecido" e a célula não recebe flag. O cliente faz o mesmo: a célula é `Other`, bloqueada e não atirável, e o mapa reporta `GatUnknownType` uma vez com os valores e uma contagem. Nenhum dos mapas de referência o usa (T0.2).
- **A água vinda do nível de água do RSW não é aplicada aqui.** O servidor também transforma uma célula de tipo 0 cuja primeira altura está abaixo do nível de água do mapa em tipo 3 (`map_readgat`). O nível de água está no RSW, então essa regra pertence ao PLAN-0006, que é dono das configurações do mapa do mesmo asset (§4.3).
- O **tipo bruto também é armazenado** (seu byte baixo) ao lado do tipo mapeado, para que nada se perca e uma mudança de regras não exija nova leitura do arquivo.
- As flags são armazenadas por célula no asset (§4.3), de modo que a jogabilidade nunca precise da tabela.

### 4.3 O asset de dados: `MapData`, `MapCell`, `MapRoot` (runtime)

Satisfaz FR-1, FR-2, FR-4, FR-5, FR-6.

```csharp
public sealed class MapData : ScriptableObject
{
    // identity and geometry
    [SerializeField] string mapName;
    [SerializeField] int cellsX, cellsZ;                 // GAT width and height in cells
    [SerializeField] float cellSize;                     // Unity units per cell (0.5 at the default zoom)
    [SerializeField] Vector2 origin;                     // Unity x and z of the corner of cell (0, 0)
    [SerializeField] float rowSign;                      // +1 or -1: Unity z direction of increasing rows (from RoMapSpace.RowDirection)
    [SerializeField] bool diagonalFlip;                  // which diagonal splits a cell for height queries (from RoGndRules)
    // cell data, flat arrays
    [SerializeField] float[] heights;                    // 4 per cell, Unity units (up is +y): H00, H10, H01, H11
    [SerializeField] byte[] types;                       // MapCellType per cell
    [SerializeField] byte[] flags;                       // MapCellFlags: bit 0 walkable, bit 1 shootable, bit 2 water (docs/data/GatCellType.md)
    [SerializeField] byte[] rawTypes;                    // raw GAT type per cell (low byte; the value range seen is recorded by T0.2)
    // queries (no allocation, no exception)
    public int CellsX { get; } public int CellsZ { get; } public float CellSize { get; }
    public bool TryGetCell(Vector3 position, out int x, out int z);
    public bool InBounds(int x, int z);
    public bool IsWalkable(int x, int z);                // outside the map: false
    public bool IsWalkable(Vector3 position);            // outside the map: false
    public MapCellType TypeAt(int x, int z);             // outside: Other
    public MapCellFlags FlagsAt(int x, int z);           // outside: None
    public bool IsWalkableWater(int x, int z);           // walkable and water flag; outside: false
    public bool TryGetHeight(Vector3 position, out float y);   // interpolated inside the cell; false outside
    public Vector3 CellCenter(int x, int z);             // Unity position, y = height at the centre by the diagonal rule (T0.3)
    public Vector4 CornerHeights(int x, int z);          // H00, H10, H01, H11
}
```

- **Armazenamento (FR-5, D14).** Por célula: 16 bytes de alturas, 1 byte de tipo, 1 byte de flags, 1 byte de tipo bruto = **19 bytes de dados**; arrays planos, sem objeto por célula, linear no número de células. Sem compressão e sem otimização de tamanho: o asset é escrito como o Unity o serializa. Com a serialização em texto do projeto (`ForceText`) os arrays são escritos em hexadecimal, então o arquivo tem cerca do dobro dos dados (T7.2: prt_fild08, 160.000 células, 6,5 MB, cerca de 41 bytes por célula). As alturas continuam `float` (o terreno usa a mesma escala; meia precisão quebraria a tolerância de FR-3 em mapas altos). `flags` e `rawTypes` podem ser reconstruídos a partir de `types` para valores brutos de 0 a 6; são mantidos para que a jogabilidade nunca precise da tabela e nada do arquivo se perca.
- **Conversão na importação.** O conversor preenche os campos de geometria a partir de `RoMapSpace`, de modo que **a única função do PLAN-0004 §4.2 seja a fonte única da verdade** e o código de runtime tenha apenas aritmética: uma célula `(x, z)` tem o canto `(x, z)` em `origin + (x · cellSize, z · cellSize · rowSign)`. As alturas são convertidas com `RoSpace` (o Y do Ragnarok aponta para baixo; o do Unity, para cima).
- **Consultas.**
  - `TryGetCell`: `x = floor((p.x - origin.x) / cellSize)`, `z = floor((p.z - origin.y) · rowSign / cellSize)`; fora do intervalo resulta em `false`.
  - `TryGetHeight`: a posição dentro da célula é dividida pela diagonal da célula (`diagonalFlip`, mesma regra do terreno, PLAN-0004 §4.3) e a altura é interpolada ao longo do triângulo, de modo que siga a superfície do terreno, não um patch bilinear que o terreno não tem.
  - Posições fora do mapa retornam `false`; não há caminho de exceção. As consultas não alocam.
- **Configurações para a SPEC-0006.** O asset também tem um campo `MapSettings settings` e um flag `hasSettings`, vazios após este plano; o PLAN-0006 estende o conversor para preenchê-los a partir do RSW (nível de água, iluminação, nome da música), de modo que exista exatamente um asset de dados por mapa e um conversor que o possui (FR-6, SPEC-0006 FR-7).
- **Preenchimento do asset.** `internal void Assign(name, cellsX, cellsZ, cellSize, origin, rowSign, diagonalFlip, heights, types, flags, rawTypes)` define todos os campos de uma vez e lança exceção em comprimentos inconsistentes (código do importador, nunca da jogabilidade); `Uninarok.Map` concede seus internals a `Uninarok.RoImport.Editor` e aos dois assemblies de teste (`InternalsVisibleTo`), o que mantém a API pública somente leitura e não adiciona referência do runtime ao importador (T1.1).
- **`MapRoot`** é um pequeno componente de runtime para cenas: uma referência ao `MapData` do mapa e o nome do mapa. A SPEC-0006 o coloca no objeto do mapa; os gizmos do §4.6 se anexam a ele. Não contém lógica.
- O asset não tem referência a código do importador (FR-4, PLAN-0002 FR-14); um teste verifica as referências do assembly.

### 4.4 Geometria das células e o terreno (FR-3): `RoMapSpace`, `RoGroundSampler`

Satisfaz FR-3.

- A geometria das células é `RoMapSpace` do PLAN-0004 com a largura, altura e zoom do GND; uma célula GAT `(x, z)` pertence ao cubo do terreno `(x / 2, z / 2)` (`CubeOfGatCell`). Nada aqui tem direção de linha ou deslocamento próprios.
- `RoGroundSampler.HeightAt(RoGnd gnd, RoGndRules rules, Vector3 roPosition, out float h)` (puro, em Core) retorna a altura da superfície do terreno em uma posição pelas mesmas regras do quad superior (cantos, diagonal) do construtor de malha, `false` sobre um vão. É usado pelo teste de FR-3 e pela verificação de contato com o terreno do PLAN-0006.
- **Verificação de FR-3 (owner, 2026-11-18, após T0.3).** Sobre toda célula caminhável de cada mapa de referência (tipos com a flag de caminhável, célula sobre o topo do terreno), a altura GAT no centro da célula (`TryGetHeight`, regra da diagonal) é comparada com `RoGroundSampler` no mesmo ponto:
  1. **Nunca abaixo do terreno:** nenhum centro fica mais do que `GroundTolerance = 0.3` unidades Unity (3 unidades do Ragnarok) abaixo do terreno. Centros acima do terreno por mais do que isso são superfícies de modelos caminháveis (pontes, decks); são permitidos e sua contagem é reportada.
  2. **Sobre o terreno:** em prontera e prt_fild08, pelo menos `OnGroundShare = 98%` das células caminháveis ficam dentro de `OnGroundTolerance = 0.05` unidades Unity. Uma grade com linhas espelhadas dá 69,6% e 20,3%, então a verificação detecta uma direção de linha errada ou uma grade trocada. izlude (uma cidade sobre decks) é reportada, não verificada.
- **Medições (T0.3, 2026-11-18).** Um script descartável leu o GAT de cada mapa de referência pelo GRF e o GND por `RoGndReader`, e calculou o terreno em cada centro de célula caminhável com as regras 1.7 (cantos `H00` a `H11` do cubo `cell / 2`, diagonal `H10`–`H01`). Resultados, em unidades do Ragnarok salvo indicação:

  | Mapa | Células caminháveis sobre o terreno | Canto `H00` igual ao terreno (exato) | Dentro de ±0,05 Unity (centro pela diagonal) | Linhas espelhadas | Mais de 1 RO acima do terreno | Abaixo do terreno: p99 / máx |
  |---|---|---|---|---|---|---|
  | prontera | 60.813 | 60.176 (99,0%) | 99,73% | 69,64% | 162 (0,3%) | 0 / 0,25 |
  | izlude | 14.529 | 11.392 (78,4%) | 78,00% | 51,73% | 3.061 (21,1%) | 0,25 / 3,0 |
  | prt_fild08 | 90.001 | 81.460 (90,5%) | 98,89% | 20,30% | 148 (0,2%) | 0,5 / 2,06 |

  Achados: as alturas do GAT têm o mesmo sinal e escala do terreno (Y do Ragnarok para baixo; o sinal oposto é muito pior); a célula `(x, z)` fica no cubo `(x / 2, z / 2)` com as linhas de `RoMapSpace.RowDirection` nos dois mapas não quadrados (sem troca, sem espelhamento); não há deslocamento sistemático (as pequenas diferenças são simétricas, de até cerca de 1 RO, vindas de células cujos cantos não seguem exatamente os triângulos do terreno). A altura do centro pela regra da diagonal se ajusta melhor ao terreno do que a média dos quatro cantos (prt_fild08: 492 contra 2.361 células mais de 0,5 RO abaixo), então `CellCenter` a usa.

### 4.5 Conversor e imagem opcional: `RoMapDataConverter`, `RoGatImageWriter`

Satisfaz FR-6, FR-8 (usa SPEC-0002 FR-5, FR-6, FR-10, FR-16).

```csharp
public sealed class RoMapDataConverter : IRoConverter      // registers RoJobKind.MapData; source path is <name>.gat at the data root (D9)
{
    public const int RulesVersion = 1;
    public RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath path);   // returns the MapData asset
}
```

- `RoJobKind.MapData` é adicionado ao enum e a `RoConverterRegistry`, com `RoImport.MapData(string mapName)` e `RoImportContext.MapData(RoPath)` para que o conversor de mapas do PLAN-0006 possa pedi-lo sob demanda.
- Novos valores de `RoIssueCode`: `GatGndMismatch`, `GatUnknownType`, `GatBadHeader`.
- O asset é escrito com `RoAssetWriter.UpsertObject` (PLAN-0002 §4.7): a primeira conversão o cria e o Unity atribui o GUID; toda conversão posterior copia o novo conteúdo para o objeto existente, de modo que uma referência de cena (`MapRoot.mapData`) sobreviva (FR-6). Um asset por mapa, no caminho previsível do §3, de propriedade da categoria de ledger `mapdata`.
- As saídas só são escritas depois que os arrays inteiros são montados (sem saída parcial em caso de falha). O conteúdo é determinístico (arrays em ordem de célula, sem timestamps), então uma segunda conversão forçada é idêntica byte a byte (FR-16).
- **Imagem opcional de tipos (FR-8, Should).** `RoGatImage` (puro) gera uma imagem RGBA, um pixel por célula, uma cor por `MapCellType` (uma paleta fixa no código, listada na legenda do §4.6), linha 0 embaixo como no mapa. É escrita como PNG com filtragem de ponto e sem compressão somente quando a requisição tem `WithImage` ligado (um toggle da janela e a opção de lote `GatImage`), e é uma saída separada do ledger da mesma entrada.
- O menu e a janela ganham o tipo `MapData` e `Tools/Ragnarok/Convert All Map Data` (`Enumerate("")`, a raiz de dados inteira, extensão `.gat`; D9).

### 4.6 Gizmos: `RoMapDataGizmos`, `RoMapDataOverlay`

Satisfaz FR-7.

- `MapData` é um asset, não um objeto de cena, então os gizmos se anexam ao seu handle de cena: `[DrawGizmo(GizmoType.Selected | GizmoType.InSelectionHierarchy, typeof(MapRoot))]` em um método estático no assembly de editor. Só desenha quando o `MapRoot` ou um de seus ancestrais ou filhos está selecionado, e retorna imediatamente caso contrário. Um asset de dados do mapa selecionado na janela Project também mostra suas informações de overlay (legenda e contagens) por meio de um inspector personalizado.
- **Camadas**, cada uma alternável no overlay "Ragnarok Map Data", valores em `EditorPrefs`: células coloridas por tipo (um toggle por grupo: caminhável (tipos 0, 2, 4, 6), água (3), parede (1), penhasco (5), outro); grade de células; alturas dos cantos (rótulos); legenda. Um tipo oculto não é desenhado.
- **Custo limitado em mapas grandes.** O desenho é limitado às células dentro de `RoMapDataGizmoSettings.Radius` (padrão 38 células, D13) do ponto de foco da câmera da cena, ou a um retângulo que o usuário escolhe arrastando na vista da cena (uma ferramenta "Region" no overlay); o número de células desenhadas tem um teto (padrão 6000), as células são tomadas da mais próxima para a mais distante (anéis ao redor do foco), e um aviso de uma linha aparece quando o teto corta a vista. As células são desenhadas como quads em lote com chamadas `Handles`/`Gizmos` em uma única passada por tipo.
- Os gizmos leem os arrays do `MapData` que já existe no projeto; nunca leem a origem.
- O auxiliar puro `RoMapDataGizmoSelector` (quais células estão na região, limitadas, por tipo) é testado; o desenho é verificado manualmente.

## 5. Threading e ciclo de vida

Satisfaz FR-4, FR-5.

- Thread principal, síncrono, dentro do lote do PLAN-0002 §4.10. Os arrays de `RoGat` de um mapa (no máximo 160.000 células nos mapas de referência) são liberados depois que o asset é escrito.
- Em runtime nada do importador roda: o player tem apenas o asset `MapData` e o assembly `Uninarok.Map`. As consultas não usam alocação nem API do Unity além de `Mathf`, então podem ser chamadas a partir de jobs mais tarde se os arrays forem copiados (fora do escopo deste plano).

## 6. Plano de testes

Satisfaz todos os FRs da spec. Testes NUnit de EditMode (comando em `CLAUDE.md` §2). Testes que precisam de dados reais são marcados `[Category("NeedsData")]`; testes puros constroem `RoGat` e `MapData` em código.

| Classe de teste | FR | Verificações |
|---|---|---|
| `RoGatRulesTests` | 1 | a tabela do §4.2 (todo tipo bruto de 0 a 7, a célula ausente -1, o bit 31 com cada tipo e um valor alto), walkable, shootable e water por tipo, `GatUnknownType` uma vez por mapa com uma contagem; os valores do enum são iguais à tabela de `docs/data/GatCellType.md` |
| `RoGatBuilderTests` | 1, 3 | um mapa sintético de 4 × 3 cubos (8 × 6 células) gera as alturas, tipos e flags esperados por célula; a célula de um canto conhecido cai na posição de `RoMapSpace`; mapas não quadrados não são trocados; uma grade que não é `2 × GND` gera `GatGndMismatch` e nenhuma saída |
| `MapDataQueryTests` (runtime) | 2 | `IsWalkable` e `TryGetHeight` para a célula (0, 0), a última célula, a borda de uma célula, uma diagonal e uma posição fora (nos quatro lados) dão o resultado certo e nunca lançam exceção; a altura interpolada na diagonal é igual nos dois triângulos; sem alocação (`GC.GetAllocatedBytesForCurrentThread` antes e depois de 10.000 chamadas) |
| `RoGroundSamplerTests` | 3 | um terreno sintético plano, em rampa e com penhasco dá as alturas esperadas; um vão retorna false; a regra da diagonal é a de `RoGndRules` |
| `MapDataStorageTests` | 5 | os dados são 19 bytes por célula (contagem de bytes dos arrays sobre a contagem de células, fixa o layout de 4.3); o crescimento é linear (dois tamanhos) |
| `MapDataAssemblyTests` | 4 | `Uninarok.Map` não referencia assembly de editor nem de importador; a classe do asset está nele; sua definição de assembly é para todas as plataformas (sem build de player, D15) |
| `RoMapDataWriterTests` | 6 | um mapa sintético converte em um asset no caminho do §3 com os campos certos; a segunda conversão é `Skipped`; uma conversão forçada deixa o asset idêntico byte a byte e seu GUID inalterado; um objeto de cena que o referencia (`MapRoot`) mantém a referência; a imagem opcional só existe quando solicitada e é igual ao layout das células |
| `RoGatImageTests` | 8 | um pixel por célula, a cor de cada tipo, direção das linhas, determinístico |
| `RoMapDataGizmoSelectorTests` | 7 | seleção por região e raio, teto, ocultação por tipo |
| `RoGatReaderTests` (`NeedsData`) | 1 | os três mapas de referência são lidos pelo GRF; `Width = 2 × GND width` e `Height = 2 × GND height`; células de amostra iguais aos valores brutos; uma cópia truncada retorna false com um motivo e nunca lança exceção |
| `RoMapDataReferenceTests` (`NeedsData`) | 1, 2, 3, 5 | consultas de amostra em todo mapa de referência são iguais às células da origem; a verificação de FR-3 em duas partes do §4.4; o tamanho dos dados do maior mapa por célula está dentro da meta; um segundo lote ignora tudo |

**Verificações manuais** (registradas no PR com capturas de tela):

- FR-7: selecionar o objeto do mapa de um mapa de referência; células caminháveis e bloqueadas aparecem em cores diferentes; um toggle oculta um tipo; mover a vista mantém o editor responsivo em prt_fild08; desselecionar não custa nada no Profiler.
- FR-8: a imagem de um mapa de referência mostra o mesmo layout dos gizmos.

## 7. Migração e compatibilidade

- `Assets/Scripts/MapData.cs` (`TileType`, `SetMapData`) é excluído depois que seus usuários são migrados (T6.1); o antigo `GatImporter.cs` (`Assets/Editor/GatImporter.cs`) é excluído por T6.2, e com ele a textura de depuração que produzia (SPEC-0005 §1: a jogabilidade não deve depender de uma textura de depuração).
- Cenas ou scripts existentes que referenciam o antigo `MapData` recebem uma migração registrada (lista de usuários e o que substitui cada um) no PR de T6.1; nada é migrado silenciosamente.
- Os assets de saída em `Assets/Data/map/` são commitados como assets comuns, serializados em texto (o projeto usa `ForceText`); T7.2 registra seus tamanhos. Nenhuma linha de LFS em `.gitattributes` é adicionada nesta spec (D14); o tratamento de tamanho, se necessário depois, está em `BACKLOG.md`.
- O PLAN-0006 usa `ctx.MapData(...)`, `MapRoot` e o campo `settings`; o contrato entre os planos: o caminho do §3, a API pública de `MapData` e um único conversor dono.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 (OQ-1) | São armazenadas quatro alturas de canto por célula (19 bytes de dados por célula no total) | Uma altura por célula (não acompanha rampas; consultas no centro da célula afundariam ou flutuariam em rampas, e a aceitação de FR-1 pede os quatro cantos) |
| D2 (OQ-2) | (owner, 2026-11-18, após T0.2) Os tipos de célula e flags seguem o `map_gat2cell` do servidor de mapas Hercules e usam seus nomes (`walkable`, `shootable`, `water`; parede, água caminhável, penhasco; `Type2`, `Type4`, `Type6` onde o servidor não tem nome), definidos para o projeto em `docs/data/GatCellType.md`; as flags são armazenadas por célula; um valor bruto com o bit 31 ligado é `Other`, como no servidor | Os nomes do enum do GRF lidos como regras (primeiro rascunho: 2 e 4 bloqueados, 3 simplesmente caminhável, bit 31 como água), o que discorda do servidor nos tipos 2, 3 e 4 e no bit 31; fixar no código "0 é caminhável" |
| D3 | O asset de runtime e suas consultas ficam em um assembly de runtime `Uninarok.Map` e carregam a geometria (origem, tamanho da célula, sinal da linha, diagonal), de modo que nenhum código do importador seja necessário em runtime | Colocar o asset em um assembly de editor (não vai para builds, FR-4); uma segunda cópia das regras do espaço do mapa em runtime |
| D4 | Um asset `MapData` por mapa, um conversor dono; a SPEC-0006 estende o mesmo conversor para as configurações do mapa inteiro | Dois assets por mapa (uma cena precisaria de duas referências; FR-6 e SPEC-0006 FR-7 pedem uma) |
| D5 | As consultas de altura dividem a célula pela diagonal do terreno | Interpolação bilinear (uma superfície que a malha do terreno não tem, um degrau visível entre os dados e o terreno) |
| D6 | Os gizmos se anexam a `MapRoot` por `DrawGizmo`, os dados são o asset do próprio projeto | Um componente de gizmo com código do importador (não permitido em cenas, FR-14); apenas uma janela de editor personalizada (não é um gizmo, FR-7) |
| D7 | A grade de células deve ser exatamente `2 × GND` ou o mapa é rejeitado com `GatGndMismatch` | Reamostrar silenciosamente (esconde um pareamento errado de arquivos) |
| D8 | A imagem de tipos é opcional e separada (`WithImage`) | Gerá-la sempre (assets extras em todo mapa) |
| D9 | (T0.1, 2026-11-18) As origens dos mapas são `<name>.gat` na raiz de dados, como o PLAN-0004 D11 encontrou para `.gnd` (decisão do owner lá); o lote enumera a raiz inteira por extensão. Os antigos assets `MapData` ficam em `Assets/Data/Map/` (M maiúsculo, mesma pasta que `Assets/Data/map/` no Windows): T6.1 os exclui e renomeia a pasta para `map` antes de qualquer mapa real ser convertido (T7.x), de modo que o novo asset nunca faça upsert em um objeto da classe antiga | Uma pasta de origem `map/` (ausente dos dados); escrever ao lado dos assets antigos e substituir seu script (os campos antigos permaneceriam no YAML) |
| D10 | (T0.2) A versão do GAT é lida pelo adaptador dos bytes 4 e 5, junto às suas verificações de magic e comprimento, porque o GRF não a expõe | Remover a versão de `RoGat` (os relatórios não a mostrariam) |
| D11 | (owner, após T0.3) FR-3 é verificado em duas partes: nunca mais de 0,3 unidades Unity abaixo do terreno, e pelo menos 98% das células caminháveis dentro de 0,05 unidades nos mapas sem grandes pisos de modelos; `CellCenter` usa a regra da diagonal | Uma única tolerância para toda célula caminhável (falha em pontes e decks: 21% de izlude); a média de quatro cantos (pior ajuste) |
| D12 | (T4.2) O ledger registra o GND como dependência pelo hash do arquivo inteiro, porque o ledger compara hashes de arquivo; uma mudança no GND converte os dados do mapa novamente (barato: apenas arrays). O número de regras do ledger é `RulesVersion * 1000 + RoGatRules.RulesVersion`, de modo que uma mudança na tabela de células converte novamente. Uma imagem solicitada para um mapa atual o converte novamente; uma imagem feita antes continua pertencendo quando uma execução posterior não a pede | Um hash do cabeçalho do GND (o ledger não tem dependência de arquivo parcial); excluir uma imagem anterior quando não solicitada (perda de saída surpreendente) |
| D13 | (T5.1) Raio padrão dos gizmos 38 (77 × 77 = 5.929 células, abaixo do teto de 6.000) e células tomadas em anéis, as mais próximas do foco primeiro, de modo que a vista padrão nunca seja cortada e uma vista cortada mantenha as células mais próximas | Raio 48 (97 × 97 = 9.409 células: o teto sempre cortaria e o aviso sempre apareceria) |
| D14 | (owner, 2026-11-18, T7.2) Sem compressão e sem otimização de tamanho dos dados do mapa por ora; FR-5 pede apenas armazenamento plano e linear. O arquivo serializado em texto tem cerca do dobro dos dados (hexadecimal); pode ser otimizado depois | Comprimir os arrays com deflate em um único array de bytes descompactado ao carregar (medido: 0,5 a 4,3 bytes por célula em disco), adiado para o backlog; uma meta de 24 bytes por célula no arquivo (o primeiro rascunho) |
| D15 | (owner, 2026-11-18) Sem build de player nesta spec: FR-4 é verificado no editor por `MapDataAssemblyTests` (assembly de runtime para todas as plataformas, sem referência de editor, importador ou GRF) e pelas consultas funcionando apenas com o asset | Uma build de player de desenvolvimento com a pasta de origem removida (o T7.3 do primeiro rascunho) |

Itens para o owner: aprovar D1 (alturas por canto), o novo assembly de runtime `Uninarok.Map`, a substituição de `MapData.cs` e `docs/data/GatCellType.md` (novo).

## 9. Riscos

| Risco | Mitigação |
|---|---|
| O cliente lê uma célula diferentemente do servidor | A tabela é o `map_gat2cell` do servidor (D2); uma tabela, um teste de fixação, e `docs/data/GatCellType.md` muda junto com ela |
| As alturas de GAT e GND diferem mais do que o assumido | T0.3 mede isso; a tolerância é um número registrado, qualquer deslocamento sistemático é descrito e decidido com o owner |
| O bit 31 do GAT versão 1.3 ou um prefixo antigo é lido errado pelo GRF | T0.2 comparou os bytes brutos (exato); o bit 31 é mantido no tipo bruto e mapeado para `Other`, como no servidor |
| `MapData` do maior mapa é grande no controle de versão | Aceito por ora (D14): cerca de 6,5 MB para prt_fild08 em texto; compressão ou LFS depois se virar um problema (`BACKLOG.md`) |
| Os gizmos são lentos em mapas grandes | Raio, ferramenta de região e o teto; verificação manual no Profiler |
| Scripts antigos dependem do antigo `MapData` | T0.1 lista os usuários antes de qualquer coisa ser excluída |

## 10. Rastreabilidade

| FR | Seções do plano | Evidência (TASKS-0005 T8.2, 2026-11-18) |
|---|---|---|
| FR-1 | 4.1, 4.2, 4.3, 6 | `RoGatReaderTests` 7/7 e `RoMapDataReferenceTests.SampleQueries_EqualTheSourceCells` (105 células por mapa de referência: tipo, flags, quatro alturas); `RoGatRulesTests` (a tabela do servidor, fixada em `docs/data/GatCellType.md`); T8.1: idêntico ao mapa de células pré-renewal do Hercules em prontera |
| FR-2 | 4.3, 6 | `MapDataQueryTests` (célula (0, 0), última célula, bordas, ambos os triângulos, fora nos quatro lados, NaN, sem alocação em 10.000 chamadas) |
| FR-3 | 4.3, 4.4, 6 | `RoMapDataReferenceTests.WalkableCells_LieOnTheGround_OrAboveIt` (verificação em duas partes, D11); `RoGatBuilderTests`; T8.1: nenhum mapa rotacionado, espelhado ou deslocado |
| FR-4 | 3, 4.3, 5, 6 | `MapDataAssemblyTests` (assembly de runtime para todas as plataformas, sem referência de editor, importador ou GRF; D15: sem build de player) |
| FR-5 | 4.3, 6 | `MapDataStorageTests` (19 bytes de dados por célula, linear); T7.2: tamanhos de arquivo registrados, sem compressão (D14) |
| FR-6 | 4.3, 4.5, 6 | `RoMapDataWriterTests` (um asset em `Data/map/<name>.asset`, reexecução ignorada, reexecução forçada idêntica byte a byte, GUID e referência de `MapRoot` mantidos); `RoMapDataBatchTests`; T7.2 |
| FR-7 | 4.6, 6 | `RoMapDataGizmoSelectorTests` 15/15; capturas de T5.3 em prt_fild08 (cores por tipo, um toggle oculta paredes, ferramenta de região) |
| FR-8 | 4.5, 6 | `RoGatImageTests`, `RoMapDataWriterTests` (imagem somente quando solicitada, com filtragem de ponto, determinística); T8.1 imagens com o norte para cima |
