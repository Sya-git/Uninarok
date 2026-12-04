# PLAN-0007: Importação de sprites SPR, ACT e PAL (núcleo)

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0007 revisão 3, aprovada em 2026-11-19) |
| **Status** | Implemented (2026-11-19) |
| **Público** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define **como**. Os IDs de requisito (`FR-n`) referem-se ao `spec.md`. Os fatos de formato vêm de [act-reference.md](act-reference.md). As regras de importação compartilhadas (caminhos, origem, writer, ledger, resultados, lote, menu, janela) vêm do [PLAN-0002](../0002-ro-import-foundation/plan.md). Este plano substitui o rascunho anterior (animator controllers e clips por arquivo, retirado pela spec §6).

## 1. Restrições e premissas

- O código de importação vive nos assemblies de editor do PLAN-0002: `Uninarok.RoImport.Core` (puro, adaptadores GRF) e `Uninarok.RoImport.Editor` (assets Unity). O que um sprite precisa **em tempo de execução** (o tipo de dados da animação, o player, o shader) vive em um novo assembly de runtime `Uninarok.Sprites` (`Assets/Scripts/Sprites/`), que não tem referência ao importador.
- **SPR, ACT e PAL são lidos somente pelo GRF** (`Spr`, `Act`, `Pal`) por três adaptadores; nenhum código nosso faz parse dos seus bytes (PLAN-0002 §1, imposto por `RoArchitectureTests`).
- **Decidido pela spec (OQ-1):** imagens como folhas de sprites Unity (uma textura por conteúdo SPR distinto, um sprite por frame), animações como um asset de dados por ACT, um sistema de runtime para todos os sprites, sem `AnimationClip` nem `Animator`.
- Fatos usados (act-reference): índice da ação = animação × 8 + direção (`UninarokDirection`); `SpriteType` 0 indexado / 1 true-colour, `SpriteIndex` contado dentro do seu tipo; −1 = camada vazia; tempo do frame = `AnimationSpeed` × 25 ms; `Width`/`Height` da camada derivados (não armazenados); um ACT não nomeia SPR.
- Medido no conjunto de dados (ferramenta descartável, 2026-11-19): o maior SPR distinto tem 6,7 milhões de pixels (`몬스터/c_amdarais.spr`, 167 frames, frames de até 300 × 500), então **todo SPR cabe em uma textura de 4096 × 4096**; 9 SPR de monstro excedem 2048 × 2048. Todos os SPR distintos juntos somam cerca de **1,07 bilhão de pixels** (monstros 548 M, corpos/cabeças/armas 236 M, headgears 118 M, NPCs 90 M, efeitos 31 M, capas 25 M, o resto 17 M). Versão do Unity 6000.7.0b7, URP 17.7, `com.unity.2d.sprite` 1.0.0 (já no manifest).
- Qual ACT acompanha qual SPR é escolha do chamador (act-reference §6). Os pontos de entrada deste plano pareiam por mesma pasta e mesmo nome base; uma spec posterior passa outros pares pela mesma API.

## 2. Arquitetura

Atende FR-1 a FR-11.

```
  data/sprite/…/x.spr ──┐                     data/palette/…/y.pal
  data/sprite/…/x.act ──┤ IRoSource                     │
                        ▼                               ▼
     RoSprReader / RoActReader (adaptadores GRF)   RoPalReader            Core/Formats
                        │                               │
          RoSpr (frames, paleta)   RoAct (ações, frames, camadas, âncoras, eventos)       Core/Sprites
                        │                    │
          RoSpriteSheetPacker (puro)    RoActCompiler (puro: deduplica ações, achata, regras)
          RoSpriteSheetPixels (puro)          │
                        │                    │
     RoSpriteSheetWriter ── RoSpriteSheetIndex (hash de conteúdo → folha)                     Editor/Sprites
                        │                    │
                        └────► RoSpriteConverter ◄──── RoPaletteConverter
                                     │
                  PNG da folha (+ PNG de índices)  ·  asset SpriteAnimation  ·  PNG da paleta
                                     │
   runtime (Uninarok.Sprites): SpriteAnimation (dados) · SpriteActor (um por sprite) · SpriteSystem (um laço)
                               SpritePalette · shader Uninarok/RoSprite
```

Fluxo de dados de `RoImport.Sprite("sprite/몬스터/poring.act")`:

1. Verificação do ledger (categoria `sprite`): hash do ACT, hash do SPR (dependência), versão das regras → atual = `Skipped`.
2. Ler o ACT e o SPR pelo GRF. Falha = uma issue, nenhuma saída (FR-8).
3. Folha: hash de conteúdo do SPR → `RoSpriteSheetIndex`. Conhecida e presente → reaproveitar (FR-2). Senão empacotar, escrever o(s) PNG(s), fatiar em sprites, registrar no índice.
4. Validar o ACT contra a folha (todo índice dentro da lista do seu tipo, FR-8).
5. ACT estático (1 ação, 1 frame, FR-11) → o resultado é o sprite do frame; sem asset de animação.
6. Senão compilar o ACT (deduplicar ações, achatar) em um asset `SpriteAnimation` que referencia os sprites da folha; escrevê-lo no lugar; registrar a entrada do ledger.

## 3. Assemblies e layout de arquivos

Atende FR-1, FR-3, FR-9, FR-10, FR-11.

| Caminho | Conteúdo | Assembly |
|---|---|---|
| `Assets/Scripts/Sprites/Uninarok.Sprites.asmdef` | assembly de runtime, todas as plataformas, não referencia nada nosso | `Uninarok.Sprites` |
| `Assets/Scripts/Sprites/SpriteAnimation.cs` | o asset de dados (§4.5) | `Uninarok.Sprites` |
| `Assets/Scripts/Sprites/SpriteActor.cs`, `SpriteSystem.cs`, `SpriteSystemDriver.cs`, `SpriteMissingAction.cs` | o player, seu laço de atualização único e o driver oculto do modo play (§4.6) | `Uninarok.Sprites` |
| `Assets/Scripts/Sprites/SpritePalette.cs` | troca de paleta por property block (§4.7) | `Uninarok.Sprites` |
| `Assets/Shaders/Sprites/RoSprite.shader` | `Uninarok/RoSprite`, shader de sprite URP com busca de paleta (§4.7) | asset de runtime |
| `Assets/Editor/RoImport/Core/Formats/` | `RoSprReader`, `RoActReader`, `RoPalReader` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Core/Sprites/` | `RoSpr`, `RoAct`, `RoPal`, `RoSpriteRules`, `RoSpriteSheetPacker`, `RoSpriteSheetPixels`, `RoActCompiler` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Editor/Sprites/` | `RoSpriteConverter`, `RoSpriteSheetWriter`, `RoSpriteSheetIndex`, `RoPaletteConverter`, `RoSpriteOutputPaths`, `SpriteAnimationEditor`, `RoSpritePreviewWindow` | `Uninarok.RoImport.Editor` (referencia `Uninarok.Sprites`) |
| `Assets/Tests/EditMode/RoImport/Sprites/` | testes de importação; `RoSpr`/`RoAct` sintéticos construídos em código | `Uninarok.RoImport.Tests` |
| `Assets/Tests/EditMode/Sprites/` | testes de runtime (player, sistema, paleta) | novo `Uninarok.Sprites.Tests` |

