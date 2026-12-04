# PLAN-0003: RSM Models

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0003) |
| **Status** | Implemented |
| **Público** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define **como**. Os IDs de requisito (`FR-n`) se referem a `spec.md`. As regras compartilhadas (paths, unidades e eixos, texturas, materiais, ledger, resultados, lote) vêm de [PLAN-0002](../0002-ro-import-foundation/plan.md) e são usadas aqui, não repetidas. Os modelos de referência estão em [`reference-models.md`](reference-models.md), que é normativo para as verificações da §6.

## 1. Restrições e premissas

- Tudo roda nos assemblies de editor de PLAN-0002 (`Uninarok.RoImport.Core`, `Uninarok.RoImport.Editor`), apenas na thread principal. O código novo fica em `Core/Rsm/`, `Core/Formats/` (adaptador) e `Editor/Rsm/`.
- **Os arquivos RSM são lidos pela biblioteca GRF** (a classe `Rsm` de `GRF.dll`, incluindo o tratamento das versões do formato e de `.rsm2`), por meio de um único adaptador, `RoRsmReader`, em `Core/Formats/`. Nenhum código nosso faz parsing de bytes RSM (PLAN-0002 §1). Tudo depois do adaptador trabalha sobre nosso próprio tipo de dados, `RoRsm` (§4.1), o que torna as regras abaixo testáveis sem a biblioteca e sem arquivos de dados.
- Os tipos `Rsm` e `Mesh` do GRF expõem tanto membros que mapeiam um a um para campos do arquivo quanto membros que o GRF deriva para o seu próprio visualizador (os nomes `LocalPosition`, `GlobalPosition`, `GlobalRotationAxis`, `GlobalRotationAngle`, `GlobalScale`, `TransformationMatrix` aparecem no importador antigo). **O adaptador usa apenas membros que correspondem a campos do arquivo, e o mapeamento é verificado pela tarefa T0.2 antes que qualquer regra dependa dele** (§4.1). Os valores derivados do GRF são usados apenas para conferir nossos próprios resultados.
- As diferenças de versão do formato não estão totalmente documentadas (a referência do formato diz que os detalhes das versões 1.x se contradizem e não foram verificados). As regras que diferem por versão ficam isoladas em uma tabela (§4.4) que é preenchida e verificada a partir do visualizador de referência e dos dados; os dados de referência têm apenas a versão 1.4 (`reference-models.md` §5).
- Malhas, prefabs, animation clips e animator controllers são escritos por meio de `RoAssetWriter` (PLAN-0002 §4.7), no próprio lugar, pertencentes à categoria de ledger `model`. Os materiais vêm de `RoMaterialFactory` (PLAN-0002 §4.6) e pertencem à categoria `material`.
- O visualizador de referência para a comparação visual é o cliente original ou um visualizador confiável (spec §6); o visualizador de modelos do próprio GRFEditor é aceitável.
- A animação é entregue como animation clips reproduzidos por um `Animator` (spec §6, decidido; D5).

## 2. Arquitetura

Atende FR-1, FR-2, FR-9.

```
 model/…/x.rsm ──(IRoSource, PLAN-0002)──> bytes
                                             │
                                  RoRsmReader (adaptador GRF)         Core/Formats
                                             │
                                             ▼
                                    RoRsm  (nossos dados)             Core/Rsm
                                             │
        ┌────────────────┬───────────────────┼───────────────────┬──────────────────┐
        ▼                ▼                   ▼                   ▼                  ▼
  RsmHierarchy     RsmPose / RsmRules   RsmMeshBuilder     RsmShading        RsmAnimationData
  (pais primeiro)  (pose de repouso,    (dedup, submalhas) (normais)         (chaves → segundos)
                    recentralização)
        └────────────────┴───────────────────┴───────────────────┴──────────────────┘
                                             │  arrays simples, matrizes, nenhum objeto UnityEngine
                                             ▼
                        RoRsmConverter  (Editor/Rsm: orquestra, usa ctx)
             malhas ─ materiais(ctx) ─ prefab ─ animation clip ─ controller ─ ledger
```

Fluxo de dados para uma requisição `RoImport.Model("model/나무잡초꽃/버섯02.rsm")`:

1. Verificação do ledger (hash da origem, versão das regras, texturas dependentes): atual → `Skipped`.
2. Leitura pelo GRF para `RoRsm`; uma falha de leitura é um único problema `CorruptFile` (ou `UnsupportedRsmVersion`) e nenhuma saída (FR-8).
3. Construir a árvore de nós, calcular as transformações da pose de repouso e a recentralização do modelo no espaço do Ragnarok, construir os dados de malha de cada nó, converter para o espaço do Unity com `RoSpace` (PLAN-0002 §4.3).
4. Resolver cada textura por `ctx.Texture`, depois o material por `ctx.Material` (o modo de superfície vem da análise da textura, a flag de dois lados vem das faces).
5. Escrever as malhas, construir e salvar o prefab, depois o clip e o controller se o modelo for animado; registrar saídas e dependências no ledger.

O núcleo do design é que **toda regra de posicionamento é uma função pura no espaço do Ragnarok** (§4.4), convertida para o espaço do Unity em um último passo por `RoSpace`. É isso que o importador antigo não fazia: ele aplicava uma transformação global apenas ao nó raiz e corrigia os eixos caso a caso no espaço do Unity, e é daí que vêm as rotações e deslocamentos errados dos modelos de `reference-models.md` §1.

## 3. Assemblies e layout de arquivos

Atende FR-1, FR-10.

| Caminho (sob `Assets/Editor/RoImport/`) | Conteúdo | Assembly |
|---|---|---|
| `Core/Formats/RoRsmReader.cs` | adaptador: GRF `Rsm` → `RoRsm` (o único código RSM que toca tipos do GRF) | `Uninarok.RoImport.Core` |
| `Core/Rsm/Data/` | `RoRsm`, `RoRsmNode`, `RoRsmFace`, `RoRsmTexCoord`, `RoRsmPosKey`, `RoRsmRotKey`, `RoRsmScaleKey`, `RsmShadeType` | Core |
| `Core/Rsm/Tree/` | `RsmHierarchy`, `RsmTree` | Core |
| `Core/Rsm/Pose/` | `RsmRules`, `RsmPose`, `RsmBounds` | Core |
| `Core/Rsm/Mesh/` | `RsmMeshBuilder`, `RsmMeshData`, `RsmSubmesh`, `RsmShading` | Core |
| `Core/Rsm/Anim/` | `RsmAnimationData`, tipos `RsmCurve`, `RsmTiming` | Core |
| `Editor/Rsm/` | `RoRsmConverter` (`IRoConverter`), `RsmPrefabBuilder`, `RsmClipBuilder`, `RsmControllerBuilder`, `RsmOutputPaths` | `Uninarok.RoImport.Editor` |
| `Assets/Tests/EditMode/RoImport/Rsm/` | testes, `Fixtures~/` (construtores de dados `RoRsm` feitos à mão; sem fixtures binários) | `Uninarok.RoImport.Tests` |

Caminhos de saída (por `RoOutputPaths.Mirror`, PLAN-0002 §4.5). Para uma origem `model/a/b.rsm`:

| Saída | Caminho | Notas |
|---|---|---|
| Prefab | `Art/Imported/model/a/b.prefab` | objeto raiz chamado `b`, um objeto filho por nó |
| Malha por nó | `Art/Imported/model/a/b/<node>.asset` | `<node>` = nome do nó tornado seguro para arquivo; nomes duplicados recebem `_2`, `_3` na ordem do arquivo |
| Animation clip | `Art/Imported/model/a/b/b.anim`, depois `b_2.anim`, `b_3.anim` … | apenas para modelos animados; um por grupo de loop (§4.8), em ordem crescente de duração do loop |
| Animator controller | `Art/Imported/model/a/b/b.controller` | apenas para modelos animados |

Os nomes dos objetos de nó dentro do prefab mantêm os nomes originais dos nós; apenas os nomes dos arquivos de malha são tornados seguros para arquivo. Dois nós com o mesmo nome mantêm nomes de objeto distintos (`name`, `name_2`) para que os caminhos de animação continuem únicos.

## 4. Contratos dos componentes

### 4.1 Leitura: `RoRsmReader` e o tipo de dados `RoRsm`

Atende FR-8, FR-2.

