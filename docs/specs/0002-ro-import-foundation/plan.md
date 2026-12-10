# PLAN-0002: Fundação de Importação do Ragnarok

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0002) |
| **Status** | Implemented |
| **Público** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define **como**. Os IDs de requisito (`FR-n`) remetem ao `spec.md`. Os planos por formato (PLAN-0003 a PLAN-0007) se apoiam nos contratos daqui. Onde este plano fixa uma regra para todos os conversores (unidades, caminhos, materiais, ledger), os planos de formato a referenciam e não a repetem.

## 1. Restrições e premissas

- Unity 6 (6000.x) com URP 17.7 (de `Packages/manifest.json`), C# conforme suportado pelo editor, perfil .NET Standard 2.1.
- Todo o código do importador é **somente de editor** (FR-14). As APIs do Unity rodam apenas na thread principal (CLAUDE.md, spec §6).
- Raízes de saída (a spec §6 deixa as pastas para este plano): `Assets/Art/Imported/` para assets visuais, `Assets/Data/` para assets de dados (a `Assets/Data/Map/` existente é mantida para dados de mapa). Presume-se que a raiz de arte fique sob `Assets/`; o responsável a escreveu como `Art/Imported/`.
- Raiz de origem: a pasta `Assets/Editor/GRF Resources~/data` (§4.2, decisão D2). Os caminhos do Ragnarok são relativos a `data`.
- A unidade de conversão é um **arquivo de origem** (um caminho do Ragnarok). Um arquivo de origem produz uma ou mais saídas; o ledger (§4.8) registra quais.
- Dependências: o Unity Test Framework (`com.unity.test-framework`, de primeira parte, adicionado ao `Packages/manifest.json`; o PLAN-0001 adiciona o mesmo pacote). Nenhuma biblioteca de terceiros nova é adicionada. **A biblioteca GRF existente** (a `GRF.dll` do GRFEditor, com `Encryption.dll`, `ErrorManager.dll`, `Utilities.dll`, em `Assets/Editor/Library/`) **lê todos os formatos de arquivo do Ragnarok** (imagens agora; RSM, RSW, GND, GAT, SPR, ACT e PAL nos planos de formato). O código do importador nunca interpreta bytes de arquivo por conta própria (sem `BinaryReader`, sem decodificadores escritos à mão): ele entrega os bytes ao GRF por um adaptador fino em `Core/Formats/` (§4.4) e trabalha com o resultado. A fundação lê arquivos de uma pasta em disco, não de arquivos GRF (spec §3); localizar um arquivo e ler seus bytes é acesso a arquivo simples, interpretá-los é trabalho do GRF.
- Os assets gerados são commitados (spec §6). As saídas binárias grandes (meshes, texturas) são cobertas por regras de caminho do Git LFS (§7).
- Os dados de referência são a pasta `Assets/Editor/GRF Resources~/data` com os mapas e modelos listados em `0003-rsm-models/reference-models.md`.

## 2. Arquitetura

Atende FR-2, FR-5, FR-6, FR-13, FR-14.

```
                    Menu / janela (§4.11)        Código: RoImport.* (§4.10)
                                   \              /
                                    v            v
                         RoImportContext  (origem, writer, ledger, report, raízes)
                                          |
        +---------------------------------+--------------------------------+
        v                                 v                                v
  Conversores de formato            Serviços compartilhados            RoAssetWriter (§4.7)
  (PLAN-0003..0007)                 RoSpace (§4.3), imagens (§4.4),    único código que chama
  dados puros -> dados Unity        materiais (§4.6), caminhos (§4.5)  AssetDatabase
        ^                                 ^                                |
        |                                 |                                v
  IRoSource (§4.2): pasta em disco    RoLedger (§4.8)               Assets/Art/Imported, Assets/Data
```

Camadas, dependências em uma só direção (uma camada inferior nunca se refere a uma superior):

1. **Origem**: `IRoSource` resolve caminhos do Ragnarok para arquivos em disco.
2. **Regras do núcleo**: caminhos, unidades e eixos, decodificação de imagem e color keying, chaves de material, caminhos de saída. Sem `AssetDatabase`. São as regras que o FR-13 exige que sejam testáveis.
3. **Writers**: `RoAssetWriter`, `RoMaterialFactory`, `RoLedger`. A única camada que toca o `AssetDatabase`.
4. **Pipeline**: contexto, resultados, report, lote, registro de conversores.
5. **Pontos de entrada**: API estática, menu, janela.

Fluxo de dados para uma solicitação (um mapa pedindo uma textura):

1. O conversor chama `ctx.Texture(path)`.
2. O ledger diz que a entrada está atual (hash da origem e versão das regras inalterados, saídas existem) → `Skipped`, retorna o asset existente.
3. Caso contrário, lê os bytes da origem, decodifica, aplica key, bleed, codifica PNG, escreve pelo writer, registra no ledger → `Created` ou `Updated`.
4. Uma origem ausente ou não decodificável gera um issue no report e o placeholder (§4.12); quem chamou continua.

## 3. Assemblies e layout de arquivos

Atende FR-13, FR-14, FR-3.

Raiz: `Uninarok-client/Assets/Editor/RoImport/`. A pasta fica sob `Editor/`, então o Unity já a trata como somente de editor; os asmdefs declaram isso explicitamente.

| Caminho | Conteúdo | Assembly |
|---|---|---|
| `Core/Paths/` | `RoPath`, `RoPathException` | `Uninarok.RoImport.Core` (`includePlatforms: ["Editor"]`) |
| `Core/Source/` | `IRoSource`, `RoSourceFile`, `RoFolderSource`, `RoHashCache` | Core |
| `Core/Space/` | `RoUnits`, `RoSpace` | Core |
| `Core/Formats/` | `RoImageReader` (adaptador sobre as classes de imagem do GRF; o único código da fundação que toca tipos do GRF; os planos de formato adicionam seus adaptadores aqui) | Core |
| `Core/Imaging/` | `RoImage`, `RoColorKey`, `RoTextureAnalysis`, `RoTextureUsage` | Core |
| `Core/Materials/` | `RoSurface`, `RoMaterialKey` | Core |
| `Core/Output/` | `RoOutputRoots`, `RoOutputPaths` | Core |
| `Core/Results/` | `RoStatus`, `RoResult<T>`, `RoIssueCode`, `RoIssue`, `RoReport` | Core |
| `Editor/Writing/` | `RoAssetWriter`, `RoPngCodec` | `Uninarok.RoImport.Editor` (`includePlatforms: ["Editor"]`; referencia Core) |
| `Editor/Materials/` | `RoMaterialFactory` | Editor |
| `Editor/Ledger/` | `RoLedger`, `RoLedgerEntry`, `Ledger/<category>.json` (dados commitados) | Editor |
| `Editor/Pipeline/` | `RoImportContext`, `RoImport`, `RoJob`, `RoJobKind`, `IRoConverter`, `RoConverterRegistry`, `RoBatch`, `RoPlaceholders`, `RoTextureConverter` | Editor |
| `Editor/Ui/` | `RoImportMenu`, `RoImportWindow`, `RoSourceLocation` | Editor |
| `Uninarok-client/Assets/Tests/EditMode/RoImport/` | testes, `Fixtures~/` (uma pasta que o Unity ignora) | `Uninarok.RoImport.Tests` (plataforma Editor; referencia Core, Editor, test framework) |

- `Uninarok.RoImport.Core` referencia `UnityEngine` para matemática (`Vector3`, `Matrix4x4`) mas nunca `UnityEditor`. Um teste (§6) verifica as referências da assembly compilada para que a regra não apodreça.
- `Core` e `Editor` referenciam a biblioteca de formatos por `overrideReferences: true` e `precompiledReferences: ["GRF.dll", "Encryption.dll", "ErrorManager.dll", "Utilities.dll"]` (as DLLs são somente de editor, então ambas as assemblies continuam somente de editor). Apenas tipos sob `Core/Formats/` podem usar tipos do GRF; o resto do código vê nossos próprios tipos (`RoImage`, e os tipos de dados dos planos de formato).
- Os namespaces seguem as pastas: `Uninarok.RoImport.Core.*`, `Uninarok.RoImport.Editor.*`.
- Nenhum gancho de conversão `AssetPostprocessor`, `ScriptedImporter` ou `[InitializeOnLoad]` existe em nenhuma das assemblies (FR-3, testado).
- `Core` e `Editor` declaram `InternalsVisibleTo("Uninarok.RoImport.Tests")`.

## 4. Contratos dos componentes

### 4.1 Caminhos do Ragnarok: `RoPath`

Atende FR-1.

```csharp
public readonly struct RoPath : IEquatable<RoPath>, IComparable<RoPath>
{
    public string Canonical { get; }          // "texture/유저인터페이스/a.bmp"
    public string Extension { get; }          // ".bmp" (minúsculas, com ponto) ou ""
    public string FileNameWithoutExtension { get; }
    public RoPath Folder { get; }
    public static RoPath Parse(string raw);                       // lança RoPathException
    public static bool TryParse(string raw, out RoPath path);
    public RoPath WithExtension(string extension);
    public RoPath Combine(string relative);                       // relativo a este caminho usado como pasta
}
```

Regras, nesta ordem:

1. Substituir `\` por `/`; colapsar `/` repetidas; remover `/` e espaços em branco do início e do fim.
2. Normalizar para a forma Unicode C (para que um nome coreano armazenado decomposto no macOS seja igual ao composto).
3. Converter para minúsculas com a cultura invariante. As sílabas coreanas não são afetadas.
4. Remover um segmento `data/` inicial, de modo que `data\texture\a.bmp`, `DATA/Texture/a.bmp` e `texture/a.bmp` sejam um único caminho.
5. Rejeitar (lançar `RoPathException`) um caminho vazio, um segmento `..` ou `.`, uma letra de unidade ou um caractere de controle.

Igualdade e hash usam `Canonical` com comparação ordinal. Todo outro componente recebe um `RoPath`, nunca uma string bruta.

Detalhes fixados pela T1.3:
- `default(RoPath)` é a raiz vazia: `Canonical` é `""`, `IsEmpty` é true. É a `Folder` de um item de nível superior, e `Combine` sobre ela é `Parse`.
- `Combine` normaliza a parte relativa pelas mesmas regras exceto a regra 4, de modo que uma pasta `data` real dentro de um caminho seja mantida.
- `WithExtension` aceita `".png"` ou `"png"`; `""` remove a extensão.
- `ToString()` retorna `Canonical`.

### 4.2 Origem: `IRoSource`, `RoFolderSource`, `RoSourceLocation`

Atende FR-1, FR-15, FR-3.

```csharp
public interface IRoSource
{
    bool TryGetFile(RoPath path, out RoSourceFile file);
    IEnumerable<RoPath> Enumerate(string folderPrefix);           // prefixo canônico, ex.: "model/"
}
public readonly struct RoSourceFile
{
    public RoPath Path { get; }
    public string DiskPath { get; }
    public long Length { get; }
    public byte[] ReadAllBytes();
    public string ContentHash();                                  // SHA-256 em hex, via RoHashCache
}
public sealed class RoFolderSource : IRoSource
{
    public RoFolderSource(string dataRootOnDisk, RoReport report = null);
    public void Refresh();                                        // reconstrói o índice
}
```

- No primeiro uso, `RoFolderSource` enumera a raiz de dados uma vez e constrói um dicionário do caminho canônico para o caminho real em disco. Uma enumeração atende todas as consultas da sessão; `Refresh` a reconstrói. É isso que torna a busca independente de maiúsculas/minúsculas, direção da barra e nomes coreanos (FR-1), porque a chave de busca é a forma canônica dos dois lados.
- Dois arquivos em disco com o mesmo caminho canônico (nomes que diferem apenas pela caixa) levantam um issue `SourceDuplicate`; o primeiro na ordem ordinal do caminho em disco vence, de modo que a escolha é determinística.
- `RoHashCache` mantém `(caminho em disco, tamanho, ticks de última escrita) → SHA-256` em `Library/RoImport/hashcache.json` (local, não commitado) para que um lote completo não recalcule o hash de gigabytes de arquivos inalterados.
- `RoSourceLocation.Resolve()` (camada de editor) retorna a raiz de dados: a chave de `EditorPrefs` `Uninarok.RoImport.SourceRoot` se definida, caso contrário o padrão relativo ao projeto `Assets/Editor/GRF Resources~/data`. A janela mostra o caminho ativo e tem um botão Browse que define a preferência.
- **O nome da pasta padrão termina com `~`.** O Unity não importa, não indexa nem inclui em builds pastas cujo nome termina com `~`. Copiar ou atualizar o conjunto completo de dados ali não cria `.meta`, nem importação, nem nada no build (FR-15). Veja a D2 para as alternativas rejeitadas.
- Nada na camada de origem escreve na pasta de origem (spec §6).
- Detalhes fixados pela T2.2:
  - O construtor é `RoFolderSource(string dataRootOnDisk, RoReport report = null, RoHashCache hashes = null)`; sem um cache, `ContentHash` calcula o hash do arquivo diretamente.
  - `RoSourceFile` também carrega `LastWriteTicks` (UTC), que indexa o cache junto com `Length`.
  - Os caminhos em disco são indexados com o `RoPath.TryParseRelative` interno, que mantém um segmento `data` inicial, porque eles já são relativos à raiz de dados. Um arquivo cujo nome não é um caminho válido do Ragnarok fica fora do índice.
  - Uma raiz de dados ausente é uma origem vazia.
  - `Enumerate` normaliza seu prefixo como um caminho e casa segmentos inteiros.
  - O NTFS não comporta dois nomes que diferem apenas pela caixa, então o teste de duplicata constrói sua colisão a partir das formas NFC e NFD de um nome coreano, que o NTFS mantém distintas.

### 4.3 Unidades e eixos: `RoUnits`, `RoSpace`

Atende FR-7.

```csharp
public static class RoUnits
{
    public const float CubeRoUnits = 10f;     // uma aresta de cubo do GND em unidades do Ragnarok
    public const float Scale = 0.1f;          // unidade do Ragnarok -> unidade Unity (1 cubo = 1 unidade)
    public const float GatCell = 0.5f;        // uma aresta de célula do GAT em unidades Unity (meio cubo)
}

public static class RoSpace
{
    public static readonly Matrix4x4 Mirror;                      // diag(1, -1, 1, 1)
    public static Vector3 Point(Vector3 ro);                      // Mirror * p * Scale
    public static Vector3 Direction(Vector3 ro);                  // Mirror * v (normais, eixos; sem escala)
    public static Matrix4x4 Matrix(Matrix4x4 roLocal);            // Mirror * M * Mirror, translação escalada
    public static Quaternion Rotation(Matrix4x4 roRotation);      // a partir da matriz convertida
    public static Vector3 Scale(Vector3 roScale);                 // inalterada pela conjugação
    public static void ReverseWinding(int[] triangleIndices);     // troca o 2º e o 3º índice de cada trio
}
```

Regras, e o motivo de cada uma:

- O eixo Y do Ragnarok aponta para baixo; o do Unity aponta para cima. A mudança de base é a reflexão `F = diag(1, -1, 1)`.
- Posições e direções são transformadas como vetores (`F·p`, escaladas por `Scale` apenas para posições).
- **Rotações e matrizes locais são transformadas como matrizes completas por conjugação, `F·M·F`.** Uma rotação conjugada continua sendo uma rotação própria (determinante +1), então nenhum ângulo de Euler é negado e nenhum eixo é trocado à mão. Isso substitui os ajustes de sinal dos importadores antigos, cujas correções caso a caso são a provável origem dos posicionamentos errados listados em `reference-models.md`.
- Os componentes de escala mantêm seu sinal (um modelo espelhado mantém seu espelhamento); o winding **não** é corrigido aqui para a escala.
- Uma reflexão inverte a orientação dos triângulos, então os construtores de mesh chamam `ReverseWinding` uma vez por mesh, e somente ali. Nenhum outro código inverte o winding.
- Somente `RoSpace` e `RoUnits` contêm os números `0.1`, `0.5` e o `-1` da inversão de Y. Um conversor de formato que precise de uma regra diferente (por exemplo os offsets de nó do RSM) a declara em seu próprio plano e a constrói a partir dessas funções.
- `RoSpace` é pura (sem `AssetDatabase`, sem cena), então é testada em EditMode sem fixtures.

### 4.4 Texturas: imagens, color key, uso

Atende FR-8.

```csharp
public sealed class RoImage { public int Width, Height; public byte[] Rgba32; /* linha de cima primeiro */ public bool SourceHadAlpha; }

public static class RoImageReader                                 // Core/Formats/: adaptador sobre o GRF
{
    public static bool IsSupportedExtension(string extension);    // ".bmp", ".png", ".jpg", ".jpeg", ".tga"
    public static bool TryRead(RoPath path, byte[] bytes, IRoPngCodec png,
                               out RoImage image, out string reason);
}
public interface IRoPngCodec { bool TryDecode(byte[] png, out RoImage image); byte[] Encode(RoImage image); }   // ImageConversion do Unity: codifica toda saída; decodifica PNG apenas se o GRF não puder (§4.4)