Saídas (raízes do PLAN-0002 §4.5):

| Saída | Caminho |
|---|---|
| Folha (textura principal, fatiada) | `Art/Imported/sprite/_sheets/<h2>/<name>_<h8>.png` — `<h8>` = primeiros 8 hex do SHA-256 do SPR, `<h2>` seus 2 primeiros (mantém as pastas pequenas), `<name>` = nome base do SPR que a produziu primeiro |
| Textura de índices (somente quando pedida, §4.4) | mesma pasta, `<name>_<h8>_index.png` |
| Asset de animação | `Art/Imported/sprite/<folders>/<name>.asset` — espelha o caminho do ACT |
| Textura de paleta | `Art/Imported/palette/<folders>/<name>.png` — espelha o caminho do PAL |
| Índice de folhas | `Assets/Editor/RoImport/Ledger/spritesheets.json` (ao lado dos ledgers) |
| Materiais compartilhados | `Art/_materials/sprite_default.mat` (`Uninarok/RoSprite`) |

## 4. Contratos dos componentes

### 4.1 Adaptadores e tipos de dados

Atende FR-1, FR-3, FR-7, FR-8.

```csharp
public sealed class RoSpr
{
    public int VersionMajor, VersionMinor;
    public IReadOnlyList<RoSprFrame> Indexed;     // SpriteType 0, ordem do arquivo
    public IReadOnlyList<RoSprFrame> TrueColor;   // SpriteType 1, ordem do arquivo
    public RoPal Palette;                         // embutida, 256 entradas
}
public sealed class RoSprFrame { public int Width, Height; public byte[] Indices; public byte[] Rgba; }   // linha de cima primeiro; exatamente um de Indices/Rgba definido
public sealed class RoPal { public Color32[] Colors; }                                                  // 256; índice 0 = transparente por regra (§4.3)
public sealed class RoAct
{
    public int VersionMajor, VersionMinor;
    public IReadOnlyList<RoActAction> Actions;    // ordem do arquivo
    public IReadOnlyList<string> Events;          // tabela de eventos: "atk", "x.wav", …
}
public sealed class RoActAction { public float AnimationSpeed; public IReadOnlyList<RoActFrame> Frames; }
public sealed class RoActFrame  { public IReadOnlyList<RoActLayer> Layers; public int EventId; public IReadOnlyList<Vector2Int> Anchors; }
public readonly struct RoActLayer
{
    public readonly int SpriteType, SpriteIndex;  // SpriteIndex −1 = vazio
    public readonly int OffsetX, OffsetY;
    public readonly bool Mirror;
    public readonly float ScaleX, ScaleY;
    public readonly int Rotation;                 // graus
    public readonly Color32 Tint;
}
public static class RoSprReader { public static bool TryRead(RoPath path, byte[] bytes, out RoSpr spr, out string reason); }
public static class RoActReader { public static bool TryRead(RoPath path, byte[] bytes, out RoAct act, out string reason); }
public static class RoPalReader { public static bool TryRead(RoPath path, byte[] bytes, out RoPal pal, out string reason); }
```

- Membros do GRF usados: `Spr.Images` dividido por tipo de `GrfImage`, `Spr.Palette`; `Act.Actions`, `Action.AnimationSpeed`, `Action.Frames`, `Frame.Layers`, `Frame.SoundId`, `Frame.Anchors` (`OffsetX`, `OffsetY`), `Act.SoundFiles`; `Layer.SpriteType`, `SpriteIndex`, `OffsetX`, `OffsetY`, `Mirror`, `ScaleX`, `ScaleY`, `Rotation`, `Color`. **Não usados:** `Action.Interval` (derivado), `Layer.Width`/`Height` (derivados), `Act.Sprite` (vínculo em memória), `Layer.Angle`/`RotationRadian` (outras visões de `Rotation`). A verificação do mapeamento do GRF (fase 0) confirma cada pareamento e a ordem das linhas de pixels.
**Mapeamento do GRF (TASKS T0.1, verificado no conjunto de referência, 2026-11-19).** Build do GRF 1 em `Assets/Editor/Library/GRF.dll`.

| Nosso campo | Membro do GRF | Notas |
|---|---|---|
| `RoSpr.VersionMajor/Minor` | `Spr.Header.MajorVersion` / `MinorVersion` (bytes) | todo SPR de referência é 2.1 |
| `RoSpr.Indexed` | `Spr.Images` onde `GrfImageType == Indexed8`, na ordem da lista | `Spr.Images` contém todos os frames indexados primeiro, depois todos os true-colour (ordem do arquivo) |
| `RoSpr.TrueColor` | `Spr.Images` onde `GrfImageType == Bgra32`, na ordem da lista | |
| `RoSprFrame.Width/Height` | `GrfImage.Width` / `Height` | |
| `RoSprFrame.Indices` | `GrfImage.Pixels` (Indexed8: 1 byte por pixel) | **linha de cima primeiro** (RLE já decodificado) |
| `RoSprFrame.Rgba` | `GrfImage.Pixels` (Bgra32: 4 bytes **B, G, R, A** por pixel), reordenado para R, G, B, A | **linha de cima primeiro** (o GRF inverte o armazenamento de baixo para cima do arquivo ao carregar) |
| `RoSpr.Palette` | `Spr.Palette.BytePalette` (1.024 bytes, **R, G, B, A** por entrada) | os bytes de alfa armazenados no SPR são 0; o GRF define 255 nas entradas 1–255 e mantém a entrada 0 como armazenada; nossa regra (§4.3) torna o índice 0 transparente de qualquer modo. `GrfImage.Palette` de um frame indexado é a mesma tabela (não usada) |
| `RoPal.Colors` | `new Pal(bytes, Pal.FormatMode.PreserveOriginal).BytePalette` (R, G, B, A) | arquivos PAL armazenam alfa 0 em toda entrada: o adaptador define alfa 255 em todas as entradas (o índice 0 é transparente por regra) |
| `RoAct.VersionMajor/Minor` | `Act.Header.MajorVersion` / `MinorVersion` | conjunto de referência: 2.1, 2.3, 2.4, 2.5 |
| `RoAct.Actions` | `Act.Actions` (ordem da lista) | |
| `RoActAction.AnimationSpeed` | `Action.AnimationSpeed` (float) | |
| `RoActAction.Frames` | `Action.Frames` | |
| `RoActFrame.Layers` | `Frame.Layers` (ordem da lista) | |
| `RoActFrame.EventId` | `Frame.SoundId` | −1 = nenhum, senão um índice em `Act.SoundFiles` |
| `RoActFrame.Anchors` | `Frame.Anchors[i].OffsetX` / `OffsetY` | `Anchor.Other` e `Anchor.Unknown` não usados |
| `RoAct.Events` | `Act.SoundFiles` | contém `atk` e nomes de som em uma tabela |
| `RoActLayer.SpriteType` | `Layer.SpriteType` (`SpriteTypes.Indexed8` = 0, `Bgra32` = 1) | |
| `RoActLayer.SpriteIndex` | `Layer.SpriteIndex` | −1 = vazio; uma camada vazia carrega escala zero e tonalização zero (não usadas) |
| `RoActLayer.OffsetX/Y` | `Layer.OffsetX` / `OffsetY` | |
| `RoActLayer.Mirror` | `Layer.Mirror` | |
| `RoActLayer.ScaleX/Y` | `Layer.ScaleX` / `ScaleY` (float) | |
| `RoActLayer.Rotation` | `Layer.Rotation` (graus inteiros, 0–359 vistos) | |
| `RoActLayer.Tint` | `Layer.Color` (`GrfColor`: `R`, `G`, `B`, `A`) | |