```csharp
public sealed class RoRsm
{
    public int VersionMajor, VersionMinor;
    public RsmShadeType ShadeType;                 // None, Flat, Smooth; Smooth quando o arquivo não tem
    public bool HasShadeType;                      // false para versões sem ele
    public int AnimationLength;                    // nas unidades de keyframe do arquivo
    public IReadOnlyList<string> Textures;         // como armazenadas, relativas a texture/
    public IReadOnlyList<RoRsmNode> Nodes;         // ordem do arquivo
}
public sealed class RoRsmNode
{
    public string Name, ParentName;                // ParentName null ou "" para uma raiz
    public int[] TextureSlots;                     // slot local do nó -> índice em RoRsm.Textures
    public float[] OffsetMatrix;                   // 3x3, row-major, como no arquivo
    public Vector3 Offset;                         // o vetor de offset por nó do arquivo
    public Vector3 Position;
    public float RotationAngle; public Vector3 RotationAxis;
    public Vector3 Scale;
    public Vector3[] Vertices;
    public RoRsmTexCoord[] TexCoords;              // u, v (e cor onde a versão tem)
    public RoRsmFace[] Faces;
    public RoRsmPosKey[] PosKeys; public RoRsmRotKey[] RotKeys; public RoRsmScaleKey[] ScaleKeys;
}
public struct RoRsmFace { public int V0, V1, V2, T0, T1, T2, TextureSlot; public bool TwoSided; public int SmoothGroup; }
public static class RoRsmReader { public static bool TryRead(RoPath path, byte[] bytes, out RoRsm rsm, out string reason); }
```

- `RoRsm` guarda os valores do arquivo como o GRF os lê, no espaço do Ragnarok, sem conversão: matrizes e vetores como no arquivo, ângulos em radianos, tempos de keyframe nas unidades do arquivo. Nenhum valor derivado ou recentralizado.
- **Mapeamento dos membros do GRF (T0.2).** A tarefa imprime, para cada modelo de referência de `reference-models.md`, todo membro de `Rsm` e `Mesh` que possa corresponder a um campo do arquivo (o importador antigo usava `Name`, `ParentName`, `LocalPosition`, `GlobalPosition`, `GlobalRotationAxis`, `GlobalRotationAngle`, `GlobalScale`, `TransformationMatrix`, `Vertices`, `TextureVertices`, `Faces`, `TextureIndexes`, `Textures`, e o GRF também tem `ShadeType`, `AnimationLength`, `PosKeyFrames`, `RotationKeyFrames`, `ScaleKeyFrames`, `SmoothGroup`, `Rsm2` e `Rsm2Converter`), e os compara com os valores brutos já registrados para os quatro modelos reportados (um único nó, rotação e posição diferentes de zero). O resultado, uma linha por campo de `RoRsm` com o membro do GRF que o fornece, é escrito nesta seção. Os campos que o GRF não fornece (por exemplo, uma versão sem tipo de sombreamento) ficam nos valores padrão com `HasShadeType = false`.
- **Resultado da T0.2 (2026-11-17).** Verificado contra uma leitura bruta do layout RSM 1.4 para `나무잡초꽃/버섯02`, `나무잡초꽃/넝쿨01` (um único nó, rotação e posição diferentes de zero), `dewata/다약화로01` (pai e filho) e `프론테라/시계탑` (5 nós, animado): todo valor abaixo é igual ao valor bruto bit a bit. Apesar dos nomes, os membros de nó `Local*`/`Global*` do GRF são os campos simples do arquivo, não valores derivados.

  | Campo de `RoRsm` | Membro do GRF | Notas |
  |---|---|---|
  | `VersionMajor`, `VersionMinor` | `Rsm.Header.MajorVersion`, `.MinorVersion` | `Rsm.Version` (double) é o mesmo, não usado |
  | `ShadeType`, `HasShadeType` | `Rsm.ShadeType` (int: 0 nenhum, 1 flat, 2 smooth) | todo arquivo 1.x nos dados o tem; `HasShadeType` vem da linha de `RsmRules` |
  | `AnimationLength` | `Rsm.AnimationLength` | unidades do arquivo (`시계탑`: 768000) |
  | `Textures` | `Rsm.Textures` | relativas a `texture/`, separadores `\`; **precisa da codificação coreana** (abaixo) |
  | `Nodes` | `Rsm.Meshes` | ordem do arquivo |
  | `Name`, `ParentName` | `Mesh.Name`, `Mesh.ParentName` | `""` para uma raiz |
  | `TextureSlots` | `Mesh.TextureIndexes` | slot do nó → índice em `Rsm.Textures` |
  | `OffsetMatrix` | `Mesh.TransformationMatrix` (`TkMatrix3`, `[row, col]`) | row-major como no arquivo (bruto `1,0,0, 0,0,1, 0,-1,0` = linhas impressas pelo GRF) |
  | `Offset` | `Mesh.LocalPosition` | o vetor de offset do arquivo (os 3 primeiros floats após a matriz); diferente de zero em 17 nós dos dados |
  | `Position` | `Mesh.GlobalPosition` | a posição do arquivo (os 3 floats seguintes) |
  | `RotationAngle`, `RotationAxis` | `Mesh.GlobalRotationAngle`, `Mesh.GlobalRotationAxis` | radianos; eixo `(0,0,0)` com ângulo 0 significa sem rotação |
  | `Scale` | `Mesh.GlobalScale` | |
  | `Vertices` | `Mesh.Vertices` (`TkVector3`) | |
  | `TexCoords` | `Mesh.TextureVertices` (`U`, `V`, `C` cor) | |
  | `Faces[].V0..V2`, `T0..T2` | `Face.VertexIds`, `Face.TextureVertexIds` | `ushort[3]` |
  | `Faces[].TextureSlot` | `Face.TextureId` | slot local do nó; nenhum slot fora do intervalo nos dados |
  | `Faces[].TwoSided` | `Face.TwoSide != 0` | |
  | `Faces[].SmoothGroup` | `Face.SmoothGroup[0]` | o GRF armazena `int[3]`; em todas as 21.184 faces dos dados os três são iguais, valores 0 a 7 (um id de grupo inteiro, não uma máscara) |
  | `PosKeys` | `Mesh.PosKeyFrames` (`Frame`, `Position`) | por nó a partir da 1.5; nenhuma nos dados 1.4 (as chaves de posição globais da 1.4 estão vazias em todo arquivo) |
  | `RotKeys` | `Mesh.RotationKeyFrames` (`Frame`, `Quaternion` X, Y, Z, W) | 44 nós dos dados as têm |
  | `ScaleKeys` | `Mesh.ScaleKeyFrames` (`Frame`, `Scale`) | apenas 2.x; vazio para 1.x |

  **Não usados** (derivados pelo GRF ou para recursos fora do escopo): `Mesh.Parent`, `Mesh.Children` (resolvemos os pais por nome, §4.2), `Mesh.Matrix1`, `Mesh.Matrix2`, `Mesh.InvertTransformationMatrix`, `Mesh.BoundingBox`, `Mesh.CalculateBoundingBox()`, `Rsm.Box`, `Rsm.MainMesh`, `Rsm.MainMeshNames`, `Mesh.Textures` (vazio para 1.x), `Mesh.TextureKeyFrameGroup` (animação de textura, não está nesta spec), `Rsm.VolumeBoxes`, `Rsm.Alpha`, `Rsm.FrameRatePerSecond` (0 para 1.x; uma entrada de timing 2.x a verificar quando houver dados 2.x), `Rsm.ScaleKeyFrames`, `Rsm.Flatten()`, `Rsm.Downgrade()`, `Rsm2Converter`.

  **Codificação de texto.** O GRF decodifica strings com `Utilities.Services.EncodingService.DisplayEncoding`, que é UTF-8 no editor; os nomes de textura coreanos (CP949 no arquivo) saem como caracteres de substituição, o que não pode ser desfeito. O adaptador define `DisplayEncoding = EncodingService.Korean` durante a leitura e restaura o valor anterior em um `finally` (apenas thread principal, §5); com isso todos os caminhos de textura dos 140 modelos são resolvidos. Os nomes de nós nos dados são ASCII.

  **Versões e `.rsm2`.** O conjunto de dados de trabalho tem 140 arquivos `.rsm`, todos 1.4; todos carregam por `new Rsm((GRF.MultiType)bytes)` sem falha. Os dados completos do jogo têm 1.5, 2.2 e 2.3 (`reference-models.md` §6), mas nenhum deles está no conjunto de trabalho, então se `.rsm2` carrega pelo GRF no editor **não está verificado**; até que um arquivo esteja disponível, essas versões não recebem linha em `RsmRules` e são reportadas como `UnsupportedRsmVersion` (§4.1, §4.4).
- Versões: o adaptador registra a versão e repassa o que o GRF retornar para ela, incluindo `.rsm2` pelo tratamento `Rsm2` do próprio GRF se carregar no editor. Um arquivo que o GRF não consegue ler dá `false` com o motivo do GRF e o conversor reporta um único problema `CorruptFile`; uma versão que o GRF lê mas para a qual nossa tabela de regras (§4.4) não tem linha dá um único problema `UnsupportedRsmVersion` e nenhuma saída (FR-8). Nenhuma versão é adivinhada.
- O adaptador nunca lança exceção para quem o chama.

### 4.2 Hierarquia: `RsmHierarchy`

Atende FR-1.

```csharp
public sealed class RsmTree
{
    public IReadOnlyList<int> Order;               // índices de nós, todo pai antes dos filhos
    public IReadOnlyList<int> Roots;
    public int[] Parent;                           // -1 para raízes
    public IReadOnlyList<int>[] Children;
    public string[] UniqueNames;                   // nomes originais, tornados únicos (name, name_2, …)
}
public static class RsmHierarchy { public static bool TryBuild(RoRsm rsm, out RsmTree tree, out RoIssue issue); }
```

- Os pais são resolvidos por nome, independentemente da ordem do arquivo (FR-1): a ordem é uma ordenação topológica (estável: entre nós prontos ao mesmo tempo, ordem do arquivo).
- Um nome de pai que não corresponde a nenhum nó torna esse nó uma raiz e gera um aviso `RsmParentMissing`. Um ciclo faz a construção falhar com um único problema `RsmCycle` e nenhuma saída. Uma colisão de nomes mantém o primeiro nó como alvo do pai e renomeia os posteriores com `_2`, `_3`, com um aviso `RsmDuplicateName`.
- **Avisos (T2.1).** `TryBuild` retorna apenas o problema que causa a falha. Os avisos acima são coletados em `RsmTree.Warnings` (`IReadOnlyList<RoIssue>`, item = nome do nó), um por condição (um por pai ausente, um por nome duplicado), e o conversor os reporta com o modelo como referenciador. Um nó que nomeia a si mesmo como pai torna-se uma raiz com um aviso `RsmParentMissing` (o roBrowser também ignora essas autorreferências).
- O RSM versão 1.x tem uma raiz; as versões que permitem várias raízes são tratadas da mesma forma (cada raiz é recentralizada, §4.4).

### 4.3 Slots de textura e materiais

Atende FR-6, FR-7.

- O `TextureSlots[face.TextureSlot]` de um nó dá um índice em `RoRsm.Textures`; a string é interpretada como `RoPath.Parse("texture").Combine(name)` (separadores e caixa seguem PLAN-0002 §4.1). Um índice inválido é um problema `RsmBadIndex` para aquela face (a face é descartada, as outras são mantidas, um aviso por nó).
- Para cada `(texture, twoSided)` distinto usado por um nó, `ctx.Material(new RoMaterialKey(texture, surface, twoSided))` retorna o material compartilhado; `surface` vem da análise da textura (`RoMaterialFactory.SurfaceFor`, PLAN-0002 §4.6), de modo que dois modelos que usam uma textura e um modo compartilham um material (FR-7). Uma textura ausente dá o material placeholder e um aviso que nomeia a textura e o modelo.
- O tipo de sombreamento não afeta os materiais; afeta apenas as normais (§4.6).

### 4.4 Posicionamento: `RsmRules`, `RsmPose`, `RsmBounds`

Atende FR-2, FR-3. Toda esta seção trabalha no espaço do Ragnarok com vetores coluna (`p' = M·p`); a conversão para o Unity está na §4.5.