public enum RoTextureAlpha { None, Keyed, Partial }
public static class RoColorKey
{
    public const byte KeyR = 255, KeyG = 0, KeyB = 255, Tolerance = 10;   // herdado do importador atual
    public static RoTextureAlpha Apply(RoImage image);            // aplica o key ou classifica; veja abaixo
    public static void BleedTransparentColor(RoImage image);      // preenche o RGB dos pixels de alpha 0 a partir dos vizinhos
}
public enum RoTextureUsage { World, Ui }
public static class RoTextureUsageRules { public static RoTextureUsage For(RoPath path); }
```

- **A leitura usa o GRF, não decodificadores nossos.** `RoImageReader` chama as classes de imagem do GRF (`GrfImage` e seu suporte a BMP e TGA) para decodificar os bytes, depois converte o resultado para o nosso `RoImage` (RGBA, linha de cima primeiro, `SourceHadAlpha` definido a partir do formato de pixel do arquivo). Os BMPs com paleta mantêm a informação de índice da paleta apenas até onde o GRF a expõe; a cor-chave é aplicada sobre RGBA (abaixo). A extensão escolhe o formato; uma leitura que o GRF rejeita (cabeçalho ruim, dados truncados) é um issue `CorruptFile` com o motivo do GRF, nunca uma exceção para quem chamou.
- **O PNG passa por `IRoPngCodec`** (registrado pela T0.4). O GRF decodifica PNG e JPG apenas por meio de um `AbstractImageConverter` registrado com `ImageConverterManager.AddConverter`, e os conversores que ele sugere são os de WPF ou WinForms (`GrfToWpfBridge.dll`, `ExampleProject`). Nenhum está registrado no Unity (`ImageConverterManager.IsSet == false`), então `ImageProvider.GetImage` lança `GrfException` ("No appropriate converter was found for the image") para um PNG. `RoImageReader` portanto envia `.png` para `IRoPngCodec.TryDecode`, que é o `ImageConversion.LoadImage` do Unity para uma textura `RGBA32`. Esse decodificador é do Unity, não nosso. `GetPixels32` retorna a **linha de baixo primeiro**, então o codec inverte as linhas para a ordem do `RoImage`. `LoadImage` retorna `false` para um PNG truncado. `SourceHadAlpha` é true para um PNG cujo alpha decodificado não é 255 em toda parte. A **codificação** do PNG de saída sempre usa `ImageConversion` (`RoPngCodec`, camada de editor).
- **O JPG (`.jpg`, `.jpeg`) também passa por `IRoPngCodec`** (adicionado em 2026-11-18, spec FR-8). Os dados do jogo têm 411 JPGs sob `texture/`, por exemplo `basepic/loading00.jpg`. O GRF lança o mesmo `GrfException` "No appropriate converter" para eles, e `ImageConversion.LoadImage` os decodifica (verificado no editor: 640 x 480, RGB24). Um JPG não tem alpha, então recebe o key como um BMP (`SourceHadAlpha` false), e a tolerância de key de 10 absorve o ruído de compressão do JPG perto do magenta. O codec mantém seu nome; ele decodifica PNG e JPG e codifica PNG.
- **Membros do GRF usados** (T0.4, da `GRF.dll` 1.0.0.0 distribuída, carregada no editor 6000.7; as DLLs de dependência referenciam apenas `netstandard`, sem `System.Drawing` nem WPF):
  - `GRF.Image.ImageProvider.GetImage(MultiType data, string extension, bool firstImageOnly)`, chamado com os bytes do arquivo (`byte[]` → `MultiType` implícito), a extensão em minúsculas com seu ponto e `true`. Retorna um `GRF.Image.GrfImage`, ou `null` para uma extensão que ele não conhece (a fixture `.dds`).
  - `GrfImage.Width`, `Height`, `GrfImageType` (`GRF.Image.GrfImageType`: `Indexed8`, `Bgr24`, `Bgr32`, `Bgra32`, e `NotEvaluated*`), e `Pixels` (linha de cima primeiro, tanto para BMP quanto para TGA com origem inferior esquerda).
  - `GrfImage.Convert(GrfImageType newFormat, byte[] palette)` com `palette = null`.
- **Conversão para `RoImage`:**
  - `Bgra32` após o carregamento (TGA de 32 bits) dá `SourceHadAlpha = true`; os `Pixels` são usados como estão, com B e R trocados para RGBA.
  - Todo outro tipo (`Indexed8`, `Bgr24`, `Bgr32`) dá `SourceHadAlpha = false`. É convertido com `Convert(Bgr24, null)` e depois `Convert(Bgra32, null)`, com B e R trocados para RGBA.
  - O passo por `Bgr24` é obrigatório: `Convert(Bgra32)` direto de `Indexed8` torna o índice 0 da paleta totalmente transparente seja qual for sua cor (a convenção de sprites), mesmo que toda entrada da paleta tenha alpha 255. Passando por `Bgr24`, todo pixel continua opaco, e o color key (abaixo) decide a transparência sobre RGBA (D16).
- **Falhas:** um BMP corrompido lança `GRF.ContainerFormat.GrfException` ("Unable to parse the image data"). Um TGA truncado lança `IndexOutOfRangeException` ou `ArgumentOutOfRangeException`. Portanto o adaptador captura **toda** exceção do GRF, retorna `false` com a mensagem da exceção como `reason`, e nunca deixa uma escapar.
- **Limitação conhecida do GRF:** um arquivo sem apenas seus últimos bytes ainda pode carregar. Por exemplo, um TGA com um byte a menos carrega com um valor de alpha errado, e um BMP sem um byte de padding de linha carrega corretamente. O adaptador não consegue detectar isso sem interpretar cabeçalhos por conta própria, o que este plano proíbe. Os testes de truncamento portanto usam cópias cortadas na metade do tamanho, que falham para toda fixture.
- Verificado na T0.4 em toda fixture do `Fixtures~/README.md`. Os BMPs de 24 e 8 bits, os BMPs nas pastas de nome coreano e de UI, e o TGA de 32 bits dão exatamente os pixels do README pelas regras acima. O PNG os dá por `ImageConversion`. O BMP corrompido falha como descrito. Nenhuma variante foi encontrada que nenhum dos dois caminhos leia.
- Uma extensão fora das três dá um issue `UnsupportedTextureFormat` nomeando o arquivo e quem o referencia, e o placeholder (§4.12) é retornado (FR-8, FR-10).
- **Color key.** Para uma imagem sem alpha real (`SourceHadAlpha == false`: BMP, TGA de 24 bits, PNG sem alpha), todo pixel dentro de `Tolerance` da cor-chave por canal recebe alpha 0. O resultado é `Keyed` se algum pixel recebeu o key, caso contrário `None`. Uma imagem com alpha real não recebe key. É `Partial` se tiver valores de alpha entre 1 e 254; senão `Keyed` se tiver um pixel com alpha 0 (alpha binário, desenhado como cutout); senão `None` (D17).
- **Bleed.** Depois do key, o RGB de todo pixel de alpha 0 é substituído pela média de seus vizinhos não transparentes mais próximos (passadas repetidas até preencher, limitadas ao tamanho da imagem). Sem isso, a filtragem bilinear e as cadeias de mip misturam a cor-chave na borda, que é a franja rosa que o FR-8 proíbe.
- **Uso por caminho, não por extensão** (FR-8): `texture/유저인터페이스/**` é `Ui`; todo o resto sob `texture/` é `World`. Os atlas de frames de sprite são produzidos pelo PLAN-0007 e não são texturas de origem.
- A saída é sempre um PNG (D7). Configurações de importação por uso (aplicadas pelo writer, §4.7):

| Configuração | World | Ui |
|---|---|---|
| Tipo de textura | Default | Sprite (single) |
| sRGB | ligado | ligado |
| Alpha is transparency | ligado | ligado |
| Mipmaps | ligado, preserve coverage quando `Keyed` | desligado |
| Wrap | Repeat | Clamp |
| Filter | Bilinear | Point |
| Compressão | qualidade normal | nenhuma |
| Read/write | desligado | desligado |
| Escala não potência de dois | nenhuma (mantém o tamanho original) | n/a (sprites nunca são reescalados) |

A linha de não potência de dois foi adicionada em 2026-11-18 (decisão do responsável, D20). O padrão do Unity reescala uma textura Default de dimensões não potência de dois para a potência de dois mais próxima, o que distorcia imagens tipo UI mantidas sob `texture/`, como `basepic/loading00.jpg` (640 x 480 importada como 512 x 512). A versão das regras do conversor de texturas vai para 2 com isso, de modo que uma reexecução aplica a configuração às texturas convertidas antes.

### 4.5 Caminhos de saída: `RoOutputRoots`, `RoOutputPaths`

Atende FR-4, FR-16.

```csharp
public sealed class RoOutputRoots
{
    public string Art  = "Assets/Art/Imported";
    public string Data = "Assets/Data";
    public string Scenes = "Assets/Scenes/Maps";          // cenas de mapa geradas e as cenas aditivas feitas à mão (§4.13)
}
public static class RoOutputPaths
{
    public static string Mirror(RoOutputRoots r, RoPath source, string newExtension);        // Art/<pasta canônica>/<nome><ext>
    public static string Texture(RoOutputRoots r, RoPath source);                            // Art/texture/a/b.png
    public static string Material(RoOutputRoots r, RoMaterialKey key);                      // Art/_materials/<caminho da textura>__<modo>.mat
    public static string Placeholder(RoOutputRoots r, string name);                          // Art/_placeholders/<nome>
    public static string Data(RoOutputRoots r, string kind, string name, string extension);  // Data/<tipo>/<nome>.asset
    public static string Scene(RoOutputRoots r, string mapName);                              // Scenes/<nome>.unity (cena gerada, pertencente ao ledger)
    public static string AdditiveScene(RoOutputRoots r, string mapName);                      // Scenes/<nome>.additive.unity (feita à mão, nunca escrita)
}
```

- As saídas espelham o caminho canônico do Ragnarok (minúsculas, barra normal), então dois arquivos com o mesmo nome em pastas diferentes do Ragnarok nunca colidem (FR-4), e o caminho é o mesmo em toda máquina e sistema de arquivos.
- `Material` existe primeiro como `Material(RoOutputRoots, RoPath texture, string suffix)` (T4.1), porque `RoMaterialKey` vem na T5.1; a T5.1 adiciona a sobrecarga `Material(RoOutputRoots, RoMaterialKey)` por cima dela. `RoOutputRoots.Under(folder)` coloca as três raízes sob uma única pasta (usada pelos testes). Os nomes passados para `Placeholder`, `Data` e `Scene` devem ser segmentos únicos.
- O conversor de cada formato escolhe sua própria extensão e tipo (`Mirror(r, path, ".prefab")` e assim por diante); a fundação é dona da raiz, da regra de caixa e da regra de colisão abaixo.
- **Regra de colisão:** dois arquivos de origem diferentes não devem mapear para o mesmo caminho de saída (por exemplo `a.bmp` e `a.tga`). O ledger (§4.8) atribui cada saída a um caminho de origem.
  - **O `.bmp` é preferido (D19, decisão do responsável em 2026-11-17).** Quando `X.bmp` existe na origem, um pedido de `X.tga` ou `X.png` dá um aviso `OutputCollision` e resolve para a textura do `.bmp` (`Skipped`, não falha), seja qual for pedido primeiro. Um `.bmp` assume uma saída que outra extensão possuía em uma execução anterior.
  - Duas origens não `.bmp` para uma saída mantêm a regra do primeiro dono: a segunda dá um issue `OutputCollision` e é ignorada. Encontrado na T7.1: `texture/izlude/iz_rookie_06.bmp` e `.tga` nos dados de referência.
- **Os GUIDs são atribuídos pelo Unity** quando ele importa um asset novo pela primeira vez (o writer então chama `AssetDatabase.Refresh`/`ImportAsset`); a ferramenta nunca escreve um `.meta` por conta própria. Uma saída que a ferramenta possui é sempre **atualizada no lugar** (§4.7), nunca apagada e recriada, de modo que seu GUID e toda referência a ela continuam válidos. Consequência para equipes: as saídas commitadas são obtidas (pull) do controle de versão, não regeneradas do zero em outra máquina, porque isso atribuiria GUIDs novos (D4, §9).
- Assets feitos à mão nunca são colocados sob as duas raízes de saída, exceto pela §4.13.

### 4.6 Materiais: `RoSurface`, `RoMaterialKey`, `RoMaterialFactory`

Atende FR-9.

```csharp
public enum RoSurface { Opaque, Cutout, Blend }
public readonly struct RoMaterialKey : IEquatable<RoMaterialKey>
{
    public RoMaterialKey(RoPath texture, RoSurface surface, bool twoSided);
    public RoPath Texture { get; } public RoSurface Surface { get; } public bool TwoSided { get; }
    public string Suffix { get; }                                 // "opaque", "cutout", "blend", + "_2s"
}
public static class RoMaterialFactory
{
    public static RoResult<Material> GetOrCreate(RoImportContext ctx, RoMaterialKey key);
    public static RoSurface SurfaceFor(RoTextureAlpha alpha);     // None -> Opaque, Keyed -> Cutout, Partial -> Blend
}
```

- A chave é `(texture, surface, twoSided)`, então 1000 modelos que usam uma textura chegam a um único asset de material (FR-9). O caminho é `Art/_materials/<caminho canônico da textura sem extensão>__<suffix>.mat`.
- A superfície é **derivada da análise da textura** (`SurfaceFor`), nunca do modelo. O modelo contribui apenas com o flag `twoSided` a partir de suas faces. `Blend` existe para texturas com alpha parcial real (TGA ou PNG); a lista de modos de superfície da spec nomeia opaco, cutout e dupla face, e `Blend` é a terceira superfície que o URP Lit precisa para essas texturas (D11, marcada para aprovação).
- Shader: `Uninarok/RoLit` (PLAN-0006 §4.4, D21: o URP Simple Lit com a soma da luz limitada a 1, como no cliente; antes, `Universal Render Pipeline/Lit`), encontrado por `Shader.Find`; se estiver ausente, a factory retorna um resultado `Failed` com um issue `ShaderMissing`. Mudou nas regras 2 do material.
- A configuração de propriedades é explícita, em um único método, para não depender do inspector de materiais. Para todos os materiais: `_BaseMap` = a textura, `_BaseColor` = branco, `_Smoothness` = 0, `_SpecularHighlights` = 0, sem as keywords de especular `_SPECGLOSSMAP` e `_SPECULAR_COLOR`. Então:

| Modo | `_Surface` | `_AlphaClip` | `_Cutoff` | Blend | `_ZWrite` | Queue | Keywords |
|---|---|---|---|---|---|---|---|
| Opaque | 0 | 0 | n/a | One/Zero | 1 | 2000 | nenhuma |
| Cutout | 0 | 1 | 0.5 | One/Zero | 1 | 2450 | `_ALPHATEST_ON` |
| Blend | 1 | 0 | n/a | SrcAlpha/OneMinusSrcAlpha | 0 | 3000 | `_SURFACE_TYPE_TRANSPARENT` |

  Dupla face define `_Cull` = 0 (a face traseira usa a normal da face da frente na iluminação; nem o URP nem o `Uninarok/RoLit` a invertem), caso contrário `_Cull` = 2.

  Também definidos por `Setup`, porque o URP 17.7 os escreve ao salvar e um material sem eles seria reescrito a cada execução (encontrado na T5.3):

  | Configuração | Valor |
  |---|---|
  | `_MainTex` e `_Color` | iguais a `_BaseMap` e `_BaseColor` |
  | `doubleSidedGI` | true quando dupla face |
  | `_AlphaToMask` | 1 para Cutout, senão 0 |
  | `_SrcBlendAlpha` / `_DstBlendAlpha` | One/Zero quando opaco, One/OneMinusSrcAlpha para Blend |
  | passe `MOTIONVECTORS` | desabilitado |
  | passes `DepthOnly` e `SHADOWCASTER` | desabilitados para Blend, habilitados nos demais |
  | tag `RenderType` | `Opaque`, `TransparentCutout` ou `Transparent` |

  `_BlendModePreserveSpecular` = 0 e `_ALPHAPREMULTIPLY_ON` desligado, de modo que Blend mantém o SrcAlpha/OneMinusSrcAlpha da tabela. Com o padrão 1 do URP, o URP muda o material para One/OneMinusSrcAlpha premultiplicado.
- Uma chave cuja textura está ausente é construída com a textura placeholder (§4.12) e o issue é reportado uma vez.
- Todo material é registrado no ledger sob a categoria `material`: a origem da entrada é o caminho do Ragnarok da textura mais o sufixo da chave, seu hash é o hash de origem da textura, e sua saída é o caminho do `.mat`. Vários modelos e mapas podem pedir um material sem possuí-lo (adicionado ao escrever o PLAN-0003).
- Quando um material é salvo, o URP adiciona a tag de override `RenderType` e desabilita o passe de shader `MOTIONVECTORS`. Encontrado na T4.4. Um material recém-construído sem elas nunca é igual ao salvo, então seria reescrito a cada execução. A factory portanto também define ambos explicitamente, pelos métodos públicos `Material.SetOverrideTag` e `SetShaderPassEnabled`, com os valores que o URP definiria para o modo. A T5.3 verifica que um segundo `GetOrCreate` é `Skipped`.
- Os materiais são escritos por `RoAssetWriter.UpsertObject`, então um material existente mantém seu GUID e suas referências. Uma edição manual de um material gerado pelo usuário é sobrescrita quando suas entradas mudam (spec §6: apenas as camadas do FR-12 sobrevivem).

### 4.7 Escrita de assets: `RoAssetWriter`

Atende FR-4, FR-5, FR-16.

```csharp
public sealed class RoAssetWriter
{
    public RoStatus WriteBytes(string projectPath, byte[] bytes, Action<AssetImporter> configure = null);   // PNG
    public RoStatus UpsertObject<T>(string projectPath, T fresh) where T : UnityEngine.Object;              // mesh, material, SO
    public bool Exists(string projectPath);
    public T Load<T>(string projectPath) where T : UnityEngine.Object;
    public void BeginBatch(); public void EndBatch();             // StartAssetEditing / StopAssetEditing, reentrante
}
```

- Somente esta classe e os helpers de `RoAssetWriter` chamam `AssetDatabase` para escritas.
- `WriteBytes`: se o arquivo existe com bytes idênticos, nada é escrito (`Skipped`). Caso contrário a pasta é criada, os bytes são escritos com `File.WriteAllBytes`, e `AssetDatabase.ImportAsset` roda. O callback `configure` define o importador (configurações de textura da §4.4) e é aplicado apenas quando as configurações atuais do importador diferem, de modo que uma execução repetida não dispara reimportação.
- Detalhes fixados pela T4.4:
  - O construtor recebe os `RoOutputRoots` em que pode escrever, e `InBatch` informa se um bloco está aberto.
  - "As configurações diferem" significa que a forma `EditorJsonUtility` do importador mudou após `configure`. Um arquivo criado dentro de um lote não tem importador até que as importações do lote rodem, então seu `configure` é aplicado no `EndBatch` mais externo.
  - `UpsertObject` ignora quando o objeto existente e o novo têm a mesma forma `EditorJsonUtility`. Para meshes, os streams de vértices e os triângulos também são comparados. Os objetos `fresh` ignorados e atualizados são destruídos.
  - O Unity 6.7 pode retornar um novo wrapper gerenciado para o mesmo asset a cada carregamento. A identidade é verificada com `==` ou `GetEntityId`, não com igualdade de referência.
- `UpsertObject`: um asset novo é criado com `AssetDatabase.CreateAsset` e o Unity atribui seu GUID. Para um asset existente o writer carrega o objeto existente e copia o conteúdo novo para dentro dele com `EditorUtility.CopySerialized`, depois o marca como sujo; nunca apaga e recria, de modo que os GUIDs e toda referência a ele sobrevivem (FR-5). `fresh` é destruído após a cópia.
- Todas as escritas passam pelo writer para que um lote as envolva com `StartAssetEditing`/`StopAssetEditing` (em `try/finally`), depois `AssetDatabase.SaveAssets` por bloco (§4.10).
- A serialização dos objetos gerados é a configuração do projeto (texto). Os meshes serializam seus dados em uma ordem estável, então uma reexecução produz arquivos idênticos byte a byte; isso é afirmado pelo teste de determinismo (§6).
- O determinismo tem duas formas (encontradas na T6.4).
  - **Reexecução no lugar:** uma reexecução deixa todo arquivo e `.meta` idêntico byte a byte. É isso que o FR-16 pede.
  - **Do zero:** depois de apagar as saídas e converter de novo, texturas e placeholders são idênticos byte a byte. Os materiais diferem de duas formas esperadas. Primeiro, os GUIDs que referenciam: assets recriados recebem GUIDs novos (D4). Segundo, o file ID local aleatório do objeto oculto `AssetVersion` que o URP 17.7 adiciona a todo material, que também define a ordem dos dois objetos no arquivo. O `RoDeterminismTests` mascara exatamente isso e compara o resto.
  - Este é mais um motivo para as saídas commitadas serem obtidas por pull, não regeneradas (§4.5, D4).
- O writer recusa com uma exceção um caminho fora das duas raízes de saída (e da área aditiva da §4.13): um bug, não uma condição esperada.

### 4.8 Ledger e ignorar itens: `RoLedger`

Atende FR-5, FR-16, FR-6.

```csharp
public sealed class RoLedgerEntry
{
    public string Source;            // caminho canônico de origem
    public string SourceHash;        // SHA-256 em hex do arquivo de origem
    public int Rules;                // versão das regras do conversor
    public string[] Outputs;         // caminhos do projeto pertencentes a esta origem, ordenados ordinalmente
    public RoLedgerDependency[] Dependencies;   // pares (caminho de origem, hash), ordenados
}
public sealed class RoLedger
{
    public static RoLedger Load(string category);
    public bool IsCurrent(RoPath source, string hash, int rules, IRoSource files, RoAssetWriter writer);
    public RoLedgerEntry Find(RoPath source);
    public void Record(RoLedgerEntry entry);                      // detecta colisões de saída
    public string OwnerOf(string outputPath);
    public void Save();
}
```

- Um arquivo JSON por categoria (`texture`, `model`, `map`, `sprite`) em `Assets/Editor/RoImport/Ledger/<category>.json`, commitado. Entradas ordenadas por caminho de origem, chaves escritas em ordem fixa, quebras de linha `\n`, sem timestamps, de modo que o arquivo é determinístico e os diffs mostram apenas mudança real. O `JsonUtility` serializa uma lista ordenada (ele não suporta dicionários).
- `IsCurrent` é true somente se o hash da origem confere, a versão das regras do conversor confere, **todas as saídas ainda existem**, e o hash atual de cada dependência é igual ao registrado (um mapa fica obsoleto quando um modelo que ele usa muda). Caso contrário o item é convertido. Isso dá o relatório "skipped" do FR-5 e significa que um lote completo inalterado não escreve nada.
- A versão das regras de um conversor é uma constante inteira nesse conversor. Mudar uma regra a incrementa e força a regeneração (FR-16: uma mudança aparece no controle de versão somente quando uma entrada ou uma regra mudou). Uma atualização do editor que muda codificadores é tratada do mesmo modo: incrementar a versão.
- O ledger e os caminhos de saída delimitam o que a ferramenta pode tocar (D14, decisão do responsável em 2026-11-17):
  - **Somente caminhos listados em uma entrada do ledger são removidos.**
  - **Sobrescritos (no lugar, GUID mantido) são apenas os caminhos pertencentes ao ledger e os caminhos gerados reservados.** Os caminhos reservados são os caminhos espelhados da §4.5 e as pastas `_materials` e `_placeholders`. Um arquivo encontrado em um caminho reservado que o ledger não lista é tratado como gerado. Isso acontece quando o arquivo do ledger foi perdido, ou quando as saídas foram obtidas sem ele, e o ledger se reconstrói a partir da próxima execução.
  - Assets feitos à mão em outros pontos das raízes nunca são tocados, e as cenas aditivas são sempre protegidas (§4.13).
- O salvamento acontece ao fim de cada bloco (§4.10), de modo que um lote abortado retoma de onde parou.
- Detalhes fixados pela T4.6:
  - `Load(category, folder = DefaultFolder)` recebe uma pasta, para que os testes possam usar uma temporária.
  - `Record` retorna `false` quando recusa uma entrada. Ele avisa `OutputCollision` com o item definido como a origem recusada e o dono nomeado na mensagem. O referrer continua sendo o referrer real, se houver, de modo que o resumo nunca chama o dono de referrer (corrigido após a T7.1). Ele lança exceção para uma saída de cena aditiva.
  - Registrar de novo uma origem substitui suas saídas.
  - `Entries` lista as entradas em ordem de origem.
  - `Save` escreve apenas quando o texto mudou.

### 4.9 Resultados, issues e logging: `RoResult<T>`, `RoReport`, `RoIssue`

Atende FR-2, FR-10, FR-11.

```csharp
public enum RoStatus { Created, Updated, Skipped, Failed }
public readonly struct RoResult<T> { public RoStatus Status; public T Value; public RoIssue Failure; }

public enum RoIssueCode { SourceMissing, TextureMissing, UnsupportedTextureFormat, CorruptFile,
                          OutputCollision, SourceDuplicate, ShaderMissing, DependencyCycle, Unexpected }
public sealed class RoIssue { public RoIssueCode Code; public string Item; public string Referrer; public string Message; }

public sealed class RoReport
{
    public void Warn(RoIssueCode code, string item, string referrer, string message);   // desduplicado por (code, item)
    public void Fail(RoPath item, RoIssue issue);
    public int Created, Updated, Skipped, Failed;
    public IReadOnlyList<RoIssue> Issues { get; }
    public string Summarize();                                    // contagens, depois cada item que falhou uma vez com seu motivo
}
```

- `RoReport.Fail` recebe o item como uma `string` (seu caminho canônico) a partir da T1.1. `RoPath` só existe a partir da T1.3, que adiciona a sobrecarga `Fail(RoPath, RoIssue)` e encaminha para ela. O report também expõe `Failures` (cada item que falhou uma vez) ao lado de `Issues`. `RoResult<T>` tem os métodos de fábrica `Created`/`Updated`/`Skipped`/`Failed` e `Succeeded`.
- **Condições esperadas são avisos, não erros** (FR-11): um arquivo de origem ausente, uma textura ausente, um formato não suportado, um arquivo corrompido, uma colisão. `Warn` escreve um `Debug.LogWarning` por `(code, item)` distinto na execução inteira e lista o item uma vez no resumo final (FR-10). O aviso nomeia o item e, quando há um, o referrer (o modelo ou mapa que o pediu).
- `Debug.LogError` é usado apenas para `Unexpected`: uma exceção que escapou de um conversor (um bug). O `RoBatch` a captura por item, registra um resultado `Failed` com a mensagem da exceção, a registra uma vez como erro com a stack, e continua. Um lote limpo portanto não produz entradas de log de erro.
- Os conversores nunca lançam exceção para condições esperadas; eles retornam `Failed` ou um `Created` apoiado em placeholder.

### 4.10 Contexto, pontos de entrada e lote: `RoImportContext`, `RoImport`, `RoBatch`

Atende FR-2, FR-3, FR-5, FR-6, FR-10.

```csharp
public sealed class RoImportContext
{
    public IRoSource Source; public RoAssetWriter Writer; public RoReport Report;
    public RoOutputRoots Roots; public IRoPngCodec Png; public bool Force;
    public RoLedger Ledger(string category);
    public RoResult<Texture2D> Texture(RoPath path, string referrer = null);          // sob demanda (FR-6)
    public RoResult<Material> Material(RoMaterialKey key, string referrer = null);
}

public static class RoImport
{
    public static RoResult<Texture2D> Texture(string roPath);                          // FR-2: por caminho, sem UI
    public static RoResult<Material> Material(RoPath texture, RoSurface surface, bool twoSided);
    public static RoReport Run(IEnumerable<RoJob> jobs, RoImportOptions options = null);
    // Model(...), Map(...), Sprite(...) são adicionados pelos PLAN-0003..0007 como wrappers de uma linha sobre Run.
}

public readonly struct RoJob { public RoJobKind Kind; public RoPath Path; }
public enum RoJobKind { Texture /*, Model, Ground, MapData, Map, Sprite: adicionados por planos posteriores */ }
public interface IRoConverter { RoJobKind Kind { get; } RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath path); }
public static class RoConverterRegistry { public static IRoConverter For(RoJobKind kind); }   // um array escrito à mão
public sealed class RoImportOptions { public bool Force; public bool ShowProgress = true; public RoOutputRoots Roots; }
```

- `RoImportContext` (T5.2):
  - Construtor: `(IRoSource source, RoOutputRoots roots, string ledgerFolder = RoLedger.DefaultFolder, RoReport report = null)`, para que os testes mantenham os ledgers fora do projeto.
  - Ele possui seu writer (sobre as raízes) e um `RoPngCodec`, e `SaveLedgers()` salva todo ledger que a execução carregou.
  - O memo (`TryGetMemo`/`Memo`) e o conjunto em andamento (`TryEnter`/`Exit`) são internos.
  - `Texture` vem em dois passos. A T5.3 o adiciona em uma forma mínima que carrega uma textura já convertida e reporta `TextureMissing` caso contrário. A T6.2 o substitui pela conversão sob demanda.
- Detalhes da T6.2:
  - `ctx.Texture` converte sob demanda por `RoTextureConverter`.
  - Uma textura ausente, não suportada ou corrompida, ou uma cuja saída pertence a outra origem, é `Failed` com o placeholder como seu `Value` e um aviso. Assim o lote a lista, e o que precisou dela ainda converte.
  - Os conversores que dependem de texturas envolvem seus pedidos com `BeginDependencies()`/`EndDependencies()` para coletar pares `(source, hash)` para sua entrada de ledger. Uma textura ausente é registrada com um hash vazio, nunca como o placeholder (§4.12).
  - O conversor de texturas armazena o `RoTextureAlpha` da textura no `userData` do importador (`alpha=Keyed`). `RoTextureConverter.AlphaOf(path)` o lê de volta, de modo que os conversores de modelo podem escolher a superfície (`SurfaceFor`) sem decodificar a textura de novo.
- A classe `RoImport` tem o mesmo nome do namespace raiz `Uninarok.RoImport`. Código fora dos nossos namespaces (scripts, outras assemblies) escreve `RoImport.Texture(...)` com um `using Uninarok.RoImport.Editor.Pipeline;`. Dentro de `Uninarok.RoImport.*` o nome simples resolve para o namespace, então nosso próprio código usa um alias (`using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;`). O nome continua como planejado; encontrado na T6.3.
- `RoImportOptions` também carrega `Source` e `LedgerFolder`; null significa os padrões do projeto. Isso permite que testes e scripts rodem contra outras pastas.
- Toda conversão começa de uma string de caminho do Ragnarok e retorna um resultado; nada precisa de uma janela ou de uma seleção (FR-2). Testes e scripts chamam `RoImport.*` diretamente.
- **Dependências sob demanda (FR-6).** Um conversor pede a `ctx.Texture(...)`/`ctx.Material(...)` (e depois `ctx.Model(...)` a partir do plano de mapa) o que precisa. Cada chamada consulta o ledger, converte se estiver ausente ou obsoleto, e se registra como dependência de quem chamou. Um memo por execução torna pedidos repetidos gratuitos; um conjunto em andamento interrompe um ciclo de dependência com um issue `DependencyCycle` (ciclos não ocorrem nesses formatos; a proteção evita um loop infinito).
- **Sem conversão implícita (FR-3).** O importador não tem `AssetPostprocessor`, nem `ScriptedImporter`, nem conversor `InitializeOnLoad`. Os arquivos de origem não são assets (§4.2), então copiá-los não dispara nada. Os importadores antigos (`BmpImporter`, um postprocessor em todo `.bmp`, e os demais) são excluídos da compilação pela T0.2 e apagados depois (§7, D15).
- **Lote.** `RoBatch.Run`:
  1. Ordena os jobs por `(kind, path)` para uma ordem determinística.
  2. Trava o reload de assemblies (`EditorApplication.LockReloadAssemblies`) em `try/finally`. Ele **não** mantém `AssetDatabase.StartAssetEditing` através dos jobs (D18). Os conversores carregam o que acabaram de escrever (um material, sua textura), e dentro de um bloco de edição de assets um arquivo novo não tem importador e não pode ser carregado (verificado no editor 6000.7 ao escrever a T6.4). Cada asset portanto importa de forma síncrona quando escrito. Um conversor que escreve muitos assets independentes pode envolvê-los ele mesmo com `RoAssetWriter.BeginBatch`/`EndBatch`.
  3. Mostra uma barra de progresso cancelável (`EditorUtility.DisplayCancelableProgressBar`) com o nome do item e contagens.
  4. A cada 200 jobs (constante) chama `SaveAssets`, salva os ledgers e o cache de hash, e chama `EditorUtility.UnloadUnusedAssetsImmediate`, o que limita a memória em uma execução do jogo inteiro.
  5. Captura uma exceção por job (§4.9) e continua.
  6. Termina com o resumo (um `Debug.Log`) listando as falhas uma vez.
- Cancelar para após o job atual e ainda salva os ledgers; executar o mesmo lote de novo retoma porque os itens concluídos são `Skipped`.

### 4.11 Pontos de entrada do editor: `RoImportMenu`, `RoImportWindow`

Atende FR-2.

- Os arquivos de origem não são assets do Unity (§4.2), então a seleção da janela Project não consegue nomeá-los. O menu portanto abre uma janela:
  - `Tools/Ragnarok/Import Window` abre `RoImportWindow`.
  - `Tools/Ragnarok/Convert All Textures` executa um lote sobre `Enumerate("texture/")`.
- `RoImportWindow` mostra a raiz de origem (com Browse), um popup de tipo (uma entrada por `RoJobKind` registrado), uma área de texto com um caminho do Ragnarok ou prefixo de pasta por linha (um prefixo de pasta termina com `/` e expande por `Enumerate`), um botão **Scan** que lista no que as linhas expandem, um toggle **Force**, e **Convert**. O resumo do resultado é mostrado na janela e registrado no log uma vez.
- A janela e o menu chamam apenas `RoImport.Run`, então os caminhos de UI e de código não podem divergir.
- **As linhas de pasta expandem apenas para arquivos que o conversor do tipo trata** (decisão do responsável em 2026-11-18, D21). `IRoConverter` ganha `bool Handles(RoPath path)`; para texturas isso significa BMP, PNG, JPG e TGA. Os outros arquivos sob `texture/` são ignorados silenciosamente: cerca de 3.200 nos dados do jogo, por exemplo efeitos `.str`, `.ezv`, `.db`, e sprites `.spr`/`.act`, que o PLAN-0007 importa. Uma linha de caminho único, ou uma textura que um modelo ou mapa pede, ainda vai para o conversor, então um formato não suportado ali ainda dá seu único aviso e o placeholder (FR-8).

### 4.12 Placeholders: `RoPlaceholders`

Atende FR-8, FR-10.

- `RoPlaceholders.MissingTexture(ctx)` retorna um PNG gerado de xadrez magenta e preto de 16 x 16 em `Art/_placeholders/missing_texture.png`, criado uma vez pelo writer normal (bytes determinísticos), com sua própria chave de material. É criado na primeira necessidade, não na instalação.
- Uma textura de origem ausente, um formato não suportado e uma textura corrompida resolvem todos para ele, de modo que o modelo ou mapa que precisou da textura ainda converte e mostra um placeholder óbvio (FR-10), com um aviso nomeando a textura e quem a referencia.
- Detalhes fixados pela T5.4:
  - O xadrez é feito de células de 4 pixels, magenta primeiro, e importa com filtragem point e sem mipmaps.
  - `RoPlaceholders.MissingMaterial(ctx)` é seu próprio material opaco em `Art/_placeholders/missing_texture.mat`.
  - Ambos os arquivos pertencem ao ledger `placeholder` (D14).
  - Um material cuja textura está ausente mantém sua própria chave e caminho, usa a textura placeholder, e registra um hash de textura vazio.
- O placeholder nunca é listado como dependência, então substituir um arquivo ausente depois e reexecutar um lote basta: o item dependente está obsoleto porque sua lista de dependências registrada contém o caminho ausente com o hash vazio, que não confere mais.

### 4.13 Regra da camada aditiva

Atende FR-12.

- A fundação garante duas coisas; os planos de formato as usam:
  1. Os conversores escrevem, sobrescrevem ou apagam **apenas** caminhos pertencentes a uma entrada do ledger (§4.8), nunca outros arquivos, mesmo sob as raízes de saída.
  2. A pasta de cenas `Assets/Scenes/Maps/` (a terceira raiz, `RoOutputRoots.Scenes`) contém dois tipos de arquivo lado a lado, e o importador os trata de forma diferente: a cena de mapa **gerada** `<map>.unity` pertence a uma entrada do ledger e é reescrita pela conversão (decisão do responsável sobre a SPEC-0006 OQ-2); a cena **aditiva** `<map>.additive.unity` é feita à mão e nunca é criada, escrita, renomeada nem apagada pelo importador, embora esteja na mesma pasta. O importador nunca escreve nenhum outro arquivo nesta pasta (regra 1). O PLAN-0006 carrega as duas juntas.
- Reconverter um mapa reescreve apenas a cena gerada e os dados do mapa. A cena aditiva fica intocada, então seus objetos personalizados permanecem. A verificação de referência é por nome e caminho do objeto personalizado, então uma cena gerada regenerada não deve renomear nem mover os objetos a que a cena aditiva se refere; o PLAN-0006 define quais referências são estáveis.

### 4.14 Somente editor e exclusão do build

Atende FR-14, FR-15, FR-3.

- Ambas as assemblies do importador e a assembly de testes têm `includePlatforms: ["Editor"]`. Elas não são compiladas nos players. Os assets gerados de que o player precisa (dados de mapa, meshes, texturas) são assets comuns referenciados por cenas; nenhum código do importador é referenciado por eles.
- A pasta de origem tem o sufixo `~` (§4.2) para que o Unity a ignore por completo.
- O JSON do ledger fica sob `Assets/Editor/`, então não é empacotado nos builds.
- Um development build é feito uma vez como verificação manual (lista T em `tasks.md`) e sua saída é pesquisada em busca dos nomes das assemblies do importador e de qualquer arquivo de origem.

## 5. Threading e ciclo de vida

Atende FR-5, FR-10.

- Tudo roda na thread principal, de forma síncrona, dentro de uma única chamada do editor. Sem `Task`, sem thread pool. O código puro de `Core` (key, bleed, regras de caminho e espaço; adaptadores do GRF) aloca apenas arrays gerenciados e poderia ser paralelizado depois sem mudar um contrato (D12).
- Domain reload: `LockReloadAssemblies` é mantido durante um lote. Se o editor for fechado ou travar no meio de um lote, o ledger guarda todo bloco concluído; a próxima execução os ignora.
- `RoFolderSource` constrói seu índice de forma preguiçosa no primeiro uso e pertence ao contexto de uma execução; o arquivo do `RoHashCache` é carregado e salvo em torno de cada execução.
- Memória: as imagens decodificadas (`byte[]`) são liberadas após cada textura; o `UnloadUnusedAssetsImmediate` em blocos da §4.10 libera os objetos do Unity. Uma origem RGBA de 4096 x 4096 precisa de cerca de 64 MB transitoriamente; as texturas do Ragnarok são muito menores.

## 6. Plano de testes

Atende FR-13 e toda linha de aceitação da spec §4. Os testes são testes NUnit de EditMode em `Uninarok.RoImport.Tests`, executados em batch mode com o comando do `CLAUDE.md` §2 (`-runTests -testPlatform EditMode`). As fixtures são arquivos minúsculos criados em código ou colocados em `Fixtures~/` (ignorada pelo Unity). Os testes que escrevem assets usam uma raiz de saída descartável `Assets/__RoImportTests/` criada no `SetUp` e apagada no `TearDown`.

| Classe de teste | Cobre | Verificações |
|---|---|---|
| `RoPathTests` | FR-1 | `data\texture\a.bmp`, `DATA/Texture/a.bmp` e `texture/a.bmp` são iguais; nome de pasta coreano composto e decomposto são iguais; rejeita `..`, letras de unidade, vazio |
| `RoFolderSourceTests` | FR-1, FR-15 | uma pasta temporária com arquivos de caixa mista e nome coreano: buscas por qualquer forma retornam o mesmo arquivo em disco; duplicata por caixa dá um issue `SourceDuplicate`; o nome da raiz de origem padrão termina com `~` e `AssetDatabase.AssetPathToGUID` de um arquivo dentro dela é vazio |
| `RoSpaceTests` | FR-7 | `Matrix` de uma rotação tem determinante +1 e faz round-trip; `Point` de uma aresta de cubo RO de 10 unidades é 1 unidade; `Direction` não é escalado; `ReverseWinding` troca cada trio uma vez; um ponto e uma rotação RO conhecidos mapeiam para os valores Unity esperados (tabela no teste) |
| `RoImageReaderTests`, `RoPngCodecTests` | FR-8 | o BMP de fixture (8 bits com paleta e 24 bits), TGA (32 bits com alpha) e PNG, e um JPG construído no teste, decodificam pelo GRF (ou por `IRoPngCodec` para PNG se a T0.4 disser isso) para os pixels esperados em coordenadas conhecidas; a fixture corrompida retorna false com um motivo e nunca lança exceção; um round trip de codificar e decodificar uma imagem pequena é sem perdas |
| `RoColorKeyTests` | FR-8 | pixels da cor-chave e quase-chave (dentro da tolerância) recebem alpha 0; os outros não; imagens com alpha real não recebem key; depois do bleed o RGB de nenhum pixel de alpha 0 está dentro da tolerância da chave; a amostra bilinear em uma borda com key de uma imagem verde sobre magenta não tem matiz magenta |
| `RoTextureConverterTests` | FR-8, FR-10 | um BMP, um PNG, um JPG e um TGA convertem cada um para um PNG com as configurações de importação certas por uso; `.dds` dá um aviso `UnsupportedTextureFormat` e retorna o placeholder; uma textura ausente dá um aviso nomeando referrer e arquivo |
| `RoMaterialTests` | FR-9 | 1000 pedidos com uma chave dão um asset de material; chaves que diferem em superfície ou dupla face dão materiais diferentes; a tabela de propriedades da §4.6 por modo (`_Cull`, `_AlphaClip`, keywords, queue) |
| `RoIdempotencyTests` | FR-5, FR-6 | converter uma textura de fixture duas vezes: o segundo resultado é `Skipped`, conjunto de assets, GUIDs e referências inalterados; apagar uma saída e reexecutar a recria com o mesmo conteúdo (o GUID é novo, atribuído pelo Unity); pedir um material em uma raiz de saída vazia converte a textura primeiro |
| `RoDeterminismTests` | FR-16, FR-4 | converter, tirar snapshot do SHA-256 de todo arquivo sob a raiz de saída exceto `.meta`, apagar a raiz, converter de novo, tirar snapshot de novo: idênticos; uma segunda execução no lugar também deixa todo `.meta` idêntico byte a byte; duas origens com o mesmo nome de arquivo em pastas diferentes do Ragnarok dão duas saídas e nenhuma colisão |
| `RoLedgerTests` | FR-5, FR-12 | o arquivo do ledger é ordenado e idêntico byte a byte após recarregar e salvar; um hash de origem ou versão de regras alterado torna a entrada obsoleta; o conversor nunca apaga nem reescreve um arquivo que não pertence a uma entrada do ledger (um asset feito à mão na raiz sobrevive; a área aditiva fica intocada) |
| `RoBatchTests` | FR-10, FR-11 | um lote com um arquivo corrompido e um arquivo ausente termina o resto, lista cada falha uma vez, e não produz `LogError` (`LogAssert.NoUnexpectedReceived`); cancelar salva o ledger e uma reexecução retoma |
| `RoArchitectureTests` | FR-3, FR-13, FR-14 | nenhum tipo nas assemblies do importador deriva de `AssetPostprocessor`, `ScriptedImporter` ou tem `InitializeOnLoad`; as assemblies referenciadas pela assembly `Core` não incluem `UnityEditor.*`; os asmdefs do importador e dos testes têm `includePlatforms == ["Editor"]`; nenhum arquivo C# das assemblies do importador fora de `Core/Formats/` usa `BinaryReader`, `BitConverter`, interpretação baseada em `MemoryStream` ou referencia um tipo do GRF (busca de texto nos arquivos de código), de modo que nenhum formato de arquivo é interpretado fora do GRF e de seus adaptadores |

**Verificações manuais** (executadas pelo responsável, fora do `tasks.md` desde 2026-11-18; registradas com capturas de tela quando visuais):

- FR-7 e FR-8 visual: um modelo e mapa de referência lado a lado com o visualizador de referência, uma textura de folha de perto e de longe sem borda rosa.
- FR-15: copiar o conjunto completo de dados para a pasta de origem com o editor aberto: sem progresso de importação, sem novos `.meta`, e um development build não contém nenhum dos arquivos.
- FR-14: um development build não contém nenhuma assembly `Uninarok.RoImport.*`.
- Critério de sucesso: um lote de texturas do jogo inteiro, depois um segundo lote que reporta tudo como `Skipped` e não altera nenhum arquivo no `git status`.

## 7. Migração e compatibilidade

- **Esconder a pasta de origem.** Com o Unity fechado, renomear `Assets/Editor/GRF Resources` para `Assets/Editor/GRF Resources~` e apagar `GRF Resources.meta` (e os arquivos `.meta` dentro dela, se algum restar). O Unity então ignora a pasta (FR-15). Reabrir o editor; a pasta some da janela Project, o que é esperado.
- **Local antigo dos dados.** `Assets/Res/` (a cópia anterior dos dados usada pelos importadores antigos) já foi removida pelo responsável; não resta nada a decidir.
- **Importadores antigos.** A T0.2 exclui da compilação todo arquivo do pipeline antigo em `Assets/Editor/` (`BmpImporter.cs`, `AssetPostProcessor.cs`, `RsmImpoter.cs`, `RsmImpoter.bkp.cs`, `RswImporter.cs`, `GNDImporter.cs`, `GatImporter.cs`, `UtilExtensions.cs`) envolvendo cada um em `#if RO_LEGACY_IMPORTERS`. O define não é definido em nenhum alvo de build, então nenhum deles roda em nenhum arquivo, onde quer que ele esteja em `Assets/` (FR-3), e o código continua legível para os planos de formato que o substituem (D15). `BmpImporter.cs` e `AssetPostProcessor.cs` são apagados pela T8.1, porque conflitam com FR-3 e FR-8. Os outros são apagados pela tarefa do plano que substitui cada um (0003, 0004, 0005, 0006), não aqui. Definir o define temporariamente traz o pipeline antigo de volta para comparação.

  Estado após a SPEC-0002 (registrado pela T8.3): `BmpImporter.cs` e `AssetPostProcessor.cs` foram apagados (T8.1). Estes permanecem em `Assets/Editor/`, todos excluídos da compilação sob `RO_LEGACY_IMPORTERS`:

  | Arquivo | O que era | Apagado por |
  |---|---|---|
  | `RsmImpoter.cs` | `ScriptedImporter` para modelos `.rsm` | PLAN-0003 (modelos) |
  | `RsmImpoter.bkp.cs` | cópia anterior do importador RSM, atributo já comentado | PLAN-0003 (modelos) |
  | `UtilExtensions.cs` | helpers de `TkVector3` do GRF para `Vector3`; usados apenas por `RsmImpoter.cs` | PLAN-0003 (modelos), junto com `RsmImpoter.cs` |
  | `GNDImporter.cs` | `ScriptedImporter` para terreno `.gnd` | PLAN-0004 (terreno) |
  | `GatImporter.cs` | `ScriptedImporter` para dados de mapa `.gat` | PLAN-0005 (dados do mapa) |
  | `RswImporter.cs` | `ScriptedImporter` para cenas de mapa `.rsw` | PLAN-0006 (cena do mapa) |

  Cada plano posterior apaga seus arquivos (e `.meta`) em sua própria tarefa, e seu teste de arquitetura então não precisa de exceção para eles.