**Não usados:** `Action.Interval` (= `AnimationSpeed × 25`), `Layer.Width`/`Height` (0 quando o ACT é carregado sem seu SPR, senão o tamanho da imagem), `Layer.Angle`/`RotationRadian`, `Act.Sprite`, `Act.Version` (double; os bytes do header são usados no lugar), `Anchor.Other`/`Unknown`.

**Entrada inválida como o GRF a reporta.** Bytes lixo: `GrfException` ("Unrecognized file format") para SPR e ACT. Entrada vazia ou muito curta: `IndexOutOfRangeException`. Um ACT truncado lança exceção. **Um SPR truncado não lança:** o GRF mantém os frames que cabem e lê a paleta de quaisquer que sejam os últimos 1.024 bytes. O adaptador de SPR, portanto, lê as duas contagens de frames que o header declara (bytes 4–7, após o magic `SP` e a versão, o mesmo tipo de verificação de header que o adaptador de RSW faz com seu magic) e rejeita o arquivo quando o GRF carregou menos frames (D11). Um PAL menor que 1.024 bytes também não lança; o adaptador exige exatamente 1.024 bytes.

- Os adaptadores nunca lançam exceção: uma leitura rejeitada é `false` com a mensagem do GRF. O adaptador de ACT recebe apenas os bytes do ACT (`new Act(bytes)`); o pareamento com um SPR é feito pelo conversor.
- Os valores são brutos; nenhuma regra de §4.3 é aplicada aqui.

### 4.2 Folha: `RoSpriteSheetPacker`, `RoSpriteSheetPixels`, `RoSpriteSheetWriter`, `RoSpriteSheetIndex`

Atende FR-1, FR-2, FR-7, FR-9.

```csharp
public static class RoSpriteSheetPacker
{
    public const int Padding = 2, MaxSize = 4096;
    public static bool TryPack(IReadOnlyList<Vector2Int> sizes, out RoSheetLayout layout);   // false somente se > MaxSize (nenhum no conjunto de dados)
}
public sealed class RoSheetLayout { public int Width, Height; public RectInt[] Rects; }     // Rects[i] = frame i; frames indexados primeiro, depois true-colour
public static class RoSpriteSheetPixels
{
    public static byte[] Color(RoSpr spr, RoSheetLayout layout);   // RGBA32: frames indexados pela paleta embutida, índice 0 → alfa 0; true-colour como armazenado
    public static byte[] Index(RoSpr spr, RoSheetLayout layout);   // R8: índice de paleta dos pixels indexados; 0 para pixels transparentes e true-colour
}
```

- **Ordem dos frames e slots.** O slot `s` de uma folha = frame indexado `s` para `s < IndexedCount`, senão o frame true-colour `s − IndexedCount`. O slot de uma camada é `SpriteType == 0 ? SpriteIndex : IndexedCount + SpriteIndex`.
- **Empacotamento.** Nosso próprio empacotador de prateleiras determinístico (ordena por altura, depois por slot), tamanho potência de dois, padding de 2 pixels preenchido por sangria de borda para que a amostragem por ponto nunca mostre um vizinho. `Texture2D.PackTextures` não é usado (layout não estável, FR-9).
- **Configurações de textura (FR-1).** Textura principal: modo de sprite Multiple, filtro point, sem mipmaps, clamp, sRGB, alfa é transparência, sem compressão (RGBA32) neste plano (veja D6 e R1), tamanho máximo 4096. Sprites: um por slot, chamados `f<slot>`, retângulo a partir do layout, **pivô no centro do frame**, `PixelsPerUnit` de §4.3, malha de retângulo completo. Os ids de sprite são derivados do nome para que as referências sobrevivam à reimportação (FR-9). Definidos por `ISpriteEditorDataProvider` (`com.unity.2d.sprite`); a textura de índices é anexada como textura secundária `_IndexTex` por `ISecondaryTextureDataProvider`.
- **API do Unity (TASKS T0.3, spike no Unity 6000.7.0b7, 2026-11-19).** Chamadas, em ordem:
  1. Escrever o(s) PNG(s) com `Texture2D.EncodeToPNG` (principal: `RGBA32`; índices: `TextureFormat.R8`, linear, `SetPixelData`, que codifica como PNG cinza de 8 bits e reimporta como bytes exatos), depois `AssetDatabase.ImportAsset(path, ForceSynchronousImport)`.
  2. Importer da textura de índices: `textureType = Default`, `sRGBTexture = false`, `alphaSource = None`, `mipmapEnabled = false`, `filterMode = Point`, `wrapMode = Clamp`, `npotScale = None`, configurações de plataforma padrão `format = R8`, `textureCompression = Uncompressed`; `SaveAndReimport()`.
  3. Importer principal: `textureType = Sprite`, `spriteImportMode = Multiple`, `spritePixelsPerUnit`, point, clamp, sem mipmaps, sRGB, `alphaIsTransparency`, `npotScale = None`, `maxTextureSize = 4096`; `TextureImporterSettings.spriteMeshType = FullRect`, `spriteGenerateFallbackPhysicsShape = false`; **configurações de plataforma padrão `format = RGBA32` definidas explicitamente** (apenas com `Uncompressed`, uma folha opaca é importada como `RGB24`); `SaveAndReimport()`.
  4. `new SpriteDataProviderFactories().Init()`, `GetSpriteEditorDataProviderFromObject(importer)`, `InitSpriteEditorDataProvider()`; `SetSpriteRects(SpriteRect[])` com `name`, `rect`, `alignment = Center` (ou `Custom` com `pivot`), `spriteID`; `GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(…)` com os mesmos ids; `GetDataProvider<ISecondaryTextureDataProvider>().textures = { new SecondarySpriteTexture { name = "_IndexTex", texture } }`; `Apply()`; `importer.SaveAndReimport()`.
  - **Ids de sprite:** `spriteID = new GUID(<32 hex de MD5("uninarok-sprite:" + nome do sprite)>)`. Após duas reimportações forçadas, os nomes, retângulos, pivôs, PPU, ids de sprite, file ids de sub-assets e a textura secundária permaneceram inalterados.
  - **Renderização:** um `SpriteRenderer` vincula a textura secundária do sprite à propriedade de material de mesmo nome (`_IndexTex`); uma textura de paleta definida por um `MaterialPropertyBlock` recolorou exatamente os pixels com índice > 0 (paleta sRGB 256 × 1, valores lidos de volta inalterados), deixou inalterados os pixels true-colour (índice 0) e não criou textura. `Camera.Render()` do URP em uma `RenderTexture` funciona para testes.
  - Nenhuma ressalva além da do RGB24 foi encontrada.