**Conjunto de regras R1** (a regra implementada pelos visualizadores RSM comuns, a ser verificada por versão pela T0.3; D1):

1. **Pose de repouso de um nó.** `restPosition` = a primeira chave de posição do nó se ele tem chaves de posição, senão `Position`. `restRotation` = a primeira chave de rotação do nó (um quaternion) se ele tem chaves de rotação, senão a rotação em torno de `RotationAxis` por `RotationAngle` (o eixo/ângulo do arquivo). `restScale` = a primeira chave de escala se a versão tem chaves de escala e o nó as tem, senão `Scale`.
2. **Matriz local.** `Local = T(restPosition) · R(restRotation) · S(restScale)`.
3. **Matriz no espaço do modelo.** `Model(n) = Model(parent(n)) · Local(n)` (pais primeiro, §4.2); para uma raiz, `Model = Local`.
4. **Matriz de vértices.** Os vértices de cada nó passam primeiro pelo próprio offset do nó: `A = [OffsetMatrix | Offset]` (a matriz de offset 3x3 com o vetor de offset como translação, `v' = OffsetMatrix·v + Offset`). `A` se aplica apenas aos vértices desse nó e **não** é herdada pelos filhos. Um vértice no espaço do modelo é `Model(n) · A(n) · v`.
5. **Recentralização (FR-3).** A partir dos vértices no espaço do modelo na pose de repouso de **todos** os nós, tomar os limites alinhados aos eixos. Com o eixo Y do Ragnarok apontando para baixo, a origem do modelo é o centro da base: `Recenter = T(-center.x, -max.y, -center.z)`. Ela é aplicada a toda raiz: `Local(root) := Recenter · Local(root)`, o que para uma raiz com chaves de posição significa somar a mesma translação a cada chave de posição.
6. A recentralização usa a pose de repouso e ignora a animação após o frame 0, como fazem os visualizadores.

- **Convenção da matriz de offset (T0.3).** Os nove floats do arquivo são três grupos de três, e **cada grupo é uma coluna** de `OffsetMatrix` (equivalentemente, a matriz do arquivo multiplica vetores linha: `v' = v · M_file`). Os dois visualizadores de referência a leem assim (roBrowser `mat3.toMat4`, BrowEdit3 `offset[i][j]` em `glm` column-major). Ler os grupos como linhas muda o resultado de 139 dos 140 modelos dos dados, então `RoRsm.OffsetMatrix` mantém a ordem do arquivo e `RsmPose` constrói a matriz como `A[r, c] = OffsetMatrix[3c + r]`; um teste fixa isso em `나무잡초꽃/버섯02` (`1,0,0, 0,0,1, 0,-1,0`).
- **Resultado de R1 (T0.3, 2026-11-17).** R1 foi verificada de três maneiras.
  1. **Contra as implementações de referência.** O código 1.x do roBrowser (`src/Loaders/Model.js`) e do BrowEdit3 (`components/Rsm.cpp`, `RsmRenderer.cpp`) foi reimplementado em um script descartável e executado nos 140 modelos dos dados. Após a recentralização própria de cada implementação, todo vértice de R1 é igual ao roBrowser dentro de 1e-5 e ao BrowEdit3 dentro de 1,4e-4 unidades do Ragnarok (arredondamento de float). Os visualizadores diferem em detalhes que se cancelam: o roBrowser ignora o vetor de offset de um modelo de um único nó, o BrowEdit3 ignora a posição da raiz e recentraliza duas vezes; qualquer translação constante do modelo inteiro desaparece na recentralização pelo centro da base, então os três dão o mesmo modelo.
  2. **Visualmente.** Os quatro modelos reportados, o grupo de controle e um modelo por arranjo de `reference-models.md` §3 (18 modelos) foram construídos com R1 em uma cena descartável e capturados de frente, de lado, de trás e de cima (`Uninarok-client/Screenshots/0003-T0.3/`). Todo modelo está de pé com o centro da base na origem; as construções fechadas mostram seu exterior; nenhum modelo está deslocado ou rotacionado.
  3. **Lateralidade (handedness).** O BrowEdit3 posiciona modelos com uma inversão de Y e Z (uma rotação), o que trata o espaço do arquivo como destro; a única inversão de Y de `RoSpace` (PLAN-0002 D6) é a única reflexão desse espaço para o espaço canhoto do Unity, então os modelos não ficam espelhados. Uma observação fica para o visualizador de referência: os planos de placa de dois lados de `외부소품/이정표01` são lidos corretamente pela face de trás (a textura está espelhada no lado para o qual seu winding aponta), que é como o plano foi autorado: o responsável comparou as 18 capturas com o visualizador de referência e elas correspondem (2026-11-17).

  | Modelo | Resultado de R1 |
  |---|---|
  | §1 버섯02, 버섯01, 넝쿨01, 덤불02 | correspondem às fórmulas do visualizador; de pé, centro da base na origem |
  | §2 덤불01, 야자수01, 성_기둥, 휘장, 이정표01 | correspondem; o lado de leitura da placa de 이정표01 a confirmar no visualizador |
  | §3 나무01, 나무기둥01, 벤치01, 입구초소, iz_bridge01 (9 nós), 시계탑 (5 nós, chaves de rotação), iz_enchant, 이즈루드초소, 동굴입구 | correspondem |
  | todos os 140 modelos | correspondem ao roBrowser e ao BrowEdit3 numericamente |