- **Git LFS.** O `.gitattributes` já rastreia `*.png`, `*.spr`, `*.act`, `*.rsw`, `*.gat`, `*.grf`, `*.jpg` e áudio. Uma tarefa adiciona `Uninarok-client/Assets/Art/Imported/**/*.asset filter=lfs diff=lfs merge=lfs -text` para os meshes gerados. Os materiais e o JSON do ledger continuam como texto para diffs legíveis. Se o conjunto de dados de origem em si é commitado fica fora deste plano; a pasta `~` funciona nos dois casos.
- **Verificação do GRF.** A T0.4 prova que as classes de imagem do GRF carregam as imagens de fixture dentro do editor do Unity e registra os membros usados (§4.4).
- **Test framework.** `com.unity.test-framework` é adicionado ao `Packages/manifest.json` (compartilhado com o PLAN-0001).
- **Classe de dados de mapa.** O `Assets/Scripts/MapData.cs` de runtime existente fica como está; o PLAN-0005 decide como ele se torna o asset de dados do mapa.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | Duas assemblies de editor (`Core` para regras, `Editor` para writers e UI) mais uma assembly de testes; camadas verificadas por um teste | Uma assembly (as regras testáveis se misturariam com código de `AssetDatabase`); `Core` para todas as plataformas (iria para os builds, violando o FR-14) |
| D2 | Pasta de origem `Assets/Editor/GRF Resources~/data`, escondida do Unity pelo sufixo `~` | Mantê-la visível e tentar impedir a importação (o Unity importa todo `.bmp`/`.png`/`.tga` e cria arquivos `.meta`; um postprocessor não consegue cancelar); uma pasta fora do projeto Unity (quebra a decisão do responsável de mantê-la em `Editor/GRF Resources`) |
| D3 | API estática explícita e contexto; sem `ScriptedImporter` nem `AssetPostprocessor` | `ScriptedImporter` por extensão (as saídas são sub-assets somente leitura, a conversão é implícita: os problemas que iniciaram este trabalho) |
| D4 | Os GUIDs são atribuídos pelo Unity na primeira importação; as saídas são atualizadas no lugar, e as saídas commitadas são obtidas por pull, não regeneradas em outro lugar | Escolher os GUIDs nós mesmos escrevendo arquivos `.meta` (decisão do responsável: deixar o Unity criá-los e dar refresh; mais frágil entre versões do Unity) |
| D5 | Ledger JSON commitado por categoria mais um cache de hash local não commitado | Ledger em `AssetImporter.userData` (meshes e materiais não têm importador); apenas timestamps de arquivo (não estáveis entre checkouts do git); recalcular o hash do conjunto de dados a cada execução |
| D6 | Mudança de coordenadas por conjugação de matrizes completas com `diag(1,-1,1)`; winding invertido uma vez | Ajustes de sinal de Euler por eixo (a provável causa das rotações erradas nos modelos de referência); espelhar por escala negativa (quebra a iluminação e a física) |
| D7 | Todas as texturas saem como PNG (color key e bleed embutidos). **Os arquivos são lidos pela biblioteca GRF** (classes de imagem para BMP e TGA, e para PNG se funcionar no Unity; caso contrário o `ImageConversion` do Unity); o PNG de saída é codificado pelo Unity | Decodificadores de BMP/TGA escritos à mão (decisão do responsável: usar a biblioteca GRF para ler os dados; trabalho duplicado e risco de variantes raras); manter o BMP/TGA original como assets (sem alpha real, franja magenta nos níveis de mip); `UnityWebRequestTexture` (sem suporte a BMP nem TGA) |
| D8 | O uso da textura (`World`/`Ui`) é decidido pelo caminho de origem | Um argumento de uso por chamada (um arquivo poderia ser convertido duas vezes com configurações diferentes e colidir) |
| D9 | Os caminhos de saída são o caminho canônico do Ragnarok em minúsculas | Manter a caixa original (duas máquinas ou sistemas de arquivos discordam; os caminhos do Ragnarok não diferenciam maiúsculas de minúsculas) |
| D10 | Propriedades do material definidas explicitamente por modo em um único método | Métodos auxiliares do `BaseShaderGUI` (API interna, muda entre versões do URP) |
| D11 | Uma terceira superfície `Blend` para texturas com alpha parcial real, derivada da textura | Tratar todo alpha como cutout (perde bordas suaves); decidir por modelo (a mesma textura precisaria de materiais diferentes por modelo) |
| D12 | Lote síncrono de thread única | Thread pool para decodificação (complexidade antes de uma necessidade medida; os contratos permitem depois) |
| D13 | A janela e o menu abrem uma lista de caminhos, não "converter os assets selecionados" | Seleção da janela Project (os arquivos de origem não são assets do Unity, então não há nada a selecionar) |
| D14 | Saídas pertencentes ao ledger são os únicos arquivos que a ferramenta apaga. Ela sobrescreve essas, mais qualquer arquivo em um caminho gerado reservado (caminho espelhado, `_materials`, `_placeholders`), no lugar (decisão do responsável em 2026-11-17, após a T6.2) | Limpar a pasta de saída inteira antes de uma execução (destrói assets aditivos e feitos à mão); propriedade estrita do ledger também para sobrescritas (após um ledger perdido toda saída existente falharia até ser apagada, o que mudaria seu GUID) |
| D15 | Os importadores antigos são excluídos da compilação de uma vez com `#if RO_LEGACY_IMPORTERS` (decisão do responsável, 2026-11-17) e apagados depois pelo plano que substitui cada um; a pasta de origem continua escondida com `~` (D2) | Confiar apenas na pasta `~` (os importadores antigos ainda disparariam em qualquer arquivo de origem colocado em outro lugar de `Assets/`); comentar o código (um diff grande e ilegível); apagar tudo agora (os planos de formato leem o código antigo como referência); manter a pasta visível e apenas desabilitar os importadores antigos (o Unity ainda importaria toda imagem e criaria um `.meta` por arquivo, violando o FR-15) |
| D21 | A expansão de pastas na janela e no menu mantém apenas os arquivos que o conversor trata (decisão do responsável em 2026-11-18) | Enviar todo arquivo sob a pasta ao conversor (milhares de avisos para efeitos e sprites que não são texturas); filtrar dentro do conversor (uma textura não suportada pedida explicitamente ainda deve avisar, FR-8) |
| D20 | As texturas World mantêm seu tamanho original: escala não potência de dois nenhuma (decisão do responsável em 2026-11-18) | O padrão do Unity de potência de dois mais próxima (distorce imagens tipo UI sob `texture/`, p. ex. `basepic/loading00.jpg`); reclassificar essas pastas como Ui agora (deixado para depois, decisão do responsável) |
| D19 | O `.bmp` de mesmo nome vence sobre `.tga`/`.png`, e os pedidos pelos outros resolvem para ele (decisão do responsável após a T7.1) | O primeiro dono vence para toda extensão, como planejado inicialmente (um modelo que nomeia o `.tga` mostraria o placeholder); a origem com alpha real vence; manter a extensão no nome da saída (renomeia apenas os arquivos em conflito, mas as referências precisariam saber disso) |
| D18 | O lote importa cada asset de forma síncrona conforme é escrito, sem `StartAssetEditing` para o lote inteiro (encontrado ao escrever a T6.4) | Um bloco de edição de assets por chunk, como planejado inicialmente: arquivos novos não podem ser carregados até o bloco terminar, então um material no mesmo chunk que sua textura não receberia nenhuma; resolver as referências após cada chunk: uma segunda passada em todo conversor, mais complexa para um ganho de velocidade que ainda não foi medido (D12) |
| D17 | Uma imagem com alpha real cujo alpha é apenas 0 e 255 é classificada `Keyed` (cutout), encontrado ao escrever a T3.3 | `None`, como escrito inicialmente: um material opaco desenharia seus pixels transparentes sólidos, contra o FR-8; `Partial`: um material com blend para uma textura de borda dura custa ordenação e escrita de profundidade à toa |
| D16 | As imagens do GRF sem alpha chegam a RGBA por `Convert(Bgr24)` e depois `Convert(Bgra32)`; PNG por `IRoPngCodec` (achados da T0.4, §4.4) | `Convert(Bgra32)` direto (o GRF torna o índice 0 da paleta transparente, o que aplicaria key a uma cor não magenta); consulta à paleta no nosso próprio código (lógica de decodificação fora do GRF); registrar um `AbstractImageConverter` apoiado no Unity no GRF para PNG (mais superfície que o fallback planejado, para o mesmo resultado) |