- **Textura de índices (FR-7).** Escrita somente quando o chamador pede suporte a paletas (`RoSpriteOptions.Palettes`), porque acrescenta 1 byte por pixel a toda folha que a tem; R8, point, sem sRGB, sem compressão, sem mipmaps.
- **Deduplicação por conteúdo (FR-2).** `RoSpriteSheetIndex` mapeia um hash de conteúdo de SPR (SHA-256 do arquivo, como o `IRoSource` o fornece) ao caminho da sua folha e se ela tem textura de índices. Converter qualquer SPR primeiro busca seu hash; uma folha presente é reaproveitada (`Skipped`), uma folha sem textura de índices ganha uma quando paletas passam a ser pedidas. As folhas pertencem ao índice, não a uma entrada de ledger, porque uma folha atende muitas origens (o ledger permite um dono por saída, PLAN-0002 §4.8). O índice é JSON, ordenado, reescrito somente quando muda.
- Folhas que nenhuma animação referencia mais não são apagadas por este plano (R5).

### 4.3 Regras: `RoSpriteRules`

Atende FR-1, FR-3, FR-5, FR-6.

Uma tabela de constantes nomeadas, cada uma verificada pela verificação de regras (fase 0) contra o visualizador de referência e fixada por testes:

| Regra | Valor final (`RoSpriteRules`) | Verificada por |
|---|---|---|
| Tempo do frame | `AnimationSpeed × 25` ms (`FrameUnitMs`) | act-reference §4 (confirmado) |
| Direcional | a contagem de ações é um múltiplo não nulo de 8 (`IsDirectional`); nenhuma sobrescrita por arquivo é necessária: os 49 efeitos de oito ações são carrinhos com 8 direções distintas, ou se repetem em pares, ou são idênticos (T0.2) | verificação de regras, contagens da T0.4 |
| Offset da camada | posição em pixels do **centro** da imagem relativa à origem, X para a direita, **Y para baixo** (`OffsetYDown`) | verificação de regras, owner |
| Origem | o ponto de chão da unidade (pés) | verificação de regras, owner |
| Pixels por unidade | **35 pixels de sprite por célula GAT** (`PixelsPerGatCell`), então `PixelsPerUnit` = 35 / `RoUnits.GatCell` = **70** | verificação de regras, owner |
| Espelhamento | flip horizontal em torno do próprio centro da camada, antes da escala e da rotação (`MirrorAboutLayerCentre`) | verificação de regras, owner |
| Rotação | graus, **no sentido horário na tela**, em torno do centro da camada (`RotationClockwise`) | verificação de regras, owner |
| Escala | multiplica o tamanho da imagem; aplicada antes da rotação (`ScaleBeforeRotation`) | verificação de regras, owner |
| Tonalização | multiplica a cor do frame, alfa incluído (`TintMultipliesAlphaIncluded`) | verificação de regras, owner |
| Índice 0 da paleta | transparente qualquer que seja o alfa armazenado (`PaletteIndex0Transparent`) | act-reference §5 |
| Ordem de desenho | camadas na ordem do arquivo, as posteriores por cima (`LaterLayersOnTop`) | verificação de regras, owner |
| Loop | toda ação faz loop; o chamador decide segurar o último frame (morte) (`EveryActionLoops`) | verificação de regras, owner |

**Verificação de regras (TASKS T0.2, 2026-11-19).** Folhas de contato do conjunto de referência (poring em 8 direções e todas as animações, um monstro true-colour, corpo + cabeça na âncora, espadachim com espada e rastro, NPC, emote, ACT de classe de capa na folha raiz, item no chão, um carrinho de 8 ações) foram desenhadas sob estes valores em uma grade de células GAT; o owner as comparou com o visualizador de referência (poring, monstro true-colour, espada, e lunatic para o conjunto completo de regras) e confirmou toda regra inalterada.

Uma mudança de regras toca somente esta tabela e seus testes de fixação, e aumenta `RoSpriteConverter.RulesVersion`.

### 4.4 Conversor: `RoSpriteConverter`, `RoPaletteConverter`

Atende FR-2, FR-8, FR-9, FR-11 (usa SPEC-0002 FR-5, FR-6, FR-16).

```csharp
public sealed class RoSpriteOptions { public bool Palettes; }                 // escrever / anexar a textura de índices
public sealed class RoSpriteConverter : IRoConverter                          // RoJobKind.Sprite; Handles(.act)
{
    public const string Category = "sprite";
    public const int RulesVersion = 1;
    public RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath act);                     // pareia o act com o .spr de mesmo nome
    public static RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath act, RoPath spr, RoSpriteOptions options);
}
public sealed class RoPaletteConverter : IRoConverter { /* RoJobKind.Palette; Handles(.pal) */ }
// RoImportContext ganha: RoResult<UnityEngine.Object> Sprite(RoPath act, RoPath spr, RoSpriteOptions options = null);   memoizado por execução
// RoImport ganha:        Sprite(string actPath, RoImportOptions o = null), Palette(string palPath, RoImportOptions o = null)
```