- **Valores de referência de R1 (T0.3, registrados para a T3.3).** Calculados pela implementação descartável da T0.3 sobre os valores do GRF (independente do código de produção), no espaço do Ragnarok após a recentralização: a transformação de repouso da raiz e os limites do modelo. `RsmReferenceTests` verifica o código de produção contra eles dentro de 1e-4.

  | Modelo | Posição da raiz | Rotação da raiz (x, y, z, w) | Escala da raiz | Limites mín. | Limites máx. |
  |---|---|---|---|---|---|
  | 나무잡초꽃/버섯02 | (0.046991, 1.665913, -0.145184) | (0.000000, -0.923878, 0.000000, -0.382688) | (0.090100, 0.090100, 0.090100) | (-4.358802, -5.739874, -3.774851) | (4.358802, 0.000000, 3.774849) |
  | 나무잡초꽃/버섯01 | (0.046991, 1.665913, -0.145184) | (0.000000, -0.923878, 0.000000, -0.382688) | (0.090100, 0.090100, 0.090100) | (-4.358802, -5.739874, -3.774851) | (4.358802, 0.000000, 3.774849) |
  | 나무잡초꽃/넝쿨01 | (0.226999, -40.240800, -0.000001) | (0.707108, 0.000000, 0.000000, 0.707106) | (1.000000, 1.000000, 1.000000) | (-20.000000, -80.000000, -0.000148) | (20.000000, 0.000000, 0.000148) |
  | 나무잡초꽃/덤불02 | (-8.305627, 17.983480, -3.509289) | (0.029820, -0.208807, 0.056931, 0.975843) | (0.181100, 0.181100, 0.181100) | (-25.048090, -14.989550, -24.902880) | (25.048090, 0.000000, 24.902880) |
  | 나무잡초꽃/덤불01 | (-8.305627, 19.501370, -1.240438) | (0.029820, -0.208807, 0.056931, 0.975843) | (0.181100, 0.181100, 0.181100) | (-25.048090, -13.471660, -22.634030) | (25.048090, 0.000000, 22.634030) |
  | 나무잡초꽃/야자수01 | (4.419601, 0.000000, -8.387604) | (0.000000, -0.500001, 0.000000, 0.866025) | (1.000000, 1.000000, 1.000000) | (-21.954750, -67.951930, -21.047910) | (21.954750, 0.000000, 21.047910) |
  | 프론테라/성_기둥 | (0.155977, -193.096600, 3.696754) | (0.000000, 0.831471, 0.000000, 0.555568) | (0.265800, 0.239500, 0.265800) | (-17.868410, -102.102000, -19.082910) | (17.868410, 0.000000, 19.082910) |
  | 프론테라/휘장 | (2.689514, -7.367931, -0.000003) | (0.707108, 0.000000, 0.000000, 0.707106) | (0.690800, 0.690800, 0.690800) | (-5.785612, -24.320100, -0.000045) | (5.785612, 0.000000, 0.000045) |
  | 외부소품/이정표01 | (-0.183999, -15.701740, 6.458787) | (0.707108, 0.000000, 0.000000, 0.707106) | (1.000000, 1.000000, 1.000000) | (-21.913400, -24.420230, -3.504345) | (21.913400, 0.000000, 3.504345) |
- **Tipos de sombreamento (T0.3, verificação do plano §4.6).** roBrowser: nenhum = uma normal constante `(0, -1, 0)` no espaço do arquivo, que é para cima após a inversão (a regra do plano); flat = normal da face; smooth = normais das faces somadas por (smoothing group, índice de vértice do arquivo), sem ponderação. BrowEdit3: nenhum = sem iluminação por normal (fator de luz constante), flat e smooth como o roBrowser. A regra smooth do plano difere apenas onde a spec pede: ela mescla por valor de posição (FR-5, sem costuras onde dois vértices do arquivo compartilham uma posição) e pondera pelo ângulo do canto (D3). `iz_enchant` e `이즈루드초소` (nenhum), `넝쿨01`, `동굴입구`, `iz_bridge01` (flat) e os modelos smooth foram renderizados com essas regras nas capturas acima.
- **Versões encontradas (T0.3).** Os dados de trabalho têm apenas 1.4 (140 arquivos) e nenhuma escala espelhada nem matriz de offset espelhada (nenhum determinante negativo). Os dados completos do jogo têm 1.5, 2.2 e 2.3 (`reference-models.md` §6). O BrowEdit3 mostra que a 2.x usa uma regra diferente (sem campos de posição, rotação ou escala; o vetor de offset é uma posição absoluta; os filhos usam o inverso da matriz de offset do pai; sem recentralização); isso é registrado aqui como uma pista e não recebe linha em `RsmRules` até que haja dados 2.x. A 1.5 difere da 1.4 apenas por chaves de posição por nó (lidas pelo GRF), então sua linha seria igual à da 1.4 com `hasPosKeys`; ela fica fora da tabela até que um arquivo 1.5 possa ser verificado contra um visualizador.

  | Versão | restFromFirstKey | hasScaleKeys | recenter | offsetVectorInVertexMatrix | Status |
  |---|---|---|---|---|---|
  | 1.4 | sim | não | centro da base dos limites da pose de repouso | sim | verified (T0.3) |
  | outra | — | — | — | — | `UnsupportedRsmVersion` |
- As regras vivem em `RsmRules` como uma pequena tabela indexada por `(major, minor)` de `{ restFromFirstKey, hasScaleKeys, recenter, offsetVectorInVertexMatrix }` com uma linha para 1.4 vinda dos dados de referência e uma linha padrão conservadora para outras versões 1.x que precisa ser confirmada pela T0.3 quando tal arquivo for encontrado; para uma versão sem linha e sem padrão seguro o conversor reporta `UnsupportedRsmVersion` (§4.1). Nada mais no código se ramifica pela versão.
- **Por que isso resolve as falhas de referência.** Os quatro modelos em `reference-models.md` §1 são modelos de um único nó com rotação e posição diferentes de zero, então todo o resultado depende de como a rotação, a posição, o offset e a recentralização se combinam. R1 faz isso com uma cadeia de matrizes em um espaço, e calcula os limites a partir dos nossos próprios vértices transformados em vez de valores que o GRF deriva para o seu visualizador. O grupo de controle da §2 do arquivo de referência (mesmo arranjo, não reportado como errado) faz parte dos mesmos testes, para que uma regra que conserta os quatro e quebra os cinco falhe.
- `RsmPose` expõe `ComputeRest(RoRsm, RsmTree, RsmRules) → RsmRestPose` (matrizes `Local` e `Model` por nó, `Recenter`) e `RsmBounds.OfRestPose(...)`. Ambos são puros e recebem `Matrix4x4` e `Vector3`.
- **Verificação (T0.3).** Para cada modelo de referência, R1 é executada em uma comparação descartável e seu resultado é comparado com o visualizador de referência de frente, de lado e de cima (spec FR-2). Qualquer modelo em que R1 difira é registrado com a diferença, e a regra (não o modelo) é corrigida em `RsmRules`; a tabela de comparação é guardada nesta seção (como "resultado de R1 por modelo") quando a T0.3 termina. Se os dados forçarem uma regra diferente para alguma versão, a tabela ganha outra linha; o código não muda de forma.

### 4.5 Conversão para o Unity e construção dos objetos de nó

Atende FR-2, FR-6.