Itens marcados para aprovação do responsável: D2 (a renomeação da pasta), a raiz de saída de arte `Assets/Art/Imported`, e D11 (`Blend`). A D4 foi decidida pelo responsável.

## 9. Riscos

| Risco | Mitigação |
|---|---|
| Regenerar saídas commitadas do zero em outra máquina atribui GUIDs novos e quebra referências em cenas e prefabs commitados | As saídas são atualizadas apenas no lugar; as saídas commitadas são obtidas por pull do controle de versão; uma mudança de regras é regenerada uma vez, por uma pessoa, no lugar e commitada |
| A saída de `EncodeToPNG` pode diferir entre versões do editor, o que quebraria reexecuções idênticas byte a byte | Os testes de determinismo rodam na versão do editor do projeto; a versão das regras do conversor de texturas é incrementada em uma atualização do editor (§4.8) |
| Nomes de pasta coreanos em caminhos de assets do Unity, no git e caminhos longos do Windows | Os testes usam uma fixture de nome coreano; o primeiro lote é executado nos dados de referência; caminhos acima do limite do Windows são reportados como um aviso da classe `CorruptFile`, não um crash |
| Um lote do jogo inteiro é lento em thread única e calcular o hash de gigabytes é lento uma vez | Cache de hash após a primeira execução; lotes em blocos com retomada; a decodificação pura em paralelo fica disponível depois (D12) |
| Crescimento de memória em um lote longo | Blocos de edição com descarregamento (§4.10); medido na execução do critério do jogo inteiro |
| Os nomes de propriedades do URP mudam em uma versão posterior do URP | Um método as define (§4.6); um teste compara a tabela por modo, então uma atualização falha de forma ruidosa |
| Os importadores antigos continuam importando ou confundindo o projeto | Excluídos da compilação pela T0.2 (§7, D15); `Assets/Res` já foi removida |
| O responsável depende da pasta visível `GRF Resources` na janela Project | A janela mostra o caminho de origem e oferece Browse; a pasta é uma renomeação para desfazer, e a configuração pode apontar para qualquer lugar |
| As classes de imagem do GRF se comportam diferente no runtime Mono do Unity do que no GRFEditor (`Utilities.dll` referencia `System.Drawing`), ou não decodificam PNG ou uma variante de TGA | A T0.4 carrega toda fixture pelo GRF no editor antes de qualquer adaptador ser escrito; o PNG recai no decodificador do Unity; uma variante que o GRF não consegue ler é listada uma vez pelo lote e reportada ao mantenedor da biblioteca GRF ou contornada no adaptador, nunca por um decodificador privado |