- **Resultado.** Um asset `SpriteAnimation`, ou, para um ACT estático (1 ação com 1 frame com no máximo uma camada não vazia), o `Sprite` do frame (FR-11). Um frame estático cujo offset de camada não é (0, 0) ganha seu próprio sprite `f<slot>@<x>_<y>` na folha com o pivô movido pelo offset, para que o sprite sozinho seja posicionado corretamente; a verificação de dados (fase 0) conta quantos precisam disso.
- **Verificação de dados (TASKS T0.4, todo `sprite/`, 2026-11-19).** 106.412 arquivos ACT, todos lidos pelo GRF (80.963 sob `로브`, todos com 104 ações). Estáticos (1 ação, 1 frame, no máximo uma camada não vazia): **10.210**; destes, **125** têm offset de camada diferente de zero (amostras: `아이템/shoes` (0, −7), `아이템/가드` (0, −5), `book/책닫기` (4, −1)) e **0** não desenham nada. Mais 183 arquivos têm uma ação mas não são estáticos (vários frames ou camadas) e viram animações. Contagem de ações que não é múltiplo de 8: **10.460** (아이템 10.193, 이팩트 178, item 23, 몬스터 20, npc 19, root 16, 악세사리 6, book 5). Exatamente 8 ações: 1.123 (npc 1.016, 몬스터 54, 이팩트 49, 아이템 4); se os 49 efeitos são direcionais é uma questão de regras (§4.3, R7). Contagens mais comuns: 104 (93.098 com 로브), 1 (10.393), 40 (1.468), 8 (1.123), 64 (112), 48 (64), 56 (35).
- **Ledger** (categoria `sprite`): origem = o ACT; saídas = o asset de animação (nenhum para um resultado estático); dependências = o SPR (caminho e hash), de modo que um SPR alterado reconverte todo ACT que o usa.
- **Sem saída parcial (FR-8).** Tudo é construído em memória, depois escrito: a folha primeiro (compartilhada, então uma falha posterior deixa apenas uma folha válida e reutilizável), depois a animação. Issues, cada uma uma vez, nomeando o arquivo: `SourceMissing` (nenhum SPR ao lado do ACT), `CorruptFile` (o GRF o rejeitou), `UnsupportedSprVersion`, `UnsupportedActVersion`, `SpriteIndexOutOfRange` (uma camada aponta para fora da lista do seu tipo; desde D16 um **warning**: a camada compila como vazia e o arquivo converte), `SpriteSheetTooLarge` (acima de 4096, nenhum no conjunto de dados). Nomes de evento desconhecidos são mantidos e reportados uma vez como info (`a`, `atk.txt`).
- **Paletas.** Um `.pal` vira um PNG 256 × 1 (point, clamp, sem mipmaps, sem compressão, sRGB, índice 0 alfa 0), categoria de ledger `palette`.
- **Menu e janela.** `RoJobKind.Sprite` e `RoJobKind.Palette` entram no enum, no registro, na janela e no menu (`Tools/Ragnarok/Convert Sprite Folder…`, `Convert All Palettes`). A importação por categoria é uma spec posterior; este plano converte o que lhe é dado.

### 4.5 Dados de animação: `RoActCompiler` → `SpriteAnimation`

Atende FR-3, FR-4, FR-6.

```csharp
public sealed class SpriteAnimation : ScriptableObject          // Uninarok.Sprites
{
    public const float FrameUnitMs = 25f;
    public Sprite[] Sprites;           // por slot (§4.2); compartilhado com toda animação que usa a folha
    public float PixelsPerUnit;        // de RoSpriteRules
    public int FileActionCount;        // como no ACT
    public bool Directional;
    public short[] ActionMap;          // ação do arquivo → ação única (FR-4)
    public ActionData[] Actions;       // ações únicas
    public FrameData[] Frames;
    public LayerData[] Layers;
    public Vector2Int[] Anchors;       // pixels, Y para baixo como no arquivo
    public string[] Events;            // tabela de eventos
    public int MaxLayers;              // slots de que um player precisa

    [Serializable] public struct ActionData { public int FirstFrame; public int FrameCount; public float FrameMs; }
    [Serializable] public struct FrameData  { public int FirstLayer; public short LayerCount; public short EventId; public int FirstAnchor; public short AnchorCount; }
    [Serializable] public struct LayerData  { public short Slot; public short OffsetX, OffsetY; public bool Mirror; public float ScaleX, ScaleY, Rotation; public Color32 Tint; }   // Slot −1 = vazio

    public bool TryGetAction(int animation, int direction, SpriteMissingAction policy, out int uniqueAction);
}
```

- **Arrays planos**, sem listas aninhadas: baratos de serializar, amigáveis ao cache para o laço de atualização, sem alocação em tempo de execução.
- **Deduplicação (FR-4).** `RoActCompiler` compara ações por valor (velocidade, camadas de cada frame, evento, âncoras) e mantém a primeira; `ActionMap` aponta toda ação do arquivo para sua ação única. Uma ação totalmente vazia permanece como dado (FR-5).
- **Busca e FR-5.** `TryGetAction` calcula a ação do arquivo (`Directional ? animation × 8 + direction : animation`). Dentro da contagem de ações do arquivo → essa ação, mesmo vazia (não desenha nada). Fora → `policy`: `DrawNothing` retorna false; `Fallback` tenta a primeira direção da mesma animação, depois a animação 0 na direção pedida, depois a ação 0.
- Os valores em pixels são armazenados como no arquivo; o player converte com `PixelsPerUnit` e as regras (Y para baixo → Y para cima do Unity).

### 4.6 Player de runtime: `SpriteActor`, `SpriteSystem`

Atende FR-3, FR-5, FR-6 (modo de exibição da spec §6).

```csharp
public enum SpriteMissingAction { DrawNothing, Fallback }
public sealed class SpriteActor : MonoBehaviour
{
    public SpriteAnimation Data;
    public SpriteMissingAction Missing = SpriteMissingAction.DrawNothing;
    public int Animation { get; }  public int Direction { get; }             // atual
    public float Speed = 1f;                                                 // multiplica o tempo do frame (velocidade de andar, de ataque)
    public bool Billboard = true;
    public void Play(int animation, int direction, bool restart = true);    // restart = false mantém o frame (troca de direção)
    public int CurrentFrame { get; }
    public bool TryGetAnchor(int index, out Vector3 localPosition);          // FR-6
    public event Action<SpriteActor, string> FrameEvent;                     // "atk" ou um nome de som, no início do frame
}
public static class SpriteSystem { /* registro + um driver oculto; laço em LateUpdate sobre todos os atores */ }
```