- Um objeto de nó carrega `Local(n)` convertido com `RoSpace`: `localPosition = RoSpace.Point(translationOf(Local))`, `localRotation = RoSpace.Rotation(rotationOf(Local))`, `localScale = RoSpace.Scale(scaleOf(Local))`. Como a inversão de Y é uma conjugação, a translação, a rotação e a escala se decompõem da mesma forma antes e depois (PLAN-0002 §4.3), então a cadeia de matrizes da §4.4 e a hierarquia de transforms do prefab concordam. Um componente de escala negativo (modelo espelhado) continua sendo um `localScale` negativo; o Unity inverte o culling para determinantes negativos, então os nós espelhados são renderizados corretamente (FR-2).
- Os vértices da malha de um nó são `RoSpace.Point(A·v)` (o offset próprio do nó embutido, §4.4 passo 4). Se o determinante de `OffsetMatrix` for negativo, o winding dos triângulos é invertido mais uma vez, para que a orientação final seja para fora (FR-6).
- Winding dos triângulos: um construtor de malhas chama `RoSpace.ReverseWinding` uma vez, para a conversão, mais a inversão extra acima quando a matriz de offset espelha. Nenhum outro lugar inverte o winding (PLAN-0002 §4.3).
- Coordenadas de textura: `uv = (u, 1 - v)`, como no importador antigo, aplicada uma vez no construtor de malhas (§4.6).

### 4.6 Malhas: `RsmMeshBuilder` e `RsmShading`

Atende FR-4, FR-5, FR-6.

```csharp
public sealed class RsmMeshData
{
    public Vector3[] Positions; public Vector3[] Normals; public Vector2[] Uvs;     // espaço do Unity, local ao nó
    public IReadOnlyList<RsmSubmesh> Submeshes;                                      // ordenadas por (índice de textura, twoSided)
}
public sealed class RsmSubmesh { public int TextureIndex; public bool TwoSided; public int[] Triangles; }
public static class RsmMeshBuilder
{
    public static RsmMeshData Build(RoRsmNode node, RsmShadeType shade, bool hasShadeType, in Matrix4x4 vertexMatrix,
                                    bool reverseExtraWinding, RoReport report);
}
```

**Desduplicação de vértices (FR-4).**

1. As posições são mescladas por valor: o `(x, y, z)` convertido como padrões de bits de float exatos, com `-0` normalizado para `0`. Dois índices de vértice do arquivo com coordenadas iguais são uma posição.
2. Uma **chave de vértice** é `(posição mesclada, padrões de bits de u, v, chave do grupo de normal)`. Cada chave distinta vira um vértice; cada canto de face procura sua chave. A contagem de vértices portanto é igual ao número de pares (posição, coordenada de textura) distintos, mais vértices extras apenas onde a regra de sombreamento abaixo exige normais diferentes na mesma posição e coordenada.
3. As faces mantêm sua ordem dentro de uma submalha. Faces duplicadas e degeneradas no arquivo são mantidas como estão (a referência do formato observa que existem duplicatas; o cliente original as desenha), mas uma face de área zero não contribui para as normais.
4. Os índices são de 16 bits, a menos que um nó tenha mais de 65.535 vértices; então são de 32 bits.

**Normais (FR-5): `RsmShading`.** A chave do grupo de normal de um canto de face depende do tipo de sombreamento:

| Tipo de sombreamento | Chave do grupo de normal | Resultado |
|---|---|---|
| Smooth, ou a versão não tem tipo de sombreamento | `(posição mesclada, face.SmoothGroup)` | as faces que se encontram em uma posição e estão no mesmo smoothing group compartilham uma normal, **inclusive através de costuras de textura** porque a posição é mesclada por valor, não por (posição, uv); as faces em grupos diferentes mantêm uma aresta dura; uma versão sem smoothing groups tem toda face no grupo 0, que é suave em todo lugar como no cliente original |
| Flat | a normal da face, arredondada a 1e-4 (D11) | cada face mantém sua própria normal (facetas nítidas); faces coplanares compartilham seus cantos |
| Nenhum | uma constante | todos os vértices recebem uma normal fixa (para cima, no espaço do Unity), o que dá o aspecto uniforme de um modelo sem sombreamento; verificado nas referências `iz_enchant` e `이즈루드초소` na T0.3 |

- Uma normal compartilhada é a soma das normais das faces naquela posição e grupo, **ponderada pelo ângulo do canto** de cada face naquela posição e depois normalizada. A ponderação por ângulo torna o resultado independente de como uma superfície é triangulada.
- As normais das faces vêm do triângulo convertido após a correção do winding, então apontam para fora por construção.
- A igualdade de smoothing group usa o inteiro `SmoothGroup` que o GRF reporta; se a T0.2 mostrar que o campo é uma máscara de bits em alguma versão, a igualdade passa a ser "as máscaras se intersectam" (uma mudança de uma linha em `RsmShading.SameGroup`, coberta por um teste).
- **Nota sobre a spec (D3).** A aceitação do FR-4 conta pares (posição, UV) distintos; uma aresta dura (sombreamento flat, ou smoothing groups diferentes) em que duas faces compartilham posição e UV precisa de dois vértices com normais diferentes, então a contagem ali é maior exatamente por esses vértices. Os testes afirmam a igualdade exata para modelos smooth e "(posição, uv, grupo de normal) distintos" para os demais; a redação da spec é levantada com o responsável (§8 D3).

**Submalhas (FR-6).** As faces são agrupadas por `(índice de textura, twoSided)` em submalhas, em ordem crescente, de modo que um nó tem no máximo uma submalha por textura por tipo de lado. Uma face de dois lados vai para uma submalha de dois lados e a chave do material carrega `twoSided = true` (§4.3); as faces de um lado descartam o verso por culling. As faces de dois lados **não** são duplicadas no buffer de índices.

### 4.7 Prefab: `RsmPrefabBuilder`

Atende FR-1, FR-7, FR-10.

- Um `GameObject` raiz em memória com o nome do modelo; um filho por nó, criado em `RsmTree.Order`, com pai definido pela árvore, nomeado com `UniqueNames`, com transforms locais da §4.5. Os nós com pelo menos uma face recebem um `MeshFilter` (o asset de malha do nó) e um `MeshRenderer` (materiais na ordem das submalhas, projeção e recebimento de sombras deixados nos padrões do Unity, light probes desligadas, conforme os não objetivos da SPEC-0003).
- (T6.3) O salvamento passa por um novo `RoAssetWriter.SavePrefab(path, root)` (caminho verificado contra as raízes de saída, pasta criada, `PrefabUtility.SaveAsPrefabAsset` dentro), de modo que o writer continua sendo o único código que escreve assets (PLAN-0002 4.7).
- O prefab é salvo com `PrefabUtility.SaveAsPrefabAsset` no caminho espelhado, e então o objeto em memória é destruído. Salvar em um caminho existente substitui seu conteúdo e mantém seu GUID; as referências de malha e material são a objetos de asset (malhas inseridas/atualizadas primeiro por `RoAssetWriter.UpsertObject`, no próprio lugar, PLAN-0002 §4.7), então as referências ao modelo a partir de mapas (PLAN-0006) sobrevivem à reconversão (SPEC-0002 FR-5).
- Malhas e materiais são assets separados do modelo (FR-10): uma malha pode ser atribuída a um collider, um material pode ser alterado sem tocar na origem.
- Um modelo sem animação não tem `Animator` nem scripts; um modelo com animação também recebe o `Animator` da §4.8.

### 4.8 Animação: `RsmAnimationData`, `RsmClipBuilder`, `RsmControllerBuilder`

Atende FR-9.

```csharp
public sealed class RsmAnimationData
{
    public IReadOnlyList<RsmLoopGroup> Loops;      // um por duração de loop de nó distinta, crescente por duração
}
public sealed class RsmLoopGroup
{
    public int LengthUnits; public float LengthSeconds;   // o tempo da última chave dos nós, e via RsmTiming
    public IReadOnlyList<RsmNodeCurves> Nodes;     // apenas nós com keyframes que fazem loop nesta duração
}
public sealed class RsmNodeCurves { public int Node; public RsmKey<Vector3>[] Position; public RsmKey<Quaternion>[] Rotation; public RsmKey<Vector3>[] Scale; }
public readonly struct RsmKey<T> { public float Time; public T Value; }
public static class RsmTiming { public const float SecondsPerUnit = 0.001f; }                  // verificado pela T0.4
```