## 10. Rastreabilidade

"Verificado por" foi preenchido no encerramento (T9.5, 2026-11-18). Toda classe de teste nomeada passa: 318/318 testes EditMode em `Uninarok.RoImport.Tests`, executados pelo Unity Test Framework no editor 6000.7. "Responsável" marca as verificações manuais que o responsável executa (§6).

| FR | Seções do plano | Verificado por |
|---|---|---|
| FR-1 | 4.1, 4.2, 6 | `RoPathTests`, `RoFolderSourceTests`, `RoHashCacheTests`, `RoSourceLocationTests` |
| FR-2 | 2, 4.9, 4.10, 4.11 | `RoIdempotencyTests` (`TextureByPath_WorksWithoutAnyUi`), `RoImportContextTests`, `RoBatchTests`, `RoImportJobsTests`; verificação da janela e do script em `evidence/` (T7.1) |
| FR-3 | 3, 4.2, 4.10, 4.14, 6 | `RoArchitectureTests` (nenhum gancho de importação ou carga nas assemblies do importador nem em `Assembly-CSharp-Editor`), `RoSourceLocationTests` (arquivos de origem não têm GUID); T0.2 |
| FR-4 | 4.5, 4.7, 6 | `RoOutputPathsTests`, `RoAssetWriterTests`, `RoTextureConverterTests` (mesmo nome em duas pastas) |
| FR-5 | 2, 4.7, 4.8, 4.10, 6 | `RoAssetWriterTests`, `RoLedgerTests`, `RoIdempotencyTests`, `RoMaterialTests` (segunda execução ignorada), `RoBatchTests` (retomada); responsável: reexecução do jogo inteiro |
| FR-6 | 4.8, 4.10, 6 | `RoIdempotencyTests` (material em uma raiz vazia converte sua textura), `RoImportContextTests` (frames de dependência) |
| FR-7 | 4.3, 6 | `RoSpaceTests` (lateralidade, eixo para cima, 1 cubo = 1 unidade); responsável: comparação visual com o visualizador de referência, possível quando os PLAN-0003 a 0006 converterem modelos e mapas |
| FR-8 | 4.4, 4.7, 4.12, 6 | `RoImageReaderTests` (BMP, PNG, JPG, TGA), `RoColorKeyTests`, `RoTextureUsageTests`, `RoTextureConverterTests`, `RoPngCodecTests`, `RoPlaceholdersTests`; responsável: textura de folha de perto e de longe |
| FR-9 | 4.6, 6 | `RoMaterialKeyTests`, `RoMaterialTests` (1000 pedidos, um material; `_Cull` 0 quando dupla face) |
| FR-10 | 4.9, 4.10, 4.12, 6 | `RoReportTests`, `RoBatchTests`, `RoTextureConverterTests`, `RoPlaceholdersTests` |
| FR-11 | 4.9, 6 | `RoReportTests`, `RoBatchTests` (sem log de erro para condições esperadas) |
| FR-12 | 4.8, 4.13, 6 | `RoLedgerTests` (asset feito à mão e cena aditiva sobrevivem), `RoAssetWriterTests` (cena aditiva nunca escrita); a própria cena aditiva chega com o PLAN-0006 |
| FR-13 | 2, 3, 6 | os testes de regras acima rodam em EditMode sem fixtures no projeto; `RoArchitectureTests` (Core não tem referência a `UnityEditor`); responsável: a execução em batch mode pela CLI (`-batchmode -runTests`), que precisa do editor fechado |
| FR-14 | 3, 4.14, 6 | `RoArchitectureTests` (os três asmdefs somente de editor); responsável: development build |
| FR-15 | 4.2, 4.14, 7 | `RoSourceLocationTests`; T0.2; cópia completa dos dados observada em `evidence/` (277.460 arquivos, sem `.meta`, sem importação); responsável: development build |
| FR-16 | 4.5, 4.7, 4.8, 6 | `RoDeterminismTests`, `RoLedgerTests` (formato do arquivo), `RoPngCodecTests` (codificação determinística), `RoAssetWriterTests` (sem reescrita de conteúdo idêntico); responsável: reexecução do jogo inteiro |