- O ator cria `MaxLayers` `SpriteRenderer`s filhos (`Layer_0…`), ordem de ordenação por slot, material compartilhado `sprite_default.mat`, sem sombras. A cada troca de frame define, para cada slot, o sprite (ou o desabilita para −1/não usado), a posição local (offset / PPU, Y invertido, um pequeno passo em z por slot), a rotação, a escala, `flipX` para espelhamento e a cor para tonalização.
- **Um laço (desempenho).** Os atores se registram ao habilitar; o `SpriteSystem` avança o tempo, calcula o frame (`elapsed / (FrameMs × Speed)` módulo a contagem de frames) e toca nos renderers **somente quando o índice do frame muda**; aplica a orientação billboard (rotação para o yaw da câmera, câmera em cache, ignorada quando a câmera não se moveu). Sem `Update` por ator, sem alocação por frame.
- **Tempo compartilhado.** Tempo e frame são uma pequena struct de estado no ator; uma spec de composição posterior pode fazer vários atores lerem o estado de um líder. Este plano expõe o estado mas não acrescenta composição.
- Os eventos disparam uma vez por entrada de frame (FR-3); nada é reproduzido (áudio é uma spec posterior).

### 4.7 Troca de paleta: `SpritePalette`, shader `Uninarok/RoSprite`

Atende FR-7, FR-1.

- `Uninarok/RoSprite`: shader de sprite unlit compatível com URP 2D, transparente, cull off, cor por renderer. Amostra `_MainTex`; quando `_PaletteTex` está definida e o sprite tem `_IndexTex` (vinculada pelo `SpriteRenderer` a partir da textura secundária do sprite), um pixel cujo índice é maior que 0 toma sua cor da linha da paleta (256 × 1, point) em vez de `_MainTex`, mantendo alfa e tonalização. Pixels true-colour têm índice 0 e permanecem inalterados. Escrito à mão e commitado, não gerado.
- `SpritePalette.Apply(SpriteActor actor, Texture2D palette)` / `Clear(actor)`: um `MaterialPropertyBlock` em cache por ator, definido nos renderers das suas camadas; sem nova textura, sem novos frames.

### 4.8 Pré-visualização: `SpriteAnimationEditor`, `RoSpritePreviewWindow`

Atende FR-10.

- O inspetor de um `SpriteAnimation` mostra contagens (ações, ações únicas, frames, camadas) e um botão "Open preview". A janela reproduz o asset em uma cena de pré-visualização (`PreviewRenderUtility`) com um campo de número de animação, um seletor de direção (8 botões dispostos como bússola), play/pause/step, velocidade, política de ação ausente, um slot de paleta e âncoras desenhadas como marcadores. Somente editor.

## 5. Threads e ciclo de vida

Atende FR-8, FR-9.

- Importação: thread principal, síncrona, dentro do lote do PLAN-0002 §4.10 (edição do `AssetDatabase` em lote pelo `RoAssetWriter`). Os buffers de pixels de um SPR são liberados após a escrita da sua folha; a memória é limitada pela maior folha (4096² × 5 bytes ≈ 84 MB). O checkpoint a cada 200 jobs descarrega assets não usados.
- Em tempo de execução: o `SpriteSystem` roda na thread principal em `LateUpdate`; atores e dados são somente leitura durante o laço. Seguro contra domain reload: o registro é reconstruído a partir dos atores habilitados (statics reiniciados por `[AutoStaticsCleanup]`, D12).

## 6. Plano de testes

Atende todo FR. NUnit em EditMode. Testes dependentes de dados são `[Category("NeedsData")]`; testes puros constroem `RoSpr`/`RoAct` em código.

| Classe de teste | FR | Verificações |
|---|---|---|
| `RoSprReaderTests`, `RoActReaderTests`, `RoPalReaderTests` (`NeedsData`) | 1, 3, 8 | arquivos de referência lidos com as contagens registradas pela verificação do mapeamento do GRF; `SpriteType`/`SpriteIndex` por tipo; entrada truncada e vazia retornam false, nunca lançam |
| `RoSpriteSheetPackerTests` | 1, 9 | layout determinístico; sem sobreposição; dentro dos limites; potência de dois; padding com sangria; 100 frames → uma textura |
| `RoSpriteSheetPixelsTests` | 1, 7 | paleta aplicada; índice 0 transparente qualquer que seja o alfa; true-colour mantém o alfa; a textura de índices contém índices apenas para pixels indexados |
| `RoSpriteRulesTests` | 3, 5, 6 | a tabela de §4.3 fixada |
| `RoActCompilerTests` | 3, 4, 5 | o achatamento mantém todo campo de camada; ações idênticas armazenadas uma vez e mapeadas; ações vazias mantidas; ms do frame = speed × 25; detecção de não direcional |
| `SpriteAnimationLookupTests` | 5 | dentro da contagem → ação mesmo vazia; fora → `DrawNothing` false, cadeia de `Fallback` |
| `RoSpriteConverterTests` | 2, 8, 9, 11 | par sintético → folha + asset nos caminhos de §3; segundo SPR idêntico reaproveita a folha; ACT contra a folha de outro arquivo; corrompido, SPR ausente → uma issue e nenhuma saída; índice fora do intervalo → converte, aquela camada vazia, um warning (D16); ACT estático → somente sprite; segunda execução `Skipped`; execução forçada mantém GUIDs, ids de sprite e bytes |
| `RoPaletteConverterTests` | 7 | 256 × 1, índice 0 transparente |
| `SpriteActorTests` (Uninarok.Sprites.Tests) | 3, 5, 6 | avanço de frame com velocidade; renderers mudam somente na troca de frame; frame vazio esconde slots; âncoras; eventos uma vez por frame; troca de direção mantém o frame com `restart: false` |
| `SpriteSystemTests` | 3 | 1.000 atores: zero alocação de GC por frame; desabilitar cancela o registro |
| `SpritePaletteTests` | 7 | renderização de um sprite com duas paletas difere por pixel, sem nova textura; pixels true-colour inalterados |
| `RoSpriteReferenceTests` (`NeedsData`) | 1–9, 11 | o conjunto de referência da spec §5 converte sem falha; contagem de folhas = hashes de SPR distintos; ações armazenadas ≤ ações do arquivo |

**Verificações manuais** (evidência no PR, Unity MCP ou owner): sprites de referência contra o visualizador de referência (layout, tempo, direção, espelhamento, rotação); nítido em 1× e 4×; uma arma oculta ao andar; troca de paleta em um corpo; 300 atores em tela com o Profiler (tempo do laço de atualização, zero GC).

## 7. Migração e compatibilidade