- **As chaves são convertidas uma vez, no Core.** As chaves de posição passam por `RoSpace.Point`; para uma raiz, incluem a translação de `Recenter` (§4.4 passo 5). As chaves de rotação (quaternions) viram matrizes, passam por `RoSpace.Rotation` e voltam a quaternions (esta é a conjugação pela inversão de Y; para um quaternion `(x, y, z, w)` dá `(-x, y, -z, w)`, o que os testes afirmam). As chaves de escala não mudam. Os sinais das chaves são mantidos como no arquivo (sem inversão para o caminho curto): a referência mistura os quaternions armazenados como estão, e `라헬/분수` tem chaves consecutivas a 174° de distância cujo caminho depende disso (T0.4).
- **Timing (D4, verificado pela T0.4).** Os tempos das chaves e `AnimationLength` da 1.x são **milissegundos**: `RsmTiming.SecondsPerUnit = 0.001`. Esta é a unidade do BrowEdit3 (`tick = time * 1000`) e foi confirmada pelo responsável contra o visualizador de referência em `프론테라/시계탑` (ponteiro dos minutos: 49 chaves espaçadas de 16000, 90° cada, uma volta em 64 s; ponteiro das horas: 5 chaves espaçadas de 192000, uma volta em 12,8 min; ambos no sentido horário vistos do mostrador) e em `라헬/분수`. O espaçamento de chaves de 160 unidades comum nos dados é 0,16 s. A 2.x multiplica os tempos pela taxa de quadros do cabeçalho (BrowEdit3), uma pista para quando existirem dados 2.x.
- **Loop (T0.4).** Cada nó animado faz loop no **seu próprio tempo da última chave**, não em `AnimationLength` (BrowEdit3: `tick = time % lastKey.time`; confirmado em `라헬/분수`, cujos nós `Object*` fazem loop em 12,8 s e os nós `Cylinder*` em 19,36 s enquanto `AnimationLength` é 12,8 s). A última chave é alcançada no fim do loop e o próximo loop começa na primeira chave; o segmento da última chave de volta à primeira nunca é interpolado. Um nó cujo tempo da última chave é 0 mantém sua primeira chave. `AnimationLength` não é usado na reprodução.
- **Interpolação de rotação (T0.4).** Entre duas chaves a referência mistura os quaternions linearmente e normaliza (`glm::mix` + `normalize`), que é como o Unity amostra uma curva de `localRotation` com tangentes lineares. Portanto as curvas de rotação são escritas chave por chave com tangentes lineares, sem chaves extras e sem mudanças de sinal. As curvas de posição e escala são lineares com tangentes lineares. As chaves são escritas em ordem de tempo; o resultado é determinístico.
- **Clips.** Os nós são agrupados por duração de loop (`RsmLoopGroup`). Um `AnimationClip` por grupo, com curvas de `localPosition`, `localRotation` e `localScale` no caminho de cada nó do grupo (caminho = nomes a partir da raiz, `UniqueNames`), loop time ligado, duração = a duração do loop do grupo, primeira chave no tempo 0 (a pose de repouso da §4.4). Os nós sem chaves mantêm sua transformação estática. A maioria dos modelos tem um grupo; `라헬/분수` tem dois.
- **Reprodução.** O prefab recebe um `Animator` cujo controller é `b.controller` (`UnityEditor.Animations.AnimatorController`): uma layer por grupo de loop (layer 0 base, as outras sobrescrevem com peso 1; seus nós são disjuntos, então nenhuma layer sobrescreve outra), cada uma com um estado `Play` em loop que contém o clip do grupo, estado padrão, sem transições, sem parâmetros. O animator usa `cullingMode = CullUpdateTransforms` (sem atualização de transforms enquanto fora da tela) e sem root motion. Nada aqui precisa de um script de runtime, então o assembly do importador continua apenas de editor e o prefab referencia apenas tipos do Unity.
- **Orçamento (FR-9, D5).** O "orçamento acordado" da spec é proposto aqui e faz parte da aprovação do plano: um mapa com 200 instâncias de um modelo animado produz **nenhuma alocação gerenciada por quadro** em regime estável (o `GC.Alloc` do Unity Profiler é zero para a atualização do animator), e custa no máximo **0,5 ms** de atualização de animação na thread principal por quadro em um build standalone de desenvolvimento na máquina de desenvolvimento do responsável, com instâncias fora da tela custando quase nada (culling). Medido por T9.x com 200 instâncias da torre do relógio; se o orçamento não for atingido, o plano de contingência está em D5.

### 4.9 Conversor: `RoRsmConverter`

Atende FR-8, FR-10 (e usa SPEC-0002 FR-5, FR-6, FR-10, FR-16).

```csharp
public sealed class RoRsmConverter : IRoConverter       // registra RoJobKind.Model
{
    public const int RulesVersion = 1;
    public RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath path);    // retorna o prefab
}
```

- `RoJobKind.Model` é adicionado ao enum e a `RoConverterRegistry` de PLAN-0002 §4.10 com o wrapper de uma linha `RoImport.Model(string roPath)`.
- Passos como na §2. A entrada de ledger (categoria `model`) lista como saídas o prefab, toda malha, e o clip e o controller se presentes; como dependências o hash da origem de cada textura que o modelo usa (o modo de superfície, e portanto o material, depende do conteúdo da textura). Uma mudança no conteúdo de uma textura torna o modelo obsoleto (stale); uma mudança na versão das regras torna todo modelo obsoleto.
- Um modelo com falha nunca interrompe um lote: `RoReport.Fail` com o motivo; nenhuma saída parcial é deixada (as saídas só são escritas depois que o modelo inteiro é construído em memória; uma falha durante a escrita remove a entrada do ledger e deixa as saídas anteriores intactas).
- As condições esperadas (textura ausente, versão não suportada, índice inválido, nome duplicado) são avisos (PLAN-0002 §4.9) e novos valores de `RoIssueCode`: `UnsupportedRsmVersion`, `RsmParentMissing`, `RsmCycle`, `RsmDuplicateName`, `RsmBadIndex`.
- O menu e a janela (PLAN-0002 §4.11) ganham o tipo `Model` e a entrada `Tools/Ragnarok/Convert All Models` (`Enumerate("model/")`, extensões `.rsm` e `.rsm2`).

## 5. Threading e ciclo de vida

Atende FR-9, FR-10.

- Apenas thread principal, síncrono, dentro do lote de PLAN-0002 §4.10. O código puro de `Core/Rsm` usa arrays e structs amigáveis à alocação e não tem dependências de objetos Unity, exceto tipos matemáticos.
- O objeto de prefab em memória, as malhas temporárias e o controller são criados e destruídos dentro de uma chamada de `Convert`; nenhum sobrevive a ela. Os modelos grandes (o maior, `라헬/분수`, tem 23 nós e 1078 keyframes) são construídos nó a nó e liberados antes do próximo.
- Em runtime nada deste plano roda. O player vê apenas prefabs, malhas, materiais, clips e controllers.

## 6. Plano de testes

Atende todo FR da spec. Testes NUnit EditMode em `Uninarok.RoImport.Tests` (comando em `CLAUDE.md` §2). Os testes que precisam do conjunto de dados real são marcados com `[Category("NeedsData")]` e são ignorados com uma mensagem quando a pasta de origem está ausente; todo teste puro constrói seu `RoRsm` em código.

| Classe de teste | FR | Verificações |
|---|---|---|
| `RsmHierarchyTests` | 1 | filho listado antes do pai dá a árvore correta; nomes mantidos; nomes duplicados recebem `_2` e um aviso; pai ausente cria uma raiz com um aviso; um ciclo falha com um problema; a ordem é estável |
| `RsmPoseTests` | 2, 3 | casos calculados à mão: nó identidade; apenas rotação; apenas posição; posição + rotação (a classe das falhas de referência); matriz de offset aplicada aos vértices do nó e **não** ao seu filho; a rotação do pai move o filho; a pose de repouso da primeira chave prevalece sobre os campos estáticos; escala espelhada; `Recenter` coloca o centro da base dos limites na origem e desloca as chaves de posição; o mesmo modelo com a fórmula do importador antigo falha no teste (guarda contra reintroduzi-la) |
| `RsmSpaceConversionTests` | 2, 6 | `localPosition/Rotation/Scale` do Unity de um nó compostos com seus vértices de malha são iguais a `RoSpace.Matrix(Model·A)` aplicada ao vértice do Ragnarok, para nós aleatórios; um cubo unitário tem volume com sinal positivo (voltado para fora) antes e depois de uma escala espelhada e de uma matriz de offset espelhada |
| `RsmMeshBuilderTests` | 4 | um cubo com UVs por face → 24 vértices; um cubo com UV contínua → 8; uma faixa que aproxima um cilindro → vértices iguais ao número de pares (posição, uv) distintos (smooth); vértices duplicados do arquivo com valores iguais são mesclados; um modelo com faces duplicadas mantém ambas |
| `RsmShadingTests` | 5 | smooth: um cilindro com uma costura de UV tem normais iguais nos dois lados da costura; a ponderação por ângulo é independente da triangulação de um quad plano; flat: cada face mantém sua normal e a contagem de vértices sobe exatamente pelos cantos duplicados; dois smoothing groups mantêm uma aresta dura; nenhum: normal constante; sem tipo de sombreamento na versão: smooth |
| `RsmSubmeshTests` | 6, 7 | as faces são agrupadas por (textura, twoSided) em ordem crescente; faces de dois lados não são duplicadas; a chave de material de um grupo de dois lados tem `twoSided = true`; um índice de slot de textura ausente descarta essa face com um aviso |
| `RsmAnimationTests` | 9 | as chaves convertem: posição por `RoSpace.Point` (mais recentralização para raízes), rotação `(x,y,z,w) → (-x,y,-z,w)`, escala inalterada; `RsmTiming` mapeia unidades para segundos; a subdivisão de slerp mantém a rotação amostrada dentro de 0,5° do slerp exato para pares de chaves aleatórios; continuidade de sinal |
| `RsmWriterTests` | 1, 10 | converter um pequeno modelo feito à mão para a raiz de saída descartável produz o prefab, as malhas e os materiais como assets separados com os caminhos da §3; atribuir uma malha a um `MeshCollider` e editar um material não tocam a origem; a hierarquia do prefab é igual à árvore |
| `RsmIdempotencyTests` | (0002 FR-5, FR-16) | a segunda conversão é `Skipped`; uma segunda conversão forçada deixa toda malha, material, clip e controller idênticos byte a byte e todo GUID inalterado; apagar apenas o prefab e reexecutar o restaura com malhas inalteradas |
| `RsmReferenceTests` (`NeedsData`) | 2, 4, 5, 8 | cada modelo de `reference-models.md` converte sem falhas; para os quatro modelos reportados como errados e o grupo de controle, a transformação de repouso da raiz e os limites correspondem à tabela registrada pela T0.3; as contagens de vértices são menores que as do importador antigo (3 por face) com contagem de triângulos igual; um lote sobre a pasta `model/` completa converte todo arquivo ou lista cada falha uma vez; qualquer arquivo não 1.4 encontrado é convertido ou reportado uma vez |

**Verificações manuais** (registradas no PR com capturas de tela, referenciadas a partir de `reference-models.md`):

- FR-2: todo modelo das tabelas de referência, de frente, de lado e de cima, contra o visualizador de referência, lado a lado (`reference-models.md` §1 primeiro).
- FR-5: um modelo curvo (tronco de `야자수01`, um barril) não tem facetas nem costuras nas bordas de textura; `넝쿨01`, `동굴입구` e `iz_bridge01` (flat) mantêm arestas nítidas; `iz_enchant` e `이즈루드초소` (nenhum) correspondem à referência.
- FR-9: os ponteiros da torre do relógio se movem na velocidade e direção originais; a medição do orçamento de 200 instâncias da §4.8 com o Profiler.
- O FR-3 é encerrado junto com a verificação de contato com o chão da SPEC-0006 em prontera, izlude e prt_fild08 (encerrado em 2026-11-19, TASKS-0006 T8.2).

## 7. Migração e compatibilidade

- `RsmImpoter.cs` (um `ScriptedImporter` em `.rsm`), `RsmImpoter.bkp.cs` e os auxiliares de `UtilExtensions.cs` que só ele usa são apagados pela última tarefa da implementação deste plano. `UtilExtensions.cs` só é apagado quando nenhum arquivo restante o usa; os usuários restantes (os importadores de GND, GAT e RSW) são removidos por PLAN-0004 a PLAN-0006, e o último deles o apaga.
- Os modelos importados pelo importador antigo são sub-assets dos arquivos de origem `.rsm`, que ficam ocultos do Unity (PLAN-0002 §7); nada deles é referenciado por cenas commitadas, exceto a busca de prefab do `RswImporter`, que o PLAN-0006 substitui. Nenhuma migração de dados é necessária.
- O PLAN-0006 (cena do mapa) posiciona os prefabs deste plano. O contrato entre eles é exatamente: o prefab no caminho espelhado (§3), cuja raiz não tem transformação própria e cuja origem é o centro da base dos limites da pose de repouso (§4.4).
- Os assets de saída são cobertos pela regra de caminho LFS de PLAN-0002 §7 (`*.asset` sob `Art/Imported/`). Prefabs, clips e controllers permanecem texto.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | Um conjunto de regras R1 no espaço do Ragnarok, construído a partir dos nossos próprios limites e de uma cadeia de matrizes; diferenças de versão em uma pequena tabela; uma comparação de referência descartável (T0.3) a verifica antes da implementação | Reutilizar os valores derivados `Global*`/`Local*` do GRF (servem ao visualizador do GRF, seu significado não é documentado, e o uso deles pelo importador antigo é a provável origem dos posicionamentos errados); correções por modelo (não escala para o conjunto de dados completo) |
| D2 | A biblioteca GRF lê o RSM; o adaptador produz nosso próprio `RoRsm`; as regras são testadas em objetos `RoRsm` construídos à mão | Fazer o parsing dos bytes RSM nós mesmos (decisão do responsável: ler pelo GRF); aplicar as regras diretamente sobre os tipos do GRF (intestável sem dados, acopla toda regra à biblioteca) |
| D3 | A chave de vértice é (posição mesclada, uv, grupo de normal); o sombreamento smooth mescla através de costuras de textura por valor de posição; as contagens são iguais aos pares (posição, uv) distintos para modelos smooth e só sobem onde arestas duras precisam de normais separadas | Desduplicar por (índice de posição, índice de uv) (não mescla valores iguais, perde costuras); fazer a média das normais em todas as faces independentemente dos grupos (arredonda arestas nítidas); recalcular as normais com `RecalculateNormals` do Unity (divide em toda costura de uv, que é o bug de iluminação do importador antigo). **A redação da aceitação do FR-4 na spec deve ser alinhada a isto (responsável)** |
| D4 | O timing da animação em uma constante mais uma coluna por versão, verificado na torre do relógio | Fixar no código por modelo; confiar em um número de uma nota do formato sem a referência |
| D5 | Clip + `Animator` com um controller de um estado por modelo, sem script de runtime; modo de culling `CullUpdateTransforms`; orçamento da §4.8 | Um componente de runtime próprio que amostra keyframes (precisa de um assembly de runtime e quebra o importador apenas de editor); um componente `Animation` legado (caminho obsoleto, menos controle de culling); gravar a animação em vertex shaders (a animação rígida de nós não precisa; sistema extra grande). **Se o orçamento não for atingido:** desabilitar o `Animator` por instância quando fora da tela, depois um amostrador de runtime em um assembly de runtime separado decidido em um novo plano |
| D6 | Uma malha por nó, os nós permanecem separados (não objetivo da spec), com o offset próprio do nó embutido em seus vértices | Mesclar nós estáticos (não objetivo); embutir a cadeia inteira nos vértices (quebra a animação) |
| D7 | As faces de dois lados vão para submalhas separadas com um material de dois lados | Duplicar os triângulos com winding invertido (dobra os dados de índices, quebra as normais smooth); tornar modelos inteiros de dois lados (paredes transparentes e z-fighting) |
| D8 | Os assets de malha e animação são arquivos separados por nó e por modelo | Sub-assets do prefab (somente leitura no editor, o FR-10 da spec proíbe) |
| D9 | (T0.2, T0.3, 2026-11-17) Os grupos de arquivo da matriz de offset são colunas; o leitor define a codificação de exibição do GRF como coreana durante a leitura; a tabela de regras tem uma linha verificada apenas para 1.4, e 1.5 e 2.x continuam `UnsupportedRsmVersion` até que um arquivo dessa versão seja verificado | Ler a matriz como linhas (rotaciona 139 de 140 modelos de forma errada); corrigir a posteriori nomes de textura corrompidos (com perdas); uma "linha padrão conservadora" adivinhada para outras versões 1.x (primeiro rascunho da §4.4: nada nos dados de trabalho pode verificá-la) |
| D10 | (T0.4, 2026-11-17) Tempos de chave 1.x em milissegundos; loop por nó no tempo da última chave do nó, um clip e uma layer de animator por duração de loop distinta; mistura linear de quaternions escrita chave por chave (a amostragem de curva própria do Unity), sem subdivisão de slerp e sem inversões de sinal | Um clip de `AnimationLength` para o modelo inteiro (período errado para os nós de 19,36 s de `라헬/분수`); um clip do mínimo múltiplo comum das durações de loop (25,8 min para `라헬/분수`); subdivisão de slerp (primeiro rascunho da §4.8: a referência não faz slerp, então mudaria o movimento); inverter os sinais das chaves para o caminho curto (muda as oscilações de 174° de `라헬/분수`) |
| D11 | (T4.4, 2026-11-18) O sombreamento flat define o grupo de normal de um canto pela normal da face (arredondada a 1e-4), não pelo índice da face: faces coplanares compartilham seus cantos, toda aresta entre faces de normais diferentes continua dura. Os modelos de referência flat caem abaixo de três vértices por face como o FR-4 pede | Índice da face (primeiro rascunho da §4.6): os modelos flat `넝쿨01`, `동굴입구`, `iz_bridge01` mantinham exatamente três vértices por face, duplicando cantos cuja posição, uv e normal são todas iguais |
| D12 | (T7.1, T7.2, 2026-11-18; regra do responsável: qualquer coisa acima de um `.tga`) O nome de textura de um modelo é resolvido antes de ser requisitado: um `.tga` com um `.bmp`, senão um `.png`, de mesmo nome ao lado usa esse arquivo; um `.png` com um `.bmp` usa o `.bmp` (PLAN-0002 D19). A chave do material e a dependência do ledger nomeiam o arquivo realmente usado | Requisitar o nome como escrito: o pipeline de texturas redireciona para o `.bmp`, mas a chave do material manteve o `.tga` (duas chaves eram donas de um arquivo de material) e o ledger registrou o `.tga` com um hash vazio, então `izlude/iz_enchant` era reconstruído a cada execução |