- Não existe hoje importador para estes formatos; nada é apagado. A pasta de origem continua oculta do Unity (`~`).
- `RoJobKind` ganha `Sprite` e `Palette`; `RoIssueCode` ganha `UnsupportedSprVersion`, `UnsupportedActVersion`, `SpriteIndexOutOfRange`, `SpriteSheetTooLarge`. `Uninarok.RoImport.Editor` e `Uninarok.RoImport.Core` ganham uma referência a `Uninarok.Sprites` (D13), o de editor também a `Unity.2D.Sprite.Editor`; `RoArchitectureTests` tem os novos asmdefs adicionados às suas verificações.
- As folhas PNG caem sob a regra LFS existente para PNG; as animações `.asset` sob a regra LFS `Art/Imported/**/*.asset`.
- Uma spec posterior (agrupamento por objeto do jogo, importação por categoria, composição) chama `RoImportContext.Sprite(act, spr, options)` com seus próprios pares e lê o estado de tempo compartilhado dos atores; nada aqui precisa mudar para isso.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | Ler somente pelo GRF; regras testadas com dados sintéticos | Parser próprio (PLAN-0002 §1) |
| D2 | Uma folha por conteúdo de SPR distinto, pertencente a um índice de conteúdo, compartilhada por todo ACT | Uma folha por arquivo (60.438 folhas de capa em vez de 294); propriedade pelo ledger (um dono por saída) |
| D3 | ACT → um asset de dados `SpriteAnimation` com arrays planos e um mapa de ações | AnimationClips + Animator (spec OQ-1: milhões de assets, sem relógio compartilhado, custo por instância) |
| D4 | Um laço `SpriteSystem`, renderers tocados somente na troca de frame | `Update` por ator; Animator |
| D5 | `SpriteRenderer` filho por slot de camada | Uma malha combinada por frame (desenho mais rápido, mas perde tonalização e ordem por camada, mais código); mantida como fallback se a verificação de orçamento estourar o orçamento |
| D6 (owner, 2026-11-19) | Textura principal RGBA32 sem compressão, textura de índices R8 somente quando paletas são pedidas; medido na execução com todos os dados | Folhas só de índices decodificadas pelo shader (4× menores, exatas, mas toda visualização de uma folha precisa do shader e o editor mostra imagens cinza); BC7 (4× menor, não exato por pixel, FR-1) — ambas mantidas como opções para R1 |
| D7 | Pivô no centro do frame; offsets aplicados pelo player | Pivô por uso da camada (um sprite é compartilhado por muitas camadas e arquivos) |
| D8 | A unidade de job é o ACT; o SPR é uma dependência | SPR como unidade (um ACT sem SPR próprio não poderia ser pedido) |
| D9 | ACT estático → somente sprite (FR-11), com um sprite de offset apenas quando o offset não é zero | Um asset de animação para um frame |
| D10 | Folhas não usadas são mantidas; a limpeza é uma ferramenta posterior | Apagar por contagem de referências durante a importação (lento, arriscado com execuções parciais) |
| D11 (T0.1) | O adaptador de SPR lê as duas contagens de frames declaradas no header e rejeita um arquivo em que o GRF carregou menos (o GRF aceita um SPR truncado em silêncio) | Confiar no GRF (um arquivo cortado converteria com frames faltando, FR-8); regravar pelo GRF e comparar (lento, a saída RLE pode diferir) |
| D12 (T2.3) | O `SpriteSystem` reinicia seus statics com o `[AutoStaticsCleanup]` do Unity 6.7 (o analisador o exige para estado estático; a classe é `partial` para o seu gerador); o `SpriteActor` é `[ExecuteAlways]` para se registrar e mostrar seu primeiro frame no modo de edição (nenhum tick roda fora do modo play exceto os testes e a pré-visualização); o driver é seu próprio `SpriteSystemDriver.cs` (um MonoBehaviour por arquivo) | Reinício por `RuntimeInitializeOnLoadMethod` (gera UAL0010/UAL0013); atores em modo de edição que não desenham nada |
| D13 (T4.1) | `Uninarok.RoImport.Core` referencia o `Uninarok.Sprites` de runtime (sem código de editor) para que `RoActCompiler` produza os próprios arrays `ActionData`/`FrameData`/`LayerData` do `SpriteAnimation` (`RoCompiledAct`), que o conversor copia para o asset | Um conjunto paralelo de structs só do Core convertido campo a campo na camada de editor (duas cópias de um mesmo layout para manter em sincronia) |
| D14 (T5.2) | Detalhes do conversor: (a) o índice de folhas é carregado uma vez por execução e salvo com os ledgers (`RoImportContext.SaveWithLedgers`), não após cada folha; (b) toda verificação (versões a partir do header, leitura GRF, compilação contra as contagens do SPR, empacotamento) roda antes de qualquer escrita, então um arquivo ruim não deixa folha também; (c) sprites de offset `f<slot>@x_y` que outros ACT acrescentaram a uma folha compartilhada são mantidos quando a folha é reescrita; (d) uma execução pede paletas com `RoImportOptions.SpritePalettes` (`RoImportContext.SpritePalettes`), uma spec posterior por par com `RoSpriteOptions`; (e) o índice de folhas registra a contagem de frames indexados de cada folha, de modo que um sprite estático atual é encontrado sem ler o SPR; (f) os adaptadores expõem `TryReadVersion` (somente bytes do header) porque o próprio GRF recusa SPR 1.x | Salvar o índice por folha (cerca de 17.000 reescritas de um arquivo crescente em uma execução completa); escrever a folha antes de verificar o ACT (uma folha reutilizável mas não pedida em caso de falha) |
| D15 (T5.4) | `SpriteActor.Step(seconds)` avança um ator isolado, para ferramentas e a pré-visualização do editor (que não deve dar tick nos atores da cena); no jogo somente o `SpriteSystem` avança atores | Expor `SpriteSystem.Tick` ao editor (ele avança todo ator); um segundo player só de pré-visualização |
| D16 (owner, 2026-11-21, SPEC-0008 T7.4) | Uma camada cujo índice de imagem está além da lista do seu tipo compila como uma **camada vazia** (slot −1, com chave de vazio para que ações iguais ainda se unam) e o conversor reporta um warning `SpriteIndexOutOfRange` por arquivo com a contagem e a primeira localização; um tipo de imagem desconhecido ainda rejeita o arquivo. Visto nos dados reais: quatro ACT de capa (`c_guardian_angelwing` e `lop_bunny_cloak` `마도기어_여`, 372 de 456 camadas além de um SPR de 9 imagens; `c_evil_scythe` e `c_sakura_wing` `kagerou_여`, 16 camadas em pick up e cast); no visualizador de referência esses frames mostram nada ou a imagem errada, então são importados quebrados como o cliente os mostra | Rejeitar o arquivo (revisão 3: uma camada ruim perdia a animação inteira e, na SPEC-0008, a capa inteira); limitar à última imagem (desenha uma figura errada) |

D6 aprovada pelo owner (2026-11-19): RGBA32 agora; a execução com todos os dados mede o total real e o owner decide sobre as opções de R1 a partir desse número. **R1 decidido pelo owner (2026-11-19), após a execução de amostra de §9: manter RGBA32** (sem compressão, exato por pixel). D3–D5 aprovadas pelo owner com o plano (2026-11-19).

## 9. Riscos