Itens para a aprovação do responsável: a redação da spec em D3, e o orçamento de animação da §4.8 (D5).

## 9. Riscos

| Risco | Mitigação |
|---|---|
| A semântica dos membros do GRF difere dos campos do arquivo de maneiras que os nomes não revelam | A T0.2 mapeia e verifica todo membro contra valores brutos dos modelos reportados antes que qualquer regra dependa dele; os membros derivados nunca são usados |
| R1 é a regra comumente implementada mas não documentada de forma autoritativa; alguma versão ou arranjo difere | A T0.3 compara todo modelo de referência com o visualizador de referência antes da implementação; a tabela de regras isola as diferenças de versão; o grupo de controle protege contra consertar um caso e quebrar outro |
| Os dados têm apenas a versão 1.4 e nenhuma escala espelhada (`reference-models.md` §5) | Versões não suportadas avisam uma vez e não produzem saída; testes sintéticos cobrem escala espelhada e o espelhamento da matriz de offset; uma varredura dos dados completos extraídos em busca de outras versões faz parte da T0.3 quando disponível |
| Os smoothing groups podem ser uma máscara de bits em algumas versões | Troca de uma linha em `SameGroup`, coberta por testes (§4.6) |
| A unidade de keyframe e o comportamento de loop são premissas | A T0.4 verifica na torre do relógio e no modelo de estresse `라헬/분수`; uma constante para mudar |
| 200 instâncias animadas excedem o orçamento | Cadeia de contingência da D5; a medição é uma tarefa, não uma esperança |
| A serialização do prefab não é idêntica byte a byte em um novo salvamento forçado (IDs de objeto dentro do prefab) | O teste de determinismo compara malhas, materiais, clips e controllers byte a byte e o prefab por estrutura; se o prefab diferir textualmente o plano o registra e o FR-16 da SPEC-0002 é lido como aplicável apenas aos arquivos de dados (responsável) |
| Um modelo muito grande excede índices de 16 bits | Índices de 32 bits são escolhidos por nó (§4.6) |
| Nomes coreanos em nomes de arquivos de malha | Os nomes de nós são tornados seguros para arquivo (caracteres inválidos substituídos, coreano mantido); os testes usam um nó com nome coreano |

## 10. Rastreabilidade

| FR | Seções do plano | Evidência (TASKS-0003 T8.5, 2026-11-18) |
|---|---|---|
| FR-1 | 3, 4.2, 4.7, 6 | `RsmHierarchyTests` (filho antes do pai, nomes, duplicatas, pai ausente, ciclo, várias raízes); `RsmWriterTests.PrefabHierarchy_EqualsTheTree_WithUniqueNames`; `RsmOutputPathsTests` |
| FR-2 | 2, 4.1, 4.4, 4.5, 6 | `RsmPoseTests`, `RsmSpaceConversionTests` (incl. escala espelhada e matriz de offset, guarda da fórmula antiga); `RsmReferenceTests` parte 1 e `RsmReferenceConversionTests` (transformações de raiz e limites registrados dos modelos reportados e de controle); T0.3: R1 é igual ao roBrowser e ao BrowEdit3 nos 140 modelos, e o responsável comparou as 18 capturas com o visualizador de referência |
| FR-3 | 4.4, 6 | Regra: centro da base dos limites da pose de repouso na origem, `RsmPoseTests.Recenter_*`, y máx. dos limites de referência = 0. **Encerrado (2026-11-19):** verificação de contato com o chão da SPEC-0006 (TASKS-0006 T0.4, T7.1, T8.2): 29 instâncias dos mapas de referência posicionadas no chão ficam na distância que o visualizador de referência mostra (diferença 0,000, tolerância 0,05). |
| FR-4 | 4.6, 6 | `RsmMeshBuilderTests` (cubo 24/8, costura, mesclagem por valor, 16/32 bits); `RsmReferenceTests` parte 2 (todo modelo de referência abaixo de 3 vértices por face, contagens = (posição, uv[, grupo de normal]) distintos); D11 |
| FR-5 | 4.6, 6 | `RsmShadingTests` (costura, ponderação por ângulo, flat, grupos, nenhum, sem tipo de sombreamento); `RsmReferenceTests` parte 2 (amostras nenhum, flat e smooth); capturas da T0.3 das amostras de sombreamento vistas pelo responsável |
| FR-6 | 4.3, 4.5, 4.6, 6 | `RsmSubmeshTests` (agrupamento, dois lados não duplicado, chave de material); `RsmSpaceConversionTests` (voltado para fora); `RsmWriterTests.TwoSidedFaces_UseTheTwoSidedMaterial` |
| FR-7 | 4.3, 4.7, 6 | `RsmWriterTests` (materiais compartilhados do pipeline, 1000 nós um material, resolução tga/png/bmp D12) |
| FR-8 | 4.1, 4.9, 6 | `RoRsmReaderTests` (34 modelos de referência contra uma leitura bruta, entrada truncada e vazia); `RsmWriterTests.FailingModel_*`; T7.1/T7.2: 140 de 140 modelos convertem, nova execução tudo Skipped sem arquivo alterado (`reference-models.md` §8). 1.5 e 2.x: `UnsupportedRsmVersion` (D9), nenhum nos dados de trabalho |
| FR-9 | 4.8, 5, 6 | `RsmAnimationTests`; `RsmWriterTests.AnimatedModel_*`, `TwoLoopLengths_*`; T0.4: timing, direção e loop da torre do relógio e da fonte confirmados pelo responsável. O orçamento de 200 instâncias não foi medido (T8.3 removida pelo responsável) |
| FR-10 | 3, 4.7, 4.9, 6 | `RsmWriterTests.MeshAndMaterial_AreEditableWithoutTouchingTheSource`, assets de malha/material separados; `RsmIdempotencyTests` (skip, nova execução forçada idêntica byte a byte, GUIDs mantidos) |