| Risco | Mitigação |
|---|---|
| R1 Tamanho das texturas: todos os SPR distintos ≈ 1,07 G pixels → cerca de 4,3 GB como RGBA32 (+1 byte/px onde há paletas), antes da sobrecarga de empacotamento | a execução com todos os dados mede o total real; opções prontas sem mudar a estrutura dos assets: BC7 por plataforma (não exato), folhas só de índices (exatas, shader em todo lugar), ou converter apenas o que o jogo usa (uma spec posterior escolhe categorias) **Execução de amostra (TASKS T6.2, escolha do owner, 2026-11-19):** 1.053 ACT (548 corpos com paletas, 502 armas, 3 monstros) → 685 folhas (482 com índice), 0 falhas; 451 s na primeira execução, 4,0 s na segunda (tudo pulado). 206,9 M de pixels de frame viraram 352,2 M de pixels de folha (**×1,70**, principalmente arredondamento para potência de dois; a maioria das folhas é 512 × 1024 ou 1024 × 1024): 1.344 MiB como RGBA32 + 331 MiB R8 em memória, 133 MiB de PNG de folha + 64 MiB de PNG de índices + 55 MiB de assets de animação em disco. Extrapolado para os 1,07 G de pixels distintos: cerca de 1,8 G de pixels de folha, **≈ 6,8 GiB em RGBA32** se toda folha fosse carregada, ≈ 0,7 GB de PNG em disco. Uma opção adicional: folhas de tamanho não potência de dois (o Unity as aceita sem compressão), que remove a maior parte do ×1,70. |
| R2 Uma regra de §4.3 difere do candidato | a verificação de regras confere cada uma contra o visualizador de referência; cada regra é uma constante com um teste de fixação |
| R3 A API de dados do sprite editor ou texturas secundárias se comportam diferente no Unity 6000.7 beta | O spike da API do Unity (fase 0) testa isso primeiro (criar, fatiar, anexar `_IndexTex`, reimportar, ids estáveis); isolado em `RoSpriteSheetWriter` |
| R4 Tempo de importação com ~108.000 ACT e ~17.000 SPR distintos | Deduplicação por conteúdo, skip pelo ledger, edição de assets em lote; a execução com todos os dados registra o tempo; uma execução completa é retomável |
| R5 Folhas órfãs se acumulam após mudanças na origem | O índice lista os usuários; uma ferramenta de limpeza posterior; as folhas são pequenas diante do total |
| R6 Muitos renderers de camada (monstros com até 10) custam draw calls | Mesmo material e folha por ator agrupam bem em batch; a verificação de orçamento mede 300 atores; fallback D5 **Verificação de orçamento (TASKS T7.2, aceita pelo owner em 2026-11-19, medida no editor, não em uma build de desenvolvimento):** 300 atores da amostra (775 renderers de camada), URP, 1280 × 720: `SpriteSystem` 0,30 ms/frame (pior 1,09 ms), renderização da câmera 0,98 ms em tela / 0,83 ms fora de tela, **0 bytes** de alocação gerenciada em 600 frames. Fallback D5 não necessário. |
| R7 Arquivos de 8 ações que não são direcionais (efeitos) | Regra em §4.3 com verificação na verificação de regras; a flag é por arquivo e pode ser sobrescrita pelo chamador |

## 10. Rastreabilidade

Verificação de encerramento (TASKS T7.3, 2026-11-19): os 157 testes de `Uninarok.Sprites.Tests`, `Uninarok.RoImport.Tests.Sprites` e `RoArchitectureTests` passam.

| FR | Seções do plano | Testes aprovados e evidência registrada |
|---|---|---|
| FR-1 | 4.1, 4.2, 4.3, 4.7, 6 | `RoSprReaderTests`, `RoSpriteSheetPackerTests`, `RoSpriteSheetPixelsTests`, `RoSpriteSheetWriterTests`, `SpritePaletteTests`, `RoSpriteReferenceTests`; T7.1 chão claro/escuro em 1× e 4× (owner) |
| FR-2 | 2, 4.2, 4.4, 6 | `RoSpriteSheetIndexTests`, `RoSpriteConverterTests` (SPR idêntico reaproveita a folha, ACT contra a folha de outro arquivo), `RoSpriteReferenceTests` (uma folha por conteúdo distinto); amostra da T6.2: 1.053 ACT → 685 folhas |
| FR-3 | 4.1, 4.3, 4.5, 4.6, 6 | `RoActReaderTests`, `RoActCompilerTests`, `RoSpriteRulesTests`, `SpriteAnimationLookupTests`, `SpriteActorTests`, `SpriteSystemTests`; regras da T0.2 e T7.1 (owner) |
| FR-4 | 4.5, 6 | `RoActCompilerTests`, `RoSpriteReferenceTests` (poring armazena 36 de 72) |
| FR-5 | 4.3, 4.5, 4.6, 6 | `SpriteAnimationLookupTests`, `SpriteActorTests`, `RoActCompilerTests`, `RoSpriteConverterTests` (arma), `RoSpriteReferenceTests` (espada vazia ao andar, desenhada no ataque 2); T5.4 pré-visualização com alternativa / não desenhar nada |
| FR-6 | 4.3, 4.5, 4.6, 6 | `SpriteActorTests` (âncoras), `RoSpriteRulesTests`; T7.1 cabeça na âncora e unidades em células GAT (owner; o contato com o chão sob câmera inclinada é da spec de exibição, `BACKLOG.md`) |
| FR-7 | 4.2, 4.4, 4.7, 6 | `RoPalReaderTests`, `RoPaletteConverterTests`, `SpritePaletteTests`, `RoSpriteSheetPixelsTests`; T5.4 e T7.1 corpo com duas paletas de roupa (owner) |
| FR-8 | 4.1, 4.4, 5, 6 | testes de truncamento dos leitores, `RoSpriteConverterTests` (corrompido, SPR ausente, versão não suportada: uma issue, nenhuma saída; fora do intervalo: um warning, a camada não desenha nada, D16); T6.2 0 falhas |
| FR-9 | 4.2, 4.4, 5, 6 | `RoSpriteSheetWriterTests` (segunda escrita não muda nada), `RoSpriteSheetIndexTests`, `RoSpriteConverterTests` (segunda execução pulada, execução forçada mantém GUIDs, ids e bytes, SPR alterado converte de novo); T6.2 segunda execução 4,0 s tudo pulado |
| FR-10 | 4.8, 6 | T5.4: contagens do inspetor e pré-visualização (direções, step, velocidade, política de ação ausente, paleta, âncoras) em sprites convertidos, frames salvos como evidência |
| FR-11 | 4.4, 6 | `RoSpriteConverterTests` (sprite estático, sprite de offset), `RoSpriteReferenceTests` (item no chão e ícone de skill são sprites) |
